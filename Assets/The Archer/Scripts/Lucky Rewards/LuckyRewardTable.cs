using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Development;
using UnityEngine;

namespace MrX.Rewards
{
    public enum LuckyRewardKind
    {
        [InspectorName("Currency · Tiền")] Currency = 0,
        [InspectorName("Equipment · Trang bị")] Equipment = 1,
        [InspectorName("Fragments · Mảnh trang bị")] Fragments = 2,
        [InspectorName("Material · Nguyên liệu")] Material = 3,
        [InspectorName("HeroShard · Thẻ hero chỉ định")] HeroShard = 4,
        [InspectorName("RandomHeroShard · Thẻ hero ngẫu nhiên")] RandomHeroShard = 5,
        [InspectorName("RandomGoodRune · Rune phẩm Tốt ngẫu nhiên")] RandomGoodRune = 6,
        [InspectorName("MysteryGift · Hộp quà nhiều món")] MysteryGift = 7,
        [InspectorName("Rune · Rune chỉ định")] Rune = 8
    }

    [Serializable]
    public sealed class LuckyGiftReward
    {
        [InspectorName("Loại phần thưởng")]
        public LuckyRewardKind kind;
        [InspectorName("Mã loại tiền"), Tooltip("Dùng khi phần thưởng là tiền, ví dụ gold hoặc gem.")]
        public string currencyId = "gold";
        [InspectorName("Nguyên liệu")]
        public CraftingMaterial material;
        [InspectorName("Số lượng")]
        [Min(1)] public int amount = 1;
    }

    [Serializable]
    public sealed class LuckyPrize
    {
        [InspectorName("Mã phần thưởng"), Tooltip("Không đổi sau khi phát hành và không được trùng trong cùng một bảng.")]
        public string id;
        [InspectorName("Đang dùng"), Tooltip("Tắt thì phần thưởng không xuất hiện và không tính vào tỉ lệ.")]
        public bool enabled = true;
        [InspectorName("Tên hiển thị")]
        public string title;
        [InspectorName("Biểu tượng")]
        public Sprite icon;
        [InspectorName("Trọng số"), Tooltip("Tỉ lệ trúng = trọng số này chia tổng trọng số của các mục đang dùng.")]
        [Min(0)] public float weight = 1;
        [InspectorName("Loại phần thưởng"), Tooltip("Quyết định ô nào bên dưới được dùng.")]
        public LuckyRewardKind kind;
        [InspectorName("Mã loại tiền"), Tooltip("Dùng khi phần thưởng là tiền, ví dụ gold hoặc gem.")]
        public string currencyId = "gold";
        [InspectorName("Trang bị")]
        public ItemData item;
        [InspectorName("Loại thẻ hero")]
        [NonSerialized] public HeroShardDefinition heroShard;
        [InspectorName("Rune")]
        [NonSerialized] public RuneData rune;
        [InspectorName("Nguyên liệu")]
        public CraftingMaterial material;
        [InspectorName("Các món trong hộp quà"), Tooltip("Dùng khi loại phần thưởng là Mystery Gift.")]
        public List<LuckyGiftReward> giftRewards;
        [InspectorName("Số lượng ít nhất")]
        [Min(1)] public int minimumAmount = 1;
        [InspectorName("Số lượng nhiều nhất")]
        [Min(1)] public int maximumAmount = 1;
    }
    [CreateAssetMenu(menuName = "MrX Studio/Lucky Rewards/Reward Table", fileName = "Lucky Reward Table")]
    public sealed class LuckyRewardTable : ScriptableObject
    {
        [InspectorName("Mã bảng quà"), Tooltip("Dùng trong dữ liệu lưu nên không đổi, kể cả khi đổi tên hiển thị.")]
        public string id;
        [InspectorName("Tên hiển thị")]
        public string title = "LUCKY WHEEL";
        [InspectorName("Giá mỗi lượt")]
        public Price price = new Price("gem", 10);
        [InspectorName("Các phần thưởng")]
        public List<LuckyPrize> prizes = new List<LuckyPrize>();
        [InspectorName("Thời gian quay (giây)")]
        [Min(.1f)] public float animationSeconds = 3.5f;
        [InspectorName("Sự kiện vòng quay")]
        public LuckyWheelEventSettings wheelEvent = new LuckyWheelEventSettings();
        public bool IsAdOnly => wheelEvent?.enabled == true;

        public bool IsValid(out double total)
        {
            total = 0;
            if (string.IsNullOrEmpty(id) || prizes == null ||
                (!IsAdOnly && (price == null || price.CurrencyId != "gem" || price.Amount < 1))) return false;
            var identities = new HashSet<string>(StringComparer.Ordinal);
            foreach (var prize in prizes)
            {
                if (prize == null || !prize.enabled) continue;
                if (float.IsNaN(prize.weight) || float.IsInfinity(prize.weight) || prize.weight < 0) return false;
                if (prize.weight == 0) continue;
                if (string.IsNullOrEmpty(prize.id) || !identities.Add(prize.id) || prize.minimumAmount < 1 || prize.maximumAmount < prize.minimumAmount || prize.maximumAmount > 1000000) return false;
                if (!Enum.IsDefined(typeof(LuckyRewardKind), prize.kind) ||
                    prize.kind == LuckyRewardKind.HeroShard || prize.kind == LuckyRewardKind.Rune) return false;
                if (prize.kind == LuckyRewardKind.Equipment && (prize.minimumAmount != 1 || prize.maximumAmount != 1)) return false;
                if ((prize.kind == LuckyRewardKind.RandomGoodRune || prize.kind == LuckyRewardKind.MysteryGift) &&
                    (prize.minimumAmount != 1 || prize.maximumAmount != 1)) return false;
                if (prize.kind == LuckyRewardKind.MysteryGift && !IsGiftValid(prize.giftRewards)) return false;
                total += prize.weight;
            }
            return total > 0 && !double.IsInfinity(total) &&
                (wheelEvent == null || !wheelEvent.enabled || wheelEvent.IsValid());
        }

        private static bool IsGiftValid(List<LuckyGiftReward> rewards)
        {
            if (rewards == null || rewards.Count == 0) return false;
            foreach (var reward in rewards)
            {
                if (reward == null || reward.amount < 1 || reward.amount > 1000000) return false;
                if (reward.kind == LuckyRewardKind.Currency && !string.IsNullOrEmpty(reward.currencyId)) continue;
                if (reward.kind == LuckyRewardKind.Material &&
                    Enum.IsDefined(typeof(CraftingMaterial), reward.material)) continue;
                return false;
            }
            return true;
        }
        public int Pick(double roll) => Pick(roll, null);

        internal int Pick(double roll, Predicate<LuckyPrize> accepts)
        {
            if (!IsValid(out var total) || double.IsNaN(roll) || double.IsInfinity(roll) || roll < 0 || roll > 1) return -1;
            if (accepts != null)
            {
                total = 0;
                foreach (var prize in prizes)
                    if (prize != null && prize.enabled && prize.weight > 0 && accepts(prize)) total += prize.weight;
            }
            double cumulative = 0, target = roll * total; int last = -1;
            for (int i = 0; i < prizes.Count; i++)
            {
                var prize = prizes[i];
                if (prize == null || !prize.enabled || prize.weight <= 0 || (accepts != null && !accepts(prize))) continue;
                last = i;
                cumulative += prize.weight;
                if (target < cumulative) return i;
            }
            return last; // Unity Random.value may equal 1.
        }
    }
}
