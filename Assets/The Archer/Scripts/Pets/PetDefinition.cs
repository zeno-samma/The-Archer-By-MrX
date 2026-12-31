using MrX.Abilities;
using UnityEngine;

namespace MrX.Pets
{
    [CreateAssetMenu(fileName = "ArcBornPet", menuName = "ArcBorn/Pets/Pet Definition")]
    public sealed class PetDefinition : ScriptableObject
    {
        [InspectorName("Tên thú cưng")]
        [SerializeField] private string displayName = "Freeze Spirit";
        [InspectorName("Chân dung")]
        [SerializeField] private Sprite portrait;
        [InspectorName("Kỹ năng chiến đấu")]
        [SerializeField] private FreezeSpiritAbilityData combatAbility;

        [Header("Food · Thức ăn")]
        [InspectorName("Số bánh ban đầu")]
        [SerializeField, Min(0)] private int startingCakes = 3;
        [InspectorName("Số bánh mỗi lần cho ăn")]
        [SerializeField, Min(1)] private int cakesPerFeeding = 1;

        [Header("Owner Bonuses · Chỉ số cộng cho chủ (%)")]
        [InspectorName("Cộng Sức công cho chủ (%)")]
        [SerializeField, Min(0)] private float attackBonus;
        [InspectorName("Cộng máu tối đa cho chủ (%)")]
        [SerializeField, Min(0)] private float maxHealthBonus;
        [InspectorName("Cộng tỉ lệ chí mạng cho chủ (điểm %)")]
        [SerializeField, Min(0)] private float criticalChanceBonus;
        [InspectorName("Cộng tốc độ chạy cho chủ (%)")]
        [SerializeField, Min(0)] private float movementSpeedBonus;

        public string DisplayName => displayName;
        public Sprite Portrait => portrait;
        public FreezeSpiritAbilityData CombatAbility => combatAbility;
        public int StartingCakes => Mathf.Max(0, startingCakes);
        public int CakesPerFeeding => Mathf.Max(1, cakesPerFeeding);
        public float AttackBonus => attackBonus;
        public float MaxHealthBonus => maxHealthBonus;
        public float CriticalChanceBonus => criticalChanceBonus;
        public float MovementSpeedBonus => movementSpeedBonus;
    }
}
