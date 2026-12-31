using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Poison Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/Poison")]
    public class PoisonAbilityData : GenericAbilityData<PoisonAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_Poison;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_Poison;
        }
    }

    [System.Serializable]
    public class PoisonAbilityLevel : AbilityLevel
    {
        [InspectorName("Thời gian hiệu ứng (giây)")]
        [SerializeField, Min(0.1f)] protected float effectDuration = 3f;
        public float EffectDuration => effectDuration;

        [InspectorName("Hệ số suy yếu của quái trúng độc")]
        [SerializeField, Range(0, 1)] protected float targetDamageReductionMultiplier = 0.6f;
        public float TargetDamageReductionMultiplier => targetDamageReductionMultiplier;

        [InspectorName("Hệ số sát thương mũi tên (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField, Range(0, 2)] protected float arrowDamageMultiplier = 0.8f;
        public float ArrowDamageMultiplier => arrowDamageMultiplier;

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