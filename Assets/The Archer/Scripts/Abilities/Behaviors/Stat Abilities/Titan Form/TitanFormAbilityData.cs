using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "TitanForm Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/TitanForm")]
    public class TitanFormAbilityData : GenericAbilityData<TitanFormAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_TitanForm;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_TitanForm;
        }
    }

    [System.Serializable]
    public class TitanFormAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số kích thước nhân vật (×)")]
        [SerializeField] protected float playerSizeMultiplier = 1f;
        public float PlayerSizeMultiplier => playerSizeMultiplier;

        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier = 1f;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Hệ số tốc độ chạy (×)"), Tooltip("1 là giữ nguyên, 1.2 là chạy nhanh hơn 20%.")]
        [SerializeField] protected float movementSpeedMultiplier = 1f;
        public float MovementSpeedMultiplier => movementSpeedMultiplier;

        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier = 1f;
        public float MaxHPMultiplier => maxHPMultiplier;
    }
}