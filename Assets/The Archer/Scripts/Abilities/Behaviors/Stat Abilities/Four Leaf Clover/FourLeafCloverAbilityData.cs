using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Four Leaf Clover Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Four Leaf Clover")]
    public class FourLeafCloverAbilityData : GenericAbilityData<FourLeafCloverAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_FourLeafClover;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_FourLeafClover;
        }
    }

    [System.Serializable]
    public class FourLeafCloverAbilityLevel : AbilityLevel
    {
        [InspectorName("Tỉ lệ nâng phẩm chất bảng thẻ (%)")]
        [SerializeField, Range(0, 100)] public int chanceToIncreaseRarityPrecent = 25;
        public int ChanceToIncreaseRarityPercent => chanceToIncreaseRarityPrecent;

        [InspectorName("Cộng tỉ lệ né tránh (điểm %)")]
        [SerializeField, Range(0, 100)] protected int dodgeChancePercent = 8;
        public int DodgeChancePercent => dodgeChancePercent;
    }
}
