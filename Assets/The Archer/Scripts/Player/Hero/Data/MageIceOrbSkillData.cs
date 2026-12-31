using UnityEngine;

namespace MrX.Player
{
    [CreateAssetMenu(fileName = "Glacial Orb", menuName = "MrX Studio/Armory/Hero Skills/Glacial Orb")]
    public sealed class MageIceOrbSkillData : HeroSkillData
    {
        [InspectorName("Mô hình cầu băng")]
        [SerializeField] private MrX.Projectile.MageIceOrbProjectile projectile;
        [InspectorName("Hệ số sát thương (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField, Min(0f)] private float damageMultiplier = 4f;
        [InspectorName("Cộng tỉ lệ chí mạng (điểm %)")]
        [SerializeField, Range(0f, 100f)] private float bonusCriticalChance = 35f;
        [InspectorName("Bán kính nổ (mét)")]
        [SerializeField, Min(0.1f)] private float radius = 3.5f;
        [InspectorName("Tốc độ bay")]
        [SerializeField, Min(0.1f)] private float travelSpeed = 12f;

        public GameObject ProjectilePrefab => projectile != null ? projectile.gameObject : null;
        public float DamageMultiplier => damageMultiplier;
        public float BonusCriticalChance => bonusCriticalChance;
        public float Radius => radius;
        public float TravelSpeed => travelSpeed;
    }
}
