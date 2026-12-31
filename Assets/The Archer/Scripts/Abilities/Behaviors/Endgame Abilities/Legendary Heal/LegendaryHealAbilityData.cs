using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "LegendaryHeal Ability Data", menuName = "MrX Studio/Abilities/Endgame Abilities/LegendaryHeal")]
    public class LegendaryHealAbilityData : GenericAbilityData<LegendaryHealAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Endgame_LegendaryHeal;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Endgame_LegendaryHeal;
        }
    }

    [System.Serializable]
    public class LegendaryHealAbilityLevel : AbilityLevel
    {
        [InspectorName("Phần máu tối đa được hồi"), Tooltip("Từ 0 đến 1. Ví dụ 0.3 là hồi 30% máu tối đa.")]
        [SerializeField] protected Float healingProportion;
        public Float HealingProportion => healingProportion;
    }
}