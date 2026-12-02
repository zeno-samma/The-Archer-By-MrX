using System;
using MrX.Armory;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentRuneIndicators : MonoBehaviour
    {
        [SerializeField] private Button emptySlotButton;
        [SerializeField] private SocketIndicator[] sockets;
        [SerializeField] private Color lockedRim;
        [SerializeField] private Color openRim;
        [SerializeField] private Color filledRim;

        private EquipmentSlot equipmentSlot;
        private Action<EquipmentSlot, int, Button> onSocketClicked;

        public static EquipmentRuneIndicators CreateFor(RectTransform parent)
        {
            var template = Resources.Load<GameObject>("Equipment Rune Indicators");
            if (template == null || !template.TryGetComponent(out EquipmentRuneIndicators view)) return null;
            return Instantiate(view, parent, false);
        }

        internal void Bind(EquipmentSlot slot, bool empty, Action<EquipmentSlot, int, Button> onClick)
        {
            equipmentSlot = slot;
            onSocketClicked = onClick;
            gameObject.SetActive(true);
            emptySlotButton.interactable = empty;
            emptySlotButton.image.raycastTarget = empty;
            Refresh();
        }

        private void Awake()
        {
            emptySlotButton.onClick.AddListener(OpenEmptySlot);
            for (int index = 0; index < sockets.Length; index++)
            {
                int socketIndex = index;
                var button = sockets[index].Button;
                button.onClick.AddListener(() => onSocketClicked?.Invoke(equipmentSlot, socketIndex, button));
            }
        }

        private void OnEnable() => EquipmentRuneSockets.Changed += HandleSocketsChanged;

        private void OnDisable() => EquipmentRuneSockets.Changed -= HandleSocketsChanged;

        private void HandleSocketsChanged(EquipmentSlot changed)
        {
            if (changed == equipmentSlot) Refresh();
        }

        private void OpenEmptySlot()
        {
            int unlocked = EquipmentRuneSockets.GetUnlockedCount(equipmentSlot);
            int index = unlocked < EquipmentRuneSockets.MaxSockets ? unlocked : 0;
            onSocketClicked?.Invoke(equipmentSlot, index, emptySlotButton);
        }

        internal Button FirstButton => sockets.Length > 0 ? sockets[0].Button : null;

        private void Refresh()
        {
            int unlocked = EquipmentRuneSockets.GetUnlockedCount(equipmentSlot);
            for (int index = 0; index < sockets.Length; index++)
            {
                bool open = index < unlocked;
                var rune = open ? RuneInventory.Find(EquipmentRuneSockets.GetRuneId(equipmentSlot, index)) : null;
                bool next = unlocked > 0 && index == unlocked;
                sockets[index].Bind(open, open || next, rune != null ? rune.Icon : null,
                    !open ? lockedRim : rune != null ? filledRim : openRim);
            }
        }

        [Serializable]
        private sealed class SocketIndicator
        {
            [SerializeField] private Button button;
            [SerializeField] private Image rim;
            [SerializeField] private Image runeIcon;
            [SerializeField] private GameObject lockMark;

            public Button Button => button;

            public void Bind(bool open, bool available, Sprite rune, Color border)
            {
                button.interactable = available;
                rim.color = border;
                runeIcon.sprite = rune;
                runeIcon.enabled = rune != null;
                lockMark.SetActive(!open);
            }
        }
    }
}
