using System;
using System.Collections.Generic;
using MrX.Armory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentRuneSocketPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private SlotView[] sockets;

        private EquipmentSlot? equipmentSlot;
        private RuneSocketPicker picker;
        private RectTransform popupRoot;
        private Action<int> onSocketSelected;

        public bool IsPickerOpen => picker != null && picker.gameObject.activeSelf;

        private void Awake()
        {
            for (int index = 0; index < sockets.Length; index++)
            {
                int socket = index;
                sockets[index].Init(() => OpenSocket(socket));
            }
        }

        public void Bind(EquipmentSlot slot, RectTransform owner)
        {
            if (equipmentSlot != slot || onSocketSelected != null) Clear();
            equipmentSlot = slot;
            popupRoot = owner;
            Render(null, -1);
        }

        public void BindForSelection(EquipmentSlot slot, RuneData rune, int selected, Action<int> onSelect)
        {
            if (equipmentSlot != slot || onSocketSelected == null) Clear();
            equipmentSlot = slot;
            onSocketSelected = onSelect;
            Render(rune, selected);
        }

        public void CollectAvailableButtons(List<Button> buttons)
        {
            foreach (var socket in sockets)
                if (socket.Button.interactable) buttons.Add(socket.Button);
        }

        public void Clear()
        {
            TryClosePicker();
            onSocketSelected = null;
            equipmentSlot = null;
            popupRoot = null;
        }

        private void OnEnable() => EquipmentRuneSockets.Changed += OnSocketsChanged;

        private void OnDisable()
        {
            EquipmentRuneSockets.Changed -= OnSocketsChanged;
            Clear();
        }

        private void OnSocketsChanged(EquipmentSlot slot)
        {
            if (equipmentSlot == slot && onSocketSelected == null) Render(null, -1);
        }

        public bool TryClosePicker()
        {
            if (!IsPickerOpen) return false;
            picker.Close();
            return true;
        }

        private void OpenSocket(int index)
        {
            if (!sockets[index].Button.interactable || !equipmentSlot.HasValue) return;
            if (onSocketSelected != null)
            {
                onSocketSelected(index);
                return;
            }

            if (EnsurePicker()) picker.OpenSlot(equipmentSlot.Value, index, sockets[index].Button);
        }

        private bool EnsurePicker()
        {
            if (picker != null) return true;
            var prefab = Resources.Load<GameObject>("Rune Socket Picker");
            if (popupRoot == null || prefab == null || !prefab.TryGetComponent(out RuneSocketPicker view)) return false;
            picker = Instantiate(view, popupRoot, false);
            return true;
        }

        private void Render(RuneData rune, int selected)
        {
            if (!equipmentSlot.HasValue) return;
            EquipmentSlot slot = equipmentSlot.Value;
            int unlocked = EquipmentRuneSockets.GetUnlockedCount(slot);
            title.text = $"Rune sockets {unlocked}/{EquipmentRuneSockets.MaxSockets}";

            for (int index = 0; index < sockets.Length; index++)
            {
                string runeId = EquipmentRuneSockets.GetRuneId(slot, index);
                bool nextSocket = onSocketSelected == null && unlocked > 0 && index == unlocked;
                bool available = onSocketSelected == null ? index < unlocked || nextSocket
                    : EquipmentRuneSockets.CanSocket(slot, index, rune);
                sockets[index].Bind(index < unlocked, available, index == selected, nextSocket, runeId);
            }
        }

        [Serializable]
        private sealed class SlotView
        {
            [SerializeField] private Button button;
            [SerializeField] private Image icon;
            [SerializeField] private GameObject locked;
            [SerializeField] private TMP_Text level;

            public Button Button => button;
            private Color originalColor;

            public void Init(UnityEngine.Events.UnityAction onClick)
            {
                originalColor = button.image.color;
                button.onClick.AddListener(onClick);
            }

            public void Bind(bool unlocked, bool available, bool selected, bool nextSocket, string runeId)
            {
                button.interactable = available;
                button.image.color = selected ? new Color(1f, .79f, .35f) : originalColor;
                locked.SetActive(!unlocked && runeId == null);
                icon.sprite = RuneInventory.Find(runeId)?.Icon;
                icon.gameObject.SetActive(icon.sprite != null);
                level.gameObject.SetActive(nextSocket || (runeId != null && icon.sprite == null));
                level.text = nextSocket ? EquipmentRuneSockets.HammerCost.ToString() : "?";
            }
        }
    }
}
