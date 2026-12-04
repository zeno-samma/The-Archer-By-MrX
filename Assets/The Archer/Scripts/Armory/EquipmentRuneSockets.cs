using System;
using UnityEngine;

namespace MrX.Armory
{
    public static class EquipmentRuneSockets
    {
        public const int MaxSockets = 5;
        public const string HammerCurrencyId = "socket_hammer";
        public const int HammerCost = 10;
        public static event Action<EquipmentSlot> Changed;
        private static bool changingSockets;
        private static ArmorySave Save => GameController.ArmoryManager?.EquipmentSlotsSave;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Changed = null;
            changingSockets = false;
        }

        public static bool IsValidSlot(EquipmentSlot slot) =>
            slot is EquipmentSlot.Weapon or EquipmentSlot.Armor or EquipmentSlot.Helmet or
                EquipmentSlot.Ring or EquipmentSlot.Necklace or EquipmentSlot.Boots or
                EquipmentSlot.Talisman or EquipmentSlot.Bracers or EquipmentSlot.Charm or EquipmentSlot.Belt;

        public static bool IsCompatible(EquipmentSlot slot, RuneData rune) =>
            IsValidSlot(slot) && rune != null && (rune.TargetSlot == slot ||
                (slot == EquipmentSlot.Ring && rune.TargetSlot == EquipmentSlot.SecondRing));

        public static bool CanSocket(EquipmentSlot slot, int index, RuneData rune) =>
            CanSetRune(slot, index, rune) && GetRuneId(slot, index) == null;

        internal static bool CanReplace(EquipmentSlot slot, int index, string expectedRuneId, RuneData rune) =>
            !string.IsNullOrEmpty(expectedRuneId) && rune != null && rune.Id != expectedRuneId &&
            CanSetRune(slot, index, rune) && GetRuneId(slot, index) == expectedRuneId;

        private static bool CanSetRune(EquipmentSlot slot, int index, RuneData rune) =>
            IsCompatible(slot, rune) && index >= 0 && index < GetUnlockedCount(slot) &&
            RuneInventory.Find(rune.Id) == rune &&
            RuneInventory.HasAvailableCopy(rune, Save);

        public static int GetUnlockedCount(EquipmentSlot slot) =>
            Save?.GetUnlockedRuneSocketCount(slot) ?? 0;

        public static string GetRuneId(EquipmentSlot slot, int index) =>
            Save?.GetSocketedRuneId(slot, index);

        public static int GetHammerBalance() =>
            GameController.CurrenciesManager?.GetCurrency(HammerCurrencyId, false)?.Amount ?? 0;

        public static bool CanUnlockNext(EquipmentSlot slot)
        {
            int unlocked = GetUnlockedCount(slot);
            return unlocked > 0 && unlocked < MaxSockets && GetHammerBalance() >= HammerCost;
        }

        public static bool TryUnlockNext(EquipmentSlot slot, int expectedUnlockedCount = -1)
        {
            if (changingSockets || !CanUnlockNext(slot) ||
                (expectedUnlockedCount >= 0 && expectedUnlockedCount != GetUnlockedCount(slot)))
                return false;

            var save = Save;
            var persistence = GameController.SaveManager;
            if (persistence == null) return false;
            var wallet = GameController.CurrenciesManager.GetCurrency(HammerCurrencyId, false);
            changingSockets = true;
            bool committed = false;
            try
            {
                return wallet.TryWithdrawAndCommit(HammerCost, () =>
                {
                    save.OpenNextRuneSocket(slot);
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
                        Changed?.Invoke(slot);
                    }
                }
                finally { changingSockets = false; }
            }
        }

        public static bool TrySocket(EquipmentSlot slot, int index, RuneData rune)
        {
            if (changingSockets || !CanSocket(slot, index, rune)) return false;
            return TrySetRuneId(slot, index, rune.Id);
        }

        internal static bool TryReplace(EquipmentSlot slot, int index, string expectedRuneId, RuneData rune)
        {
            if (changingSockets || !CanReplace(slot, index, expectedRuneId, rune)) return false;
            return TrySetRuneId(slot, index, rune.Id);
        }

        public static bool TryRemove(EquipmentSlot slot, int index, RuneData expectedRune = null)
        {
            string current = GetRuneId(slot, index);
            if (changingSockets || current == null || (expectedRune != null && current != expectedRune.Id)) return false;
            return TrySetRuneId(slot, index, null);
        }

        private static bool TrySetRuneId(EquipmentSlot slot, int index, string runeId)
        {
            var persistence = GameController.SaveManager;
            var save = Save;
            if (persistence == null || save == null) return false;

            changingSockets = true;
            try
            {
                save.SetSocketedRuneId(slot, index, runeId);
                persistence.Save(false);
                Changed?.Invoke(slot);
                return true;
            }
            finally { changingSockets = false; }
        }
    }
}
