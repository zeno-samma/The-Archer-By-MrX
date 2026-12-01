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
            Action<int> onSelect, RectTransform owner)
        {
            if (item != data || save != saveData) Clear();
            item = data;
            save = saveData;
            onSocketSelected = onSelect;
            popupRoot = owner;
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
            if (!sockets[index].Button.interactable) return;

            int unlocked = EquipmentRuneSockets.GetUnlockedCount(item, save);
            if (index == unlocked && unlocked > 0)
            {
                if (!EnsurePicker()) return;
                picker.OpenUnlock(item, save, index, sockets[index].Button, () =>
                {
                    if (!EquipmentRuneSockets.TryUnlockNext(item, save, index)) return false;
                    if (onSocketSelected != null) onSocketSelected(index);
                    else Render(null, -1);
                    return true;
                });
                return;
            }

            if (onSocketSelected != null)
            {
                onSocketSelected(index);
                return;
            }

            string runeId = EquipmentRuneSockets.GetRuneId(save, index);
            if (runeId == null && (index >= unlocked ||
                !EquipmentRuneSockets.IsEquipped(item, save))) return;

            if (!EnsurePicker()) return;

            picker.Open(item, index, runeId, sockets[index].Button,
                rune => Commit(EquipmentRuneSockets.TrySocket(item, save, index, rune)),
                () => Commit(EquipmentRuneSockets.TryRemove(item, save, index)));
        }

        private bool EnsurePicker()
        {
            if (picker != null) return true;
            var prefab = Resources.Load<GameObject>("Rune Socket Picker");
            if (popupRoot == null || prefab == null || !prefab.TryGetComponent(out RuneSocketPicker view)) return false;
            picker = Instantiate(view, popupRoot, false);
            return true;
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
            bool canAddRune = onSocketSelected == null && EquipmentRuneSockets.IsEquipped(item, save);
            title.text = $"Rune sockets {unlocked}/{EquipmentRuneSockets.MaxSockets}";

            for (int index = 0; index < sockets.Length; index++)
            {
                string runeId = EquipmentRuneSockets.GetRuneId(save, index);
                bool nextSocket = unlocked > 0 && index == unlocked;
                bool available = nextSocket || (onSocketSelected == null ? runeId != null || (index < unlocked && canAddRune)
                    : EquipmentRuneSockets.CanSocket(item, save, index, rune));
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
