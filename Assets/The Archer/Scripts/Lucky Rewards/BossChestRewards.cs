using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using UnityEngine;

namespace MrX.Rewards
{
    [Serializable]
    public struct BossStoneQuantity
    {
        [SerializeField, Min(1), InspectorName("Tối thiểu")] private int minimum;
        [SerializeField, Min(1), InspectorName("Tối đa")] private int maximum;

        public int Min => Mathf.Clamp(minimum, 1, 1000000);
        public int Max => Mathf.Clamp(maximum, Min, 1000000);

        public BossStoneQuantity(int minimum, int maximum)
        {
            this.minimum = minimum;
            this.maximum = maximum;
        }

        internal int Roll(double roll) => Min + Math.Min(Max - Min, (int)(roll * (Max - Min + 1)));
    }

    [Serializable]
    public struct BossStoneReward
    {
        [SerializeField, Range(0, 100), InspectorName("Tỷ lệ rơi (%)")] private float chance;
        [SerializeField, InspectorName("Số lượng Đá cường hoá cấp 1")] private BossStoneQuantity quantity;

        public float ChancePercent => chance >= 0f ? Mathf.Min(chance, 100f) : 0f;
        public BossStoneQuantity Quantity => quantity;

        public BossStoneReward(float chance, BossStoneQuantity quantity)
        {
            this.chance = chance;
            this.quantity = quantity;
        }
    }

    [CreateAssetMenu(menuName = "MrX Studio/Loot/Boss Chest Rewards")]
    public sealed class BossChestRewards : ScriptableObject
    {
        [InspectorName("Tỉ lệ rơi trang bị (%)"), Tooltip("Cơ hội boss rơi một món từ bảng trang bị bên dưới.")]
        [Range(0, 100)] public float dropChance = 100;
        [InspectorName("Tỉ lệ rơi Đá cường hóa cấp 1 (%)")]
        [Range(0, 100), Tooltip("Absolute chance to receive grade-1 Enhancement Stones.")]
        public float enhancementStoneDropChance;
        [InspectorName("Quay Đá cường hóa riêng"), Tooltip("Bật để có thể nhận đá cùng lúc với trang bị.")]
        public bool rollStoneIndependently;
        [InspectorName("Số lượng Đá cường hóa")]
        [SerializeField] private BossStoneQuantity enhancementStoneQuantity = new BossStoneQuantity(1, 1);
        [InspectorName("X-1 Cơ bản: số lượng Đá cường hóa")]
        [SerializeField] private BossStoneQuantity basicStoneQuantity = new BossStoneQuantity(1, 1);
        [InspectorName("X-2 Trung bình: số lượng Đá cường hóa")]
        [SerializeField] private BossStoneQuantity intermediateStoneQuantity = new BossStoneQuantity(1, 1);
        [InspectorName("X-3 Khó: số lượng Đá cường hóa")]
        [SerializeField] private BossStoneQuantity hardStoneQuantity = new BossStoneQuantity(1, 1);
        [InspectorName("Ưu tiên bảng thưởng boss"), Tooltip("Dùng bảng này thay cho phần trang bị rơi khai báo ở ải hoặc ở quái.")]
        public bool overrideLegacyItemDrops;
        [InspectorName("Số búa đục lỗ tặng kèm")]
        [Min(0), Tooltip("Socket Hammers bundled with the chest.")]
        public int bonusHammers;
        [InspectorName("Theo quy tắc rune chiến dịch"), Tooltip("Ải bắt đầu rơi rune lấy từ Rune Balance Settings.")]
        public bool useCampaignRuneSettings = true;
        [InspectorName("Quay rune theo độ khó"), Tooltip("Tặng một rune ngẫu nhiên phẩm Thường, Tốt hoặc Hiếm ứng với X-1, X-2, X-3.")]
        public bool randomBonusRuneByDifficulty;
        [InspectorName("Rune thưởng cố định"), Tooltip("Tặng một viên này khi không quay rune ngẫu nhiên.")]
        public RuneData bonusRune;
        [InspectorName("Dùng bảng riêng theo độ khó"), Tooltip("Búa và rune vẫn được tặng khi quay trượt trang bị.")]
        public bool useDifficultyPools;
        [InspectorName("Bảng trang bị dùng chung"), Tooltip("Dùng cho mức độ khó nào có bảng riêng đang trống.")]
        public List<LuckyPrize> prizes = new List<LuckyPrize>();
        [InspectorName("X-1 Cơ bản: bảng trang bị")]
        public List<LuckyPrize> basicPrizes = new List<LuckyPrize>();
        [InspectorName("X-2 Trung bình: bảng trang bị")]
        public List<LuckyPrize> intermediatePrizes = new List<LuckyPrize>();
        [InspectorName("X-3 Khó: bảng trang bị")]
        public List<LuckyPrize> hardPrizes = new List<LuckyPrize>();
        [InspectorName("Ác Mộng: bảng trang bị (tùy chọn)")]
        [Tooltip("Optional equipment pool for Nightmare encounters that use this stage override.")]
        public List<LuckyPrize> nightmarePrizes = new List<LuckyPrize>();

        internal bool HasNightmarePool => nightmarePrizes is { Count: > 0 };

