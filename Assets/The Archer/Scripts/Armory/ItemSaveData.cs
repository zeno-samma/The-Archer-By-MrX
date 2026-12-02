using System;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.Armory
{
    [System.Serializable]
    public class ItemSaveData
    {
        [SerializeField] protected string id;
        [SerializeField] protected bool isEquipped;
        [SerializeField] private bool isSecondRingSlot;
        [SerializeField] protected int level;
        [SerializeField] private string[] socketedRuneIds;
        [SerializeField] private int openedRuneSocketCount;

        public string Id => id;
        public bool IsEquipped
        {
            get => isEquipped; 
            set
            {
                if (isEquipped == value || CanChangeEquipment?.Invoke(this, value) == false) return;
                isEquipped = value;
                OnItemEquipped?.Invoke(this, value);
            }
        }
        public int Level
        {
            get => level;
            set => PublishLevelChanged(SetLevelWithoutNotification(value));
        }

        internal int SetLevelWithoutNotification(int value)
        {
            var gainedLevels = value - level;
            level = value;
            return gainedLevels;
        }

        internal void PublishLevelChanged(int gainedLevels)
        {
            if (gainedLevels > 0)
                GameController.AchievementsManager?.Record(Achievements.AchievementMetric.ItemUpgrades, gainedLevels);
            OnItemLevelChanged?.Invoke(this, level);
        }

        public event UnityAction<ItemSaveData, bool> OnItemEquipped;
        public event UnityAction<ItemSaveData, int> OnItemLevelChanged;

        internal Func<ItemSaveData, bool, bool> CanChangeEquipment { private get; set; }
        internal bool IsSecondRingSlot { get => isSecondRingSlot; set => isSecondRingSlot = value; }
        // Keep these fields readable until the Armory has migrated old item data.
        internal int LegacyOpenedRuneSocketCount => Mathf.Clamp(
            Mathf.Max(openedRuneSocketCount, socketedRuneIds?.Length ?? 0), 1, EquipmentRuneSockets.MaxSockets);

        internal string[] LegacySocketedRuneIds => socketedRuneIds;

        internal void SetUnequippedWithoutEvent() => isEquipped = false;

        internal void ClearLegacyRuneSockets()
        {
            socketedRuneIds = null;
            openedRuneSocketCount = 0;
        }

        public ItemSaveData(string id)
        {
            this.id = id;
            this.isEquipped = false;
            this.level = 0;
        }
    }
}
