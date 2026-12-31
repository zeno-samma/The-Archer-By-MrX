using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class StatData
    {
        [SerializeField, InspectorName("Loại chỉ số")] protected StatType statType;
        [SerializeField, InspectorName("Giá trị")] protected float value;
        [Tooltip("Tắt thì chỉ số vẫn có tác dụng nhưng không hiện ở bảng nâng cấp hero.")]
        [SerializeField, InspectorName("Hiện trong game")] protected bool isVisibleOnUI = false;

        public StatType StatType => statType;
        public float Value => value;
        public bool IsVisibleOnUI => isVisibleOnUI;

        internal StatData WithValue(float newValue) => new StatData
        {
            statType = statType,
            value = newValue,
            isVisibleOnUI = isVisibleOnUI
        };
    }
}
