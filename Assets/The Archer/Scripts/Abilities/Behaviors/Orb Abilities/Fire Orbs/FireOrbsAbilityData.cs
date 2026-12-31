using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Fire Orbs Ability Data", menuName = "MrX Studio/Abilities/Orb Abilities/Fire Orbs")]
    public class FireOrbsAbilityData : GenericAbilityData<FireOrbsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Orb_FireOrbs;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Orb_FireOrbs;
        }
    }

    [System.Serializable]
    public class FireOrbsAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương quả cầu (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float orbDamageMultiplier;
        public float OrbDamageMultiplier => orbDamageMultiplier;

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