using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Spirit Enhancement Ability Data", menuName = "MrX Studio/Abilities/Spirit Abilities/Spirit Enhancement")]
    public class SpiritEnhancementAbilityData : GenericAbilityData<SpiritEnhancementAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Spirit_SpiritEnhancement;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Spirit_SpiritEnhancement;
        }
    }

    [System.Serializable]
    public class SpiritEnhancementAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương mọi tinh linh (×)")]
        [SerializeField] float spiritsDamageMultiplier;
        public float SpiritsDamageMultiplier => spiritsDamageMultiplier;
    }
}