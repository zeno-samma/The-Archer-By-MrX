using System;
using System.Collections.Generic;
using MrX.Crafting;
using MrX.Weapon;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Armory
{
    [System.Serializable]
    public class ItemSaveData
    {
        private const string SuntrailBootsId = "14a21a3e9148591191fc72f6e6c1cfec";

        [SerializeField] protected string id;
        [SerializeField] protected bool isEquipped;
        [SerializeField] private bool isSecondRingSlot;
        [SerializeField] protected int level;
        [SerializeField] private string[] socketedRuneIds;
        [SerializeField] private int openedRuneSocketCount;
        [SerializeField] private bool boundByEnhancement;
        // The hero this weapon goes back to after another hero was used.
        [SerializeField] private string reservedHeroId;
        [SerializeField] private long enhancementGoldSpent;
        [SerializeField] private List<CraftingStack> enhancementStonesSpent;
        [SerializeField] private RolledLevel[] rolledLevels;
        [SerializeField] private RolledStat[] weaponBaseRolls;
        [SerializeField] private FixedStatRoll[] fixedStatRolls;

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

        [Serializable]
        private struct FixedStatRoll
        {
            public StatType type;
            public string rowId;
            public int occurrence;
            public float value;
        }

        public string Id => id;
        internal string ReservedHeroId { get => reservedHeroId; set => reservedHeroId = value; }
        public bool IsBound => boundByEnhancement;
        internal void BindFromEnhancement() => boundByEnhancement = true;

        internal long EnhancementGoldSpent => Math.Max(0, enhancementGoldSpent);

        internal long GetEnhancementStoneSpent(CraftingMaterial material) =>
            Math.Max(0, FindEnhancementStoneSpend(material)?.amount ?? 0);

        internal void RecordEnhancementSpend(long gold, IReadOnlyList<int> selectedStones)
        {
            enhancementGoldSpent = AddSpend(EnhancementGoldSpent, gold);
            var stones = EquipmentEnhancementRules.Stones;
            for (int i = 0; i < selectedStones.Count; i++)
            {
                int amount = selectedStones[i];
                if (amount <= 0) continue;

                var material = stones[i].Material;
                var stack = FindEnhancementStoneSpend(material);
                if (stack == null)
                {
                    stack = new CraftingStack { id = CraftingInventorySave.MaterialKey(material) };
                    enhancementStonesSpent ??= new List<CraftingStack>();
                    enhancementStonesSpent.Add(stack);
                }
                stack.amount = AddSpend(Math.Max(0, stack.amount), amount);
            }
        }

        private CraftingStack FindEnhancementStoneSpend(CraftingMaterial material)
        {
            string key = CraftingInventorySave.MaterialKey(material);
            return key == null ? null : enhancementStonesSpent?.Find(stack => stack?.id == key);
        }

        private static long AddSpend(long current, long amount) => current + Math.Min(long.MaxValue - current, amount);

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
            if (seed == 0) seed = NewRollSeed();
            ResolveFixedStats(item.FixedStats, seed);
            ResolveElementActivationBonuses(item, enhancementLevel: 0, seed: seed);
            if (item is WeaponData { UsesBaseStats: true } weapon)
            {
                var random = new System.Random(seed);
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
                EnsureWeaponBaseRolls(weapon.BaseStats.CreateStats(), weapon.BaseStats.PhysicalAttackIsPercent);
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

        private void EnsureWeaponBaseRolls(List<EquipmentStatData> configured, bool physicalAttackIsPercent)
        {
            if (weaponBaseRolls != null && weaponBaseRolls.Length == configured.Count &&
                configured.TrueForAll(stat => FindRoll(weaponBaseRolls, stat.StatType).HasValue)) return;

            var prior = weaponBaseRolls;
            bool migrateAttackUnit = physicalAttackIsPercent && !configured.Exists(stat => stat.StatType == StatType.Damage) &&
                !FindRoll(prior, StatType.PhysicalAttackPercent).HasValue;
            var legacyAttack = FindRoll(prior, StatType.Damage);
            weaponBaseRolls = configured.ConvertAll(stat => new RolledStat
            {
                type = stat.StatType,
                value = ResolveBaseRoll(stat)
            }).ToArray();

            float ResolveBaseRoll(EquipmentStatData stat)
            {
                if (migrateAttackUnit && stat.StatType == StatType.PhysicalAttackPercent)
                {
                    float? oldAttack = legacyAttack ?? FindOldLevelRoll(stat, StatType.Damage);
                    return oldAttack.HasValue ? Mathf.Clamp(oldAttack.Value, stat.MinValue, stat.MaxValue) : stat.Value;
                }
                return FindRoll(prior, stat.StatType) ?? FindOldLevelRoll(stat, stat.StatType) ?? stat.Value;
            }
        }

        private float? FindOldLevelRoll(EquipmentStatData stat, StatType savedType)
        {
            if (rolledLevels == null) return null;
            foreach (var oldLevel in rolledLevels)
            {
                var existing = FindRoll(oldLevel?.stats, savedType);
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

        internal ItemLevel ResolveLevel(ItemData item, int index)
        {
            var authored = ResolveUnenhancedLevel(item, index);
            if (authored?.FixedStats.Count > 0)
            {
                var resolved = ResolveFixedStats(authored.FixedStats);
                if (resolved != authored.FixedStats) authored = authored.WithFixedStats(resolved);
            }
            return item.WithEnhancementStats(authored, index);
        }

        internal void InitializeFixedStatRolls(ItemData item)
        {
            ResolveFixedStats(item.FixedStats);
            ResolveElementActivationBonuses(item, enhancementLevel: 0);
        }

        internal IReadOnlyList<FixedEquipmentStat> ResolveElementActivationBonuses(ItemData item, int? enhancementLevel = null, int seed = 0)
        {
            var activation = item.ElementActivation;
            if (activation == null) return Array.Empty<FixedEquipmentStat>();

            var rolledBonuses = ResolveFixedStats(activation.CreateBonuses(), seed);
            int level = Mathf.Clamp(enhancementLevel ?? Level, 0, Mathf.Max(0, item.ItemLevelCount - 1));
            return activation.ApplyEnhancements(rolledBonuses, level);
        }

        private IReadOnlyList<FixedEquipmentStat> ResolveFixedStats(IReadOnlyList<FixedEquipmentStat> authored, int seed = 0)
        {
            Dictionary<(StatType, string), int> occurrences = null;
            List<FixedEquipmentStat> resolved = null;
            List<FixedStatRoll> added = null;
            for (int i = 0; i < authored.Count; i++)
            {
                var stat = authored[i];
                if (stat is not { HasRollRange: true }) continue;

                occurrences ??= new Dictionary<(StatType, string), int>();
                var key = (stat.StatType, stat.RollId);
                occurrences.TryGetValue(key, out int occurrence);
                occurrences[key] = occurrence + 1;

                int match = fixedStatRolls == null ? -1 : Array.FindIndex(fixedStatRolls, saved =>
                    saved.type == stat.StatType && (saved.rowId ?? string.Empty) == stat.RollId &&
                    saved.occurrence == occurrence && float.IsFinite(saved.value));
                float amount;
                if (match >= 0)
                {
                    amount = fixedStatRolls[match].value;
                }
                else
                {
                    if (seed == 0) seed = GetLegacyFixedRollSeed();
                    amount = stat.GetRolledValue(FixedRollPercentile(seed, stat, occurrence));
                    added ??= fixedStatRolls == null ? new List<FixedStatRoll>() : new List<FixedStatRoll>(fixedStatRolls);
                    added.Add(new FixedStatRoll { type = stat.StatType, rowId = stat.RollId, occurrence = occurrence, value = amount });
                }

                resolved ??= new List<FixedEquipmentStat>(authored);
                resolved[i] = stat.WithResolvedValue(amount);
            }

            if (added != null) fixedStatRolls = added.ToArray();
            return resolved ?? authored;
        }

        private int GetLegacyFixedRollSeed()
        {
            // Old saves have no fixed rolls. Use persisted item data so initialization is repeatable.
            int seed = Guid.TryParse(id, out var itemId) ? itemId.GetHashCode() : 17;
            var existing = weaponBaseRolls ?? (rolledLevels is { Length: > 0 } ? rolledLevels[0]?.stats : null);
            if (existing is { Length: > 0 }) seed ^= existing[0].value.GetHashCode();
            return seed == 0 ? 1 : seed;
        }

        private static double FixedRollPercentile(int seed, FixedEquipmentStat stat, int occurrence)
        {
            // Separate this roll from the existing enhancement stat sequence.
            unchecked
            {
                uint hash = ((uint)seed ^ 2166136261u) * 16777619u;
                hash = (hash ^ (uint)stat.StatType) * 16777619u;
                foreach (char letter in stat.RollId) hash = (hash ^ letter) * 16777619u;
                hash = (hash ^ (uint)occurrence) * 16777619u;
                return new System.Random((int)(hash & int.MaxValue)).NextDouble();
            }
        }

        private ItemLevel ResolveUnenhancedLevel(ItemData item, int index)
        {
            var authored = item.GetUnenhancedItemLevel(index);
            if (authored != null && item is WeaponData { UsesBaseStats: true } weapon)
            {
                EnsureWeaponBaseRolls(authored.Stats, weapon.BaseStats.PhysicalAttackIsPercent);
                return authored.WithStats(authored.Stats.ConvertAll(stat =>
                    stat.WithResolvedValue(Mathf.Clamp(FindRoll(weaponBaseRolls, stat.StatType) ?? stat.Value,
                        stat.MinValue, stat.MaxValue))), true);
            }
            int rollIndex = item.UsesPerLevelEnhancementStats ? 0 : index;
            if (authored?.Stats == null || rolledLevels == null || rollIndex >= rolledLevels.Length) return authored;

            var rolled = rolledLevels[rollIndex]?.stats;
            if (rolled == null || rolled.Length == 0) return authored;

            var stats = new List<EquipmentStatData>(authored.Stats.Count);
            for (int statIndex = 0; statIndex < authored.Stats.Count; statIndex++)
            {
                var stat = authored.Stats[statIndex];
                if (stat == null) continue;
                int match = statIndex < rolled.Length && rolled[statIndex].type == stat.StatType
                    ? statIndex : Array.FindIndex(rolled, value => value.type == stat.StatType);
                if (match < 0 || !float.IsFinite(rolled[match].value))
                {
                    stats.Add(stat);
                    continue;
                }

                float value = rolled[match].value;
                // Recover Suntrail rolls saved when its 10–12% bonus was stored as a 0.10–0.12 multiplier.
                if (item.Id == SuntrailBootsId && stat.StatType == StatType.MovementSpeed && value is >= 0.1f and <= 0.12f)
                    value += 1f;
                // Linear enhancement starts from the authored +0 range, including previously saved rolls.
                if (item.UsesPerLevelEnhancementStats)
                    value = Mathf.Clamp(value, stat.MinValue, stat.MaxValue);
                stats.Add(stat.WithResolvedValue(value));
            }
            return authored.WithStats(stats, true);
        }
    }
}
