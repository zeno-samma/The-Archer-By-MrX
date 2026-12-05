using MrX.Abilities;
using MrX.Currency;
using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Item Data 001", menuName = "MrX Studio/Armory/Item Data")]
    public class ItemData: ScriptableObject
    {
        [SerializeField, HideInInspector] protected int dataVersion;
        public int DataVersion => dataVersion;

        [SerializeField, HideInInspector] protected string guid;
        [SerializeField] protected ItemType itemType;
        [SerializeField] protected string itemName;
        [SerializeField] protected Sprite icon;

        [SerializeField, Min(0)]
        [Tooltip("Cấp tài khoản phải lớn hơn ngưỡng này mới được đeo. Ví dụ ngưỡng 10 cần cấp 11. Đặt 0 để mở từ cấp 1.")]
        private int playerLevelThreshold;
        [SerializeField] private EquipmentSetData equipmentSet;

        [Space]
        [SerializeField] protected bool isDefaultItem;
        [SerializeField] protected bool isUnlockedByDefault;

        [SerializeField, HideInInspector] private bool useInitialEquipmentStats;
        [SerializeField, HideInInspector] private List<EquipmentStatData> initialEquipmentStats;

        [Space]
        [SerializeField] protected List<ItemLevel> itemLevels;

        [Header("Crafting — unlock equipment, independent of Item Levels")]
        [SerializeField] protected MrX.Crafting.CraftingRecipe crafting = new MrX.Crafting.CraftingRecipe();
        public MrX.Crafting.CraftingRecipe Crafting => crafting;

        public string Id => guid;

        public ItemType ItemType => itemType;
        public EquipmentSlot RuneTargetSlot => itemType.ToEquipmentSlot();
        public string ItemName => itemName;
        public Sprite Icon => icon;
        public int PlayerLevelThreshold => Mathf.Max(0, playerLevelThreshold);
        public EquipmentSetData EquipmentSet => equipmentSet;

        public bool MeetsPlayerLevelRequirement(int playerLevel) => playerLevel > PlayerLevelThreshold;

        public bool IsDefaultItem => isDefaultItem;
        public bool IsUnlockedByDefault => isUnlockedByDefault;
        public bool UsesInitialEquipmentStats => useInitialEquipmentStats;

        public int ItemLevelCount => itemLevels?.Count ?? 0;
        public List<ItemLevel> ItemLevels => itemLevels;

        public virtual ItemLevel GetItemLevel(int levelId) => WithEnhancementStats(GetUnenhancedItemLevel(levelId), levelId);

        internal virtual ItemLevel GetUnenhancedItemLevel(int levelId)
        {
            if (levelId < 0 || levelId >= ItemLevelCount) return null;
            var level = itemLevels[levelId];
            if (!UsesInitialEquipmentStats || level == null) return level;

            var baseStats = initialEquipmentStats ?? new List<EquipmentStatData>();
            if (levelId == 0 || level.Stats == null || level.Stats.Count == 0)
                return level.WithStats(baseStats, false);

            // Opted-in items store the existing progression as offsets from the initial range at +0.
            return level.WithStats(baseStats.ConvertAll(stat =>
            {
                if (stat == null) return null;
                var offset = level.Stats.Find(entry => entry != null && entry.StatType == stat.StatType);
                return offset == null ? stat : stat.WithLevelOffset(offset);
            }), false);
        }

        internal ItemLevel WithEnhancementStats(ItemLevel itemLevel, int levelId)
        {
            if (itemLevel == null) return null;
            // Keep the stored roll intact. Bonuses use the same rounded base seen in the UI.
            itemLevel = WithWholeUnitStats(itemLevel, itemLevel.Stats);
            List<EquipmentStatData> resolved = null;
            for (int tier = 0; tier <= levelId; tier++)
            {
                var bonuses = itemLevels[tier]?.EnhancementStats;
                if (bonuses == null) continue;

                foreach (var bonus in bonuses)
                {
                    if (!ItemLevel.IsValidEnhancementStat(bonus)) continue;
                    resolved ??= itemLevel.Stats == null
                        ? new List<EquipmentStatData>() : new List<EquipmentStatData>(itemLevel.Stats);

                    int index = resolved.FindIndex(stat => stat != null && stat.StatType == bonus.StatType);
                    var basis = index >= 0 ? resolved[index] : null;
                    var enhanced = EquipmentStatData.ApplyEnhancement(basis, bonus);
                    if (index < 0) resolved.Add(enhanced);
                    else resolved[index] = enhanced;
                }
            }
            return resolved == null ? itemLevel : WithWholeUnitStats(itemLevel, resolved);
        }

        private static ItemLevel WithWholeUnitStats(ItemLevel level, List<EquipmentStatData> stats)
        {
            if (stats == null) return level;
            List<EquipmentStatData> rounded = null;
            for (int i = 0; i < stats.Count; i++)
            {
                var stat = stats[i];
                if (stat == null) continue;
                var whole = stat.WithWholeUnits();
                if (whole == stat) continue;
                rounded ??= new List<EquipmentStatData>(stats);
                rounded[i] = whole;
            }
            if (rounded == null && stats == level.Stats) return level;
            return level.WithStats(rounded ?? stats, level.HasRolledStats);
        }

        public virtual void RecalculateId()
        {
#if UNITY_EDITOR
            var path = AssetDatabase.GetAssetPath(this);
            guid = AssetDatabase.AssetPathToGUID(path);
            EditorUtility.SetDirty(this);
#endif
        }


        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(guid))
            {
                RecalculateId();
            }
        }
    }

    [Serializable]
    public class EquipmentStatData : StatData
    {
        [SerializeField] private bool hasRollRange;
        [SerializeField] private float minValue;
        [SerializeField] private float maxValue;

        private bool HasValidRange => hasRollRange && !float.IsNaN(minValue) && !float.IsInfinity(minValue) &&
            !float.IsNaN(maxValue) && !float.IsInfinity(maxValue);

        public float MinValue => HasValidRange ? Mathf.Min(minValue, maxValue) : Value;
        public float MaxValue => HasValidRange ? Mathf.Max(minValue, maxValue) : Value;
        internal bool HasExplicitEnhancement { get; private set; }

        public static bool UsesPercentUnits(StatType type) =>
            type == StatType.CriticalChance || ItemLevel.IsEnhancementMultiplier(type);

        public static float WholeUnits(StatType type, float rawValue)
        {
            float units = ItemLevel.IsEnhancementMultiplier(type) ? rawValue * 100f : rawValue;
            return (float)Math.Round(units, MidpointRounding.AwayFromZero);
        }

        public static float FromWholeUnits(StatType type, float units) =>
            ItemLevel.IsEnhancementMultiplier(type) ? units / 100f : units;

        internal EquipmentStatData WithWholeUnits()
        {
            float min = Round(MinValue);
            float value = Round(Value);
            float max = Round(MaxValue);
            if (min == MinValue && value == Value && max == MaxValue) return this;

            var resolved = WithResolvedValue(value);
            resolved.minValue = min;
            resolved.maxValue = max;
            return resolved;

            float Round(float rawValue)
            {
                float units = WholeUnits(StatType, rawValue);
                return float.IsFinite(units) ? FromWholeUnits(StatType, units) : rawValue;
            }
        }

        public float GetRolledValue(float roll)
        {
            var min = MinValue;
            var max = MaxValue;
            if (float.IsNaN(roll)) return Value;
            if (roll <= 0f) return min;
            if (roll >= 1f) return max;
            return (float)(min + ((double)max - min) * roll);
        }

        internal static EquipmentStatData CreateRange(StatType type, float min, float max) => new EquipmentStatData
        {
            statType = type,
            value = (float)(((double)min + max) / 2d),
            minValue = min,
            maxValue = max,
            hasRollRange = true,
            isVisibleOnUI = true
        };

        internal EquipmentStatData WithResolvedValue(float resolvedValue)
        {
            var resolved = (EquipmentStatData)MemberwiseClone();
            resolved.value = resolvedValue;
            return resolved;
        }

        internal EquipmentStatData WithLevelOffset(EquipmentStatData offset)
        {
            bool ranged = offset.HasValidRange;
            float min = MinValue + (ranged ? offset.minValue : offset.Value);
            float max = MaxValue + (ranged ? offset.maxValue : offset.Value);
            var resolved = (EquipmentStatData)MemberwiseClone();
            resolved.minValue = Mathf.Min(min, max);
            resolved.maxValue = Mathf.Max(min, max);
            resolved.value = Mathf.Clamp(Value + offset.Value, resolved.minValue, resolved.maxValue);
            resolved.hasRollRange = true;
            return resolved;
        }

        internal static EquipmentStatData ApplyEnhancement(EquipmentStatData basis, EquipmentEnhancementStat bonus)
        {
            bool multiplier = ItemLevel.IsEnhancementMultiplier(bonus.StatType);
            float neutral = multiplier ? 1f : 0f;
            float currentValue = basis?.Value ?? neutral;
            float enhancedValue = Combine(currentValue);
            return new EquipmentStatData
            {
                statType = bonus.StatType,
                value = enhancedValue,
                minValue = Combine(basis?.MinValue ?? neutral),
                maxValue = Combine(basis?.MaxValue ?? neutral),
                hasRollRange = true,
                isVisibleOnUI = bonus.IsVisibleOnUI || basis?.IsVisibleOnUI == true,
                HasExplicitEnhancement = basis?.HasExplicitEnhancement == true ||
                    (bonus.Mode != EquipmentEnhancementMode.Legacy && enhancedValue != currentValue)
            };

            float Combine(float original)
            {
                double result = bonus.Mode switch
                {
                    EquipmentEnhancementMode.Percent => original * (1d + bonus.Value / 100d),
                    EquipmentEnhancementMode.Legacy when multiplier => (double)original * bonus.Value,
                    _ => (double)original + bonus.Value
                };
                return (float)Math.Min(float.MaxValue, Math.Max(multiplier ? 0f : -float.MaxValue, result));
            }
        }
    }

    public enum EquipmentEnhancementMode
    {
        // Entries authored before enhancement modes retain their original units.
        Legacy = 0,
        Flat = 1,
        Percent = 2
    }

    [Serializable]
    public sealed class EquipmentEnhancementStat : StatData
    {
        [SerializeField] private EquipmentEnhancementMode mode;

        public EquipmentEnhancementMode Mode => mode;
    }

    [Serializable]
    public class ItemLevel
    {
        [Obsolete("Migrating to Price")]
        [SerializeField, HideInInspector] protected int cost;
        [SerializeField] protected Price price;

        [SerializeField, HideInInspector] private int runeSocketsUnlocked;

        [Space]
        [SerializeField] protected ItemRarityType itemRarity;
        [SerializeField] protected List<EquipmentStatData> stats;
        [SerializeField] private List<EquipmentEnhancementStat> enhancementStats = new List<EquipmentEnhancementStat>();
        [SerializeField] protected List<AbilityType> attachedAbilities;
        [SerializeField] private List<EquipmentAttachedAbility> attachedAbilityLevels;

        [Obsolete("Migrating to Price")]
        public int Cost => cost;
        public Price Price => price;

        public ItemRarityType ItemRarity => itemRarity;
        public List<EquipmentStatData> Stats => stats;
        public IReadOnlyList<EquipmentEnhancementStat> EnhancementStats => enhancementStats;
        public List<AbilityType> AttachedAbilities => attachedAbilities;
        internal bool HasRolledStats { get; private set; }

        public IReadOnlyList<EquipmentAttachedAbility> GetAttachedAbilityLevels()
        {
            if ((attachedAbilities?.Count ?? 0) == 0 && (attachedAbilityLevels?.Count ?? 0) == 0)
                return Array.Empty<EquipmentAttachedAbility>();

            var abilities = new List<EquipmentAttachedAbility>();
            if (attachedAbilities != null)
                foreach (var ability in attachedAbilities)
                    new EquipmentAttachedAbility(ability, 1).IncludeStrongest(abilities);
            if (attachedAbilityLevels != null)
                foreach (var ability in attachedAbilityLevels)
                    ability.IncludeStrongest(abilities);
            return abilities;
        }

        internal ItemLevel WithStats(List<EquipmentStatData> resolvedStats, bool rolled)
        {
            var resolved = (ItemLevel)MemberwiseClone();
            resolved.stats = resolvedStats;
            resolved.HasRolledStats = rolled;
            return resolved;
        }

        public static bool IsEnhancementMultiplier(StatType type) =>
            type is StatType.AttackSpeed or StatType.MovementSpeed or StatType.DamageReduction;

        internal static bool IsValidEnhancementStat(EquipmentEnhancementStat stat)
        {
            if (stat == null || float.IsNaN(stat.Value) || float.IsInfinity(stat.Value)) return false;
            return stat.Mode switch
            {
                EquipmentEnhancementMode.Legacy => !IsEnhancementMultiplier(stat.StatType) || stat.Value >= 0f,
                EquipmentEnhancementMode.Flat => true,
                EquipmentEnhancementMode.Percent => stat.Value >= -100f,
                _ => false
            };
        }

        public float GetStatValue(StatType statType) => GetStatValue(statType, out _);

        internal float GetStatValue(StatType statType, out bool usePreciseValue)
        {
            usePreciseValue = HasRolledStats;
            if (stats == null) return GetDefaultStatValue(statType);
            foreach (var stat in stats)
            {
                if (stat != null && stat.StatType == statType)
                {
                    // Explicit bonuses can create fractions even on older items without stored rolls.
                    usePreciseValue |= stat.HasExplicitEnhancement;
                    return stat.Value;
                }
            }
            return GetDefaultStatValue(statType);
        }

        public bool HasStat(StatType statType)
        {
            if (stats == null) return false;
            foreach (var stat in stats)
            {
                if (stat != null && stat.StatType == statType)
                {
                    return true;
                }
            }
            return false;
        }

        protected virtual float GetDefaultStatValue(StatType statType)
        {
            switch (statType)
            {
                case StatType.HP: return 0;
                case StatType.Damage: return 0;
                case StatType.AttackSpeed: return 1f; // multiplier
                case StatType.MovementSpeed: return 1f; // multiplier
                case StatType.CriticalChance: return 0f;
                case StatType.DamageReduction: return 1f; // multiplier
                case StatType.HPRecovery: return 0f;
                default: return 0;

            }
        }
    }

    [Serializable]
    public struct EquipmentAttachedAbility
    {
        [SerializeField] private AbilityType ability;
        [SerializeField, Min(1)] private int level;

        public AbilityType Ability => ability;
        public int Level => Mathf.Max(1, level);

        internal EquipmentAttachedAbility(AbilityType ability, int level)
        {
            this.ability = ability;
            this.level = level;
        }

        public int GetEffectiveLevel(AbilityData data)
        {
            int count = data?.Levels?.Length ?? 0;
            if (count == 0) return 0;
            return data.IsRepeatedAbility ? 1 : Mathf.Min(Level, count);
        }

        internal void IncludeStrongest(List<EquipmentAttachedAbility> abilities)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                if (abilities[i].Ability != ability) continue;
                if (abilities[i].Level < Level) abilities[i] = this;
                return;
            }
            abilities.Add(this);
        }
    }
}
