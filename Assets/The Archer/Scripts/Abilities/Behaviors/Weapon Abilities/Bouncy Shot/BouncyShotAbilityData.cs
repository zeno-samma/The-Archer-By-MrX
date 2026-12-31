using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Bouncy Shot Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Bouncy Shot")]
    public class BouncyShotAbilityData : GenericAbilityData<BouncyShotAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_BouncyShot;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_BouncyShot;
        }
    }

    [System.Serializable]
    public class BouncyShotAbilityLevel : AbilityLevel
    {
        [InspectorName("Số lần bật tường")]
        [SerializeField, Min(1)] protected int bouncesCount = 1;
        public int BouncesCount => bouncesCount;

        [InspectorName("Hệ số sát thương sau mỗi lần bật (×)"), Tooltip("Nhỏ hơn 1 thì càng bật càng yếu.")]
        [SerializeField, Min(0.01f)] protected float eachBounceDamageMultiplier = 1f;
        public float EachBounceDamageMultiplier => eachBounceDamageMultiplier;
    }
}