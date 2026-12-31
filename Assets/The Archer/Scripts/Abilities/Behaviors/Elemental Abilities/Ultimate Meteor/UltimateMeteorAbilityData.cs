using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "UltimateMeteor Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/UltimateMeteor")]
    public class UltimateMeteorAbilityData : GenericAbilityData<UltimateMeteorAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_UltimateMeteor;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_UltimateMeteor;
        }
    }

    [System.Serializable]
    public class UltimateMeteorAbilityLevel : AbilityLevel
    {
        [InspectorName("Khoảng cách giữa hai lần rơi (giây)")]
        [SerializeField] protected float meteorSpawnDelay;
        public float MeteorSpawnDelay => meteorSpawnDelay;

        [InspectorName("Độ lệch tối đa so với quái (mét)")]
        [SerializeField] protected float maxOffsetFromEnemy = 5f;
        public float MaxOffsetFromEnemy => maxOffsetFromEnemy;

        [InspectorName("Hệ số sát thương thiên thạch (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float meteorDamageMultiplier;
        public float MeteorDamageMultiplier => meteorDamageMultiplier;
    }
}