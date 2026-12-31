using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Trifecta Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Trifecta")]
    public class TrifectaAbilityData : GenericAbilityData<TrifectaAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_Trifecta;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_Trifecta;
        }
    }

    [System.Serializable]
    public class TrifectaAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier;
        public float MaxHPMultiplier => maxHPMultiplier;
    }
}