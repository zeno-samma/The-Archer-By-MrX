using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "GnomeForm Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/GnomeForm")]
    public class GnomeFormAbilityData : GenericAbilityData<GnomeFormAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_GnomeForm;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_GnomeForm;
        }
    }

    [System.Serializable]
    public class GnomeFormAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số kích thước nhân vật (×)")]
        [SerializeField] protected float playerSizeMultiplier = 1f;
        public float PlayerSizeMultiplier => playerSizeMultiplier;

        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier = 1f;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        [InspectorName("Hệ số tốc độ chạy (×)"), Tooltip("1 là giữ nguyên, 1.2 là chạy nhanh hơn 20%.")]
        [SerializeField] protected float movementSpeedMultiplier = 1f;
        public float MovementSpeedMultiplier => movementSpeedMultiplier;

        [InspectorName("Cộng tỉ lệ né tránh (điểm %)")]
        [SerializeField] protected int dodgeChancePercent = 8;
        public int DodgeChancePercent => dodgeChancePercent;
    }
}