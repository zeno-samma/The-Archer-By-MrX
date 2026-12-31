using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "PoisonSpirit Ability Data", menuName = "MrX Studio/Abilities/Spirit Abilities/PoisonSpirit")]
    public class PoisonSpiritAbilityData : GenericAbilityData<PoisonSpiritAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Spirit_PoisonSpirit;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Spirit_PoisonSpirit;
        }
    }

    [System.Serializable]
    public class PoisonSpiritAbilityLevel : AbilityLevel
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

        [InspectorName("Hệ số suy yếu của quái trúng độc")]
        [SerializeField, Range(0, 1)] protected float targetDamageReductionMultiplier = 0.6f;
        public float TargetDamageReductionMultiplier => targetDamageReductionMultiplier;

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
