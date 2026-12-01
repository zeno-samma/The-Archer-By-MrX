using System;
using MrX.Armory;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentRuneIndicators : MonoBehaviour
    {
        [SerializeField] private SocketIndicator[] sockets;
        [SerializeField] private Color lockedRim;
        [SerializeField] private Color openRim;
        [SerializeField] private Color filledRim;

        private ItemData item;
        private ItemSaveData save;

        public static EquipmentRuneIndicators CreateFor(RectTransform parent)
        {
            var template = Resources.Load<GameObject>("Equipment Rune Indicators");
            if (template == null || !template.TryGetComponent(out EquipmentRuneIndicators view)) return null;
            return Instantiate(view, parent, false);
        }

        public void Bind(ItemData itemData, ItemSaveData saveData)
        {
            if (save != saveData)
            {
                if (isActiveAndEnabled && save != null) save.OnItemLevelChanged -= HandleLevelChanged;
                save = saveData;
                if (isActiveAndEnabled && save != null) save.OnItemLevelChanged += HandleLevelChanged;
            }

            item = itemData;
            bool visible = item != null && save != null;
            gameObject.SetActive(visible);
            if (visible) Refresh();
        }

        private void OnEnable()
        {
            EquipmentRuneSockets.Changed += HandleSocketsChanged;
            if (save != null) save.OnItemLevelChanged += HandleLevelChanged;
        }

        private void OnDisable()
        {
            EquipmentRuneSockets.Changed -= HandleSocketsChanged;
            if (save != null) save.OnItemLevelChanged -= HandleLevelChanged;
        }

        private void HandleSocketsChanged(ItemSaveData changed)
        {
            if (changed == save) Refresh();
        }

        private void HandleLevelChanged(ItemSaveData changed, int level) => HandleSocketsChanged(changed);

        private void Refresh()
        {
            int unlocked = EquipmentRuneSockets.GetUnlockedCount(item, save);
            for (int index = 0; index < sockets.Length; index++)
            {
                bool open = index < unlocked;
                var rune = open ? RuneInventory.Find(EquipmentRuneSockets.GetRuneId(save, index)) : null;
                sockets[index].Bind(open, rune != null ? rune.Icon : null,
                    !open ? lockedRim : rune != null ? filledRim : openRim);
            }
        }

        [Serializable]
        private sealed class SocketIndicator
        {
            [SerializeField] private Image rim;
            [SerializeField] private Image runeIcon;
            [SerializeField] private GameObject lockMark;

            public void Bind(bool open, Sprite rune, Color border)
            {
                rim.color = border;
                runeIcon.sprite = rune;
                runeIcon.enabled = rune != null;
                lockMark.SetActive(!open);
            }
        }
    }
}
