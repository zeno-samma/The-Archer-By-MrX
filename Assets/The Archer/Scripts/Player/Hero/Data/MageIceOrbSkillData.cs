using UnityEngine;

namespace MrX.Player
{
    [CreateAssetMenu(fileName = "Glacial Orb", menuName = "MrX Studio/Armory/Hero Skills/Glacial Orb")]
    public sealed class MageIceOrbSkillData : HeroSkillData
    {
        [SerializeField] private MrX.Projectile.MageIceOrbProjectile projectile;
        [SerializeField, Min(0f)] private float damageMultiplier = 4f;
        [SerializeField, Range(0f, 100f)] private float bonusCriticalChance = 35f;
        [SerializeField, Min(0.1f)] private float radius = 3.5f;
        [SerializeField, Min(0.1f)] private float travelSpeed = 12f;

        public GameObject ProjectilePrefab => projectile != null ? projectile.gameObject : null;
        public float DamageMultiplier => damageMultiplier;
        public float BonusCriticalChance => bonusCriticalChance;
        public float Radius => radius;
        public float TravelSpeed => travelSpeed;
    }
}
