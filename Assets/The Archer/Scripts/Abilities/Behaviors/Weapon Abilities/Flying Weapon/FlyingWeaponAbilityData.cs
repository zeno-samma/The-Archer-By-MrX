using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Flying Weapon Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Flying Weapon")]
    public class FlyingWeaponAbilityData : GenericAbilityData<FlyingWeaponAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_FlyingWeapon;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_FlyingWeapon;
        }
    }

    [System.Serializable]
    public class FlyingWeaponAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier = 0.6f;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier = 0.6f;
        public float AttackDamageMultiplier => attackDamageMultiplier;
    }
}