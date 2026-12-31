using UnityEngine;

namespace MrX.UI
{
    [System.Serializable]
    public class WorldSpaceIndicatorData
    {
        [InspectorName("Loại chữ nổi")]
        [SerializeField] protected WorldSpaceTextType textType;
        [InspectorName("Mẫu chữ")]
        [SerializeField] protected GameObject textPrefab;

        [Header("Animation · Hoạt ảnh")]
        [InspectorName("Thời gian hiện (giây)")]
        [SerializeField] protected Float duration;

        [InspectorName("Kích thước lớn nhất (×)")]
        [Space]
        [SerializeField] protected Float maxScale;
        [InspectorName("Bay lên tối đa")]
        [SerializeField] protected Float maxY;
        [InspectorName("Lệch ngang tối đa")]
        [SerializeField] protected Float maxX;

        [InspectorName("Dời điểm xuất hiện theo chiều ngang")]
        [Space]
        [SerializeField] protected Float spawnPostionOffsetX;
        [InspectorName("Dời điểm xuất hiện theo chiều dọc")]
        [SerializeField] protected Float spawnPositionOffsetY;

        [InspectorName("Đường kích thước theo thời gian")]
        [Space]
        [SerializeField] protected AnimationCurve scaleCurve;
        [InspectorName("Đường di chuyển ngang theo thời gian")]
        [SerializeField] protected AnimationCurve xPositionCurve;
        [InspectorName("Đường di chuyển dọc theo thời gian")]
        [SerializeField] protected AnimationCurve yPositionCurve;

        public WorldSpaceTextType TextType => textType;
        public GameObject TextPrefab => textPrefab;

        public Float Duration => duration;

        public Float MaxScale => maxScale;
        public Float MaxX => maxX;
        public Float MaxY => maxY;

        public Float SpawnPostionOffsetX => spawnPostionOffsetX;
        public Float SpawnPositionOffsetY => spawnPositionOffsetY;

        public AnimationCurve ScaleCurve => scaleCurve;
        public AnimationCurve XPositionCurve => xPositionCurve;
        public AnimationCurve YPositionCurve => yPositionCurve;
    }
}