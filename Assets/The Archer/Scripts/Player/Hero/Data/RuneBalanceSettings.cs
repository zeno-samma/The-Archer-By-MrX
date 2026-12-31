using System;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Rune Balance Settings", menuName = "MrX Studio/Armory/Rune Balance Settings")]
    public sealed class RuneBalanceSettings : ScriptableObject
    {
        [Flags]
        internal enum Slots
        {
            [InspectorName("Weapon · Vũ khí")] Weapon = 1 << (int)EquipmentSlot.Weapon,
            [InspectorName("Armor · Áo giáp")] Armor = 1 << (int)EquipmentSlot.Armor,
            [InspectorName("Helmet · Mũ")] Helmet = 1 << (int)EquipmentSlot.Helmet,
            [InspectorName("Ring · Nhẫn")] Ring = 1 << (int)EquipmentSlot.Ring,
            [InspectorName("Necklace · Dây chuyền")] Necklace = 1 << (int)EquipmentSlot.Necklace,
            [InspectorName("Boots · Giày")] Boots = 1 << (int)EquipmentSlot.Boots,
            [InspectorName("Talisman · Phù")] Talisman = 1 << (int)EquipmentSlot.Talisman,
            [InspectorName("Bracers · Giáp tay")] Bracers = 1 << (int)EquipmentSlot.Bracers,
            [InspectorName("Charm · Bội")] Charm = 1 << (int)EquipmentSlot.Charm,
            [InspectorName("Belt · Thắt lưng")] Belt = 1 << (int)EquipmentSlot.Belt
        }

        [Serializable]
        internal sealed class Rule
        {
            [InspectorName("Cho phép")]
            public bool enabled = true;
            [InspectorName("Trọng số rơi"), Tooltip("Tỉ lệ = trọng số này chia tổng trọng số các hiệu ứng đang cho phép.")]
            [Range(0, 10000)] public int weight;
            [InspectorName("Vị trí khảm được")]
            public Slots slots;
            [InspectorName("Tối đa mỗi vị trí (viên)")]
            [Range(1, 5)] public int perSlot = 1;
            [InspectorName("Tối đa toàn nhân vật (viên)")]
            [Range(1, 50)] public int maxCopies = 6;
            [InspectorName("Trần chỉ số (%)")]
            [Min(0)] public float limit;
            [InspectorName("Chỉ số phẩm Thường (%)")]
            [Min(0)] public float standard;
            [InspectorName("Chỉ số phẩm Tốt (%)")]
            [Min(0)] public float good;
            [InspectorName("Chỉ số phẩm Hiếm (%)")]
            [Min(0)] public float rare;
            [InspectorName("Chỉ số phẩm Thần bí (%)")]
            [Min(0)] public float mystic;
            [InspectorName("Chỉ số phẩm Huyền thoại (%)")]
            [Min(0)] public float legendary;
            [InspectorName("Chỉ số phẩm Thần thoại (%)")]
            [Min(0)] public float mythic;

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

        [Header("General · Thiết lập chung")]
        [InspectorName("Bật rune")]
        [SerializeField] private bool enableRunes = true;
        [InspectorName("Cấp tài khoản để khảm")]
        [SerializeField, Min(1)] private int requiredAccountLevel = 40;
        [InspectorName("Số lỗ mỗi vị trí")]
        [SerializeField, Range(1, 5)] private int maxSockets = 5;
        [InspectorName("Ải bắt đầu nhận rune từ boss và thắng ải")]
        [SerializeField, Min(1)] private int firstBossRuneStage = 7;
        [InspectorName("Danh sách rune bị cấm")]
        [SerializeField] private RuneAvailabilitySettings availability;

        [Header("Fusion Cost · Số viên cần ghép, gồm cả viên chính")]
        [InspectorName("Số viên ghép: Thường → Tốt"), Tooltip("Tính cả viên chính.")]
        [SerializeField, Min(2)] private int toGood = 3;
        [InspectorName("Số viên ghép: Tốt → Hiếm"), Tooltip("Tính cả viên chính.")]
        [SerializeField, Min(2)] private int toRare = 3;
        [InspectorName("Số viên ghép: Hiếm → Thần bí"), Tooltip("Tính cả viên chính.")]
        [SerializeField, Min(2)] private int toMystic = 4;
        [InspectorName("Số viên ghép: Thần bí → Huyền thoại"), Tooltip("Tính cả viên chính.")]
        [SerializeField, Min(2)] private int toLegendary = 4;
        [InspectorName("Số viên ghép: Huyền thoại → Thần thoại"), Tooltip("Tính cả viên chính.")]
        [SerializeField, Min(2)] private int toMythic = 5;

        [Header("Rune Stats · Chỉ số và trọng số từng hiệu ứng")]
        [InspectorName("Sát thương")]
        [SerializeField] private Rule attackDamage;
        [InspectorName("Tốc đánh")]
        [SerializeField] private Rule attackSpeed;
        [InspectorName("Tỉ lệ chí mạng (điểm %)")]
        [SerializeField] private Rule criticalChance;
        [InspectorName("Hệ số sát thương chí mạng")]
        [SerializeField] private Rule criticalDamage;
        [InspectorName("Sinh lực tối đa")]
        [SerializeField] private Rule maxHealth;
        [InspectorName("Hồi % máu tối đa mỗi đợt")]
        [SerializeField] private Rule flatHPRecovery;
        [InspectorName("Thời gian hiệu ứng xấu")]
        [SerializeField] private Rule debuffDuration;
        [InspectorName("Vàng từ đợt quái")]
        [SerializeField] private Rule goldGain;
        [InspectorName("Kinh nghiệm chiến đấu")]
        [SerializeField] private Rule combatExperience;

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
