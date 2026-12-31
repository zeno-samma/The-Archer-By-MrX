using UnityEngine;

namespace MrX.Player
{
    [CreateAssetMenu(fileName = "Ranger Fury", menuName = "MrX Studio/Armory/Hero Skills/Ranger Fury")]
    public sealed class RangerFurySkillData : HeroSkillData
    {
        [InspectorName("Thời gian hiệu lực (giây)")]
        [SerializeField, Min(0.1f)] private float duration = 5f;
        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField, Min(1f)] private float attackSpeedMultiplier = 3.5f;
        [InspectorName("Hệ số sát thương (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField, Min(1f)] private float damageMultiplier = 1.5f;
        [InspectorName("Khoảng cách giữa hai loạt bắn (giây)")]
        [SerializeField, Min(0.02f)] private float shotInterval = 0.15f;

        public float Duration => duration;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;
        public float DamageMultiplier => damageMultiplier;
        public float ShotInterval => shotInterval;
    }
}
