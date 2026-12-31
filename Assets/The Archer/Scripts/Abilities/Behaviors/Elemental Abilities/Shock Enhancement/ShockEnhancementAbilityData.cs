using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "ShockEnhancement Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/ShockEnhancement")]
    public class ShockEnhancementAbilityData : GenericAbilityData<ShockEnhancementAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_ShockEnhancement;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_ShockEnhancement;
        }
    }

    [System.Serializable]
    public class ShockEnhancementAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương điện giật (×)")]
        [SerializeField] protected float shockDamageMultiplier = 1f;
        public float ShockDamageMultiplier => shockDamageMultiplier;

        [InspectorName("Hệ số tốc độ đạn (×)"), Tooltip("1 là giữ nguyên.")]
        [SerializeField] protected float arrowSpeedMultiplier = 1f;
        public float ArrowSpeedMultiplier => arrowSpeedMultiplier;
    }
}