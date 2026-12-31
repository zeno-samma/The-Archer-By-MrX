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
    [Serializable]
    public struct EquipmentQualityDisplay
    {
        [SerializeField, InspectorName("Màu tên trang bị")] private Color32 nameColor;
        [SerializeField, InspectorName("Màu sao")] private Color32 starColor;
        [SerializeField, Range(0, 7), InspectorName("Tổng số sao")] private int totalStars;
        [SerializeField, Range(0, 7), InspectorName("Số sao đầy")] private int filledStars;

        public Color32 NameColor => nameColor;
        public Color32 StarColor => starColor;
        public int TotalStars => Mathf.Clamp(totalStars, 0, 7);
        public int FilledStars => Mathf.Clamp(filledStars, 0, TotalStars);
    }

    [CreateAssetMenu(fileName = "Item Data 001", menuName = "MrX Studio/Armory/Item Data")]
    public class ItemData: ScriptableObject
    {
        [SerializeField, HideInInspector] protected int dataVersion;
        public int DataVersion => dataVersion;

        [SerializeField, HideInInspector] protected string guid;
        [InspectorName("Loại trang bị")]
        [SerializeField] protected ItemType itemType;
        [InspectorName("Tên trang bị"), Tooltip("Tên gốc tiếng Anh. Tên tiếng Việt trong game lấy từ bảng dịch theo tên này.")]
        [SerializeField] protected string itemName;
        [InspectorName("Biểu tượng")]
        [SerializeField] protected Sprite icon;
        [SerializeField, InspectorName("Màu tên và sao trang bị")]
        [Tooltip("Thiết lập hiển thị riêng của món đồ. Tổng số sao bằng 0 sẽ dùng hiển thị mặc định.")]
        private EquipmentQualityDisplay qualityDisplay;
        [InspectorName("Giá bán cho cửa hàng (vàng)")]
        [SerializeField, Min(0)] private int vendorSellPrice;

        [InspectorName("Cấp tài khoản tối thiểu")]
        [SerializeField, Min(0)]
        [Tooltip("Cấp tài khoản phải lớn hơn ngưỡng này mới được đeo. Ví dụ ngưỡng 10 cần cấp 11. Đặt 0 để mở từ cấp 1.")]
        private int playerLevelThreshold;
        [SerializeField, InspectorName("Lớp hero được sử dụng")]
        [Tooltip("Thêm các lớp được phép trang bị món này. Danh sách trống cho phép mọi lớp có animation tương thích với vũ khí.")]
        private List<HeroClass> allowedHeroClasses = new();
        [InspectorName("Bộ trang bị")]
        [SerializeField] private EquipmentSetData equipmentSet;
        [SerializeField, InspectorName("Ngũ Hành trang bị")]
        private WuxingElement equipmentElement;
        [InspectorName("Kích hoạt Ngũ Hành")]
        [SerializeField]
        private EquipmentElementActivation elementActivation;

        [InspectorName("Trang bị mặc định"), Tooltip("Hồ sơ mới có sẵn món này.")]
        [Space]
        [SerializeField] protected bool isDefaultItem;
        [InspectorName("Mở khóa mặc định"), Tooltip("Hồ sơ mới có sẵn món này.")]
        [SerializeField] protected bool isUnlockedByDefault;

        [SerializeField, HideInInspector] private bool useInitialEquipmentStats;
        [SerializeField, HideInInspector] private List<EquipmentStatData> initialEquipmentStats;
        [SerializeField, HideInInspector] private bool usePerLevelEnhancementStats;
        [SerializeField, HideInInspector] private List<EquipmentEnhancementStat> perLevelEnhancementStats;
        [SerializeField, HideInInspector] private List<FixedEquipmentStat> fixedStats = new();

        [InspectorName("Các cấp cường hóa")]
        [Space]
        [SerializeField] protected List<ItemLevel> itemLevels;

        [Header("Crafting · Rèn mở khóa, không liên quan cấp cường hóa")]
        [InspectorName("Công thức rèn")]
        [SerializeField] protected MrX.Crafting.CraftingRecipe crafting = new MrX.Crafting.CraftingRecipe();
        public MrX.Crafting.CraftingRecipe Crafting => crafting;

        public string Id => guid;

        public ItemType ItemType => itemType;
        public EquipmentSlot RuneTargetSlot => itemType.ToEquipmentSlot();
        public string ItemName => itemName;
        public Sprite Icon => icon;
        public EquipmentQualityDisplay QualityDisplay => qualityDisplay;
        public int VendorSellPrice => Mathf.Max(0, vendorSellPrice);
        public int PlayerLevelThreshold => Mathf.Max(0, playerLevelThreshold);
        public EquipmentSetData EquipmentSet => equipmentSet;
        public WuxingElement EquipmentElement => equipmentElement;
        public EquipmentElementActivation ElementActivation => elementActivation is { Enabled: true } ? elementActivation : null;

        public bool MeetsPlayerLevelRequirement(int playerLevel) => playerLevel > PlayerLevelThreshold;

        public bool HasHeroRestrictions => allowedHeroClasses is { Count: > 0 };

        public bool AllowsHero(HeroData hero) => !HasHeroRestrictions ||
            (hero != null && hero.Class != HeroClass.Unassigned && allowedHeroClasses.Contains(hero.Class));

        public bool IsDefaultItem => isDefaultItem;
        public bool IsUnlockedByDefault => isUnlockedByDefault;
        public bool UsesInitialEquipmentStats => useInitialEquipmentStats;
        public bool UsesPerLevelEnhancementStats => usePerLevelEnhancementStats;
        public virtual IReadOnlyList<FixedEquipmentStat> FixedStats =>
            fixedStats == null ? Array.Empty<FixedEquipmentStat>() : fixedStats;

        public int ItemLevelCount => itemLevels?.Count ?? 0;
        public List<ItemLevel> ItemLevels => itemLevels;

        public virtual ItemLevel GetItemLevel(int levelId) => WithEnhancementStats(GetUnenhancedItemLevel(levelId), levelId);

        internal virtual ItemLevel GetUnenhancedItemLevel(int levelId)
        {
            if (levelId < 0 || levelId >= ItemLevelCount) return null;
            var level = itemLevels[levelId];
            if (level == null) return null;

            var fixedValues = FixedStats;
            if (fixedValues.Count > 0) level = level.WithFixedStats(fixedValues);

            if (UsesPerLevelEnhancementStats)
                return level.WithStats(UsesInitialEquipmentStats ? initialEquipmentStats : itemLevels[0]?.Stats, false);
            if (!UsesInitialEquipmentStats) return level;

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
            if (UsesPerLevelEnhancementStats && levelId > 0)
                ApplyBonuses(perLevelEnhancementStats, levelId, true);

            for (int tier = 0; tier <= levelId; tier++)
                ApplyBonuses(itemLevels[tier]?.EnhancementStats, 1);

            return resolved == null ? itemLevel : WithWholeUnitStats(itemLevel, resolved);

            void ApplyBonuses(IReadOnlyList<EquipmentEnhancementStat> bonuses, int levels, bool fromBase = false)
            {
                if (bonuses == null) return;

                foreach (var bonus in bonuses)
                {
                    if (!ItemLevel.IsValidEnhancementStat(bonus)) continue;
                    resolved ??= itemLevel.Stats == null
                        ? new List<EquipmentStatData>() : new List<EquipmentStatData>(itemLevel.Stats);

                    int index = resolved.FindIndex(stat => stat != null && stat.StatType == bonus.StatType);
                    var basis = index >= 0 ? resolved[index] : null;
                    var original = fromBase ? itemLevel.Stats?.Find(stat => stat != null && stat.StatType == bonus.StatType) : basis;
                    var enhanced = EquipmentStatData.ApplyEnhancement(basis, original, bonus, levels);
                    if (index < 0) resolved.Add(enhanced);
                    else resolved[index] = enhanced;
                }
            }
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
        public const int DefaultRecoveryIntervalSeconds = 5;

        [InspectorName("Quay ngẫu nhiên"), Tooltip("Bật để mỗi món nhận một giá trị ngẫu nhiên trong khoảng tối thiểu và tối đa.")]
        [SerializeField] private bool hasRollRange;
        [InspectorName("Tối thiểu")]
        [SerializeField] private float minValue;
        [InspectorName("Tối đa")]
        [SerializeField] private float maxValue;
        [InspectorName("Chu kỳ hồi (giây)"), Tooltip("Chỉ dùng cho chỉ số hồi theo chu kỳ.")]
        [SerializeField, Min(0)] private int recoveryIntervalSeconds;

        private bool HasValidRange => hasRollRange && !float.IsNaN(minValue) && !float.IsInfinity(minValue) &&
            !float.IsNaN(maxValue) && !float.IsInfinity(maxValue);

        public float MinValue => HasValidRange ? Mathf.Min(minValue, maxValue) : Value;
        public float MaxValue => HasValidRange ? Mathf.Max(minValue, maxValue) : Value;
        public int RecoveryIntervalSeconds => RecoveryIntervalOrDefault(recoveryIntervalSeconds);
        internal bool HasExplicitEnhancement { get; private set; }

        public static bool IsPeriodicRecovery(StatType type) =>
            type is StatType.LifeRecoveryPerInterval or StatType.ManaRecoveryPerInterval;

        internal static int RecoveryIntervalOrDefault(int seconds) => seconds > 0 ? seconds : DefaultRecoveryIntervalSeconds;

        public static bool UsesPercentUnits(StatType type) =>
            type is StatType.CriticalChance or StatType.PhysicalAttackPercent or StatType.MagicAttackPercent or
                StatType.MeleeReflectPercent or StatType.MaxLifePercent or StatType.MaxManaPercent or StatType.DamageTakenToManaPercent ||
            type is StatType.WeaponBaseAttackPercent or StatType.CriticalDamageBonusPercent or StatType.LifeRecoveryEfficiencyPercent or
                StatType.ManaRecoveryEfficiencyPercent or StatType.CriticalDamageTakenReductionPercent ||
            ItemLevel.IsEnhancementMultiplier(type);

        public static float WholeUnits(StatType type, float rawValue)
        {
            float units = ItemLevel.IsEnhancementMultiplier(type) ? rawValue * 100f : rawValue;
            return (float)Math.Round(units, MidpointRounding.AwayFromZero);
        }

        public static float FromWholeUnits(StatType type, float units) =>
            ItemLevel.IsEnhancementMultiplier(type) ? units / 100f : units;

        public static float ToDisplayUnits(StatType type, float value) =>
            WholeUnits(type, type == StatType.MovementSpeed ? value - 1f : value);

        public static float FromDisplayUnits(StatType type, float units) => type == StatType.MovementSpeed
            ? 1f + FromWholeUnits(type, Mathf.Max(-100f, units)) : FromWholeUnits(type, units);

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

        internal static EquipmentStatData ApplyEnhancement(EquipmentStatData basis, EquipmentStatData original,
            EquipmentEnhancementStat bonus, int levels)
        {
            bool multiplier = ItemLevel.IsEnhancementMultiplier(bonus.StatType);
            float neutral = multiplier ? 1f : 0f;
            float currentValue = basis?.Value ?? neutral;
            float enhancedValue = Combine(currentValue, original?.Value ?? neutral);
            return new EquipmentStatData
            {
                statType = bonus.StatType,
                value = enhancedValue,
                minValue = Combine(basis?.MinValue ?? neutral, original?.MinValue ?? neutral),
                maxValue = Combine(basis?.MaxValue ?? neutral, original?.MaxValue ?? neutral),
                recoveryIntervalSeconds = bonus.RecoveryIntervalOverrideSeconds > 0
                    ? bonus.RecoveryIntervalOverrideSeconds : basis?.recoveryIntervalSeconds ?? 0,
                hasRollRange = true,
                isVisibleOnUI = bonus.IsVisibleOnUI || basis?.IsVisibleOnUI == true,
                HasExplicitEnhancement = basis?.HasExplicitEnhancement == true ||
                    (bonus.Mode != EquipmentEnhancementMode.Legacy && enhancedValue != currentValue)
            };

            float Combine(float value, float percentBasis)
            {
                double result = bonus.Mode switch
                {
                    EquipmentEnhancementMode.Percent => value + percentBasis * Math.Max(-1d, bonus.Value * (double)levels / 100d),
                    EquipmentEnhancementMode.Legacy when multiplier => value + percentBasis * (bonus.Value - 1d) * levels,
                    _ => value + bonus.Value * (double)levels
                };
                return (float)Math.Min(float.MaxValue, Math.Max(multiplier ? 0f : -float.MaxValue, result));
            }
        }
    }

    public enum EquipmentEnhancementMode
    {
        // Entries authored before enhancement modes retain their original units.
        [InspectorName("Legacy · Thiết lập cũ")] Legacy = 0,
        [InspectorName("Flat · Cộng số")] Flat = 1,
        [InspectorName("Percent · Cộng %")] Percent = 2
    }

    [Serializable]
    public sealed class EquipmentEnhancementStat : StatData
    {
        [InspectorName("Cách cộng")]
        [SerializeField] private EquipmentEnhancementMode mode;
        [InspectorName("Chu kỳ hồi (giây)"), Tooltip("Chỉ dùng cho chỉ số hồi theo chu kỳ.")]
        [SerializeField, Min(0)] private int recoveryIntervalSeconds;

        public EquipmentEnhancementMode Mode => mode;
        public int RecoveryIntervalOverrideSeconds => Mathf.Max(0, recoveryIntervalSeconds);
    }

    [Serializable]
    public sealed class EquipmentElementActivation
    {
        [InspectorName("Dùng kích hoạt")]
        [SerializeField]
        private bool enabled;
        [InspectorName("Hệ yêu cầu")]
        [SerializeField]
        [Tooltip("Cần hai trong ba nguồn cùng hệ: hai vị trí bên dưới và Ấn Ngũ Hành của nhân vật.")]
        private WuxingElement requiredElement;
        [InspectorName("Vị trí thứ nhất")]
        [SerializeField]
        private EquipmentSlot firstSlot;
        [InspectorName("Vị trí thứ hai")]
        [SerializeField]
        private EquipmentSlot secondSlot;
        [InspectorName("Chỉ số thưởng")]
        [SerializeField]
        private StatType bonusStatType;
        [InspectorName("Điểm tối thiểu")]
        [SerializeField]
        private int bonusMin;
        [InspectorName("Điểm tối đa")]
        [SerializeField]
        private int bonusMax;
        [InspectorName("Tăng đều mỗi cấp cường hóa")]
        [SerializeField]
        private EquipmentElementPerLevelEnhancement bonusPerLevelEnhancement;
        [InspectorName("Mức tăng theo mốc cường hóa")]
        [SerializeField]
        [Tooltip("Cộng vào giá trị đã quay khi đạt mốc. Số điểm đã cộng được giữ ở các cấp sau.")]
        private List<EquipmentElementEnhancementStep> bonusEnhancementSteps;
        [InspectorName("Chỉ số thưởng bổ sung")]
        [SerializeField]
        private List<EquipmentElementActivationBonus> additionalBonuses = new();

        public bool Enabled => enabled && WuxingEncounter.IsElement(requiredElement) && firstSlot != secondSlot;
        public WuxingElement RequiredElement => requiredElement;
        public EquipmentSlot FirstSlot => firstSlot;
        public EquipmentSlot SecondSlot => secondSlot;

        internal IReadOnlyList<FixedEquipmentStat> CreateBonuses()
        {
            var bonuses = new List<FixedEquipmentStat>(1 + (additionalBonuses?.Count ?? 0))
            {
                FixedEquipmentStat.RollRange(bonusStatType, bonusMin, bonusMax, "elementActivation")
            };
            if (additionalBonuses != null)
                foreach (var bonus in additionalBonuses)
                    bonuses.Add(bonus.CreateBonus());
            return bonuses;
        }

        internal IReadOnlyList<FixedEquipmentStat> ApplyEnhancements(IReadOnlyList<FixedEquipmentStat> rolledBonuses, int level)
        {
            if (level <= 0) return rolledBonuses;

            List<FixedEquipmentStat> enhanced = null;
            for (int i = 0; i < rolledBonuses.Count; i++)
            {
                var perLevel = i == 0 ? bonusPerLevelEnhancement : additionalBonuses[i - 1].PerLevelEnhancement;
                var milestones = i == 0 ? bonusEnhancementSteps : additionalBonuses[i - 1].EnhancementSteps;
                float points = perLevel.GetPoints(level);
                if (milestones != null)
                    foreach (var step in milestones)
                        if (step.Level > 0 && step.Level <= level) points += step.Amount;

                if (points == 0f) continue;
                enhanced ??= new List<FixedEquipmentStat>(rolledBonuses);
                enhanced[i] = rolledBonuses[i].WithEnhancementPoints(points);
            }
            return enhanced ?? rolledBonuses;
        }
    }

    [Serializable]
    public struct EquipmentElementActivationBonus
    {
        [InspectorName("Chỉ số thưởng")]
        [SerializeField]
        private StatType statType;
        [InspectorName("Điểm tối thiểu")]
        [SerializeField]
        private int min;
        [InspectorName("Điểm tối đa")]
        [SerializeField]
        private int max;
        [InspectorName("Tăng đều mỗi cấp cường hóa")]
        [SerializeField]
        private EquipmentElementPerLevelEnhancement perLevelEnhancement;
        [InspectorName("Mức tăng theo mốc cường hóa")]
        [SerializeField]
        [Tooltip("Cộng vào giá trị đã quay khi đạt mốc. Số điểm đã cộng được giữ ở các cấp sau.")]
        private List<EquipmentElementEnhancementStep> enhancementSteps;

        internal EquipmentElementPerLevelEnhancement PerLevelEnhancement => perLevelEnhancement;
        internal IReadOnlyList<EquipmentElementEnhancementStep> EnhancementSteps => enhancementSteps;

        internal FixedEquipmentStat CreateBonus() =>
            FixedEquipmentStat.RollRange(statType, min, max, "additionalElementActivation");
    }

    [Serializable]
    public struct EquipmentElementPerLevelEnhancement
    {
        [InspectorName("Tăng đều mỗi cấp")]
        [SerializeField] private bool enabled;
        [InspectorName("Số điểm cộng mỗi cấp")]
        [SerializeField] private int amount;
        [InspectorName("Cấp cường hóa tối đa được tính")]
        [SerializeField, Min(0)] private int maximumLevel;

        internal float GetPoints(int level)
        {
            if (!enabled) return 0f;
            int rewardedLevels = maximumLevel > 0 ? Mathf.Min(level, maximumLevel) : level;
            return amount * (float)rewardedLevels;
        }
    }

    [Serializable]
    public struct EquipmentElementEnhancementStep
    {
        [InspectorName("Mốc cường hóa")]
        [SerializeField, Min(1)]
        private int level;
        [InspectorName("Số điểm cộng")]
        [SerializeField]
        [Tooltip("Với chỉ số theo %, nhập số điểm phần trăm.")]
        private int amount;

        internal int Level => level;
        internal int Amount => amount;
    }

    [Serializable]
    public sealed class FixedEquipmentStat
    {
        [InspectorName("Chỉ số")]
        [SerializeField] private StatType statType;
        [InspectorName("Mã lần quay"), Tooltip("Phân biệt hai dòng cùng loại chỉ số trong dữ liệu lưu.")]
        [SerializeField] private string rollId;
        [InspectorName("Quay ngẫu nhiên"), Tooltip("Bật để mỗi món nhận một giá trị ngẫu nhiên trong khoảng tối thiểu và tối đa.")]
        [SerializeField] private bool hasRollRange;
        [InspectorName("Giá trị"), Tooltip("Dùng khi không quay ngẫu nhiên.")]
        [SerializeField] private float value;
        [InspectorName("Tối thiểu")]
        [SerializeField] private float min;
        [InspectorName("Tối đa")]
        [SerializeField] private float max;
        [InspectorName("Chu kỳ hồi (giây)"), Tooltip("Chỉ dùng cho chỉ số hồi theo chu kỳ.")]
        [SerializeField, Min(0)] private int recoveryIntervalSeconds;
        [InspectorName("Hiện trong game")]
        [SerializeField] private bool isVisibleOnUI = true;
        [NonSerialized] private float? resolvedValue;

        public StatType StatType => statType;
        public float Value => resolvedValue ?? (HasRollRange ? GetRolledValue(0.5d) : FixedValue());
        public float Min => RangeEndpoint(Mathf.Min(Finite(min), Finite(max)));
        public float Max => RangeEndpoint(Mathf.Max(Finite(min), Finite(max)));
        public int RecoveryIntervalSeconds => EquipmentStatData.RecoveryIntervalOrDefault(recoveryIntervalSeconds);
        public bool HasRollRange => hasRollRange || IsAttackRange(statType);
        public bool IsVisibleOnUI => isVisibleOnUI;
        internal string RollId => rollId ?? string.Empty;

        public static bool IsAttackRange(StatType type) => type is StatType.BasePhysicalAttack or StatType.BaseMagicAttack;

        internal static FixedEquipmentStat AttackRange(StatType type, float minimum, float maximum) =>
            new() { statType = type, min = minimum, max = maximum };

        internal static FixedEquipmentStat RollRange(StatType type, float minimum, float maximum, string id) =>
            new() { statType = type, min = minimum, max = maximum, hasRollRange = true, rollId = id };

        internal float GetRolledValue(double roll)
        {
            double low = EquipmentStatData.WholeUnits(statType, Min);
            double high = EquipmentStatData.WholeUnits(statType, Max);
            double units = Math.Min(high, low + Math.Floor(roll * (high - low + 1d)));
            return EquipmentStatData.FromWholeUnits(statType, (float)units);
        }

        internal FixedEquipmentStat WithResolvedValue(float amount)
        {
            var resolved = (FixedEquipmentStat)MemberwiseClone();
            resolved.resolvedValue = Mathf.Clamp(amount, Min, Max);
            return resolved;
        }

        internal FixedEquipmentStat WithEnhancementPoints(float points)
        {
            var enhanced = (FixedEquipmentStat)MemberwiseClone();
            float amount = Value + EquipmentStatData.FromWholeUnits(statType, points);
            // Min and Max describe the original roll. The enhanced value can exceed them.
            enhanced.resolvedValue = ItemLevel.IsEnhancementMultiplier(statType) ? Mathf.Max(0f, amount) : amount;
            return enhanced;
        }

        private float FixedValue() => EquipmentStatData.IsPeriodicRecovery(statType) ? RangeEndpoint(value) : Finite(value);

        private float RangeEndpoint(float amount)
        {
            if (IsAttackRange(statType) || ItemLevel.IsEnhancementMultiplier(statType)) amount = Mathf.Max(0f, amount);
            var units = EquipmentStatData.WholeUnits(statType, amount);
            return float.IsFinite(units) ? EquipmentStatData.FromWholeUnits(statType, units) : 0f;
        }

        private static float Finite(float amount) => float.IsFinite(amount) ? amount : 0f;
    }

    [Serializable]
    public class ItemLevel
    {
        [Obsolete("Migrating to Price")]
        [SerializeField, HideInInspector] protected int cost;
        [InspectorName("Giá nâng lên cấp này")]
        [SerializeField] protected Price price;

        [SerializeField, HideInInspector] private int runeSocketsUnlocked;

        [InspectorName("Độ hiếm")]
        [Space]
        [SerializeField] protected ItemRarityType itemRarity;
        [InspectorName("Chỉ số")]
        [SerializeField] protected List<EquipmentStatData> stats;
        [InspectorName("Chỉ số cộng khi cường hóa")]
        [SerializeField] private List<EquipmentEnhancementStat> enhancementStats = new List<EquipmentEnhancementStat>();
        [InspectorName("Kỹ năng đi kèm (kiểu cũ)"), Tooltip("Dữ liệu cũ. Nên dùng ô Attached Ability Levels.")]
        [SerializeField] protected List<AbilityType> attachedAbilities;
        [InspectorName("Kỹ năng đi kèm"), Tooltip("Chỉ tính cấp hiện tại, không cộng dồn các cấp trước.")]
        [SerializeField] private List<EquipmentAttachedAbility> attachedAbilityLevels;

        [Obsolete("Migrating to Price")]
        public int Cost => cost;
        public Price Price => price;

        public ItemRarityType ItemRarity => itemRarity;
        public List<EquipmentStatData> Stats => stats;
        public IReadOnlyList<EquipmentEnhancementStat> EnhancementStats => enhancementStats;
        public List<AbilityType> AttachedAbilities => attachedAbilities;
        internal bool HasRolledStats { get; private set; }
        internal IReadOnlyList<FixedEquipmentStat> FixedStats { get; private set; } = Array.Empty<FixedEquipmentStat>();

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

        internal ItemLevel WithFixedStats(IReadOnlyList<FixedEquipmentStat> fixedValues)
        {
            var resolved = (ItemLevel)MemberwiseClone();
            resolved.FixedStats = fixedValues;
            return resolved;
        }

        public static bool IsEnhancementMultiplier(StatType type) =>
            type is StatType.AttackSpeed or StatType.MovementSpeed or StatType.DamageReduction;

        internal static bool IsValidEnhancementStat(EquipmentEnhancementStat stat)
        {
            if (stat == null || !float.IsFinite(stat.Value) || FixedEquipmentStat.IsAttackRange(stat.StatType)) return false;
            return stat.Mode switch
            {
                EquipmentEnhancementMode.Legacy => !IsEnhancementMultiplier(stat.StatType) || stat.Value >= 0f,
                EquipmentEnhancementMode.Flat => true,
                EquipmentEnhancementMode.Percent => stat.Value >= -100f,
                _ => false
            };
        }

        public float GetStatValue(StatType statType) => GetStatValue(statType, out _);

        internal float GetCombatStatValue(StatType type) => GetCombatStatValue(type, out _);

        internal float GetCombatStatValue(StatType type, out bool usePreciseValue)
        {
            float value = GetStatValue(type, out usePreciseValue);
            foreach (var stat in FixedStats)
            {
                if (stat == null || stat.StatType != type) continue;
                value = IsEnhancementMultiplier(type) ? value * Mathf.Max(0f, stat.Value) : value + stat.Value;
                usePreciseValue = true;
            }
            return value;
        }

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
        [InspectorName("Kỹ năng")]
        [SerializeField] private AbilityType ability;
        [InspectorName("Cấp kỹ năng"), Tooltip("Cấp 1 hiển thị +1, cấp 2 hiển thị +2.")]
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
