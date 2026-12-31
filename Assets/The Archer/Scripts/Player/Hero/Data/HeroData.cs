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
        [InspectorName("Đạo tặc")] Thief = 3,
        [InspectorName("Hiệp sĩ")] Knight = 4,
        [InspectorName("Hộ pháp")] Guardian = 5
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
        [Tooltip("Kỹ năng thứ hai, dùng nút của Mưa Tên. Để trống thì hero dùng Mưa Tên khi đã học trong cây kỹ năng.")]
        [SerializeField, InspectorName("Kỹ năng thứ hai")] private MrX.Player.HeroSkillData secondSkill;
        [SerializeField, Min(0f), InspectorName("Tầm đánh (0 = tầm mặc định của cung)")] private float attackRange;
        [Tooltip("Tự cấp khi chọn hero mà trong túi chưa có vũ khí nào dùng được.")]
        [SerializeField, InspectorName("Vũ khí khởi đầu")] private MrX.Weapon.WeaponData starterWeapon;
        [Tooltip("Các thẻ không có tác dụng với hero này. Thẻ trong danh sách không xuất hiện khi chọn kỹ năng.")]
        [SerializeField, InspectorName("Thẻ kỹ năng bị loại")] private List<AbilityType> blockedAbilities = new List<AbilityType>();
        [Tooltip("Tên, mô tả và biểu tượng riêng của các thẻ mũi tên khi hero này đánh bằng cầu lửa hoặc lưỡi đao.")]
        [SerializeField, InspectorName("Thẻ kỹ năng bản riêng")] private List<HeroAbilityVariant> abilityVariants = new List<HeroAbilityVariant>();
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
        [Tooltip("Bật để chơi thử trong Unity Editor. Bản build luôn theo cấp mở hero ở trên.")]
        [SerializeField, InspectorName("Mở thử trong Editor")] private bool openInEditor;
        [Tooltip("Khi hero còn khóa, trang Anh hùng chỉ hiện bóng đen và ??? thay cho tên, chỉ số và kỹ năng.")]
        [SerializeField, InspectorName("Che khi còn khóa")] private bool hideWhileLocked;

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
        public MrX.Player.HeroSkillData SecondSkill => secondSkill;
        public float AttackRange => attackRange;
        public MrX.Weapon.WeaponData StarterWeapon => starterWeapon;
        public bool BlocksAbility(AbilityType type) => blockedAbilities != null && blockedAbilities.Contains(type);
        public HeroAbilityVariant GetAbilityVariant(AbilityType type) => abilityVariants?.Find(variant => variant.Type == type);
        public bool UsesMagicAttack => usesMagicAttack;
        public float MaxManaBonus => maxManaBonus;
        public float MaxStaminaBonus => maxStaminaBonus;
        public MenuHeroAnimationSequence MenuAnimationSequence => menuAnimationSequence;
        public RuntimeAnimatorController MenuAnimatorController => menuAnimatorController;
        public HeroProfile Profile => profile;

        public bool IsDefaultHero => isDefaultHero;
        public bool IsUnlockedByDefault => isUnlockedByDefault;
        public int UnlockAccountLevel => unlockAccountLevel;
        public bool HideWhileLocked => hideWhileLocked;
        public bool IsOpenForTesting => Application.isEditor && openInEditor;
        public bool IsLockedForAccount(int level) =>
            !isDefaultHero && !IsOpenForTesting && (unlockAccountLevel < 0 || level < unlockAccountLevel);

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
