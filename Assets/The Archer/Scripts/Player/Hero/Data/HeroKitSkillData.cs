using MrX.Audio;
using MrX.Localization;
using MrX.Projectile;
using UnityEngine;

namespace MrX.Player
{
    // Serialized. Only add new values at the end.
    public enum HeroKitSkillKind
    {
        [InspectorName("Sét đánh nhiều quái")] Lightning = 0,
        [InspectorName("Thiên thạch")] Meteor = 1,
        [InspectorName("Lao kiếm")] SwordDash = 2,
        [InspectorName("Khiên rồi đập")] Guard = 3,
        [InspectorName("Tiếng hét")] WarCry = 4,
        [InspectorName("Hồi phục")] Heal = 5
    }

    /// <summary>One of a hero's two own skills. Each kind reads only the numbers it needs.</summary>
    [CreateAssetMenu(fileName = "Hero Kit Skill", menuName = "MrX Studio/Armory/Hero Skills/Hero Kit Skill")]
    public sealed class HeroKitSkillData : HeroSkillData
    {
        [SerializeField, InspectorName("Loại kỹ năng")] private HeroKitSkillKind kind;
        [Tooltip("{0} sát thương %, {1} số quái, {2} bán kính, {3} thời gian, {4} tăng công %, {5} hồi máu %, {6} quãng lướt, {7} cộng chí mạng %, {8} tăng tốc đánh %, {9} giảm sát thương nhận %, {10} choáng")]
        [SerializeField, TextArea, InspectorName("Mô tả tiếng Việt")] private string vietnameseDescription;
        [SerializeField, TextArea, InspectorName("Mô tả tiếng Anh")] private string englishDescription;

        [Header("Sát thương")]
        [SerializeField, Min(0f), Tooltip("1 = 100% sức công.")] private float damageMultiplier = 1f;
        [SerializeField, Range(0f, 100f)] private float bonusCriticalChance;
        [SerializeField, Min(0f)] private float radius = 3f;
        [SerializeField, Min(0f), Tooltip("Khoảng cách tìm mục tiêu.")] private float range = 14f;
        [SerializeField, Min(1)] private int maxTargets = 1;
        [SerializeField, Min(0f)] private float stun;
        [SerializeField, Min(0f)] private float knockback;

        [Header("Thời gian")]
        [SerializeField, Min(0f), Tooltip("Từ lúc bấm đến lúc ra đòn.")] private float castDelay = 0.3f;
        [SerializeField, Min(0f), Tooltip("Thời gian của khiên, buff, cú lướt hoặc lúc thiên thạch rơi.")] private float duration;
        [SerializeField, Min(0f)] private float dashDistance;

        [Header("Tăng sức mạnh")]
        [SerializeField, Range(0f, 3f)] private float attackBonus;
        [SerializeField, Range(0f, 3f)] private float attackSpeedBonus;
        [SerializeField, Range(0f, 0.9f), Tooltip("0.2 = nhận ít hơn 20% sát thương.")] private float damageTakenReduction;
        [SerializeField, Range(0f, 1f)] private float healFraction;

        [Header("Hình ảnh và âm thanh")]
        [SerializeField, Tooltip("Tên trạng thái trong Animator của hero.")] private string animationState;
        [SerializeField, Tooltip("Chỉ dùng cho cú đập cuối của khiên.")] private string finishAnimationState;
        [SerializeField] private GameObject castEffect;
        [SerializeField] private GameObject impactEffect;
        [SerializeField] private FallingSpell fallingSpell;
        [SerializeField] private LightningBolt lightningBolt;
        [SerializeField, Tooltip("Lưỡi kiếm đi cùng hero khi Lao kiếm. Bề rộng tự khớp với bán kính trúng đòn.")] private BladeWave dashBlade;
        [SerializeField] private AudioData castSound;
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
