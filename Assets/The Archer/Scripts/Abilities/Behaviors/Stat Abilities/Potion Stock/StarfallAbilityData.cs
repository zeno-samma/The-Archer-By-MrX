using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Starfall Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Starfall")]
    public class StarfallAbilityData : GenericAbilityData<StarfallAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_Starfall;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_Starfall;
        }
    }

    [System.Serializable]
    public class StarfallAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số thời gian chờ sao rơi (×)"), Tooltip("Nhỏ hơn 1 thì sao xuất hiện dày hơn.")]
        [SerializeField] protected float starsSpawnIntervalMultiplier = 0.75f;
        public float StarsSpawnIntervalMultiplier => starsSpawnIntervalMultiplier;
    }
}