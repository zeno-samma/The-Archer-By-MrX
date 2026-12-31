using System;
using System.Collections.Generic;
using MrX.Armory;
using UnityEngine;

namespace MrX.Rewards
{
    [CreateAssetMenu(menuName = "MrX Studio/Lucky Rewards/Equipment Chest", fileName = "Equipment Chest")]
    public sealed class EquipmentChestData : ScriptableObject
    {
        public const int GuaranteeDraws = 10;
        private const int FullWeight = 10000;
        private static readonly int RarityCount = Enum.GetValues(typeof(ItemRarityType)).Length;

        [Serializable]
        internal sealed class RarityPool
        {
            [InspectorName("Độ hiếm")]
            public ItemRarityType rarity;
            [InspectorName("Tỉ lệ (phần vạn)"), Tooltip("100 là 1%. Tổng sáu dòng phải bằng 10.000.")]
            [Range(0, FullWeight)]
            public int weight;
            [InspectorName("Phẩm chất rune")]
            public RuneQuality runeQuality;
        }

        [InspectorName("Mã rương"), Tooltip("Dùng để lưu tiến độ bảo hiểm nên không đổi sau khi phát hành.")]
        [SerializeField]
        private string id;
        [InspectorName("Tên rương")]
        [SerializeField] private string title;
        [InspectorName("Mã loại tiền để mở")]
        [SerializeField] private string currencyId = "gem";
        [InspectorName("Mã loại chìa"), Tooltip("Một chìa thay cho giá một lần mở. Có thể để trống.")]
        [SerializeField]
        private string keyCurrencyId;
        [InspectorName("Giá mở 1 lần")]
        [SerializeField, Min(1)] private int singlePrice;
        [InspectorName("Giá mở 10 lần")]
        [SerializeField, Min(1)] private int tenPrice;
        [InspectorName("Độ hiếm được bảo hiểm"), Tooltip("Sau đủ số lần mở, chắc chắn nhận từ độ hiếm này trở lên.")]
        [SerializeField] private ItemRarityType guaranteeRarity = ItemRarityType.Rare;
        [InspectorName("Tỉ lệ theo độ hiếm")]
        [SerializeField] private RarityPool[] pools;

        public string Id => id;
        public string Title => title;
        public string CurrencyId => currencyId;
        public string KeyCurrencyId => keyCurrencyId;
        public int SinglePrice => singlePrice;
        public int TenPrice => tenPrice;
        public ItemRarityType GuaranteeRarity => guaranteeRarity;

        public float Probability(ItemRarityType rarity) => GetWeight(rarity) / 100f;

        public float GuaranteedProbability(ItemRarityType rarity)
        {
            if ((int)rarity < (int)guaranteeRarity) return 0;
            int total = EligibleWeight(true);
            return total > 0 ? GetWeight(rarity) * 100f / total : 0;
        }

        private int GetWeight(ItemRarityType rarity)
        {
            if (pools == null) return 0;
            foreach (var pool in pools)
                if (pool != null && pool.rarity == rarity) return pool.weight;
            return 0;
        }

        internal bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(currencyId) || currencyId == keyCurrencyId || singlePrice <= 0 || tenPrice <= 0 ||
                !Enum.IsDefined(typeof(ItemRarityType), guaranteeRarity) ||
                pools == null || pools.Length != RarityCount) return false;

            var rarities = new HashSet<ItemRarityType>();
            var grades = new HashSet<RuneQuality>();
            foreach (var rune in RuneInventory.RewardCandidates)
                if (RuneBalanceSettings.DropWeight(rune.BonusType) > 0) grades.Add(rune.Quality);
            int total = 0;
            foreach (var pool in pools)
            {
                if (pool == null || !Enum.IsDefined(typeof(ItemRarityType), pool.rarity) ||
                    !rarities.Add(pool.rarity) || pool.weight < 0 || pool.weight > FullWeight) return false;
                total += pool.weight;
                if (pool.weight > 0 && !grades.Contains(pool.runeQuality)) return false;
            }
            return total == FullWeight && EligibleWeight(true) > 0;
        }

        private int EligibleWeight(bool guarantee)
        {
            int total = 0;
            if (pools == null) return total;
            foreach (var pool in pools)
                if (pool != null && IsEligible(pool, guarantee)) total += pool.weight;
            return total;
        }

        private bool IsEligible(RarityPool pool, bool guarantee) =>
            pool.weight > 0 && (!guarantee || (int)pool.rarity >= (int)guaranteeRarity);

        public RuneQuality? GetRuneQuality(ItemRarityType rarity)
        {
            return pools == null ? null : Array.Find(pools, pool => pool != null && pool.rarity == rarity)?.runeQuality;
        }

        internal bool TryDraw(bool guarantee, Func<int, int> roll, out ItemRarityType rarity, out RuneQuality quality)
        {
            rarity = default;
            quality = default;
            int total = EligibleWeight(guarantee);
            int remaining = roll(total);
            if (remaining < 0 || remaining >= total) return false;
            foreach (var pool in pools)
            {
                if (!IsEligible(pool, guarantee)) continue;
                remaining -= pool.weight;
                if (remaining >= 0) continue;
                rarity = pool.rarity;
                quality = pool.runeQuality;
                return true;
            }
            return false;
        }
    }
}
