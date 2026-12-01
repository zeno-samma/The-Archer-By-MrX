using System;
using UnityEngine;

namespace MrX.Armory
{
    public static class EquipmentRuneSockets
    {
        public const int MaxSockets = 5;
        public static event Action<ItemSaveData> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetListeners() => Changed = null;

        public static bool IsCompatible(ItemData item, RuneData rune) =>
            item != null && rune != null && item.RuneTargetSlot == rune.TargetSlot;

        internal static bool IsEquipped(ItemData item, ItemSaveData save)
        {
            var armory = GameController.ArmoryManager;
            return armory != null && MatchesItem(item, save) && save.IsEquipped &&
                armory.GetEquippedItemData(item.RuneTargetSlot) == item &&
                ReferenceEquals(armory.GetEquippedItemSave(item.RuneTargetSlot), save);
        }

        public static bool CanSocket(ItemData item, ItemSaveData save, int index, RuneData rune) =>
            IsCompatible(item, rune) && index >= 0 && index < GetUnlockedCount(item, save) && IsEquipped(item, save) &&
            GetRuneId(save, index) == null && RuneInventory.Find(rune.Id) == rune &&
            RuneInventory.HasAvailableCopy(rune, GameController.ArmoryManager?.Bag?.Save);

        public static int GetUnlockedCount(ItemData item, ItemSaveData save)
        {
            if (!MatchesItem(item, save) || save.Level < 0) return 0;

            int currentLevelIndex = Mathf.Min(save.Level, item.ItemLevelCount - 1);
            int unlocked = 0;
            for (int index = 0; index <= currentLevelIndex && unlocked < MaxSockets; index++)
                unlocked = Mathf.Max(unlocked, item.GetItemLevel(index)?.RuneSocketsUnlocked ?? 0);

            return unlocked;
        }

        public static int GetRequiredLevel(ItemData item, int index)
        {
            if (item == null || index < 0 || index >= MaxSockets) return 0;

            for (int levelIndex = 0; levelIndex < item.ItemLevelCount; levelIndex++)
                if ((item.GetItemLevel(levelIndex)?.RuneSocketsUnlocked ?? 0) > index) return levelIndex + 1;

            return 0;
        }

        public static string GetRuneId(ItemSaveData save, int index)
        {
            if (save == null || index < 0 || index >= MaxSockets) return null;

            string runeId = save.GetSocketedRuneId(index);
            return string.IsNullOrEmpty(runeId) ? null : runeId;
        }

        public static bool TrySocket(ItemData item, ItemSaveData save, int index, RuneData rune)
        {
            if (!CanSocket(item, save, index, rune)) return false;

            save.SetSocketedRuneId(index, rune.Id);
            Changed?.Invoke(save);
            return true;
        }

        public static bool TryRemove(ItemData item, ItemSaveData save, int index)
        {
            if (!MatchesItem(item, save) || GetRuneId(save, index) == null) return false;

            save.SetSocketedRuneId(index, null);
            Changed?.Invoke(save);
            return true;
        }

        private static bool MatchesItem(ItemData item, ItemSaveData save) =>
            item != null && save != null && !string.IsNullOrEmpty(item.Id) && item.Id == save.Id;
    }
}
