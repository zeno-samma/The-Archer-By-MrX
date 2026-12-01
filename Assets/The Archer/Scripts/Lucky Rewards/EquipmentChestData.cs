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
        private sealed class RarityPool
        {
            public ItemRarityType rarity;
            [Range(0, FullWeight), Tooltip("Probability in hundredths of a percent. The six weights must total 10,000.")]
            public int weight;
            [Tooltip("Items whose first level matches this rarity. Each item in the pool is equally likely.")]
            public ItemData[] items;
        }

        [SerializeField, Tooltip("Stable identity used to save this chest's guarantee progress.")]
        private string id;
        [SerializeField] private string title;
        [SerializeField] private string currencyId = "gem";
        [SerializeField, Tooltip("Optional key currency. One key replaces one draw's price.")]
        private string keyCurrencyId;
        [SerializeField, Min(1)] private int singlePrice;
        [SerializeField, Min(1)] private int tenPrice;
        [SerializeField] private ItemRarityType guaranteeRarity = ItemRarityType.Rare;
        [SerializeField, Min(1)] private int maxLevelDuplicateGold = 100;
        [SerializeField] private RarityPool[] pools;

        public string Id => id;
        public string Title => title;
        public string CurrencyId => currencyId;
        public string KeyCurrencyId => keyCurrencyId;
        public int SinglePrice => singlePrice;
        public int TenPrice => tenPrice;
        public ItemRarityType GuaranteeRarity => guaranteeRarity;
        internal int MaxLevelDuplicateGold => maxLevelDuplicateGold;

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

        internal bool IsValid(ArmoryManager armory)
        {
            if (armory == null || string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(currencyId) || currencyId == keyCurrencyId || singlePrice <= 0 || tenPrice <= 0 ||
                maxLevelDuplicateGold <= 0 || !Enum.IsDefined(typeof(ItemRarityType), guaranteeRarity) ||
                pools == null || pools.Length != RarityCount) return false;

            var rarities = new HashSet<ItemRarityType>();
            var itemIds = new HashSet<string>(StringComparer.Ordinal);
            int total = 0;
            foreach (var pool in pools)
            {
                if (pool == null || !Enum.IsDefined(typeof(ItemRarityType), pool.rarity) ||
                    !rarities.Add(pool.rarity) || pool.weight < 0 || pool.weight > FullWeight) return false;
                total += pool.weight;
                if (pool.weight == 0) continue;
                if (pool.items == null || pool.items.Length == 0) return false;
                foreach (var item in pool.items)
                {
                    if (item == null || string.IsNullOrEmpty(item.Id) || armory.GetItemData(item.Id) != item ||
                        item.GetItemLevel(0)?.ItemRarity != pool.rarity || !itemIds.Add(item.Id)) return false;
                }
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

        internal bool TryDraw(bool guarantee, Func<int, int> roll, out ItemData item, out ItemRarityType rarity)
        {
            item = null;
            rarity = default;
            int total = EligibleWeight(guarantee);
            int remaining = roll(total);
            if (remaining < 0 || remaining >= total) return false;
            foreach (var pool in pools)
            {
                if (!IsEligible(pool, guarantee)) continue;
                remaining -= pool.weight;
                if (remaining >= 0) continue;
                int index = roll(pool.items.Length);
                if (index < 0 || index >= pool.items.Length) return false;
                item = pool.items[index];
                rarity = pool.rarity;
                return true;
            }
            return false;
        }
    }
}
