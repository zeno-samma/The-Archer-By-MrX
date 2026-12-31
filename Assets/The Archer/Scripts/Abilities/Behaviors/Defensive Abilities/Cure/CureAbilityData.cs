using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Cure Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/Cure")]
    public class CureAbilityData : GenericAbilityData<CureAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_Cure;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_Cure;
        }
    }

    [System.Serializable]
    public class CureAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier;
        public float MaxHPMultiplier => maxHPMultiplier;

        [InspectorName("Phần máu tối đa được hồi"), Tooltip("0.3 là 30% máu tối đa, 0.0002 là 0.02%.")]
        [SerializeField, Range(0, 1)] protected float maxHealthProportionHeal;
        public float MaxHealthProportionHeal => maxHealthProportionHeal;
    }
}