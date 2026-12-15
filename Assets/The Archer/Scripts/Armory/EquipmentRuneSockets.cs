using System;
using MrX.Localization;
using MrX.Progression;
using UnityEngine;

namespace MrX.Armory
{
    public static class EquipmentRuneSockets
    {
        public const int MaxSockets = 5;
        public const string HammerCurrencyId = "socket_hammer";
        private const int FirstUnlockHammerCost = 10;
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

        internal static string GetAccessMessage(EquipmentSlot slot)
        {
            if (!RuneBalanceSettings.Enabled) return MenuLanguage.Text("Rune unavailable");
            if (!RuneBalanceSettings.CanSocketAtLevel(PlayerProgression.Current.Level))
                return string.Format(MenuLanguage.Text("Unlock at level {0}"), RuneBalanceSettings.RequiredAccountLevel);
            return RuneInventory.HasRunesFor(slot) ? null : MenuLanguage.Text("No compatible runes.");
        }

        internal static bool IsWithinLimits(EquipmentSlot slot, int exceptIndex, RuneData rune) =>
            rune != null && Save?.HasRuneCapacity(slot, exceptIndex, rune.BonusType) == true;

        public static bool CanSocket(EquipmentSlot slot, int index, RuneData rune) =>
            CanSetRune(slot, index, rune) && GetRuneId(slot, index) == null;

        internal static bool CanReplace(EquipmentSlot slot, int index, string expectedRuneId, RuneData rune) =>
            !string.IsNullOrEmpty(expectedRuneId) && rune != null && rune.Id != expectedRuneId &&
            CanSetRune(slot, index, rune) && GetRuneId(slot, index) == expectedRuneId;

        private static bool CanSetRune(EquipmentSlot slot, int index, RuneData rune) =>
            IsCompatible(slot, rune) && index >= 0 && index < GetUnlockedCount(slot) &&
            RuneInventory.Find(rune.Id) == rune && !RuneAvailabilitySettings.IsBanned(rune) &&
            RuneInventory.HasAvailableCopy(rune, Save) && IsWithinLimits(slot, index, rune);

        public static int GetUnlockedCount(EquipmentSlot slot) =>
            IsValidSlot(slot) && RuneBalanceSettings.CanSocketAtLevel(PlayerProgression.Current.Level) &&
            RuneInventory.HasRunesFor(slot)
                ? Mathf.Min(Save?.GetUnlockedRuneSocketCount(slot) ?? 0, RuneBalanceSettings.MaxSocketsPerSlot)
                : 0;

        public static string GetRuneId(EquipmentSlot slot, int index) =>
            Save?.GetSocketedRuneId(slot, index);

        public static int GetHammerBalance() =>
            GameController.CurrenciesManager?.GetCurrency(HammerCurrencyId, false)?.Amount ?? 0;

        // Socket index 0 starts open. Each paid opening doubles the previous cost.
        public static int GetUnlockHammerCost(int socketIndex) =>
            socketIndex > 0 && socketIndex < RuneBalanceSettings.MaxSocketsPerSlot ? FirstUnlockHammerCost << (socketIndex - 1) : 0;

        public static bool CanUnlockNext(EquipmentSlot slot)
        {
            int cost = GetUnlockHammerCost(GetUnlockedCount(slot));
            return cost > 0 && GetHammerBalance() >= cost;
        }

        public static bool TryUnlockNext(EquipmentSlot slot, int expectedUnlockedCount = -1)
        {
            var save = Save;
            int unlocked = GetUnlockedCount(slot);
            int cost = GetUnlockHammerCost(unlocked);
            if (changingSockets || cost == 0 || (expectedUnlockedCount >= 0 && expectedUnlockedCount != unlocked))
                return false;

            var persistence = GameController.SaveManager;
            var wallet = GameController.CurrenciesManager?.GetCurrency(HammerCurrencyId, false);
            if (persistence == null || wallet == null) return false;
            changingSockets = true;
            bool committed = false;
            try
            {
                return wallet.TryWithdrawAndCommit(cost, () =>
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
