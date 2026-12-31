using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "MeteorRain Ability Data", menuName = "MrX Studio/Abilities/Elemental Abilities/MeteorRain")]
    public class MeteorRainAbilityData : GenericAbilityData<MeteorRainAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Elemental_MeteorRain;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Elemental_MeteorRain;
        }
    }

    [System.Serializable]
    public class MeteorRainAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số thời gian chờ thiên thạch (×)"), Tooltip("Nhỏ hơn 1 thì rơi dày hơn.")]
        [SerializeField] protected float meteorSpawnDelayMultiplier;
        public float MeteorSpawnDelayMultiplier => meteorSpawnDelayMultiplier;
    }
}