using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Diagonal Shot Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Diagonal Shot")]
    public class DiagonalShotAbilityData : GenericAbilityData<DiagonalShotAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_DiagonalShot;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_DiagonalShot;
        }
    }

    [System.Serializable]
    public class DiagonalShotAbilityLevel : AbilityLevel
    {
        [InspectorName("Số mũi tên chéo mỗi bên"), Tooltip("Đặt 1 thì bắn thêm 2 mũi, mỗi bên một mũi.")]
        [SerializeField, Min(1)] int diagonalArrowsCount = 1;
        public int DiagonalArrowsCount => diagonalArrowsCount;

        [InspectorName("Hệ số sát thương mũi chéo (×)"), Tooltip("So với sát thương mũi tên chính.")]
        [SerializeField, Min(0.01f)] float diagonalArrowsDamageMultiplier = 0.8f;
        public float DiagonalArrowsDamageMultiplier => diagonalArrowsDamageMultiplier;
    }
}