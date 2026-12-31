using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Audio;
using MrX.Currency;
using UnityEngine;

namespace MrX.Skills
{
    public enum SkillBranch { [InspectorName("Dash · Lướt")] Dash = 0, [InspectorName("ArrowRain · Nhánh giữa (Mưa Tên hoặc kỹ năng hero)")] ArrowRain = 1, [InspectorName("Passive · Bị động")] Passive = 2 }

    // Saved in the database asset. Keep the numbers when adding effects.
    public enum SkillNodeEffect
    {
        [InspectorName("DashCooldown · Lướt: giảm hồi chiêu (giây)")] DashCooldown = 0,
        [InspectorName("DashDistance · Lướt: thêm cự ly (m)")] DashDistance = 1,
        [InspectorName("DashStaminaCost · Lướt: giảm thể lực tốn")] DashStaminaCost = 2,
        [InspectorName("DashImmunity · Lướt: miễn sát thương (giây)")] DashImmunity = 3,
        [InspectorName("DashFirstShot · Lướt: phát bắn đầu mạnh hơn (tỉ lệ)")] DashFirstShot = 4,
        [InspectorName("ArrowRainUnlock · Mưa Tên: mở kỹ năng")] ArrowRainUnlock = 10,
        [InspectorName("ArrowRainDamage · Mưa Tên: thêm sát thương cả trận (lần Sức công)")] ArrowRainDamage = 11,
        [InspectorName("ArrowRainRadius · Mưa Tên: thêm bán kính (m)")] ArrowRainRadius = 12,
        [InspectorName("ArrowRainCooldown · Mưa Tên: giảm hồi chiêu (giây)")] ArrowRainCooldown = 13,
        [InspectorName("ArrowRainPin · Mưa Tên: ghim chân quái thường (giây)")] ArrowRainPin = 14,
        [InspectorName("MaxStamina · Bị động: thêm thể lực tối đa")] MaxStamina = 20,
        [InspectorName("StaminaRecovery · Bị động: hồi thể lực nhanh hơn (tỉ lệ)")] StaminaRecovery = 21,
        [InspectorName("ManaRecovery · Bị động: hồi nội lực nhanh hơn (tỉ lệ)")] ManaRecovery = 22,
        [InspectorName("SkillCooldown · Bị động: kỹ năng hồi nhanh hơn (tỉ lệ)")] SkillCooldown = 23,
        [InspectorName("SkillDamage · Bị động: thêm sát thương kỹ năng (tỉ lệ)")] SkillDamage = 24,
        [InspectorName("ArrowRainGuard · Bị động: giảm sát thương nhận sau Mưa Tên (tỉ lệ)")] ArrowRainGuard = 25,
        [InspectorName("KitTargets · Kỹ năng hero: thêm mục tiêu")] KitTargets = 30,
        [InspectorName("KitRadius · Kỹ năng hero: thêm bán kính (m)")] KitRadius = 31,
        [InspectorName("KitDamage · Kỹ năng hero: thêm sát thương (tỉ lệ)")] KitDamage = 32,
        [InspectorName("KitCooldown · Kỹ năng hero: giảm hồi chiêu (giây)")] KitCooldown = 33,
        [InspectorName("KitStun · Kỹ năng hero: thêm choáng quái thường (giây)")] KitStun = 34,
        [InspectorName("KitDuration · Kỹ năng hero: kéo dài thêm (giây)")] KitDuration = 35,
        [InspectorName("KitHeal · Kỹ năng hero: hồi thêm máu (tỉ lệ máu tối đa)")] KitHeal = 36,
        [InspectorName("KitAttackBonus · Kỹ năng hero: tăng công thêm (tỉ lệ)")] KitAttackBonus = 37
    }

    /// <summary>Which of the hero's own two skills a Kit effect changes.</summary>
    public enum HeroSkillSlot
    {
        [InspectorName("Both · Cả hai kỹ năng")] Both = 0,
        [InspectorName("First · Kỹ năng thứ nhất")] First = 1,
        [InspectorName("Second · Kỹ năng thứ hai")] Second = 2
    }

