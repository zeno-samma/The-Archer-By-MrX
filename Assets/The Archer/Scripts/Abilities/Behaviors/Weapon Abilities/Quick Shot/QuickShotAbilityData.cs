using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Quick Shot Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Quick Shot")]
    public class QuickShotAbilityData : GenericAbilityData<QuickShotAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_QuickShot;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_QuickShot;
        }
    }

    [System.Serializable]
    public class QuickShotAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Hệ số cỡ đạn (×)"), Tooltip("1 là giữ nguyên.")]
        [SerializeField] protected float arrowSizeMultiplier;
        public float ArrowSizeMultiplier => arrowSizeMultiplier;

        [InspectorName("Góc tản đạn (độ)"), Tooltip("Càng lớn thì đạn bay càng lệch hướng ngắm.")]
        [SerializeField] protected int arrowSpreadAngle;
        public int ArrowSpreadAngle => arrowSpreadAngle;
    }
}