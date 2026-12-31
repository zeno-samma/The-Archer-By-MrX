using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Laser Orbs Ability Data", menuName = "MrX Studio/Abilities/Orb Abilities/Laser Orbs")]
    public class LaserOrbsAbilityData : GenericAbilityData<LaserOrbsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Orb_LaserOrbs;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Orb_LaserOrbs;
        }
    }

    [System.Serializable]
    public class LaserOrbsAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương quả cầu (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField, Min(0)] protected float orbDamageMultiplier = 1f;
        public float OrbDamageMultiplier => orbDamageMultiplier;

        [InspectorName("Hệ số sát thương laze (×)")]
        [SerializeField, Min(0)] protected float laserDamageMultiplier = 0.5f;
        public float LaserDamageMultiplier => laserDamageMultiplier;

        [InspectorName("Thời gian bật laze (giây)")]
        [SerializeField, Min(0.1f)] protected float laserActiveDuration = 1f;
        public float LaserActiveDuration => laserActiveDuration;

        [InspectorName("Thời gian tắt laze (giây)")]
        [SerializeField, Min(0.1f)] protected float laserDisabledDuration = 5f; 
        public float LaserDisabledDuration => laserDisabledDuration;
    }
}