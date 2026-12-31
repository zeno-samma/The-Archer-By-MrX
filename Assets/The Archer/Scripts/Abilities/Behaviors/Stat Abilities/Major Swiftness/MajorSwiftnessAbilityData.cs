using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Major Swiftness Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Major Swiftness")]
    public class MajorSwiftnessAbilityData : GenericAbilityData<MajorSwiftnessAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MajorSwiftness;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MajorSwiftness;
        }
    }

    [System.Serializable]
    public class MajorSwiftnessAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        [InspectorName("Hệ số tốc độ chạy (×)"), Tooltip("1 là giữ nguyên, 1.2 là chạy nhanh hơn 20%.")]
        [SerializeField] protected float movementSpeedMultiplier;
        public float MovementSpeedMultiplier => movementSpeedMultiplier;
    }
}