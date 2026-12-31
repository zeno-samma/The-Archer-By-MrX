using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Spirit Rage Ability Data", menuName = "MrX Studio/Abilities/Spirit Abilities/Spirit Rage")]
    public class SpiritRageAbilityData : GenericAbilityData<SpiritRageAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Spirit_SpiritRage;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Spirit_SpiritRage;
        }
    }

    [System.Serializable]
    public class SpiritRageAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương mọi tinh linh (×)")]
        [SerializeField] float spiritsDamageMultiplier;
        public float SpiritsDamageMultiplier => spiritsDamageMultiplier;

        [InspectorName("Hệ số thời gian chờ đánh của tinh linh (×)"), Tooltip("Nhỏ hơn 1 thì tinh linh đánh nhanh hơn.")]
        [SerializeField] float spiritsAttackDelayMultiplier;
        public float SpiritsAttackDelayMultiplier => spiritsAttackDelayMultiplier;
    }
}