using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "StrongAura Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/StrongAura")]
    public class StrongAuraAbilityData : GenericAbilityData<StrongAuraAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_StrongAura;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_StrongAura;
        }
    }

    [System.Serializable]
    public class StrongAuraAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Bán kính (mét)")]
        [SerializeField] protected float abilityRadius;
        public float AbilityRadius => abilityRadius;

        [InspectorName("Hệ số sát thương quái phải nhận trong vùng (×)"), Tooltip("1 là giữ nguyên, 1.2 là quái chịu thêm 20%.")]
        [SerializeField] protected float enemyDamageReceivedMultiplierInsideRadius;
        public float EnemyDamageReceivedMultiplierInsideRadius => enemyDamageReceivedMultiplierInsideRadius;

        [InspectorName("Sát thương khi quái bước vào vùng (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float enemyDamageMultiplierWhenEntering;
        public float EnemyDamageMultiplierWhenEntering => enemyDamageMultiplierWhenEntering;
    }
}