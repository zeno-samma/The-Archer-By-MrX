using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Minor Swiftness Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Minor Swiftness")]
    public class MinorSwiftnessAbilityData : GenericAbilityData<MinorSwiftnessAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MinorSwiftness;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MinorSwiftness;
        }
    }

    [System.Serializable]
    public class MinorSwiftnessAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        [InspectorName("Hệ số tốc độ chạy (×)"), Tooltip("1 là giữ nguyên, 1.2 là chạy nhanh hơn 20%.")]
        [SerializeField] protected float movementSpeedMultiplier;
        public float MovementSpeedMultiplier => movementSpeedMultiplier;
    }
}