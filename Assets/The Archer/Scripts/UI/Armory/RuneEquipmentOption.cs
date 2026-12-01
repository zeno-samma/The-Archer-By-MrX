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
        public ItemData Item { get; private set; }
        public ItemSaveData Save { get; private set; }

        private Action<RuneEquipmentOption> onSelect;
        private Action<RuneEquipmentOption> onFocus;

        private void Awake() => button.onClick.AddListener(Select);

        public void Bind(ItemData item, ItemSaveData save, Action<RuneEquipmentOption> select,
            Action<RuneEquipmentOption> focus)
        {
            Item = item;
            Save = save;
            onSelect = select;
            onFocus = focus;
            icon.sprite = item.Icon;
            title.text = item.ItemName;
            detail.text = $"Level {save.Level + 1}";
            SetSelected(false);
        }

        public void SetSelected(bool value) => selected.SetActive(value);

        private void Select() => onSelect?.Invoke(this);

        public void OnSelect(BaseEventData eventData) => onFocus?.Invoke(this);
    }
}
