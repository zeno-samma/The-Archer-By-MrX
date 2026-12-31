using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Piercing Strike Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Piercing Strike")]
    public class PiercingStrikeAbilityData : GenericAbilityData<PiercingStrikeAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_PiercingStrike;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_PiercingStrike;
        }
    }

    [System.Serializable]
    public class PiercingStrikeAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương mũi tên (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float arrowDamageMultiplier;
        public float ArrowDamageMultiplier => arrowDamageMultiplier;
    }
}