using System;
using MrX.Armory;
using MrX.Progression;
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

        private void OnEnable()
        {
            EquipmentRuneSockets.Changed += HandleSocketsChanged;
            PlayerProgression.Changed += Refresh;
        }

        private void OnDisable()
        {
            EquipmentRuneSockets.Changed -= HandleSocketsChanged;
            PlayerProgression.Changed -= Refresh;
        }

        private void HandleSocketsChanged(EquipmentSlot changed)
        {
            if (changed == equipmentSlot) Refresh();
        }

        private void OpenEmptySlot() => onSocketClicked?.Invoke(equipmentSlot, -1, emptySlotButton);

        internal Button FirstButton => sockets.Length > 0 ? sockets[0].Button : null;

        private void Refresh()
        {
            int unlocked = EquipmentRuneSockets.GetUnlockedCount(equipmentSlot);
            for (int index = 0; index < sockets.Length; index++)
            {
                bool open = index < unlocked;
                var rune = open ? RuneInventory.Find(EquipmentRuneSockets.GetRuneId(equipmentSlot, index)) : null;
                sockets[index].Bind(open, rune != null ? rune.Icon : null,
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

            public void Bind(bool open, Sprite rune, Color border)
            {
                button.interactable = true;
                rim.color = border;
                runeIcon.sprite = rune;
                runeIcon.enabled = rune != null;
                lockMark.SetActive(!open);
            }
        }
    }
}
