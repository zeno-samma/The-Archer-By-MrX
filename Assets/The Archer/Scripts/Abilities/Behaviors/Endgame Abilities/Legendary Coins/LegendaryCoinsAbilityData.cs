using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "LegendaryCoins Ability Data", menuName = "MrX Studio/Abilities/Endgame Abilities/LegendaryCoins")]
    public class LegendaryCoinsAbilityData : GenericAbilityData<LegendaryCoinsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Endgame_LegendaryCoins;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Endgame_LegendaryCoins;
        }
    }

    [System.Serializable]
    public class LegendaryCoinsAbilityLevel : AbilityLevel
    {
        [InspectorName("Số vàng nhận ngay")]
        [SerializeField] protected int amountOfCoins = 10;
        public int AmountOfCoins => amountOfCoins;
    }
}