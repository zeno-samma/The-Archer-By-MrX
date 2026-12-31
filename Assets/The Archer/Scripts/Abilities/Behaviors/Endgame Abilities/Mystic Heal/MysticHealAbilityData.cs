using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "MysticHeal Ability Data", menuName = "MrX Studio/Abilities/Endgame Abilities/MysticHeal")]
    public class MysticHealAbilityData : GenericAbilityData<MysticHealAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Endgame_MysticHeal;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Endgame_MysticHeal;
        }
    }

    [System.Serializable]
    public class MysticHealAbilityLevel : AbilityLevel
    {
        [InspectorName("Phần máu tối đa được hồi"), Tooltip("Từ 0 đến 1. Ví dụ 0.3 là hồi 30% máu tối đa.")]
        [SerializeField] protected Float healingProportion;
        public Float HealingProportion => healingProportion;
    }
}