        public BossStoneReward GetStoneReward(StageDifficulty difficulty) => new BossStoneReward(enhancementStoneDropChance,
            !useDifficultyPools ? enhancementStoneQuantity : difficulty switch
            {
                StageDifficulty.Basic => basicStoneQuantity,
                StageDifficulty.Intermediate => intermediateStoneQuantity,
                StageDifficulty.Hard => hardStoneQuantity,
                _ => enhancementStoneQuantity
            });

        public bool UsesCampaignRuneSettings(int campaignNumber) =>
            campaignNumber > 0 && useCampaignRuneSettings && useDifficultyPools && overrideLegacyItemDrops;

        public RuneQuality? GetRandomBonusRuneQuality(StageDifficulty difficulty, int campaignNumber = 0)
        {
            // Campaign tables use the same threshold for live rolls and the stage preview.
            // Standalone tables or an explicit per-table override retain the local controls.
            bool enabled = UsesCampaignRuneSettings(campaignNumber)
                ? campaignNumber >= RuneBalanceSettings.FirstBossRuneStage
                : randomBonusRuneByDifficulty;
            return !enabled ? null : difficulty switch
            {
                StageDifficulty.Basic => RuneQuality.Standard,
                StageDifficulty.Intermediate => RuneQuality.Good,
                StageDifficulty.Hard => RuneQuality.Rare,
                _ => null
            };
        }

        internal RuneData GetFixedBonusRune(StageDifficulty difficulty, int campaignNumber) =>
            difficulty != StageDifficulty.Nightmare && !UsesCampaignRuneSettings(campaignNumber) &&
            !randomBonusRuneByDifficulty && !RuneAvailabilitySettings.IsBanned(bonusRune) ? bonusRune : null;

        public static IEnumerable<RuneData> GetRandomBonusRunes(RuneQuality quality)
        {
            return RuneInventory.Available.Where(rune =>
                rune.Quality == quality && RuneBalanceSettings.DropWeight(rune.BonusType) > 0);
        }

        public IReadOnlyList<LuckyPrize> GetPrizes(StageDifficulty difficulty)
        {
            if (!useDifficultyPools) return prizes;
            if (difficulty == StageDifficulty.Nightmare) return nightmarePrizes;
            if (difficulty < StageDifficulty.Basic || difficulty > StageDifficulty.Hard) return Array.Empty<LuckyPrize>();
            var pool = difficulty switch
            {
                StageDifficulty.Basic => basicPrizes,
                StageDifficulty.Intermediate => intermediatePrizes,
                _ => hardPrizes
            };
            return pool is { Count: > 0 } ? pool : prizes;
        }

        public bool IsValid(out double total)
        {
            if (!IsValid(StageDifficulty.Basic, out total)) return false;
            return !useDifficultyPools ||
                (IsValid(StageDifficulty.Intermediate, out _) && IsValid(StageDifficulty.Hard, out _) &&
                    (!HasNightmarePool || IsValid(StageDifficulty.Nightmare, out _)));
        }

        public bool IsValid(StageDifficulty difficulty, out double total) => IsValid(difficulty, out total, null);

        internal bool IsValid(StageDifficulty difficulty, out double total, Predicate<ItemData> accepts)
        {
            var pool = GetPrizes(difficulty);
            total = 0; var ids = new HashSet<string>(StringComparer.Ordinal);
            if (pool == null || !(dropChance >= 0 && dropChance <= 100 &&
                enhancementStoneDropChance >= 0 && enhancementStoneDropChance <= 100 &&
                (rollStoneIndependently || (double)dropChance + enhancementStoneDropChance <= 100)) || bonusHammers < 0 ||
                (!randomBonusRuneByDifficulty && bonusRune != null && RuneInventory.Find(bonusRune.Id) != bonusRune)) return false;
            foreach (var p in pool)
            {
                if (p == null || !p.enabled || (accepts != null && !accepts(p.item))) continue;
                if (float.IsNaN(p.weight) || float.IsInfinity(p.weight) || p.weight < 0) return false;
                if (p.weight == 0) continue;
                if (!p.item || string.IsNullOrEmpty(p.id) || !ids.Add(p.id) || p.minimumAmount < 1 || p.maximumAmount < p.minimumAmount || p.maximumAmount > 1000000) return false;
                if (p.kind != LuckyRewardKind.Equipment && p.kind != LuckyRewardKind.Fragments) return false;
                if (p.kind == LuckyRewardKind.Equipment && (p.minimumAmount != 1 || p.maximumAmount != 1)) return false;
                total += p.weight;
            }
            return total > 0 && !double.IsInfinity(total);
        }

        public LuckyPrize Pick(double roll) => Pick(roll, StageDifficulty.Basic);

        public LuckyPrize Pick(double roll, StageDifficulty difficulty) => Pick(roll, difficulty, null);

        internal LuckyPrize Pick(double roll, StageDifficulty difficulty, Predicate<ItemData> accepts)
        {
            if (double.IsNaN(roll) || roll < 0 || roll > 1 || !IsValid(difficulty, out var total, accepts)) return null;
            double target = total * roll, sum = 0; LuckyPrize last = null;
            foreach (var p in GetPrizes(difficulty))
            {
                if (p == null || !p.enabled || p.weight <= 0 || (accepts != null && !accepts(p.item))) continue;
                last = p;
                sum += p.weight;
                if (target < sum) return p;
            }
            return last;
        }
    }
}
