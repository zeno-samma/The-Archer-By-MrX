using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Multi Shot Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Multi Shot")]
    public class MultiShotAbilityData : GenericAbilityData<MultiShotAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_MultiShot;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_MultiShot;
        }
    }

    [System.Serializable] 
    public class MultiShotAbilityLevel : AbilityLevel
    {
        [InspectorName("Số loạt bắn thêm"), Tooltip("Đặt 1 thì mỗi lần bắn ra 2 loạt liên tiếp.")]
        [SerializeField] protected int additionalShotsCount = 1;
        public int AdditionalShotsCount => additionalShotsCount;

        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier = 0.8f;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier = 0.8f;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;
    }
}