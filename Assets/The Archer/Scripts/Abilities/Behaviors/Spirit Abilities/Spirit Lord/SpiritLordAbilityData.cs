using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Spirit Lord Ability Data", menuName = "MrX Studio/Abilities/Spirit Abilities/Spirit Lord")]
    public class SpiritLordAbilityData : GenericAbilityData<SpiritLordAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Spirit_SpiritLord;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Spirit_SpiritLord;
        }
    }

    [System.Serializable]
    public class SpiritLordAbilityLevel : AbilityLevel
    {
        [InspectorName("Khoảng cách giữa hai lần đánh (giây)")]
        [SerializeField] protected float spiritAttackDelay = 2f;
        public float SpiritAttackDelay => spiritAttackDelay;

        [InspectorName("Hệ số sát thương tinh linh (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float spiritDamageMultiplier;
        public float SpiritDamageMultiplier => spiritDamageMultiplier;
    }
}