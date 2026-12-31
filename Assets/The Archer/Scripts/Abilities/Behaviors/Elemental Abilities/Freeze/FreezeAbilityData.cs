using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Freeze Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/Freeze")]
    public class FreezeAbilityData : GenericAbilityData<FreezeAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_Freeze;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_Freeze;
        }
    }

    [System.Serializable]
    public class FreezeAbilityLevel : AbilityLevel
    {
        [InspectorName("Thời gian hiệu ứng (giây)")]
        [SerializeField, Min(0.1f)] protected float effectDuration = 3f;
        public float EffectDuration => effectDuration;

        [InspectorName("Hệ số tốc độ của quái trúng hiệu ứng (×)"), Tooltip("0 là đứng yên, 0.5 là chậm còn một nửa.")]
        [SerializeField, Range(0, 1)] protected float targetSpeedMultiplier = 0;
        public float TargetSpeedMultiplier => targetSpeedMultiplier;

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