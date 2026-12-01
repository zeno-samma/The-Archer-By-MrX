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

        public string Id => id;
        public bool IsEquipped
        {
            get => isEquipped; 
            set
            {
                isEquipped = value;
                OnItemEquipped?.Invoke(this, value);
            }
        }
        public int Level
        {
            get => level;
            set
            {
                var gainedLevels = value - level;
                level = value; 
                if (gainedLevels > 0)
                    GameController.AchievementsManager?.Record(Achievements.AchievementMetric.ItemUpgrades, gainedLevels);
                OnItemLevelChanged?.Invoke(this, level);
            }
        }

        public event UnityAction<ItemSaveData, bool> OnItemEquipped;
        public event UnityAction<ItemSaveData, int> OnItemLevelChanged;

        internal bool IsSecondRingSlot { get => isSecondRingSlot; set => isSecondRingSlot = value; }

        internal void SetUnequippedWithoutEvent() => isEquipped = false;

        internal string GetSocketedRuneId(int index) =>
            socketedRuneIds != null && index < socketedRuneIds.Length ? socketedRuneIds[index] : null;

        internal void SetSocketedRuneId(int index, string runeId)
        {
            if (socketedRuneIds == null || index >= socketedRuneIds.Length)
                System.Array.Resize(ref socketedRuneIds, index + 1);

            socketedRuneIds[index] = runeId;
        }

        public ItemSaveData(string id)
        {
            this.id = id;
            this.isEquipped = false;
            this.level = 0;
        }
    }
}
