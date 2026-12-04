using System;
using System.Collections.Generic;
using MrX.Weapon;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Armory
{
    [System.Serializable]
    public class ItemSaveData
    {
        [SerializeField] protected string id;
        [SerializeField] protected bool isEquipped;
        [SerializeField] private bool isSecondRingSlot;
        [SerializeField] protected int level;
        [SerializeField] private string[] socketedRuneIds;
        [SerializeField] private int openedRuneSocketCount;
        [SerializeField] private RolledLevel[] rolledLevels;
        [SerializeField] private RolledStat[] weaponBaseRolls;

        [Serializable]
        private sealed class RolledLevel
        {
            public RolledStat[] stats;
        }

        [Serializable]
        private struct RolledStat
        {
            public StatType type;
            public float value;
        }

        public string Id => id;
        public bool IsEquipped
        {
            get => isEquipped; 
            set
            {
                if (isEquipped == value || CanChangeEquipment?.Invoke(this, value) == false) return;
                isEquipped = value;
                OnItemEquipped?.Invoke(this, value);
            }
        }
        public int Level
        {
            get => level;
            set => PublishLevelChanged(SetLevelWithoutNotification(value));
        }

        internal int SetLevelWithoutNotification(int value)
        {
            var gainedLevels = value - level;
            level = value;
            return gainedLevels;
        }

        internal void PublishLevelChanged(int gainedLevels)
        {
            if (gainedLevels > 0)
                GameController.AchievementsManager?.Record(Achievements.AchievementMetric.ItemUpgrades, gainedLevels);
            OnItemLevelChanged?.Invoke(this, level);
        }

        public event UnityAction<ItemSaveData, bool> OnItemEquipped;
        public event UnityAction<ItemSaveData, int> OnItemLevelChanged;

        internal Func<ItemSaveData, bool, bool> CanChangeEquipment { private get; set; }
        internal bool IsSecondRingSlot { get => isSecondRingSlot; set => isSecondRingSlot = value; }
        // Keep these fields readable until the Armory has migrated old item data.
        internal int LegacyOpenedRuneSocketCount => Mathf.Clamp(
            Mathf.Max(openedRuneSocketCount, socketedRuneIds?.Length ?? 0), 1, EquipmentRuneSockets.MaxSockets);

        internal string[] LegacySocketedRuneIds => socketedRuneIds;

        internal void SetUnequippedWithoutEvent() => isEquipped = false;
        internal void SetEquippedWithoutEvent() => isEquipped = true;

        internal void ClearLegacyRuneSockets()
        {
            socketedRuneIds = null;
            openedRuneSocketCount = 0;
        }

        public ItemSaveData(string id)
        {
            this.id = id;
            this.isEquipped = false;
            this.level = 0;
        }

        internal static int NewRollSeed() => Mathf.Max(1, Guid.NewGuid().GetHashCode() & int.MaxValue);

        internal void RollStats(ItemData item, int seed)
        {
            if (item is WeaponData { UsesBaseStats: true } weapon)
            {
                var random = new System.Random(seed == 0 ? NewRollSeed() : seed);
                weaponBaseRolls = weapon.BaseStats.CreateStats().ConvertAll(stat => new RolledStat
                {
                    type = stat.StatType,
                    value = stat.GetRolledValue((float)random.NextDouble())
                }).ToArray();
                return;
            }
            CaptureRolls(item, seed, null);
        }

        internal void ExtendEquipmentSetRolls(ItemData item)
        {
            if (item is WeaponData { UsesBaseStats: true } weapon)
            {
                EnsureWeaponBaseRolls(weapon.BaseStats.CreateStats());
                return;
            }
            if (rolledLevels == null || rolledLevels.Length == 0) return;
            for (int i = 0; i < item.ItemLevelCount; i++)
            {
                var authored = item.GetUnenhancedItemLevel(i)?.Stats;
                if (authored == null || authored.Count == 0) continue;
                var saved = i < rolledLevels.Length ? rolledLevels[i]?.stats : null;
                if (saved == null || authored.Exists(stat => stat != null && !Array.Exists(saved, roll => roll.type == stat.StatType)))
                {
                    // Use stable inputs for old saves that have no seed of their own.
                    int seed = Guid.TryParse(id, out var itemId) ? itemId.GetHashCode() : 17;
                    var first = rolledLevels[0]?.stats;
                    if (first != null && first.Length > 0) seed ^= first[0].value.GetHashCode();
                    CaptureRolls(item, seed == 0 ? 1 : seed, rolledLevels);
                    return;
                }
            }
        }

        private void EnsureWeaponBaseRolls(List<EquipmentStatData> configured)
        {
            if (weaponBaseRolls != null && weaponBaseRolls.Length == configured.Count &&
                configured.TrueForAll(stat => FindRoll(weaponBaseRolls, stat.StatType).HasValue)) return;

            var prior = weaponBaseRolls;
            weaponBaseRolls = configured.ConvertAll(stat => new RolledStat
            {
                type = stat.StatType,
                value = FindRoll(prior, stat.StatType) ?? FindOldLevelRoll(stat) ?? stat.Value
            }).ToArray();
        }

        private float? FindOldLevelRoll(EquipmentStatData stat)
        {
            if (rolledLevels == null) return null;
            foreach (var oldLevel in rolledLevels)
            {
                var existing = FindRoll(oldLevel?.stats, stat.StatType);
                if (existing.HasValue) return Mathf.Clamp(existing.Value, stat.MinValue, stat.MaxValue);
            }
            return null;
        }

        private static float? FindRoll(RolledStat[] rolls, StatType type)
        {
            if (rolls == null) return null;
            foreach (var roll in rolls)
                if (roll.type == type && !float.IsNaN(roll.value) && !float.IsInfinity(roll.value)) return roll.value;
            return null;
        }

        private void CaptureRolls(ItemData item, int seed, RolledLevel[] previous)
        {
            var random = new System.Random(seed == 0 ? NewRollSeed() : seed);
            var rollsByType = new Dictionary<StatType, float>();
            rolledLevels = new RolledLevel[item.ItemLevelCount];
            for (int index = 0; index < rolledLevels.Length; index++)
            {
                var stats = item.GetUnenhancedItemLevel(index)?.Stats;
                if (stats == null) continue;

                var old = previous != null && index < previous.Length ? previous[index]?.stats : null;
                var rolled = new List<RolledStat>(stats.Count);
                foreach (var stat in stats)
                {
                    if (stat == null) continue;
                    int match = old == null ? -1 : Array.FindIndex(old, value => value.type == stat.StatType);
                    if (match >= 0)
                    {
                        rolled.Add(old[match]);
                        if (stat.MaxValue > stat.MinValue && !rollsByType.ContainsKey(stat.StatType))
                            rollsByType.Add(stat.StatType, Mathf.InverseLerp(stat.MinValue, stat.MaxValue, old[match].value));
                        continue;
                    }
                    // Keep the same roll percentile for this stat as the item levels up.
                    if (!rollsByType.TryGetValue(stat.StatType, out float roll))
                    {
                        roll = (float)random.NextDouble();
                        rollsByType.Add(stat.StatType, roll);
                    }
                    rolled.Add(new RolledStat { type = stat.StatType, value = stat.GetRolledValue(roll) });
                }
                rolledLevels[index] = new RolledLevel { stats = rolled.ToArray() };
            }
        }

        internal ItemLevel ResolveLevel(ItemData item, int index) =>
            item.WithEnhancementStats(ResolveUnenhancedLevel(item, index), index);

        private ItemLevel ResolveUnenhancedLevel(ItemData item, int index)
        {
            var authored = item.GetUnenhancedItemLevel(index);
            if (authored != null && item is WeaponData { UsesBaseStats: true })
            {
                EnsureWeaponBaseRolls(authored.Stats);
                return authored.WithStats(authored.Stats.ConvertAll(stat =>
                    stat.WithResolvedValue(FindRoll(weaponBaseRolls, stat.StatType) ?? stat.Value)), true);
            }
            if (authored?.Stats == null || rolledLevels == null || index >= rolledLevels.Length) return authored;

            var rolled = rolledLevels[index]?.stats;
            if (rolled == null || rolled.Length == 0) return authored;

            var stats = new List<EquipmentStatData>(authored.Stats.Count);
            for (int statIndex = 0; statIndex < authored.Stats.Count; statIndex++)
            {
                var stat = authored.Stats[statIndex];
                if (stat == null) continue;
                int match = statIndex < rolled.Length && rolled[statIndex].type == stat.StatType
                    ? statIndex : Array.FindIndex(rolled, value => value.type == stat.StatType);
                stats.Add(match < 0 ? stat : stat.WithResolvedValue(rolled[match].value));
            }
            return authored.WithStats(stats, true);
        }
    }
}
