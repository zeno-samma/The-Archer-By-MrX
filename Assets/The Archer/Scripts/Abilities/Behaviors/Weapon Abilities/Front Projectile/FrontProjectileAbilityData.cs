using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Front Projectile Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Front Projectile")]
    public class FrontProjectileAbilityData : GenericAbilityData<FrontProjectileAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_FrontProjectile;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_FrontProjectile;
        }
    }

    [System.Serializable]
    public class FrontProjectileAbilityLevel : AbilityLevel
    {
        [InspectorName("Số mũi tên thêm phía trước"), Tooltip("Đặt 1 thì mỗi lần bắn ra 2 mũi song song.")]
        [SerializeField, Min(1)] int additionalFrontArrowsCount = 1;
        public int AdditionalFrontArrowsCount => additionalFrontArrowsCount;

        [InspectorName("Hệ số sát thương mỗi mũi phía trước (×)")]
        [SerializeField, Min(0.01f)] float frontArrowsDamageMultiplier = 0.8f;
        public float FrontArrowsDamageMultiplier => frontArrowsDamageMultiplier;
    }
}