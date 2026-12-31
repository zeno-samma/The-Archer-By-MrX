using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Rear Shot Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Rear Shot")]
    public class RearShotAbilityData : GenericAbilityData<RearShotAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_RearShot;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_RearShot;
        }
    }

    [System.Serializable]
    public class RearShotAbilityLevel : AbilityLevel
    {
        [InspectorName("Số mũi tên bắn ra sau")]
        [SerializeField, Min(1)] int backArrowsCount = 1;
        public int BackArrowsCount => backArrowsCount;

        [InspectorName("Hệ số sát thương mũi bắn sau (×)"), Tooltip("So với sát thương mũi tên chính.")]
        [SerializeField, Min(0.01f)] float backArrowsDamageMultiplier = 0.8f;
        public float BackArrowsDamageMultiplier => backArrowsDamageMultiplier;
    }
}

