using UnityEngine;

namespace MrX.Abilities
{
    public class GenericAbilityData<T> : AbilityData where T : AbilityLevel
    {
        [InspectorName("Chỉ số từng cấp thẻ"), Tooltip("Dòng đầu là cấp 1. Nhận lại cùng thẻ thì chuyển sang dòng kế tiếp.")]
        [SerializeField] protected T[] levels;
        public override AbilityLevel[] Levels => levels;

        public virtual new T GetLevel(int index)
        {
            return levels[index];
        }
    }
}