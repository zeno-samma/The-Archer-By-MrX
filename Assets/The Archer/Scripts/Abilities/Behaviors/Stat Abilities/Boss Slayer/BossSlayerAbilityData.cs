using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Boss Slayer Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Boss Slayer")]
    public class BossSlayerAbilityData : GenericAbilityData<BossSlayerAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_BossSlayer;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_BossSlayer;
        }
    }

    [System.Serializable]
    public class BossSlayerAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương lên boss (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float damageToBossesMultiplier = 1.2f;
        public float DamageToBossesMultiplier => damageToBossesMultiplier;
    }
}