using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Kill To Heal Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/Kill To Heal")]
    public class KillHealAbilityData : GenericAbilityData<KillToHealAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_KilltoHeal;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_KilltoHeal;
        }
    }

    [System.Serializable]
    public class KillToHealAbilityLevel : AbilityLevel
    {
        [InspectorName("Tỉ lệ hồi máu khi hạ quái"), Tooltip("Từ 0 đến 1. Ví dụ 0.25 là 25%.")]
        [SerializeField, Range(0, 1)] protected float healChance;
        public float HealChance => healChance;

        [InspectorName("Phần máu tối đa được hồi"), Tooltip("0.3 là 30% máu tối đa, 0.0002 là 0.02%.")]
        [SerializeField, Min(0f)]
        protected float maxHealthProportionHeal;
        public float MaxHealthProportionHeal => maxHealthProportionHeal;

        [InspectorName("Giới hạn hồi mỗi đợt"), Tooltip("Phần máu tối đa, tính cả thưởng hồi máu. 0.0014 là 0.14% máu tối đa đầu đợt, làm tròn lên.")]
        [SerializeField, Min(0f)]
        private float maxHealPerWaveFraction = 0.0014f;
        public float MaxHealPerWaveFraction => maxHealPerWaveFraction;

        internal float GetWaveHealLimit(ContinuePlayingSave run, float currentMaxHP)
        {
            // The first skill choice can appear before the wave spawns.
            float startMaxHP = run.WaveStartMaxHP > 0f ? run.WaveStartMaxHP : currentMaxHP;
            return Mathf.Ceil(startMaxHP * maxHealPerWaveFraction);
        }

        internal float GetHealAmount(float maxHP, float healingMultiplier, float remaining)
        {
            // Round positive heals up to whole HP before applying the wave limit.
            float amount = maxHP * maxHealthProportionHeal * healingMultiplier;
            return Mathf.Min(Mathf.Ceil(amount), remaining);
        }
    }
}
