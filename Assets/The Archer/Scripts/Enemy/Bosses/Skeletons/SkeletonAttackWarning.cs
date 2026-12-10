using UnityEngine;

namespace MrX.Enemy
{
    public sealed class SkeletonAttackWarning : MonoBehaviour
    {
        private const int ArcSegments = 24;
        private const float FloorOffset = 0.085f;

        [SerializeField] private LineRenderer[] outlines;
        [SerializeField] private Color color = new Color(1f, 0.28f, 0.12f, 1f);

        private int visibleCount;

        public void ShowCircle(Vector3 center, float radius, float floorHeight = 0f)
        {
            var line = AddOutline(ArcSegments);
            if (line == null) return;
            for (int i = 0; i < ArcSegments; i++)
            {
                float angle = i * 360f / ArcSegments;
                line.SetPosition(i, OnFloor(center + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius, floorHeight));
            }
        }

        public void ShowSector(Vector3 origin, Vector3 direction, float radius, float halfAngle) =>
            ShowSector(origin, direction, radius, halfAngle, 0f);

        public void ShowSector(Vector3 origin, Vector3 direction, float radius, float halfAngle, float floorHeight)
        {
            var line = AddOutline(ArcSegments + 2);
            if (line == null) return;
            line.SetPosition(0, OnFloor(origin, floorHeight));
            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)ArcSegments);
                line.SetPosition(i + 1, OnFloor(origin + Quaternion.Euler(0, angle, 0) * direction * radius, floorHeight));
            }
        }

        public void ShowLane(Vector3 origin, Vector3 end, float halfWidth, float floorHeight = 0f)
        {
            var side = Vector3.Cross(Vector3.up, (end - origin).normalized) * halfWidth;
            var line = AddOutline(4);
            if (line == null) return;
            line.SetPosition(0, OnFloor(origin - side, floorHeight));
            line.SetPosition(1, OnFloor(origin + side, floorHeight));
            line.SetPosition(2, OnFloor(end + side, floorHeight));
            line.SetPosition(3, OnFloor(end - side, floorHeight));
        }

        public void SetIntensity(float intensity)
        {
            Color tint = Color.Lerp(color, Color.white, intensity);
            for (int i = 0; i < visibleCount; i++)
            {
                outlines[i].startColor = tint;
                outlines[i].endColor = tint;
            }
        }

        public void Hide()
        {
            while (visibleCount > 0)
            {
                var line = outlines[--visibleCount];
                if (line != null) line.enabled = false;
            }
        }

        private LineRenderer AddOutline(int pointCount)
        {
            if (outlines == null || visibleCount >= outlines.Length) return null;
            var line = outlines[visibleCount];
            if (line == null) return null;
            visibleCount++;
            line.positionCount = pointCount;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, color.a * 0.68f);
            line.enabled = true;
            return line;
        }

        private static Vector3 OnFloor(Vector3 point, float floorHeight = 0f)
        {
            point.y = floorHeight + FloorOffset;
            return point;
        }
    }
}
