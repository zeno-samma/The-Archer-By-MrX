using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Ultimate Orbs Ability Data", menuName = "MrX Studio/Abilities/Orb Abilities/Ultimate Orbs")]
    public class UltimateOrbsAbilityData : GenericAbilityData<UltimateOrbsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Orb_UltimateOrbs;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Orb_UltimateOrbs;
        }
    }

    [System.Serializable]
    public class UltimateOrbsAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương quả cầu (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float orbDamageMultiplier;
        public float OrbDamageMultiplier => orbDamageMultiplier;
    }
}