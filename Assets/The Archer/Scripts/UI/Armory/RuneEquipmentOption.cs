using System;
using MrX.Armory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class RuneEquipmentOption : MonoBehaviour, ISelectHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title, detail;
        [SerializeField] private GameObject selected;

        public Button Button => button;
        private Action<RuneEquipmentOption> onSelect;
        private Action<RuneEquipmentOption> onFocus;

        private void Awake() => button.onClick.AddListener(Select);

        public void Bind(EquipmentSlot slot, ItemData item, Action<RuneEquipmentOption> select,
            Action<RuneEquipmentOption> focus)
        {
            onSelect = select;
            onFocus = focus;
            icon.sprite = GameController.ArmoryManager?.GetItemTypeData(slot.ToItemType())?.ItemTypeIcon;
            icon.enabled = icon.sprite != null;
            title.text = slot.ToString();
            detail.text = item != null ? item.ItemName : "Empty equipment slot";
            SetSelected(false);
        }

        public void SetSelected(bool value) => selected.SetActive(value);

        private void Select() => onSelect?.Invoke(this);

        public void OnSelect(BaseEventData eventData) => onFocus?.Invoke(this);
    }
}
