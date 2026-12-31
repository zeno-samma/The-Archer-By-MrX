using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "FreezeEnhancement Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/FreezeEnhancement")]
    public class FreezeEnhancementAbilityData : GenericAbilityData<FreezeEnhancementAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_FreezeEnhancement;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_FreezeEnhancement;
        }
    }

    [System.Serializable]
    public class FreezeEnhancementAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương đóng băng (×)")]
        [SerializeField] protected float freezeDamageMultiplier = 1f;
        public float FreezeDamageMultiplier => freezeDamageMultiplier;

        [InspectorName("Hệ số tốc độ đạn (×)"), Tooltip("1 là giữ nguyên.")]
        [SerializeField] protected float arrowSpeedMultiplier = 1f;
        public float ArrowSpeedMultiplier => arrowSpeedMultiplier;
    }
}