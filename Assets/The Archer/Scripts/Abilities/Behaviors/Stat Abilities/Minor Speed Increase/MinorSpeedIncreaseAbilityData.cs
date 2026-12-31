using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Minor Spee dIncrease Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Minor Speed Increase")]
    public class MinorSpeedIncreaseAbilityData : GenericAbilityData<MinorSpeedIncreaseAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MinorSpeedIncrease;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MinorSpeedIncrease;
        }
    }

    [System.Serializable]
    public class MinorSpeedIncreaseAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tốc độ chạy (×)"), Tooltip("1 là giữ nguyên, 1.2 là chạy nhanh hơn 20%.")]
        [SerializeField] protected float movementSpeedMultiplier;
        public float MovementSpeedMultiplier => movementSpeedMultiplier;
    }
}