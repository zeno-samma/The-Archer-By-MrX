using System;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Rune Balance Settings", menuName = "MrX Studio/Armory/Rune Balance Settings")]
    public sealed class RuneBalanceSettings : ScriptableObject
    {
        [Flags]
        private enum Slots
        {
            Weapon = 1 << (int)EquipmentSlot.Weapon,
            Armor = 1 << (int)EquipmentSlot.Armor,
            Helmet = 1 << (int)EquipmentSlot.Helmet,
            Ring = 1 << (int)EquipmentSlot.Ring,
            Necklace = 1 << (int)EquipmentSlot.Necklace,
            Boots = 1 << (int)EquipmentSlot.Boots,
            Talisman = 1 << (int)EquipmentSlot.Talisman,
            Bracers = 1 << (int)EquipmentSlot.Bracers,
            Charm = 1 << (int)EquipmentSlot.Charm,
            Belt = 1 << (int)EquipmentSlot.Belt
        }

        [Serializable]
        private sealed class Rule
        {
            [InspectorName("Cho phép (enabled)")] public bool enabled = true;
            [InspectorName("Trọng số rơi (weight)"), Range(0, 10000)] public int weight;
            [InspectorName("Vị trí khảm (slots)")] public Slots slots;
            [InspectorName("Tối đa mỗi vị trí (perSlot)"), Range(1, 5)] public int perSlot = 1;
            [InspectorName("Tối đa toàn nhân vật (maxCopies)"), Range(1, 50)] public int maxCopies = 6;
            [InspectorName("Trần chỉ số % (limit)"), Min(0)] public float limit;
            [InspectorName("Thường (Standard)"), Min(0)] public float standard;
            [InspectorName("Tốt (Good)"), Min(0)] public float good;
            [InspectorName("Hiếm (Rare)"), Min(0)] public float rare;
            [InspectorName("Thần bí (Mystic)"), Min(0)] public float mystic;
            [InspectorName("Huyền thoại (Legendary)"), Min(0)] public float legendary;
            [InspectorName("Thần thoại (Mythic)"), Min(0)] public float mythic;

            public float Amount(RuneQuality quality) => quality switch
            {
                RuneQuality.Standard => standard,
                RuneQuality.Good => good,
                RuneQuality.Rare => rare,
                RuneQuality.Mystic => mystic,
                RuneQuality.Legendary => legendary,
                RuneQuality.Mythic => mythic,
                _ => 0f
            };
        }

        [Header("Thiết lập chung (General)")]
        [SerializeField, InspectorName("Bật rune (Enable Runes)")] private bool enableRunes = true;
        [SerializeField, Min(1), InspectorName("Cấp tài khoản để khảm (Required Account Level)")] private int requiredAccountLevel = 40;
        [SerializeField, Range(1, 5), InspectorName("Số lỗ mỗi vị trí (Max Sockets)")] private int maxSockets = 5;
        [SerializeField, Min(1), InspectorName("Màn bắt đầu nhận rune từ boss và thắng ải (First Boss Rune Stage)")] private int firstBossRuneStage = 7;
        [SerializeField, InspectorName("Danh sách cấm (Rune Availability Settings)")] private RuneAvailabilitySettings availability;

        [Header("Số viên cần ghép, gồm cả viên chính (Fusion Cost)")]
        [SerializeField, Min(2), InspectorName("Thường → Tốt (Standard → Good)")] private int toGood = 3;
        [SerializeField, Min(2), InspectorName("Tốt → Hiếm (Good → Rare)")] private int toRare = 3;
        [SerializeField, Min(2), InspectorName("Hiếm → Thần bí (Rare → Mystic)")] private int toMystic = 4;
        [SerializeField, Min(2), InspectorName("Thần bí → Huyền thoại (Mystic → Legendary)")] private int toLegendary = 4;
        [SerializeField, Min(2), InspectorName("Huyền thoại → Thần thoại (Legendary → Mythic)")] private int toMythic = 5;

        [Header("Chỉ số và trọng số từng hiệu ứng (Rune Stats)")]
        [SerializeField, InspectorName("Sát thương (AttackDamage)")] private Rule attackDamage;
        [SerializeField, InspectorName("Tốc đánh (AttackSpeed)")] private Rule attackSpeed;
        [SerializeField, InspectorName("Tỷ lệ chí mạng · điểm % (CriticalChance)")] private Rule criticalChance;
        [SerializeField, InspectorName("Hệ số sát thương chí mạng (CriticalDamage)")] private Rule criticalDamage;
        [SerializeField, InspectorName("Sinh lực tối đa (MaxHealth)")] private Rule maxHealth;
        [SerializeField, InspectorName("Hồi % HP tối đa mỗi đợt (FlatHPRecovery)")] private Rule flatHPRecovery;
        [SerializeField, InspectorName("Thời gian hiệu ứng xấu (DebuffDuration)")] private Rule debuffDuration;
        [SerializeField, InspectorName("Vàng đợt quái (GoldGain)")] private Rule goldGain;
        [SerializeField, InspectorName("Kinh nghiệm chiến đấu (CombatExperience)")] private Rule combatExperience;

        private static RuneBalanceSettings settings;
        private static RuneBalanceSettings Current => settings != null ? settings :
            settings = Resources.Load<RuneBalanceSettings>("Equipment/Rune Balance Settings");

        public static bool Enabled => Current != null && Current.enableRunes;
        public static int RequiredAccountLevel => Mathf.Max(1, Current?.requiredAccountLevel ?? 40);
        public static bool CanSocketAtLevel(int accountLevel) => Enabled && accountLevel >= RequiredAccountLevel;
        public static int FirstBossRuneStage => Mathf.Max(1, Current?.firstBossRuneStage ?? 7);
        public static int MaxSocketsPerSlot => Mathf.Clamp(Current?.maxSockets ?? 5, 1, EquipmentRuneSockets.MaxSockets);
        internal static RuneAvailabilitySettings Availability => Current?.availability;

        public static int FusionCost(RuneQuality quality)
        {
            if (!Enabled) return 0;
            return quality switch
            {
                RuneQuality.Standard => Mathf.Max(2, Current.toGood),
                RuneQuality.Good => Mathf.Max(2, Current.toRare),
                RuneQuality.Rare => Mathf.Max(2, Current.toMystic),
                RuneQuality.Mystic => Mathf.Max(2, Current.toLegendary),
                RuneQuality.Legendary => Mathf.Max(2, Current.toMythic),
                _ => 0
            };
        }

        private static Rule GetRule(RuneBonusType bonus)
        {
            if (!Enabled) return null;
            // ExtraFrontArrow retains its serialized ID only for reading old saves.
            var rule = bonus switch
            {
                RuneBonusType.AttackDamage => Current.attackDamage,
                RuneBonusType.AttackSpeed => Current.attackSpeed,
                RuneBonusType.CriticalChance => Current.criticalChance,
                RuneBonusType.CriticalDamage => Current.criticalDamage,
                RuneBonusType.MaxHealth => Current.maxHealth,
                RuneBonusType.FlatHPRecovery => Current.flatHPRecovery,
                RuneBonusType.DebuffDuration => Current.debuffDuration,
                RuneBonusType.GoldGain => Current.goldGain,
                RuneBonusType.CombatExperience => Current.combatExperience,
                _ => null
            };
            return rule != null && rule.enabled ? rule : null;
        }

        public static int DropWeight(RuneBonusType bonus) => Mathf.Clamp(GetRule(bonus)?.weight ?? 0, 0, 10000);
        public static int MaxCopies(RuneBonusType bonus) => GetRule(bonus)?.maxCopies ?? 0;
        public static int MaxPerSlot(RuneBonusType bonus) => GetRule(bonus)?.perSlot ?? 0;
        public static float Limit(RuneBonusType bonus) => Mathf.Max(0f, GetRule(bonus)?.limit ?? 0f);

        internal static float Amount(RuneData rune)
        {
            var rule = GetRule(rune.BonusType);
            if (rule == null || rule.limit <= 0 || !EquipmentRuneSockets.IsValidSlot(rune.TargetSlot)) return 0f;
            var slot = rune.TargetSlot.ToItemType().ToEquipmentSlot();
            if ((rule.slots & (Slots)(1 << (int)slot)) == 0) return 0f;
            float amount = rule.Amount(rune.Quality);
            return float.IsFinite(amount) && amount > 0 ? amount : 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSettings() => settings = null;

#if UNITY_EDITOR
        private void OnValidate() => RuneInventory.InvalidateFilters();
#endif
    }
}
