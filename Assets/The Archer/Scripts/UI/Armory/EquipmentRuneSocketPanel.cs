using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Localization;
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
        private bool previewLocked;

        public bool IsPickerOpen => picker != null && picker.gameObject.activeSelf;

        private void Awake()
        {
            for (int index = 0; index < sockets.Length; index++)
            {
                int socket = index;
                sockets[index].Init(() => OpenSocket(socket));
            }
        }

        public void Bind(EquipmentSlot slot, RectTransform owner, bool previewLocked = false)
        {
            if (equipmentSlot != slot || onSocketSelected != null || this.previewLocked != previewLocked) Clear();
            equipmentSlot = slot;
            popupRoot = owner;
            this.previewLocked = previewLocked;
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
            previewLocked = false;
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
            if (IsPickerOpen || !sockets[index].Button.interactable || !equipmentSlot.HasValue) return;
            if (onSocketSelected != null)
            {
                onSocketSelected(index);
                return;
            }

            if (EnsurePicker()) picker.OpenSlot(equipmentSlot.Value, index, sockets[index].Button, previewLocked);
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
            int max = RuneBalanceSettings.MaxSocketsPerSlot;
            int nextHammerCost = EquipmentRuneSockets.GetUnlockHammerCost(unlocked);
            title.text = EquipmentRuneSockets.GetAccessMessage(slot) ??
                string.Format(MenuLanguage.Text("Rune sockets {0}/{1}"), unlocked, max);

            for (int index = 0; index < sockets.Length; index++)
            {
                string runeId = index < unlocked ? EquipmentRuneSockets.GetRuneId(slot, index) : null;
                bool nextSocket = onSocketSelected == null && nextHammerCost > 0 && index == unlocked;
                bool available = onSocketSelected == null ? unlocked > 0 && index < max && (index < unlocked || nextSocket || previewLocked)
                    : EquipmentRuneSockets.CanSocket(slot, index, rune);
                sockets[index].Bind(index < unlocked, available, index == selected, nextSocket ? nextHammerCost : 0, runeId, previewLocked);
            }
        }

        [Serializable]
        private sealed class SlotView
        {
            [SerializeField] private Button button;
            [SerializeField] private Image icon;
            [SerializeField] private GameObject locked;
            [SerializeField] private TMP_Text level;
            [SerializeField] private TMP_Text bonus;

            public Button Button => button;
            private Color originalColor;

            public void Init(UnityEngine.Events.UnityAction onClick)
            {
                originalColor = button.image.color;
                button.onClick.AddListener(onClick);
            }

            public void Bind(bool unlocked, bool available, bool selected, int hammerCost, string runeId, bool previewLocked)
            {
                button.interactable = available;
                button.image.color = selected ? new Color(1f, .79f, .35f) :
                    previewLocked && !unlocked && hammerCost == 0 ? new Color32(91, 116, 143, 255) : originalColor;
                locked.SetActive(!unlocked && runeId == null);
                var rune = RuneInventory.Find(runeId);
                icon.sprite = rune?.Icon;
                icon.gameObject.SetActive(icon.sprite != null);
                bool showHammerCost = hammerCost > 0 && !previewLocked;
                level.gameObject.SetActive(showHammerCost || (runeId != null && icon.sprite == null));
                level.text = showHammerCost ? hammerCost.ToString("N0") : "?";

                if (bonus != null)
                {
                    bonus.text = previewLocked && unlocked
                        ? RuneAvailabilitySettings.IsBanned(rune) ? MenuLanguage.Text("Rune unavailable") : rune?.BonusDescription ?? string.Empty
                        : string.Empty;
                    bonus.gameObject.SetActive(bonus.text.Length > 0);
                }
            }
        }
    }
}
