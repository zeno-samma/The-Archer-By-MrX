using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "ShockOrbs Ability Data", menuName = "MrX Studio/Abilities/Orb Abilities/ShockOrbs")]
    public class ShockOrbsAbilityData : GenericAbilityData<ShockOrbsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Orb_ShockOrbs;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Orb_ShockOrbs;
        }
    }

    [System.Serializable]
    public class ShockOrbsAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương quả cầu (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float orbDamageMultiplier;
        public float OrbDamageMultiplier => orbDamageMultiplier;

        [InspectorName("Thời gian hiệu ứng (giây)")]
        [SerializeField, Min(0.1f)] protected float effectDuration = 3f;
        public float EffectDuration => effectDuration;

        [InspectorName("Mô hình tia sét lan")]
        [SerializeField] protected GameObject shockSpreadProjectulePrefab;
        public GameObject ShockSpreadProjectulePrefab => shockSpreadProjectulePrefab;

        [InspectorName("Bán kính sét lan (mét)")]
        [SerializeField, Min(0)] protected float shockSpreadRadius = 1;
        public float ShockSpreadRadius => shockSpreadRadius;

        [InspectorName("Hệ số sát thương tia sét lan (×)")]
        [SerializeField, Range(0, 1)] protected float shockSpreadDamageMultiplier;
        public float ShockSpreadDamageMultiplier => shockSpreadDamageMultiplier;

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