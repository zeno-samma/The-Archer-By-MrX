using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MrX.Armory
{
    public enum RuneQuality
    {
        Standard = 0,
        Good = 1,
        Rare = 2,
        Mystic = 3,
        Legendary = 4,
        Mythic = 5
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
        None = 0,
        MaxHealth = 1,
        ExtraFrontArrow = 2,
        AttackSpeed = 3,
        CriticalChance = 4,
        CriticalDamage = 5,
        AttackDamage = 6,
        DebuffDuration = 7,
        GoldGain = 8,
        CombatExperience = 9,
        FlatHPRecovery = 10
    }

    [CreateAssetMenu(fileName = "Rune Data", menuName = "MrX Studio/Armory/Rune Data")]
    public sealed class RuneData : ScriptableObject
    {
        [SerializeField, HideInInspector] private string id;
        [SerializeField] private string runeName;
        [SerializeField] private string shortName;
        [SerializeField] private Sprite icon;
        [Tooltip("Give one copy to the player if they do not own this rune when Armory loads.")]
        [SerializeField] private bool isUnlockedByDefault;
        [SerializeField] private RuneQuality quality;
        [Tooltip("The hero equipment slot this rune can be inserted into.")]
        [SerializeField] private EquipmentSlot targetSlot;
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
