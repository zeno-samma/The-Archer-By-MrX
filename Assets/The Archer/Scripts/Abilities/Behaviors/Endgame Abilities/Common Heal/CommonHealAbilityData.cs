using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "CommonHeal Ability Data", menuName = "MrX Studio/Abilities/Endgame Abilities/CommonHeal")]
    public class CommonHealAbilityData : GenericAbilityData<CommonHealAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Endgame_CommonHeal;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Endgame_CommonHeal;
        }
    }

    [System.Serializable]
    public class CommonHealAbilityLevel : AbilityLevel
    {
        [InspectorName("Phần máu tối đa được hồi"), Tooltip("Từ 0 đến 1. Ví dụ 0.3 là hồi 30% máu tối đa.")]
        [SerializeField] protected Float healingProportion;
        public Float HealingProportion => healingProportion;
    }
}