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
        [SerializeField] private TMP_Text titleText, detailText, actionText;
        [SerializeField] private GameObject selectedMarker;

        private Action toggle;
        private Action<RectTransform> reveal;
        internal Button Selectable => rowButton;

        private void Awake() => rowButton.onClick.AddListener(() => toggle?.Invoke());

        internal void Bind(Sprite icon, string title, string detail, string action, bool selected, Action onToggle,
            Action<RectTransform> onSelect)
        {
            toggle = onToggle;
            reveal = onSelect;
            rowButton.interactable = onToggle != null;
            itemIcon.sprite = icon;
            itemIcon.enabled = icon != null;
            titleText.text = title;
            detailText.text = detail;
            actionText.text = action;
            SetSelected(selected);
        }

        internal void SetSelected(bool selected) => selectedMarker.SetActive(selected);

        public void OnSelect(BaseEventData eventData) => reveal?.Invoke((RectTransform)transform);
    }
}
