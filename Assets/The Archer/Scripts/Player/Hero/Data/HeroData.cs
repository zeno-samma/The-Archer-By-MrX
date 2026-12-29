using MrX.Abilities;
using MrX.Currency;
using MrX.Development;
using MrX.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MrX.Armory
{
    public enum HeroClass
    {
        [InspectorName("Chưa gán")] Unassigned = 0,
        [InspectorName("Cung thủ")] Ranger = 1,
        [InspectorName("Pháp sư")] Mage = 2,
        [InspectorName("Đạo tặc")] Thief = 3
    }

    [CreateAssetMenu(fileName = "Hero Data 001", menuName = "MrX Studio/Armory/Hero Data")]
    public class HeroData: ScriptableObject
    {
        public const int MaxLevel = 60;

        [SerializeField, HideInInspector] protected int dataVersion;
        public int DataVersion => dataVersion;

        [SerializeField, HideInInspector] protected string guid;

        [SerializeField] protected string heroName;
        [SerializeField, InspectorName("Lớp hero")] private HeroClass heroClass;
        [SerializeField] protected Sprite icon;
        [SerializeField] protected HeroShardDefinition shard;
        [SerializeField] protected GameObject prefab;
        [FormerlySerializedAs("automaticSkill")]
        [Tooltip("The hero's unique skill, cast through the combat HUD.")]
        [SerializeField] private MrX.Player.HeroSkillData activeSkill;
        [SerializeField, InspectorName("Dùng Pháp công")] private bool usesMagicAttack;
        [SerializeField, Min(0f), InspectorName("Cộng nội lực tối đa")] private float maxManaBonus;
        [SerializeField, Min(0f), InspectorName("Cộng thể lực tối đa")] private float maxStaminaBonus;
        [Tooltip("Ordered animation clips and timings for the Journey and Armory previews.")]
        [SerializeField] private MenuHeroAnimationSequence menuAnimationSequence;
        [Tooltip("Optional fallback controller if the menu animation sequence has no playable clips.")]
        [SerializeField] private RuntimeAnimatorController menuAnimatorController;

        [Space]
        [Tooltip("Độ khó, số vạch, ưu điểm và nhược điểm hiển thị ở trang Anh hùng. Không ảnh hưởng chỉ số chiến đấu.")]
        [SerializeField, InspectorName("Giới thiệu ở trang Anh hùng")] private HeroProfile profile = new HeroProfile();

        [Space]
        [SerializeField] protected bool isDefaultHero;
        [SerializeField] protected bool isUnlockedByDefault;
        [SerializeField, Min(-1), InspectorName("Cấp tài khoản mở hero (unlockAccountLevel)")]
        [Tooltip("-1 tạm khóa, 0 dùng quy tắc mở mặc định, từ 1 trở lên tự mở khi tài khoản đạt cấp này. Hero mặc định luôn khả dụng.")]
        private int unlockAccountLevel;

        [Space]
        [Tooltip("Authored levels override the automatic progression. Each later level adds 1% of the last authored level's base HP and damage.")]
        [SerializeField] protected List<HeroLevel> heroLevels;

        public string Id => guid;

        public Sprite Icon => icon;
        public HeroShardDefinition Shard => shard;
        public string Name => heroName;
        public HeroClass Class => heroClass;
        public GameObject Prefab => prefab;
        public MrX.Player.HeroSkillData ActiveSkill => activeSkill;
        public bool UsesMagicAttack => usesMagicAttack;
        public float MaxManaBonus => maxManaBonus;
        public float MaxStaminaBonus => maxStaminaBonus;
        public MenuHeroAnimationSequence MenuAnimationSequence => menuAnimationSequence;
        public RuntimeAnimatorController MenuAnimatorController => menuAnimatorController;
        public HeroProfile Profile => profile;

        public bool IsDefaultHero => isDefaultHero;
        public bool IsUnlockedByDefault => isUnlockedByDefault;
        public int UnlockAccountLevel => unlockAccountLevel;
        public bool IsLockedForAccount(int level) =>
            !isDefaultHero && (unlockAccountLevel < 0 || level < unlockAccountLevel);

        public int AuthoredLevelCount => Mathf.Min(heroLevels?.Count ?? 0, MaxLevel);
        public int HeroLevelCount => AuthoredLevelCount > 0 ? MaxLevel : 0;
        public List<HeroLevel> HeroLevels => heroLevels;

        public virtual HeroLevel GetHeroLevel(int levelId)
        {
            if (levelId < 0 || levelId >= HeroLevelCount)
                throw new ArgumentOutOfRangeException(nameof(levelId));

            int authoredLevels = AuthoredLevelCount;
            if (levelId < authoredLevels) return heroLevels[levelId];

            return heroLevels[authoredLevels - 1].Extend(levelId - authoredLevels + 1);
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

    [System.Serializable]
    public class HeroLevel
    {
        private const float ExtraLevelBaseStatIncrease = 0.01f;
        private static readonly Price ExtraLevelPrice = new Price("gold", 0);

        [Obsolete("Migrating to Price")]
        [SerializeField, HideInInspector] protected int cost;
        [SerializeField] protected Price price;

        [Space]
        [FormerlySerializedAs("itemRarity")]
        [SerializeField] protected ItemRarityType heroRarity;
        [SerializeField] protected List<StatData> stats;
        [SerializeField] protected List<AbilityType> attachedAbilities;

        [Obsolete("Migrating to Price")]
        public int Cost => cost;
        public Price Price => price;

        public ItemRarityType HeroRarity => heroRarity;
        public List<StatData> Stats => stats;
        public List<AbilityType> AttachedAbilities => attachedAbilities;

        internal HeroLevel Extend(int additionalLevels)
        {
            float multiplier = 1f + additionalLevels * ExtraLevelBaseStatIncrease;
            var extendedStats = new List<StatData>(stats?.Count ?? 0);
            if (stats != null)
            {
                foreach (var stat in stats)
                {
                    if (stat == null) continue;
                    extendedStats.Add(stat.StatType is StatType.HP or StatType.Damage
                        ? stat.WithValue(stat.Value * multiplier)
                        : stat);
                }
            }

            return new HeroLevel
            {
                price = ExtraLevelPrice,
                heroRarity = heroRarity,
                stats = extendedStats,
                attachedAbilities = attachedAbilities
            };
        }

        public float GetStatValue(StatType statType)
        {
            foreach (var stat in stats)
            {
                if (stat.StatType == statType)
                {
                    return stat.Value;
                }
            }
            return GetDefaultStatValue(statType);
        }

        public bool HasStat(StatType statType)
        {
            foreach (var stat in stats)
            {
                if (stat.StatType == statType)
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
                case StatType.AttackSpeed: return 0f;
                case StatType.MovementSpeed: return 0f; // Default speed value
                case StatType.CriticalChance: return 0f;
                case StatType.DamageReduction: return 0f;
                case StatType.HPRecovery: return 0f;
                default: return 0;

            }
        }
    }
}
