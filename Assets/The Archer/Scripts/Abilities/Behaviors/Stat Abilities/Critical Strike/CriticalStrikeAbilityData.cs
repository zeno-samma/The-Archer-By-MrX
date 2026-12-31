using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Critical Strike Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Critical Strike")]
    public class CriticalStrikeAbilityData : GenericAbilityData<CriticalStrikeAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_CriticalStrike;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_CriticalStrike;
        }
    }

    [System.Serializable]
    public class CriticalStrikeAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương chí mạng (×)")]
        [SerializeField] protected float critDamageMultiplier = 1.5f;
        public float CritDamageMultiplier => critDamageMultiplier;

        [InspectorName("Cộng tỉ lệ chí mạng (điểm %)")]
        [SerializeField] protected int critChanceIncreasePercent = 10;
        public int CritChanceIncreasePercent => critChanceIncreasePercent;
    }
}