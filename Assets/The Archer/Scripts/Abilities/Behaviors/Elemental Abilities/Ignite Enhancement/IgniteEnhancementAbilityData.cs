using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "IgniteEnhancement Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/IgniteEnhancement")]
    public class IgniteEnhancementAbilityData : GenericAbilityData<IgniteEnhancementAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_IgniteEnhancement;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_IgniteEnhancement;
        }
    }

    [System.Serializable]
    public class IgniteEnhancementAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương thiêu đốt (×)")]
        [SerializeField] protected float igniteDamageMultiplier = 1f;
        public float IgniteDamageMultiplier => igniteDamageMultiplier;

        [InspectorName("Hệ số tốc độ đạn (×)"), Tooltip("1 là giữ nguyên.")]
        [SerializeField] protected float arrowSpeedMultiplier = 1f;
        public float ArrowSpeedMultiplier => arrowSpeedMultiplier;
    }
}