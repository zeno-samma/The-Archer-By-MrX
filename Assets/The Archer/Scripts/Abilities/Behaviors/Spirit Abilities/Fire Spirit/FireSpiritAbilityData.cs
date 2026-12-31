using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "FireSpirit Ability Data", menuName = "MrX Studio/Abilities/Spirit Abilities/Fire Spirit")]
    public class FireSpiritAbilityData : GenericAbilityData<FireSpiritAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Spirit_FireSpirit;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Spirit_FireSpirit;
        }
    }

    [System.Serializable]
    public class FireSpiritAbilityLevel : AbilityLevel
    {
        [InspectorName("Khoảng cách giữa hai lần đánh (giây)")]
        [SerializeField] protected float spiritAttackDelay = 2f;
        public float SpiritAttackDelay => spiritAttackDelay;

        [InspectorName("Hệ số sát thương tinh linh (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float spiritDamageMultiplier;
        public float SpiritDamageMultiplier => spiritDamageMultiplier;

        [InspectorName("Thời gian hiệu ứng (giây)")]
        [SerializeField, Min(0.1f)] protected float effectDuration = 3f;
        public float EffectDuration => effectDuration;

        [InspectorName("Trừ máu nhiều lần"), Tooltip("Bật: trừ máu đều đặn trong lúc còn hiệu ứng. Tắt: không trừ thêm theo thời gian.")]
        [SerializeField] protected bool effectDealsDamageOverTime = false;
        public bool EffectDealsDamageOverTime => effectDealsDamageOverTime;

        [InspectorName("Hệ số sát thương của hiệu ứng (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField, Range(0, 2)] protected float effectDamageMultiplier = 0.1f;
        public float EffectDamageMultiplier => effectDamageMultiplier;

        [InspectorName("Khoảng cách giữa hai lần trừ máu (giây)"), Tooltip("Chỉ dùng khi bật ô Effect Deals Damage Over Time.")]
        [SerializeField, Min(0.1f)] protected float effectDamageInterval = 0.5f;
        public float EffectDamageInterval => effectDamageInterval;
    }
}