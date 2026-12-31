using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "HealEnhancement Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/HealEnhancement")]
    public class HealEnhancementAbilityData : GenericAbilityData<HealEnhancementAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_HealEnhancement;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_HealEnhancement;
        }
    }

    [System.Serializable]
    public class HealEnhancementAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier;
        public float MaxHPMultiplier => maxHPMultiplier;

        [InspectorName("Hệ số lượng hồi máu (×)"), Tooltip("1 là giữ nguyên, 1.2 là hồi nhiều hơn 20%.")]
        [SerializeField] protected float healingMultiplier;
        public float HealingMultiplier => healingMultiplier;
    }
}