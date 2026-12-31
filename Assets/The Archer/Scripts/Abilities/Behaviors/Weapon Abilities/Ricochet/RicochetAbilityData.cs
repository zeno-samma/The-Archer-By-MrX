using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Ricochet Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Ricochet")]
    public class RicochetAbilityData : GenericAbilityData<RicochetAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_Ricochet;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_Ricochet;
        }
    }

    [System.Serializable]
    public class RicochetAbilityLevel : AbilityLevel
    {
        [InspectorName("Số lần nảy sang quái khác")]
        [SerializeField] protected int arrowRicochetCount;
        public int ArrowRicochetCount => arrowRicochetCount;

        [InspectorName("Hệ số sát thương sau mỗi lần nảy (×)"), Tooltip("Nhỏ hơn 1 thì càng nảy càng yếu.")]
        [SerializeField] protected float eachRicochetDamageMultiplier;
        public float EachRicochetDamageMultiplier => eachRicochetDamageMultiplier;
    }
}