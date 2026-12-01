using System;
using UnityEngine;

namespace MrX.Armory
{
    public static class EquipmentRuneSockets
    {
        public const int MaxSockets = 5;
        public const string HammerCurrencyId = "socket_hammer";
        public const int HammerCost = 10;
        public static event Action<ItemSaveData> Changed;
        private static bool unlocking;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Changed = null;
            unlocking = false;
        }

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

        public static int GetUnlockedCount(ItemData item, ItemSaveData save) =>
            MatchesItem(item, save) && save.Level >= 0 ? save.OpenedRuneSocketCount : 0;

        public static int GetHammerBalance() =>
            GameController.CurrenciesManager?.GetCurrency(HammerCurrencyId, false)?.Amount ?? 0;

        public static bool CanUnlockNext(ItemData item, ItemSaveData save)
        {
            int unlocked = GetUnlockedCount(item, save);
            return unlocked > 0 && unlocked < MaxSockets &&
                GameController.ArmoryManager?.OwnsItem(item, save) == true && GetHammerBalance() >= HammerCost;
        }

        public static bool TryUnlockNext(ItemData item, ItemSaveData save, int expectedUnlockedCount = -1)
        {
            if (unlocking || !CanUnlockNext(item, save) ||
                (expectedUnlockedCount >= 0 && expectedUnlockedCount != GetUnlockedCount(item, save)))
                return false;

            var persistence = GameController.SaveManager;
            if (persistence == null) return false;
            var wallet = GameController.CurrenciesManager.GetCurrency(HammerCurrencyId, false);
            unlocking = true;
            bool committed = false;
            try
            {
                return wallet.TryWithdrawAndCommit(HammerCost, () =>
                {
                    save.OpenNextRuneSocket();
                    committed = true;
                });
            }
            finally
            {
                try
                {
                    if (committed)
                    {
                        persistence.Save(false);
                        Changed?.Invoke(save);
                    }
                }
                finally { unlocking = false; }
            }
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