    [Serializable]
    public sealed class SkillTreeNode
    {
        [InspectorName("Mã ô")]
        [SerializeField, Tooltip("Dùng trong dữ liệu lưu. Không đổi sau khi phát hành.")] private string id;
        [InspectorName("Nhánh")]
        [SerializeField] private SkillBranch branch;
        [InspectorName("Tác dụng")]
        [SerializeField] private SkillNodeEffect effect;
        [SerializeField, InspectorName("Áp dụng cho"), Tooltip("Chỉ dùng cho các tác dụng Kỹ năng hero.")] private HeroSkillSlot skill;
        [SerializeField, InspectorName("Thay ô chung có mã"), Tooltip("Chỉ dùng ở nhánh riêng của hero. Ô này nằm đúng chỗ của ô chung đó trên trang.")] private string cell;
        [InspectorName("Tên tiếng Việt")]
        [SerializeField] private string vietnameseName;
        [InspectorName("Tên tiếng Anh")]
        [SerializeField] private string englishName;
        [InspectorName("Mô tả tiếng Việt")]
        [SerializeField, TextArea] private string vietnameseDescription;
        [InspectorName("Mô tả tiếng Anh")]
        [SerializeField, TextArea] private string englishDescription;
        [InspectorName("Biểu tượng")]
        [SerializeField] private Sprite icon;
        [InspectorName("Số cấp tối đa")]
        [SerializeField, Min(1)] private int maxRank = 1;
        [InspectorName("Điểm kỹ năng mỗi cấp"), Tooltip("Đổi số này sẽ đổi số điểm đã dùng của hồ sơ cũ.")]
        [SerializeField, Min(1)] private int pointsPerRank = 1;
        [InspectorName("Giá trị cộng mỗi cấp"), Tooltip("Đơn vị ghi ở tên của tác dụng. Loại tỉ lệ thì 0.05 là 5%.")]
        [SerializeField, Min(0f)] private float valuePerRank;
        [InspectorName("Mã ô phải tối đa trước")]
        [SerializeField, Tooltip("Mã của ô phải nâng tối đa trước. Để trống nếu mở sẵn.")] private string prerequisiteId;

        public string Id => id;
        public SkillBranch Branch => branch;
        public SkillNodeEffect Effect => effect;
        public HeroSkillSlot Skill => skill;
        /// <summary>The square on the page that shows this node.</summary>
        public string Cell => string.IsNullOrEmpty(cell) ? id : cell;
        public bool Affects(HeroSkillSlot slot) => skill == HeroSkillSlot.Both || skill == slot;
        public Sprite Icon => icon;
        public int MaxRank => Mathf.Max(1, maxRank);
        public int PointsPerRank => Mathf.Max(1, pointsPerRank);
        public float ValuePerRank => valuePerRank;
        public string PrerequisiteId => prerequisiteId;
        public string GetName(bool vietnamese) => vietnamese ? vietnameseName : englishName;
        public string GetDescription(bool vietnamese) => vietnamese ? vietnameseDescription : englishDescription;
    }

    /// <summary>The part of the tree that belongs to one hero. Every other square is shared.</summary>
    [Serializable]
    public sealed class HeroSkillBranch
    {
        [InspectorName("Hero")]
        [SerializeField] private HeroData hero;
        [SerializeField, InspectorName("Tên nhánh giữa")] private string vietnameseName;
        [SerializeField, InspectorName("Tên nhánh giữa (tiếng Anh)")] private string englishName;
        [SerializeField, InspectorName("Các ô riêng")] private List<SkillTreeNode> nodes = new List<SkillTreeNode>();

        public HeroData Hero => hero;
        public IReadOnlyList<SkillTreeNode> Nodes => nodes;
        public string GetName(bool vietnamese) => vietnamese ? vietnameseName : englishName;

        internal SkillTreeNode FindCell(string cell)
        {
            foreach (var node in nodes)
                if (node.Cell == cell) return node;
            return null;
        }
    }

