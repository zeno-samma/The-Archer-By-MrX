using MrX.Audio;
using MrX.Localization;
using MrX.Projectile;
using UnityEngine;

namespace MrX.Player
{
    // Serialized. Only add new values at the end.
    public enum HeroKitSkillKind
    {
        [InspectorName("Lightning · Sét đánh nhiều quái")] Lightning = 0,
        [InspectorName("Meteor · Thiên thạch")] Meteor = 1,
        [InspectorName("SwordDash · Lao kiếm")] SwordDash = 2,
        [InspectorName("Guard · Khiên rồi đập")] Guard = 3,
        [InspectorName("WarCry · Tiếng hét")] WarCry = 4,
        [InspectorName("Heal · Hồi phục")] Heal = 5
    }

    /// <summary>One of a hero's two own skills. Each kind reads only the numbers it needs.</summary>
    [CreateAssetMenu(fileName = "Hero Kit Skill", menuName = "MrX Studio/Armory/Hero Skills/Hero Kit Skill")]
    public sealed class HeroKitSkillData : HeroSkillData
    {
        [SerializeField, InspectorName("Loại kỹ năng")] private HeroKitSkillKind kind;
        [Tooltip("{0} sát thương %, {1} số quái, {2} bán kính, {3} thời gian, {4} tăng công %, {5} hồi máu %, {6} quãng lướt, {7} cộng chí mạng %, {8} tăng tốc đánh %, {9} giảm sát thương nhận %, {10} choáng")]
        [SerializeField, TextArea, InspectorName("Mô tả tiếng Việt")] private string vietnameseDescription;
        [SerializeField, TextArea, InspectorName("Mô tả tiếng Anh")] private string englishDescription;

        [Header("Damage · Sát thương")]
        [InspectorName("Hệ số sát thương (×)")]
        [SerializeField, Min(0f), Tooltip("1 = 100% sức công.")] private float damageMultiplier = 1f;
        [InspectorName("Cộng tỉ lệ chí mạng (điểm %)"), Tooltip("Chỉ tính cho kỹ năng này.")]
        [SerializeField, Range(0f, 100f)] private float bonusCriticalChance;
        [InspectorName("Bán kính trúng đòn (mét)")]
        [SerializeField, Min(0f)] private float radius = 3f;
        [InspectorName("Tầm tìm mục tiêu (mét)")]
        [SerializeField, Min(0f), Tooltip("Khoảng cách tìm mục tiêu.")] private float range = 14f;
        [InspectorName("Số mục tiêu tối đa")]
        [SerializeField, Min(1)] private int maxTargets = 1;
        [InspectorName("Làm choáng quái thường (giây)"), Tooltip("Boss không bị choáng.")]
        [SerializeField, Min(0f)] private float stun;
        [InspectorName("Đẩy lùi (mét)")]
        [SerializeField, Min(0f)] private float knockback;

        [Header("Timing · Thời gian")]
        [InspectorName("Chờ trước khi ra đòn (giây)")]
        [SerializeField, Min(0f), Tooltip("Từ lúc bấm đến lúc ra đòn.")] private float castDelay = 0.3f;
        [InspectorName("Thời gian kỹ năng (giây)")]
        [SerializeField, Min(0f), Tooltip("Thời gian của khiên, buff, cú lướt hoặc lúc thiên thạch rơi.")] private float duration;
        [InspectorName("Quãng đường lao (mét)")]
        [SerializeField, Min(0f)] private float dashDistance;

        [Header("Buffs · Tăng sức mạnh")]
        [InspectorName("Tăng Sức công"), Tooltip("0.3 là tăng 30%.")]
        [SerializeField, Range(0f, 3f)] private float attackBonus;
        [InspectorName("Tăng tốc độ đánh"), Tooltip("0.3 là tăng 30%.")]
        [SerializeField, Range(0f, 3f)] private float attackSpeedBonus;
        [InspectorName("Giảm sát thương phải nhận")]
        [SerializeField, Range(0f, 0.9f), Tooltip("0.2 = nhận ít hơn 20% sát thương.")] private float damageTakenReduction;
        [InspectorName("Hồi máu"), Tooltip("0.3 là hồi 30% máu tối đa.")]
        [SerializeField, Range(0f, 1f)] private float healFraction;

        [Header("Visuals and Sound · Hình ảnh và âm thanh")]
        [InspectorName("Hoạt ảnh ra chiêu")]
        [SerializeField, Tooltip("Tên trạng thái trong Animator của hero.")] private string animationState;
        [InspectorName("Hoạt ảnh kết thúc")]
        [SerializeField, Tooltip("Chỉ dùng cho cú đập cuối của khiên.")] private string finishAnimationState;
        [InspectorName("Hiệu ứng khi ra chiêu")]
        [SerializeField] private GameObject castEffect;
        [InspectorName("Hiệu ứng khi trúng")]
        [SerializeField] private GameObject impactEffect;
        [InspectorName("Vật rơi xuống")]
        [SerializeField] private FallingSpell fallingSpell;
        [InspectorName("Tia sét")]
        [SerializeField] private LightningBolt lightningBolt;
        [InspectorName("Lưỡi kiếm khi lao")]
        [SerializeField, Tooltip("Lưỡi kiếm đi cùng hero khi Lao kiếm. Bề rộng tự khớp với bán kính trúng đòn.")] private BladeWave dashBlade;
        [InspectorName("Âm thanh khi ra chiêu")]
        [SerializeField] private AudioData castSound;
        [InspectorName("Âm thanh khi trúng")]
        [SerializeField] private AudioData impactSound;

        public HeroKitSkillKind Kind => kind;
        public float DamageMultiplier => damageMultiplier;
        public float BonusCriticalChance => bonusCriticalChance;
        public float Radius => radius;
        public float Range => range;
        public int MaxTargets => maxTargets;
        public float Stun => stun;
        public float Knockback => knockback;
        public float CastDelay => castDelay;
        public float Duration => duration;
        public float DashDistance => dashDistance;
        public float AttackBonus => attackBonus;
        public float AttackSpeedBonus => attackSpeedBonus;
        public float DamageTakenReduction => damageTakenReduction;
        public float HealFraction => healFraction;
        public string AnimationState => animationState;
        public string FinishAnimationState => finishAnimationState;
        public GameObject CastEffect => castEffect;
        public GameObject ImpactEffect => impactEffect;
        public FallingSpell FallingSpell => fallingSpell;
        public LightningBolt LightningBolt => lightningBolt;
        public BladeWave DashBlade => dashBlade;
        public AudioData CastSound => castSound;
        public AudioData ImpactSound => impactSound;

        public string GetDescription()
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo(MenuLanguage.Code == "vi" ? "vi-VN" : "en-US");
            string text = MenuLanguage.Code == "vi" ? vietnameseDescription : englishDescription;
            return string.IsNullOrEmpty(text) ? "" : string.Format(culture, text, damageMultiplier * 100f, maxTargets, radius, duration,
                attackBonus * 100f, healFraction * 100f, dashDistance, bonusCriticalChance,
                attackSpeedBonus * 100f, damageTakenReduction * 100f, stun);
        }
    }
}
