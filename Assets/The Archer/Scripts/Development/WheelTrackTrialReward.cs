using System;
using System.Collections.Generic;
using MrX.Save;

namespace MrX
{
    // The tutorial receipt and the permanent wallet share one save snapshot.
    // A missing receipt is never an invitation to replay or claim the reward.
    public static class WheelTrackTrialReward
    {
        public const int Gold = 100;
        private const string SaveKey = "Wheel Track Trial";
        private enum Outcome { Exempt = 0, Won = 1, Skipped = 2, Pending = 3 }

        [Serializable]
        private sealed class Receipt : ISave
        {
            public Outcome result;
            public void Flush() { }
        }

        // Only called before a genuinely new profile is exposed to any manager.
        // Old profiles, restored backups and preferences-only resets default to Exempt.
        internal static void InitializeNewProfile(SaveDatabase database)
        {
            database.GetSave<Receipt>(SaveKey).result = Outcome.Pending;
        }

        private static SaveManager Profile =>
            GameController.SaveManager is SaveManager saves && saves && saves.IsSaveLoaded ? saves : null;

        private static Outcome Result => Profile?.GetSave<Receipt>(SaveKey).result ?? Outcome.Exempt;
        public static bool ShouldStart => Result == Outcome.Pending;
        public static bool Resolved => Result != Outcome.Pending;
        public static bool Claimed => Result == Outcome.Won;
        public static bool Skipped => Result == Outcome.Skipped;

        public static bool TryWin() => Finish(Outcome.Won);
        public static bool TrySkip() => Finish(Outcome.Skipped);

        private static bool Finish(Outcome next)
        {
            var saves = Profile;
            if (!saves || saves.NeedsRecovery || !WheelTrackTrial.Active) return false;
            var receipt = saves.GetSave<Receipt>(SaveKey);
            if (receipt.result != Outcome.Pending) return false;

            if (next == Outcome.Won)
            {
                if (!WheelTrackTrial.InRun || !StageController.IsResultFinalized) return false;
                var wallet = GameController.CurrenciesManager?.GetCurrency("gold", false);
                if (wallet == null || !CurrencySave.TryDepositRewards(
                    new Dictionary<CurrencySave, int> { { wallet, Gold } },
                    () => { receipt.result = Outcome.Won; return true; })) return false;
            }
            else receipt.result = Outcome.Skipped;

            if (saves.IsGameplayWriteDeferred) ClearRun();
            else saves.SaveGameplayCheckpoint();
            return true;
        }

        // Close only the tutorial battle. A loss keeps Pending intact for retries.
        public static void ClearRun()
        {
            var saves = Profile;
            if (!WheelTrackTrial.InRun || !saves || !saves.IsGameplayWriteDeferred) return;
            var run = saves.GetSave<ContinuePlayingSave>("Continue Playing");
            run.SavePickedUpItems(Array.Empty<StageSave.ItemDropSaveData>());
            run.Disable();
            GameController.CurrenciesManager.EraseGameplayAmounts();
            WuxingEncounter.EndRun();
            // Replace the pending XP with an empty run before closing it.
            Progression.PlayerProgression.BeginRun(false);
            Progression.PlayerProgression.SettleRun();
            saves.CommitGameplayBatch();
        }
    }
}
