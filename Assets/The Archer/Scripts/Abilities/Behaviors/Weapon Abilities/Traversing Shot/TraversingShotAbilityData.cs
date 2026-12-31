using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "TraversingShot Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/TraversingShot")]
    public class TraversingShotAbilityData : GenericAbilityData<TraversingShotAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_TraversingShot;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_TraversingShot;
        }
    }

    [System.Serializable]
    public class TraversingShotAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier = 1.25f;
        public float AttackDamageMultiplier => attackDamageMultiplier;
    }
}