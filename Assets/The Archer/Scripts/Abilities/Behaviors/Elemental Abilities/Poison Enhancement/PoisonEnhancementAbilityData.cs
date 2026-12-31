using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "PoisonEnhancement Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/PoisonEnhancement")]
    public class PoisonEnhancementAbilityData : GenericAbilityData<PoisonEnhancementAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_PoisonEnhancement;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_PoisonEnhancement;
        }
    }

    [System.Serializable]
    public class PoisonEnhancementAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương độc (×)")]
        [SerializeField] protected float poisonDamageMultiplier = 1f;
        public float PoisonDamageMultiplier => poisonDamageMultiplier;

        [InspectorName("Hệ số tốc độ đạn (×)"), Tooltip("1 là giữ nguyên.")]
        [SerializeField] protected float arrowSpeedMultiplier = 1f;
        public float ArrowSpeedMultiplier => arrowSpeedMultiplier;
    }
}