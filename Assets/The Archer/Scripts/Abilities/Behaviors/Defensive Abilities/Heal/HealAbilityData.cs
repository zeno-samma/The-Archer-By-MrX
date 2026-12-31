using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Heal Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/Heal")]
    public class HealAbilityData : GenericAbilityData<HealAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_Heal;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_Heal;
        }
    }

    [System.Serializable]
    public class HealAbilityLevel : AbilityLevel
    {
        [InspectorName("Phần máu tối đa được hồi"), Tooltip("Từ 0 đến 1. Ví dụ 0.3 là hồi 30% máu tối đa.")]
        [SerializeField] protected Float healingProportion;
        public Float HealingProportion => healingProportion;
    }
}