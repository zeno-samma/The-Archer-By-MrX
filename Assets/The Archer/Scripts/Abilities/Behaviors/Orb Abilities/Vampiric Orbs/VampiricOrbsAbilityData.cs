using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Vampiric Orbs Ability Data", menuName = "MrX Studio/Abilities/Orb Abilities/Vampiric Orbs")]
    public class VampiricOrbsAbilityData : GenericAbilityData<VampiricOrbsAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Orb_VampiricOrbs;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Orb_VampiricOrbs;
        }
    }

    [System.Serializable]
    public class VampiricOrbsAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số sát thương quả cầu (×)"), Tooltip("Nhân với Sức công của người chơi.")]
        [SerializeField] protected float orbDamageMultiplier;
        public float OrbDamageMultiplier => orbDamageMultiplier;

        [InspectorName("Phần sát thương chuyển thành máu"), Tooltip("Ví dụ 0.1 là hồi máu bằng 10% sát thương quả cầu gây ra.")]
        [SerializeField] protected float vampirismMultiplier;
        public float VampirismMultiplier => vampirismMultiplier;
    }
}