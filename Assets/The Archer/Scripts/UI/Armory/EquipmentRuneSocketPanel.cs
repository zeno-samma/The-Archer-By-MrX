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

        private ItemData item;
        private ItemSaveData save;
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

        public void Bind(ItemData data, ItemSaveData saveData, RectTransform owner)
        {
            if (item != data || save != saveData) Clear();
            item = data;
            save = saveData;
            popupRoot = owner;
            Render(null, -1);
        }

        public void BindForSelection(ItemData data, ItemSaveData saveData, RuneData rune, int selected,
            Action<int> onSelect)
        {
            item = data;
            save = saveData;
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
            item = null;
            save = null;
        }

        private void OnDisable() => Clear();

        public bool TryClosePicker()
        {
            if (!IsPickerOpen) return false;
            picker.Close();
            return true;
        }

        private void OpenSocket(int index)
        {
            if (index >= EquipmentRuneSockets.GetUnlockedCount(item, save)) return;

            if (onSocketSelected != null)
            {
                if (sockets[index].Button.interactable) onSocketSelected(index);
                return;
            }

            if (picker == null)
            {
                var prefab = Resources.Load<GameObject>("Rune Socket Picker");
                if (prefab == null || !prefab.TryGetComponent(out RuneSocketPicker view)) return;
                picker = Instantiate(view, popupRoot, false);
            }

            picker.Open(item, index, EquipmentRuneSockets.GetRuneId(save, index), sockets[index].Button,
                rune => Commit(EquipmentRuneSockets.TrySocket(item, save, index, rune)),
                () => Commit(EquipmentRuneSockets.TryRemove(item, save, index)));
        }

        private bool Commit(bool changed)
        {
            if (!changed) return false;
            GameController.SaveManager.Save(false);
            Render(null, -1);
            return true;
        }

        private void Render(RuneData rune, int selected)
        {
            int unlocked = EquipmentRuneSockets.GetUnlockedCount(item, save);
            title.text = $"Rune sockets {unlocked}/{EquipmentRuneSockets.MaxSockets}";

            for (int index = 0; index < sockets.Length; index++)
            {
                string runeId = EquipmentRuneSockets.GetRuneId(save, index);
                bool available = onSocketSelected == null ? index < unlocked
                    : EquipmentRuneSockets.CanSocket(item, save, index, rune);
                sockets[index].Bind(index < unlocked, available, index == selected,
                    EquipmentRuneSockets.GetRequiredLevel(item, index), runeId);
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

            public void Bind(bool unlocked, bool available, bool selected, int requiredLevel, string runeId)
            {
                button.interactable = available;
                button.image.color = selected ? new Color(1f, .79f, .35f) : originalColor;
                locked.SetActive(!unlocked);
                icon.sprite = unlocked ? RuneInventory.Find(runeId)?.Icon : null;
                icon.gameObject.SetActive(icon.sprite != null);
                level.gameObject.SetActive(!unlocked || (runeId != null && icon.sprite == null));
                level.text = unlocked ? "?" : requiredLevel > 0 ? $"Lv.{requiredLevel}" : "Locked";
            }
        }
    }
}
