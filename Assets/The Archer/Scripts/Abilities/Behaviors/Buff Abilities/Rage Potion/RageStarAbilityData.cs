using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "RagePotion Ability Data", menuName = "MrX Studio/Abilities/Buff Abilities/RagePotion")]
    public class RageStarAbilityData : GenericAbilityData<RageStarAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Buff_RageStar;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Buff_RageStar;
        }
    }

    [System.Serializable]
    public class RageStarAbilityLevel : AbilityLevel
    {
        [InspectorName("Thời gian hiệu lực (giây)")]
        [SerializeField] protected float abilityDuration = 4f;
        public float AbilityDuration => abilityDuration;

        [InspectorName("Khoảng cách giữa hai ngôi sao (giây)")]
        [SerializeField] protected float starSpawnInterval = 5f;
        public float StarSpawnInterval => starSpawnInterval;

        [InspectorName("Cộng tỉ lệ chí mạng (điểm %)")]
        [SerializeField] protected int critChangeIncreasePercent = 25;
        public int CritChangeIncreasePercent => critChangeIncreasePercent;

        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier = 1.5f;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;
    }
}