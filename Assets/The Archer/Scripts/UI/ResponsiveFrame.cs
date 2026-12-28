using System;
using UnityEngine;
using Screen = UnityEngine.Device.Screen;

namespace MrX.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    [DefaultExecutionOrder(-90)]
    public sealed class ResponsiveFrame : MonoBehaviour
    {
        [Serializable]
        private struct Region
        {
            public RectTransform frame;
            [Min(0)] public float designWidth;
            [Min(0)] public float minimumHeight;
            public RectTransform fullScreenBackdrop;
            public PageBackdrop[] pageBackdrops;
        }

        [Serializable]
        private struct PageBackdrop
        {
            public RectTransform target;
            [Min(0), Tooltip("Zero stretches to the display. A positive width/height ratio covers it, cropping around the pivot.")]
            public float aspectRatio;
        }

        [Serializable]
        private struct VerticalPin
        {
            public RectTransform target;
            public RectTransform frame;
            [Range(0, 1)] public float heightFraction;
            public float minimum;
            public float maximum;
            public float offset;
        }

        [SerializeField] private Region[] regions = Array.Empty<Region>();
        [SerializeField] private VerticalPin[] pins = Array.Empty<VerticalPin>();

        private RectTransform canvasRect;
        private Rect previousSafeArea;
        private Vector2Int previousPixels;
        private Vector2 previousCanvasSize;
        private bool applied;

        private void OnEnable()
        {
            canvasRect = (RectTransform)transform;
            applied = false;
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            var pixels = new Vector2Int(Screen.width, Screen.height);
            if (pixels.x <= 0 || pixels.y <= 0) return;

            var size = canvasRect.rect.size;
            if (size.x <= 0 || size.y <= 0) return;

            var safeArea = Screen.safeArea;
            if (applied && pixels == previousPixels && safeArea == previousSafeArea && size == previousCanvasSize) return;

            applied = true;
            previousPixels = pixels;
            previousSafeArea = safeArea;
            previousCanvasSize = size;

            ApplyLayout(pixels, safeArea, size);
        }

        private void ApplyLayout(Vector2Int pixels, Rect safeArea, Vector2 size)
        {
            var normalized = SafeAreaManager.Normalize(safeArea, pixels);
            var safe = new Rect(Vector2.Scale(normalized.position, size), Vector2.Scale(normalized.size, size));
            foreach (var region in regions)
            {
                if (!region.frame) continue;
                float scale = region.designWidth > 0 && region.minimumHeight > 0
                    ? FitScale(safe.size, region.designWidth, region.minimumHeight) : 1;
                Vector2 visibleSize = region.designWidth > 0 && region.minimumHeight > 0
                    ? new Vector2(region.designWidth * scale, safe.height) : safe.size;
                Place(region.frame, safe.center, visibleSize / scale);
                region.frame.localScale = Vector3.one * scale;

                // Keep controls in the safe frame. Backdrops cover the display but travel
                // with their page during transitions, even when the insets are asymmetric.
                Vector2 origin = (visibleSize * .5f - safe.center) / scale;
                Vector2 display = size / scale;
                if (region.fullScreenBackdrop)
                    Place(region.fullScreenBackdrop, origin + display * .5f, display);

                if (region.pageBackdrops == null) continue;
                foreach (var backdrop in region.pageBackdrops)
                {
                    var target = backdrop.target;
                    if (!target) continue;
                    var cover = display;
                    if (backdrop.aspectRatio > 0)
                    {
                        cover.x = Mathf.Max(display.x, display.y * backdrop.aspectRatio);
                        cover.y = Mathf.Max(display.y, display.x / backdrop.aspectRatio);
                    }

                    target.anchorMin = target.anchorMax = Vector2.zero;
                    target.sizeDelta = cover;
                    target.anchoredPosition = origin + Vector2.Scale(display, target.pivot);
                }
            }

            foreach (var pin in pins)
                PlacePin(pin, pin.target, pin.frame);
        }

        private static void PlacePin(VerticalPin pin, RectTransform target, RectTransform frame)
        {
            if (!frame || !target) return;
            var frameRect = frame.rect;
            float height = Mathf.Clamp(frameRect.height * pin.heightFraction, pin.minimum, pin.maximum) + pin.offset;
            Vector3 world = frame.TransformPoint(new Vector3(frameRect.center.x, frameRect.yMin + height, 0));
            var position = target.localPosition;
            position.y = target.parent.InverseTransformPoint(world).y;
            target.localPosition = position;
        }

        private static float FitScale(Vector2 available, float designWidth, float minimumHeight) =>
            Mathf.Min(available.x / designWidth, available.y / minimumHeight);

#if UNITY_EDITOR
        public void ApplyPreviewLayout(Vector2Int pixels, Rect safeArea) =>
            ApplyLayout(pixels, safeArea, ((RectTransform)transform).rect.size);

        public bool TryGetPreviewSize(Transform content, Vector2 available, out Vector2 size)
        {
            foreach (var region in regions)
            {
                if (!region.frame || !content.IsChildOf(region.frame) || region.designWidth <= 0 || region.minimumHeight <= 0)
                    continue;

                size = new Vector2(region.designWidth, available.y / FitScale(available, region.designWidth, region.minimumHeight));
                return true;
            }

            size = default;
            return false;
        }

        public void ApplyPreviewPins(Func<RectTransform, RectTransform> findClone)
        {
            foreach (var pin in pins)
                PlacePin(pin, findClone(pin.target), findClone(pin.frame));
        }
#endif

        // Coordinates are measured from the parent's lower-left corner.
        internal static void Place(RectTransform target, Vector2 center, Vector2 size)
        {
            target.anchorMin = target.anchorMax = Vector2.zero;
            target.pivot = Vector2.one * .5f;
            target.sizeDelta = size;
            target.anchoredPosition = center;
        }
    }
}
