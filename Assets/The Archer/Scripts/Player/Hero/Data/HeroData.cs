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
        [InspectorName("Unassigned · Chưa gán")] Unassigned = 0,
        [InspectorName("Ranger · Cung thủ")] Ranger = 1,
        [InspectorName("Mage · Pháp sư")] Mage = 2,
        [InspectorName("Thief · Đạo tặc")] Thief = 3,
        [InspectorName("Knight · Hiệp sĩ")] Knight = 4,
        [InspectorName("Guardian · Hộ pháp")] Guardian = 5
    }

    [CreateAssetMenu(fileName = "Hero Data 001", menuName = "MrX Studio/Armory/Hero Data")]
    public class HeroData: ScriptableObject
    {
        public const int MaxLevel = 60;

        [SerializeField, HideInInspector] protected int dataVersion;
        public int DataVersion => dataVersion;

        [SerializeField, HideInInspector] protected string guid;

        [Tooltip("Tên gốc trong dữ liệu. Tên tiếng Việt trong game lấy từ bảng dịch theo tên này, nên đổi tên thì phải thêm bản dịch mới.")]
        [SerializeField, InspectorName("Tên hero")] protected string heroName;
        [Tooltip("Quyết định hero mặc được trang bị và vũ khí nào, cùng chỉ số nền riêng của lớp theo cấp tài khoản.")]
        [SerializeField, InspectorName("Lớp hero")] private HeroClass heroClass;
        [Tooltip("Tranh hero ở trang Anh hùng, bảng nâng cấp và kho đồ.")]
        [SerializeField, InspectorName("Tranh hero")] protected Sprite icon;
        [Tooltip("Loại thẻ dùng để nâng cấp hero này.")]
        [SerializeField, InspectorName("Thẻ nâng cấp")] protected HeroShardDefinition shard;
        [Tooltip("Mô hình 3D của hero, dùng trong trận và ở sảnh.")]
        [SerializeField, InspectorName("Mô hình nhân vật")] protected GameObject prefab;
        [FormerlySerializedAs("automaticSkill")]
        [Tooltip("Kỹ năng riêng của hero, dùng nút của Cuồng Nộ trong trận.")]
        [SerializeField, InspectorName("Kỹ năng thứ nhất")] private MrX.Player.HeroSkillData activeSkill;
        [Tooltip("Kỹ năng thứ hai, dùng nút của Mưa Tên. Chỉ dùng được sau khi bảng Nâng cấp kỹ năng mở. Để trống thì hero dùng Mưa Tên khi đã học trong cây kỹ năng.")]
        [SerializeField, InspectorName("Kỹ năng thứ hai")] private MrX.Player.HeroSkillData secondSkill;
        [Tooltip("Khoảng cách bắt đầu đánh quái, tính bằng mét. Để 0 thì dùng tầm mặc định của cung.")]
        [SerializeField, Min(0f), InspectorName("Tầm đánh")] private float attackRange;
        [Tooltip("Tự cấp khi chọn hero mà trong túi chưa có vũ khí nào dùng được.")]
        [SerializeField, InspectorName("Vũ khí khởi đầu")] private MrX.Weapon.WeaponData starterWeapon;
        [Tooltip("Các thẻ không có tác dụng với hero này. Thẻ trong danh sách không xuất hiện khi chọn kỹ năng.")]
        [SerializeField, InspectorName("Thẻ kỹ năng bị loại")] private List<AbilityType> blockedAbilities = new List<AbilityType>();
        [Tooltip("Tên, mô tả và biểu tượng riêng của các thẻ mũi tên khi hero này đánh bằng cầu lửa hoặc lưỡi đao.")]
        [SerializeField, InspectorName("Thẻ kỹ năng bản riêng")] private List<HeroAbilityVariant> abilityVariants = new List<HeroAbilityVariant>();
        [Tooltip("Bật: sát thương là phép (nội công), tính theo Tấn công nội và kháng phép của quái. Tắt: sát thương vật lý (ngoại công).")]
        [SerializeField, InspectorName("Đánh bằng nội công")] private bool usesMagicAttack;
        [Tooltip("Số nội lực cộng thẳng vào mức tối đa của nhân vật khi dùng hero này.")]
        [SerializeField, Min(0f), InspectorName("Cộng nội lực tối đa")] private float maxManaBonus;
        [Tooltip("Số thể lực cộng thẳng vào mức tối đa của nhân vật khi dùng hero này.")]
        [SerializeField, Min(0f), InspectorName("Cộng thể lực tối đa")] private float maxStaminaBonus;
        [Tooltip("Chuỗi hoạt ảnh của hero ở sảnh Phiêu lưu và trang Trang bị. Không ảnh hưởng trong trận.")]
        [SerializeField, InspectorName("Hoạt ảnh ngoài sảnh")] private MenuHeroAnimationSequence menuAnimationSequence;
        [Tooltip("Chỉ dùng khi ô Hoạt ảnh ngoài sảnh trống. Có thể để trống.")]
        [SerializeField, InspectorName("Hoạt ảnh sảnh dự phòng")] private RuntimeAnimatorController menuAnimatorController;

        [Space]
        [Tooltip("Độ khó, số vạch, ưu điểm và nhược điểm hiển thị ở trang Anh hùng. Chỉ để hiển thị, không đổi sức mạnh.")]
        [SerializeField, InspectorName("Giới thiệu ở trang Anh hùng")] private HeroProfile profile = new HeroProfile();

        [Space]
        [Tooltip("Luôn mở và bỏ qua mọi ô khóa bên dưới. Game quay về hero này khi hero đang dùng bị khóa. Chỉ bật cho một hero, hiện là Cung thủ.")]
        [SerializeField, InspectorName("Hero mặc định")] protected bool isDefaultHero;
        [Tooltip("Tặng hero ngay từ đầu. Không có tác dụng khi Cấp tài khoản mở hero là -1.")]
        [SerializeField, InspectorName("Có sẵn từ đầu")] protected bool isUnlockedByDefault;
        [SerializeField, Min(-1), InspectorName("Cấp tài khoản mở hero")]
        [Tooltip("-1: không mở theo cấp tài khoản, chỉ mở được bằng thẻ ở ô bên dưới. 0: theo hai ô ở trên. Từ 1 trở lên: tự mở khi tài khoản đạt cấp đó.")]
        private int unlockAccountLevel;
        [Tooltip("Số thẻ của chính hero này cần gom để bấm Mở khóa ở trang Anh hùng. Mở xong thì trừ số thẻ này, thẻ dư giữ lại để nâng cấp. 0: không mở được bằng thẻ, và hero từng mở bằng thẻ cũng khóa lại.")]
        [SerializeField, Min(0), InspectorName("Số thẻ để mở khóa")] private int unlockCards;
        [Tooltip("Chỉ mở hero khi bấm Play trong Unity để thử. Bản phát hành bỏ qua ô này và theo hai ô mở khóa ở trên.")]
        [SerializeField, InspectorName("Mở thử trong Unity")] private bool openInEditor;
        [Tooltip("Khi hero còn khóa, trang Anh hùng hiện bóng đen và ??? thay cho tên, chỉ số và kỹ năng. Chỉ là hình thức, không khóa hay mở hero.")]
        [SerializeField, InspectorName("Che khi còn khóa")] private bool hideWhileLocked;

        [Space]
        [Tooltip("Chỉ số tự nhập cho các cấp đầu. Từ cấp kế tiếp trở đi, mỗi cấp cộng thêm 1% Máu và Sức công của cấp cuối cùng trong danh sách.")]
        [SerializeField, InspectorName("Chỉ số từng cấp")] protected List<HeroLevel> heroLevels;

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
        public int UnlockCards => Mathf.Max(0, unlockCards);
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
        [Tooltip("Ở cấp 1 là giá mua hero khi hero chưa mở sẵn. Từ cấp 2 là số tiền trả thêm cùng thẻ hero để lên cấp này.")]
        [SerializeField, InspectorName("Giá")] protected Price price;

        [Space]
        [FormerlySerializedAs("itemRarity")]
        [Tooltip("Phẩm hiển thị của hero ở cấp này. Không đổi sức mạnh.")]
        [SerializeField, InspectorName("Phẩm")] protected ItemRarityType heroRarity;
        [Tooltip("Chỉ số gốc của hero ở cấp này, chưa tính trang bị và nâng cấp.")]
        [SerializeField, InspectorName("Chỉ số")] protected List<StatData> stats;
        [Tooltip("Thẻ kỹ năng hero có sẵn khi vào trận. Chỉ tính cấp hiện tại, không cộng dồn các cấp trước.")]
        [SerializeField, InspectorName("Thẻ kỹ năng có sẵn")] protected List<AbilityType> attachedAbilities;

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
