using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Split Shot Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Split Shot")]
    public class SplitShotAbilityData : GenericAbilityData<SplitShotAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_SplitShot;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_SplitShot;
        }
    }

    [System.Serializable]
    public class SplitShotAbilityLevel : AbilityLevel
    {
        [InspectorName("Số mảnh tách ra")]
        [SerializeField] protected int splitArrowsCount;
        public int SplitArrowsCount => splitArrowsCount;

        [InspectorName("Hệ số sát thương mảnh tách (×)")]
        [SerializeField] protected float splitArrowDamageMultiplier;
        public float SplitArrowDamageMultiplier => splitArrowDamageMultiplier;
    }
}