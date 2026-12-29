using System;
using System.Collections.Generic;
using MrX.Audio;
using UnityEngine;

namespace MrX.Skills
{
    public enum SkillBranch { Dash = 0, ArrowRain = 1, Passive = 2 }

    // Saved in the database asset. Keep the numbers when adding effects.
    public enum SkillNodeEffect
    {
        [InspectorName("Lướt: giảm hồi chiêu (giây)")] DashCooldown = 0,
        [InspectorName("Lướt: thêm cự ly (m)")] DashDistance = 1,
        [InspectorName("Lướt: giảm thể lực tốn")] DashStaminaCost = 2,
        [InspectorName("Lướt: miễn sát thương (giây)")] DashImmunity = 3,
        [InspectorName("Lướt: phát bắn đầu mạnh hơn (tỉ lệ)")] DashFirstShot = 4,
        [InspectorName("Mưa Tên: mở kỹ năng")] ArrowRainUnlock = 10,
        [InspectorName("Mưa Tên: thêm sát thương cả trận (lần Sức công)")] ArrowRainDamage = 11,
        [InspectorName("Mưa Tên: thêm bán kính (m)")] ArrowRainRadius = 12,
        [InspectorName("Mưa Tên: giảm hồi chiêu (giây)")] ArrowRainCooldown = 13,
        [InspectorName("Mưa Tên: ghim chân quái thường (giây)")] ArrowRainPin = 14,
        [InspectorName("Bị động: thêm thể lực tối đa")] MaxStamina = 20,
        [InspectorName("Bị động: hồi thể lực nhanh hơn (tỉ lệ)")] StaminaRecovery = 21,
        [InspectorName("Bị động: hồi nội lực nhanh hơn (tỉ lệ)")] ManaRecovery = 22,
        [InspectorName("Bị động: kỹ năng hồi nhanh hơn (tỉ lệ)")] SkillCooldown = 23,
        [InspectorName("Bị động: thêm sát thương kỹ năng (tỉ lệ)")] SkillDamage = 24,
        [InspectorName("Bị động: giảm sát thương nhận sau Mưa Tên (tỉ lệ)")] ArrowRainGuard = 25
    }

    [Serializable]
    public sealed class SkillTreeNode
    {
        [SerializeField, Tooltip("Dùng trong dữ liệu lưu. Không đổi sau khi phát hành.")] private string id;
        [SerializeField] private SkillBranch branch;
        [SerializeField] private SkillNodeEffect effect;
        [SerializeField] private string vietnameseName;
        [SerializeField] private string englishName;
        [SerializeField, TextArea] private string vietnameseDescription;
        [SerializeField, TextArea] private string englishDescription;
        [SerializeField] private Sprite icon;
        [SerializeField, Min(1)] private int maxRank = 1;
        [SerializeField, Min(1)] private int pointsPerRank = 1;
        [SerializeField, Min(0f)] private float valuePerRank;
        [SerializeField, Tooltip("Mã của ô phải nâng tối đa trước. Để trống nếu mở sẵn.")] private string prerequisiteId;

        public string Id => id;
        public SkillBranch Branch => branch;
        public SkillNodeEffect Effect => effect;
        public Sprite Icon => icon;
        public int MaxRank => Mathf.Max(1, maxRank);
        public int PointsPerRank => Mathf.Max(1, pointsPerRank);
        public float ValuePerRank => valuePerRank;
        public string PrerequisiteId => prerequisiteId;
        public string GetName(bool vietnamese) => vietnamese ? vietnameseName : englishName;
        public string GetDescription(bool vietnamese) => vietnamese ? vietnameseDescription : englishDescription;
    }

    [Serializable]
    public sealed class DashSettings
    {
        [SerializeField] private string vietnameseName = "Lướt";
        [SerializeField] private string englishName = "Dash";
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0.5f), InspectorName("Cự ly (m)")] private float distance = 5f;
        [SerializeField, Range(0.05f, 1f), InspectorName("Thời gian lướt (giây)")] private float duration = 0.2f;
        [SerializeField, Min(0.1f), InspectorName("Hồi chiêu (giây)")] private float cooldown = 5f;
        [SerializeField, Min(0f), InspectorName("Thể lực mỗi lần")] private float staminaCost = 150f;
        [SerializeField, Min(0.1f), InspectorName("Giữ thưởng phát bắn đầu (giây)")] private float firstShotWindow = 2f;
        [SerializeField] private GameObject particlePrefab;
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
        [SerializeField] private string vietnameseName = "Mưa Tên";
        [SerializeField] private string englishName = "Arrow Rain";
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0f), InspectorName("Sát thương cả trận (lần Sức công)")] private float damageMultiplier = 1f;
        [SerializeField, Min(0.5f), InspectorName("Bán kính (m)")] private float radius = 2.5f;
        [SerializeField, Min(0f), InspectorName("Lệch về phía người chơi (m)"), Tooltip("Để quái đang lao tới đi hết vùng tên.")] private float leadDistance = 1f;
        [SerializeField, Range(1, 20), InspectorName("Số đợt tên"), Tooltip("Khi đổi số đợt hoặc nhịp, sửa cả các lần Burst trong prefab vùng tên.")] private int waves = 5;
        [SerializeField, Min(0f), InspectorName("Đợt đầu rơi sau (giây)")] private float firstWaveDelay = 0.35f;
        [SerializeField, Min(0.05f), InspectorName("Cách nhau (giây)")] private float waveInterval = 0.4f;
        [SerializeField, Range(0f, 0.9f), InspectorName("Làm chậm quái thường (tỉ lệ)")] private float slow = 0.3f;
        [SerializeField, Min(0.1f), InspectorName("Hồi chiêu (giây)")] private float cooldown = 21f;
        [SerializeField, Min(0f), InspectorName("Nội lực mỗi lần")] private float manaCost = 100f;
        [SerializeField, Min(0f), InspectorName("Hộ thân kéo dài (giây)")] private float guardDuration = 2f;
        [SerializeField, InspectorName("Prefab vùng tên")] private Player.ArrowRainZone zonePrefab;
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
        [SerializeField] private DashSettings dash = new DashSettings();
        [SerializeField] private ArrowRainSettings arrowRain = new ArrowRainSettings();
        [SerializeField] private List<SkillTreeNode> nodes = new List<SkillTreeNode>();

        public int RequiredAccountLevel => requiredAccountLevel;
        public DashSettings Dash => dash;
        public ArrowRainSettings ArrowRain => arrowRain;
        public IReadOnlyList<SkillTreeNode> Nodes => nodes;

        public SkillTreeNode Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var node in nodes)
                if (node.Id == id) return node;
            return null;
        }
    }
}
