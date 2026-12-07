using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class StageBossLootPanelLayout : UIBehaviour, ILayoutElement
    {
        [SerializeField] private ScrollRect rewards;
        [SerializeField] private TMP_Text emptyState;
        [SerializeField, Min(0f)] private float minimumViewportHeight = 124f;
        [SerializeField, Min(0f)] private float maximumPanelHeight = 1180f;
        [SerializeField, Min(0f)] private float screenMargin = 44f;

        public float minWidth => -1f;
        public float maxWidth => -1f;
        public float preferredWidth => -1f;
        public float flexibleWidth => -1f;
        public float minHeight => -1f;
        public float maxHeight => -1f;
        public float preferredHeight { get; private set; }
        public float flexibleHeight => -1f;
        public int layoutPriority => 1;

        public void CalculateLayoutInputHorizontal() { }

        public void CalculateLayoutInputVertical()
        {
            var panel = (RectTransform)transform;
            if (!rewards || !rewards.viewport || !rewards.content || panel.parent is not RectTransform root)
            {
                preferredHeight = -1f;
                return;
            }

            // The viewport stretches vertically, so this difference is the authored space for the header and footer.
            float frameHeight = panel.rect.height - rewards.viewport.rect.height;
            float contentHeight = LayoutUtility.GetPreferredHeight(rewards.content);
            if (emptyState && emptyState.isActiveAndEnabled)
                contentHeight = Mathf.Max(contentHeight, emptyState.preferredHeight);

            float available = root.rect.height - 2f * screenMargin;
            float cap = Mathf.Max(frameHeight, Mathf.Min(maximumPanelHeight, available));
            preferredHeight = Mathf.Min(frameHeight + Mathf.Max(minimumViewportHeight, contentHeight), cap);
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
        }
#endif
    }
}