    [Serializable]
    public sealed class DashSettings
    {
        [InspectorName("Tên tiếng Việt")]
        [SerializeField] private string vietnameseName = "Lướt";
        [InspectorName("Tên tiếng Anh")]
        [SerializeField] private string englishName = "Dash";
        [InspectorName("Biểu tượng")]
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0.5f), InspectorName("Cự ly (m)")] private float distance = 5f;
        [SerializeField, Range(0.05f, 1f), InspectorName("Thời gian lướt (giây)")] private float duration = 0.2f;
        [SerializeField, Min(0.1f), InspectorName("Hồi chiêu (giây)")] private float cooldown = 5f;
        [SerializeField, Min(0f), InspectorName("Thể lực mỗi lần")] private float staminaCost = 150f;
        [SerializeField, Min(0.1f), InspectorName("Giữ thưởng phát bắn đầu (giây)")] private float firstShotWindow = 2f;
        [InspectorName("Hiệu ứng khi lướt")]
        [SerializeField] private GameObject particlePrefab;
        [InspectorName("Âm thanh")]
        [SerializeField] private AudioData sound;

        public Sprite Icon => icon;
        public float Distance => distance;
        public float Duration => duration;
        public float Cooldown => cooldown;
        public float StaminaCost => staminaCost;
        public float FirstShotWindow => firstShotWindow;
        public GameObject ParticlePrefab => particlePrefab;
        public AudioData Sound => sound;
        public string GetName(bool vietnamese) => vietnamese ? vietnameseName : englishName;
    }

    [Serializable]
    public sealed class ArrowRainSettings
    {
        [InspectorName("Tên tiếng Việt")]
        [SerializeField] private string vietnameseName = "Mưa Tên";
        [InspectorName("Tên tiếng Anh")]
        [SerializeField] private string englishName = "Arrow Rain";
        [InspectorName("Biểu tượng")]
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0f), InspectorName("Sát thương cả trận (lần Sức công)")] private float damageMultiplier = 1f;
        [SerializeField, Min(0.5f), InspectorName("Bán kính (m)")] private float radius = 2.5f;
        [SerializeField, Min(0f), InspectorName("Lệch về phía người chơi (m)"), Tooltip("Để quái đang lao tới đi hết vùng tên.")] private float leadDistance = 1f;
        [SerializeField, Range(1, 20), InspectorName("Số đợt tên"), Tooltip("Khi đổi số đợt hoặc nhịp, sửa cả các lần Burst trong prefab vùng tên.")] private int waves = 5;
        [SerializeField, Min(0f), InspectorName("Đợt đầu rơi sau (giây)")] private float firstWaveDelay = 0.35f;
        [SerializeField, Min(0.05f), InspectorName("Cách nhau (giây)")] private float waveInterval = 0.4f;
        [SerializeField, Range(0f, 0.9f), InspectorName("Làm chậm quái thường (tỉ lệ)")] private float slow = 0.3f;
        [SerializeField, Min(0.1f), InspectorName("Hồi chiêu (giây)")] private float cooldown = 21f;
        [SerializeField, Min(0f), InspectorName("Nội lực mỗi lần")] private float manaCost = 150f;
        [SerializeField, Min(0f), InspectorName("Nội lực thêm mỗi cấp"), Tooltip("Cộng vào mức tốn cho mỗi cấp trong cây kỹ năng có tác dụng lên kỹ năng này.")] private float manaCostPerRank = 4f;
        [SerializeField, Min(0f), InspectorName("Hộ thân kéo dài (giây)")] private float guardDuration = 2f;
        [SerializeField, InspectorName("Prefab vùng tên")] private Player.ArrowRainZone zonePrefab;
        [InspectorName("Âm thanh")]
        [SerializeField] private AudioData sound;

        public Sprite Icon => icon;
        public float DamageMultiplier => damageMultiplier;
        public float Radius => radius;
        public float LeadDistance => leadDistance;
        public int Waves => Mathf.Max(1, waves);
        public float FirstWaveDelay => firstWaveDelay;
        public float WaveInterval => waveInterval;
        public float Slow => slow;
        public float Cooldown => cooldown;
        public float ManaCost => manaCost;
        public float ManaCostPerRank => manaCostPerRank;
        public float GuardDuration => guardDuration;
        public Player.ArrowRainZone ZonePrefab => zonePrefab;
        public AudioData Sound => sound;
        public string GetName(bool vietnamese) => vietnamese ? vietnameseName : englishName;
    }

    [CreateAssetMenu(fileName = "Skill Tree Database", menuName = "MrX Studio/Upgrades/Skill Tree Database")]
    public sealed class SkillTreeDatabase : ScriptableObject
    {
        public const string ResourcePath = "Skill Tree Database";

        [SerializeField, Min(1), InspectorName("Cấp tài khoản để mở")] private int requiredAccountLevel = 50;
        [InspectorName("Giá mỗi lần đặt lại điểm"), Tooltip("Đặt 0 là miễn phí.")]
        [SerializeField] private Price resetPrice = new Price("gold", 10000);
        [InspectorName("Kỹ năng Lướt")]
        [SerializeField] private DashSettings dash = new DashSettings();
        [InspectorName("Kỹ năng Mưa Tên")]
        [SerializeField] private ArrowRainSettings arrowRain = new ArrowRainSettings();
        [SerializeField, InspectorName("Cây chung (nhánh giữa của Ranger)")] private List<SkillTreeNode> nodes = new List<SkillTreeNode>();
        [SerializeField, InspectorName("Nhánh riêng của từng hero"), Tooltip("Hero có tên ở đây dùng nhánh này thay cho nhánh Mưa Tên. Hero không có tên dùng cây chung.")]
        private List<HeroSkillBranch> heroBranches = new List<HeroSkillBranch>();

        [NonSerialized] private Dictionary<HeroSkillBranch, List<SkillTreeNode>> trees;

        public int RequiredAccountLevel => requiredAccountLevel;
        public Price ResetPrice => resetPrice;
        public DashSettings Dash => dash;
        public ArrowRainSettings ArrowRain => arrowRain;
        public IReadOnlyList<HeroSkillBranch> HeroBranches => heroBranches;

        public HeroSkillBranch FindBranch(HeroData hero)
        {
            if (hero == null) return null;
            foreach (var branch in heroBranches)
                if (branch.Hero == hero) return branch;
            return null;
        }

        /// <summary>The whole tree of one hero, in page order: shared squares with the hero's own ones in their places.</summary>
        public IReadOnlyList<SkillTreeNode> GetNodes(HeroData hero)
        {
            var own = FindBranch(hero);
            if (own == null) return nodes;
            trees ??= new Dictionary<HeroSkillBranch, List<SkillTreeNode>>();
            if (trees.TryGetValue(own, out var tree)) return tree;

            tree = new List<SkillTreeNode>(nodes.Count);
            foreach (var node in nodes)
            {
                var replacement = own.FindCell(node.Id);
                if (replacement != null) tree.Add(replacement);
                // Arrow Rain belongs to the bow, so another hero never falls back to it.
                else if (node.Branch != SkillBranch.ArrowRain) tree.Add(node);
            }
            trees[own] = tree;
            return tree;
        }

        private void OnEnable() => trees = null;
        private void OnValidate() => trees = null;
    }
}
