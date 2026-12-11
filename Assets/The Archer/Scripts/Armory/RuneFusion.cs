using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Save;
using UnityEngine;

namespace MrX.Armory
{
    public enum RuneFusionResult { InvalidSelection, Ready, Success, InsufficientCopies, MaxQuality, RewardUnavailable, Stale, Busy }

    public readonly struct RuneFusionQuote
    {
        public RuneData Rune { get; }
        public int AvailableCopies { get; }
        public int BatchCount => AvailableCopies / RuneFusion.CopiesPerFusion;
        public RuneQuality NextQuality { get; }
        public RuneFusionResult Result { get; }
        internal ArmorySave Inventory { get; }
        internal long Revision { get; }

        internal RuneFusionQuote(RuneData rune, ArmorySave inventory, int availableCopies, RuneQuality nextQuality, RuneFusionResult result)
        {
            Rune = rune;
            Inventory = inventory;
            Revision = inventory?.RuneInventoryRevision ?? 0;
            AvailableCopies = availableCopies;
            NextQuality = nextQuality;
            Result = result;
        }
    }

    public readonly struct RuneFusionReward
    {
        public RuneData Rune { get; }
        public int Amount { get; }

        internal RuneFusionReward(RuneData rune, int amount)
        {
            Rune = rune;
            Amount = amount;
        }
    }

    public static class RuneFusion
    {
        public const int CopiesPerFusion = 5;
        private static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => busy = false;

        public static RuneFusionQuote GetQuote(RuneData rune) => GetQuote(GameController.ArmoryManager?.Bag?.Save, rune);

        internal static RuneFusionQuote GetQuote(ArmorySave inventory, RuneData rune)
        {
            if (rune == null || inventory?.IsInitialized != true || RuneInventory.Find(rune.Id) != rune ||
                RuneAvailabilitySettings.IsBanned(rune) || !Enum.IsDefined(typeof(RuneQuality), rune.Quality))
                return new RuneFusionQuote(rune, inventory, 0, default, RuneFusionResult.InvalidSelection);

            int copies = inventory.AvailableRuneAmount(rune.Id);
            if (rune.Quality == RuneQuality.Mythic)
                return new RuneFusionQuote(rune, inventory, copies, rune.Quality, RuneFusionResult.MaxQuality);
            var next = rune.Quality + 1;
            var result = copies < CopiesPerFusion ? RuneFusionResult.InsufficientCopies :
                Candidates(rune, next).Any() ? RuneFusionResult.Ready : RuneFusionResult.RewardUnavailable;
            return new RuneFusionQuote(rune, inventory, copies, next, result);
        }

        public static RuneFusionResult TryFuse(IReadOnlyCollection<RuneFusionQuote> quotes, out IReadOnlyList<RuneFusionReward> rewards)
        {
            var armory = GameController.ArmoryManager;
            return TryFuse(armory?.Bag?.Save, GameController.SaveManager, quotes, count => UnityEngine.Random.Range(0, count),
                () => armory.NotifyRuneInventoryChanged(), out rewards);
        }

        internal static RuneFusionResult TryFuse(ArmorySave inventory, ISaveManager persistence,
            IReadOnlyCollection<RuneFusionQuote> quotes, Func<int, int> roll, Action onCommitted,
            out IReadOnlyList<RuneFusionReward> rewards)
        {
            rewards = Array.Empty<RuneFusionReward>();
            if (busy) return RuneFusionResult.Busy;
            if (inventory?.IsInitialized != true || persistence == null ||
                (persistence as SaveManager)?.IsGameplayWriteDeferred == true || quotes == null || quotes.Count == 0 || roll == null)
                return RuneFusionResult.InvalidSelection;

            long revision = inventory.RuneInventoryRevision;
            var consumed = new Dictionary<RuneData, int>();
            foreach (var quote in quotes)
            {
                if (quote.Result != RuneFusionResult.Ready || quote.Rune == null || quote.BatchCount <= 0 ||
                    RuneAvailabilitySettings.IsBanned(quote.Rune) ||
                    !consumed.TryAdd(quote.Rune, quote.BatchCount * CopiesPerFusion)) return RuneFusionResult.InvalidSelection;
                if (quote.Inventory != inventory || quote.Revision != revision ||
                    quote.AvailableCopies != inventory.AvailableRuneAmount(quote.Rune.Id)) return RuneFusionResult.Stale;
            }

            busy = true;
            try
            {
                var planned = new Dictionary<RuneData, int>();
                foreach (var quote in quotes)
                {
                    bool CanReceive(RuneData rune)
                    {
                        consumed.TryGetValue(rune, out int outgoing);
                        planned.TryGetValue(rune, out int incoming);
                        return inventory.RuneFusionCreditCapacity(rune, outgoing) > incoming;
                    }

                    var candidates = Candidates(quote.Rune, quote.NextQuality).Where(CanReceive)
                        .GroupBy(rune => rune.BonusType).Select(group => new Queue<RuneData>(group)).ToList();
                    for (int batch = 0; batch < quote.BatchCount; batch++)
                    {
                        if (candidates.Count == 0) return RuneFusionResult.RewardUnavailable;
                        int index = roll(candidates.Count);
                        if (index < 0 || index >= candidates.Count) return RuneFusionResult.RewardUnavailable;
                        var attribute = candidates[index];
                        var selected = attribute.Peek();
                        planned.TryGetValue(selected, out int previous);
                        planned[selected] = previous + 1;
                        if (CanReceive(selected)) continue;
                        attribute.Dequeue();
                        if (attribute.Count == 0) candidates.RemoveAt(index);
                    }
                }

                if (!inventory.TryApplyRuneFusion(revision, consumed, planned)) return RuneFusionResult.Stale;
                persistence.Save(false);
                rewards = planned.Select(entry => new RuneFusionReward(entry.Key, entry.Value)).ToArray();
                onCommitted?.Invoke();
                return RuneFusionResult.Success;
            }
            finally
            {
                busy = false;
            }
        }

        private static IEnumerable<RuneData> Candidates(RuneData source, RuneQuality quality)
        {
            var slot = source.TargetSlot.ToItemType().ToEquipmentSlot();
            return RuneInventory.Available.Where(rune => rune.Quality == quality &&
                rune.BonusType != RuneBonusType.None && rune.BonusAmount > 0f && EquipmentRuneSockets.IsCompatible(slot, rune) &&
                !RuneAvailabilitySettings.IsBanned(rune));
        }
    }
}
