using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Sniper Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Sniper")]
    public class SniperAbilityData : GenericAbilityData<SniperAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_Sniper;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_Sniper;
        }
    }

    [System.Serializable]
    public class SniperAbilityLevel : AbilityLevel
    {
        [InspectorName("Đường hệ số sát thương theo khoảng cách"), Tooltip("Trục ngang là khoảng cách tới quái, trục dọc là hệ số nhân sát thương.")]
        [SerializeField] protected AnimationCurve distanceDamageMultiplierCurve;
        public AnimationCurve DistanceDamageMultiplierCurve => distanceDamageMultiplierCurve;
    }
}