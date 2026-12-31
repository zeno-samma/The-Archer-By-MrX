using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "SecondChance Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/SecondChance")]
    public class SecondChanceAbilityData : GenericAbilityData<SecondChanceAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_SecondChance;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_SecondChance;
        }
    }

    [System.Serializable]
    public class SecondChanceAbilityLevel : AbilityLevel
    {
        [InspectorName("Số lần hồi sinh")]
        [SerializeField] protected int revivesCount = 1;
        public int RevivesCount => revivesCount;
    }
}