using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MrX.Armory
{
    public enum RuneQuality
    {
        [InspectorName("Standard · Thường")] Standard = 0,
        [InspectorName("Good · Tốt")] Good = 1,
        [InspectorName("Rare · Hiếm")] Rare = 2,
        [InspectorName("Mystic · Thần bí")] Mystic = 3,
        [InspectorName("Legendary · Huyền thoại")] Legendary = 4,
        [InspectorName("Mythic · Thần thoại")] Mythic = 5
    }

    public static class RuneQualityExtensions
    {
        public static string DisplayName(this RuneQuality quality) => quality switch
        {
            RuneQuality.Good => "Good Rune",
            RuneQuality.Rare => "Rare Rune",
            RuneQuality.Mystic => "Mystic Rune",
            RuneQuality.Legendary => "Legendary Rune",
            RuneQuality.Mythic => "Mythic Rune",
            _ => "Standard Rune"
        };
    }

    public enum RuneBonusType
    {
        [InspectorName("None · Không có")] None = 0,
        [InspectorName("MaxHealth · Sinh lực tối đa")] MaxHealth = 1,
        [InspectorName("ExtraFrontArrow · Thêm mũi tên trước (dữ liệu cũ)")] ExtraFrontArrow = 2,
        [InspectorName("AttackSpeed · Tốc đánh")] AttackSpeed = 3,
        [InspectorName("CriticalChance · Tỉ lệ chí mạng")] CriticalChance = 4,
        [InspectorName("CriticalDamage · Sát thương chí mạng")] CriticalDamage = 5,
        [InspectorName("AttackDamage · Sát thương")] AttackDamage = 6,
        [InspectorName("DebuffDuration · Thời gian hiệu ứng xấu")] DebuffDuration = 7,
        [InspectorName("GoldGain · Vàng từ đợt quái")] GoldGain = 8,
        [InspectorName("CombatExperience · Kinh nghiệm chiến đấu")] CombatExperience = 9,
        [InspectorName("FlatHPRecovery · Hồi % máu tối đa mỗi đợt")] FlatHPRecovery = 10
    }

    [CreateAssetMenu(fileName = "Rune Data", menuName = "MrX Studio/Armory/Rune Data")]
    public sealed class RuneData : ScriptableObject
    {
        [SerializeField, HideInInspector] private string id;
        [InspectorName("Tên rune")]
        [SerializeField] private string runeName;
        [InspectorName("Tên ngắn")]
        [SerializeField] private string shortName;
        [InspectorName("Biểu tượng")]
        [SerializeField] private Sprite icon;
        [InspectorName("Tặng sẵn một viên"), Tooltip("Tặng một viên nếu người chơi chưa có rune này khi mở kho đồ.")]
        [SerializeField] private bool isUnlockedByDefault;
        [InspectorName("Phẩm chất")]
        [SerializeField] private RuneQuality quality;
        [InspectorName("Vị trí khảm được")]
        [Tooltip("The hero equipment slot this rune can be inserted into.")]
        [SerializeField] private EquipmentSlot targetSlot;
        [InspectorName("Hiệu ứng")]
        [SerializeField] private RuneBonusType bonusType;

        public string Id => id;
        public string Name => string.IsNullOrEmpty(runeName) ? name : runeName;
        public string ShortName => string.IsNullOrEmpty(shortName) ? Name : shortName;
        public Sprite Icon => icon;
        public bool IsUnlockedByDefault => isUnlockedByDefault;
        public RuneQuality Quality => quality;
        public EquipmentSlot TargetSlot => targetSlot;
        public RuneBonusType BonusType => bonusType;
        public float BonusAmount => RuneBalanceSettings.Amount(this);

        internal RuneData CreateFusionVariant(string variantId, RuneQuality tier)
        {
            var variant = Instantiate(this);
            variant.name = $"{name} ({tier})";
            variant.id = variantId;
            variant.quality = tier;
            variant.isUnlockedByDefault = false;
            return variant;
        }

        public string BonusDescription
        {
            get
            {
                string amount = BonusAmount.ToString("0.##");
                return bonusType switch
                {
                    RuneBonusType.MaxHealth => $"Maximum HP +{amount}%",
                    RuneBonusType.AttackSpeed => $"Attack speed +{amount}%",
                    RuneBonusType.CriticalChance => $"Critical chance +{amount} pp",
                    RuneBonusType.CriticalDamage => $"Critical damage +{amount}%",
                    RuneBonusType.AttackDamage => $"Attack damage +{amount}%",
                    RuneBonusType.DebuffDuration => $"Debuffs on enemies last {amount}% longer",
                    RuneBonusType.GoldGain => $"Wave gold +{amount}%",
                    RuneBonusType.CombatExperience => $"Combat XP +{amount}%",
                    RuneBonusType.FlatHPRecovery => $"Restore {amount}% of max HP per wave",
                    _ => string.Empty
                };
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            string assetPath = AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(assetPath)) return;

            string assetId = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(assetId) || id == assetId) return;

            id = assetId;
            EditorUtility.SetDirty(this);
        }
#endif
    }
}
