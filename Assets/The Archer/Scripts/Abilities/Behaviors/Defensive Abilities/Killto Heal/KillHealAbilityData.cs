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
        [SerializeField, Range(0, 1)] protected float healChance;
        public float HealChance => healChance;

        [SerializeField, Min(0f), Tooltip("Tỉ lệ HP tối đa hồi khi kích hoạt. 0.0002 = 0.02%. Làm tròn lên sau khi tính thưởng hồi máu.")]
        protected float maxHealthProportionHeal;
        public float MaxHealthProportionHeal => maxHealthProportionHeal;

        [SerializeField, Min(0f), Tooltip("Giới hạn mỗi đợt, tính cả thưởng hồi máu. 0.0014 = 0.14% HP tối đa đầu đợt, làm tròn lên.")]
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
