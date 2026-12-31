using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Bullseye Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Bullseye")]
    public class BullseyeAbilityData : GenericAbilityData<BullseyeAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_Bullseye;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_Bullseye;
        }
    }

    [System.Serializable]
    public class BullseyeAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier = 1.25f;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Độ hút mũi tên về phía quái"), Tooltip("Càng lớn thì mũi tên tự bẻ hướng vào quái càng mạnh.")]
        [SerializeField] protected float magnetismMultiplier = 1.25f;
        public float MagnetismMultiplier => magnetismMultiplier;
    }
}