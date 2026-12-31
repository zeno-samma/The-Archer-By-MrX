using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "PerfectStance Ability Data", menuName = "MrX Studio/Abilities/Buff Abilities/PerfectStance")]
    public class PerfectStanceAbilityData : GenericAbilityData<PerfectStanceAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Buff_PerfectStance;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Buff_PerfectStance;
        }
    }

    [System.Serializable]
    public class PerfectStanceAbilityLevel : AbilityLevel
    {
        [InspectorName("Đường hệ số sát thương theo thời gian đứng yên"), Tooltip("Trục ngang là số giây đứng yên, trục dọc là hệ số nhân.")]
        [SerializeField] protected AnimationCurve timeDamageMultiplierCurve;
        public AnimationCurve TimeDamageMultiplierCurve => timeDamageMultiplierCurve;

        [InspectorName("Đường hệ số tốc đánh theo thời gian đứng yên"), Tooltip("Trục ngang là số giây đứng yên, trục dọc là hệ số nhân.")]
        [SerializeField] protected AnimationCurve timeAttackSpeedMultiplierCurve;
        public AnimationCurve TimeAttackSpeedMultiplierCurve => timeAttackSpeedMultiplierCurve;

        [InspectorName("Hiện hiệu ứng sau khi đứng yên (giây)")]
        [SerializeField] protected float perfectStanceParticleShowTime = 2f;
        public float PerfectStanceParticleShowTime => perfectStanceParticleShowTime;
    }
}