using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class InventoryWorkshopRow : MonoBehaviour, ISelectHandler
    {
        [SerializeField] private Button rowButton;
        [SerializeField] private Image itemIcon;
        [SerializeField] private Image rarityFrame;
        [SerializeField] private TMP_Text titleText, detailText, actionText;
        [SerializeField] private GameObject selectedMarker;
        [SerializeField] private GameObject protectedMarker, emptyMarker, selectedBackground;

        private Action toggle;
        private Action<RectTransform> reveal;
        private bool protectedItem, salvage;
        internal Button Selectable => rowButton;

        private void Awake() => rowButton.onClick.AddListener(() => toggle?.Invoke());

        internal void Bind(Sprite icon, Sprite frame, string title, string detail, string action, bool selected, Action onToggle,
            Action<RectTransform> onSelect, bool salvage = false, bool protectedItem = false)
        {
            this.salvage = salvage;
            this.protectedItem = protectedItem;
            toggle = onToggle;
            reveal = onSelect;
            rowButton.interactable = onToggle != null;
            itemIcon.sprite = icon;
            // A reused row showing gold or materials falls back to its authored frame.
            if (rarityFrame != null) rarityFrame.overrideSprite = frame;
            itemIcon.enabled = icon != null;
            titleText.text = title;
            detailText.text = detail;
            actionText.text = action;
            SetSelected(selected);
        }

        internal void SetSelected(bool selected)
        {
            selectedMarker.SetActive(selected);
            if (selectedBackground) selectedBackground.SetActive(selected);
            if (protectedMarker) protectedMarker.SetActive(protectedItem && !selected);
            if (emptyMarker) emptyMarker.SetActive(salvage && !protectedItem && !selected);
        }

        public void OnSelect(BaseEventData eventData) => reveal?.Invoke((RectTransform)transform);
    }
}
