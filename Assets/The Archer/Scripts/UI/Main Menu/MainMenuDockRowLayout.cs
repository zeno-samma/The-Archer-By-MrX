using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class MainMenuDockRowLayout : LayoutGroup
    {
        [SerializeField] private Vector2 tabSize = new(300f, 300f);
        [SerializeField] private Vector2 journeySize = new(338f, 330f);
        [SerializeField] private float m_Spacing = -20f;

        private RectTransform journeyTab;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            journeyTab = null;
            int index = rectChildren.FindIndex(child => child.TryGetComponent<MainMenuDockItemBehavior>(out var item) &&
                item.PageType == MainMenuPageType.Stages);
            if (index >= 0)
            {
                journeyTab = rectChildren[index];
                rectChildren.RemoveAt(index);
                rectChildren.Insert((rectChildren.Count + 1) / 2, journeyTab);
            }

            float width = padding.horizontal + Mathf.Max(0, rectChildren.Count - 1) * m_Spacing;
            foreach (var child in rectChildren)
                width += GetTabSize(child).x;
            SetLayoutInputForAxis(width, width, width, 0, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            float height = 0f;
            foreach (var child in rectChildren)
                height = Mathf.Max(height, GetTabSize(child).y);
            height += padding.vertical;
            SetLayoutInputForAxis(height, height, height, 0, 1);
        }

        public override void SetLayoutHorizontal()
        {
            float offset = GetStartOffset(0, preferredWidth - padding.horizontal);
            foreach (var child in rectChildren)
            {
                float width = GetTabSize(child).x;
                SetChildAlongAxis(child, 0, offset, width);
                offset += width + m_Spacing;
            }
        }

        public override void SetLayoutVertical()
        {
            foreach (var child in rectChildren)
            {
                float height = GetTabSize(child).y;
                SetChildAlongAxis(child, 1, GetStartOffset(1, height), height);
            }

            var fit = GetComponentInParent<MainMenuDockWidthFit>();
            if (fit != null && fit.isActiveAndEnabled) fit.Fit();
        }

        private Vector2 GetTabSize(RectTransform tab) => tab == journeyTab ? journeySize : tabSize;
    }
}
