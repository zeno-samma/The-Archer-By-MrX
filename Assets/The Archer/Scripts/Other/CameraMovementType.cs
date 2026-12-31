using UnityEngine;

namespace MrX
{
    public enum CameraMovementType
    {
        [InspectorName("Free · Tự do theo nhân vật")] Free,
        [InspectorName("Fixed · Đứng yên")] Fixed,
        [InspectorName("Line · Theo một đường")] Line,
        [InspectorName("Polygon · Trong một vùng")] Polygon
    }
}