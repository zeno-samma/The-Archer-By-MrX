using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "MysticCoins Ability Data", menuName = "MrX Studio/Abilities/Endgame Abilities/MysticCoins")]
    public class MysticCoinsAbilityData : GenericAbilityData<MysticCoinsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Endgame_MysticCoins;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Endgame_MysticCoins;
        }
    }

    [System.Serializable]   
    public class MysticCoinsAbilityLevel : AbilityLevel
    {
        [InspectorName("Số vàng nhận ngay")]
        [SerializeField] protected int amountOfCoins = 10;
        public int AmountOfCoins => amountOfCoins;
    }
}