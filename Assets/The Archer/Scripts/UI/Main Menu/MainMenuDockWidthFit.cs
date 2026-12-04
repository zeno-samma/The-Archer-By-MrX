using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MainMenuDockWidthFit : MonoBehaviour
    {
        [SerializeField] private RectTransform tabRow;
        [SerializeField] private RectTransform primaryTab;
        [SerializeField, Min(0f)] private float edgeInset = 24f;
        [SerializeField, Min(.01f)] private float maximumScale = .74f;

        private void OnEnable() => PrepareLayout();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Fit();
        }

        internal void PrepareLayout()
        {
            if (!tabRow) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(tabRow);
            Fit();
        }

        internal void Fit()
        {
            if (!tabRow || tabRow.rect.width <= 0f) return;
            var dock = (RectTransform)transform;
            float available = dock.rect.width - 2f * edgeInset;
            if (available <= 0f) return;

            bool centerPrimary = primaryTab && primaryTab.parent == tabRow && primaryTab.gameObject.activeInHierarchy;
            float width = tabRow.rect.width;
            if (centerPrimary)
            {
                float center = tabRow.InverseTransformPoint(primaryTab.TransformPoint(primaryTab.rect.center)).x;
                // The wider side sets the scale when the two sides have different numbers of tabs.
                width = 2f * Mathf.Max(center - tabRow.rect.xMin, tabRow.rect.xMax - center);
            }

            Vector3 scale = Vector3.one * Mathf.Min(maximumScale, available / width);
            if (tabRow.localScale != scale) tabRow.localScale = scale;

            if (!centerPrimary) return;
            float primaryCenter = dock.InverseTransformPoint(primaryTab.TransformPoint(primaryTab.rect.center)).x;
            float shift = dock.rect.center.x - primaryCenter;
            if (Mathf.Abs(shift) > .01f) tabRow.anchoredPosition += Vector2.right * shift;
        }
    }
}
