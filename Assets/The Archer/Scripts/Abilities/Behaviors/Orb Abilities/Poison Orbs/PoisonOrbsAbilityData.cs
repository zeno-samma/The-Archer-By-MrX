using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Poison Orbs Ability Data", menuName = "MrX Studio/Abilities/Orb Abilities/Poison Orbs")]
    public class PoisonOrbsAbilityData : GenericAbilityData<PoisonOrbsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Orb_PoisonOrbs;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Orb_PoisonOrbs;
        }
    }

    [System.Serializable]
    public class PoisonOrbsAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương quả cầu (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float orbDamageMultiplier;
        public float OrbDamageMultiplier => orbDamageMultiplier;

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