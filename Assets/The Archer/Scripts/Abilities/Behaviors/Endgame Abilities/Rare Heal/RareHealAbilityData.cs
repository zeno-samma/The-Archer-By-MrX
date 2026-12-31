using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "RareHeal Ability Data", menuName = "MrX Studio/Abilities/Endgame Abilities/RareHeal")]
    public class RareHealAbilityData : GenericAbilityData<RareHealAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Endgame_RareHeal;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Endgame_RareHeal;
        }
    }

    [System.Serializable]
    public class RareHealAbilityLevel : AbilityLevel
    {
        [InspectorName("Phần máu tối đa được hồi"), Tooltip("Từ 0 đến 1. Ví dụ 0.3 là hồi 30% máu tối đa.")]
        [SerializeField] protected Float healingProportion;
        public Float HealingProportion => healingProportion;
    }
}