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
        public int CopiesPerFusion { get; }
        public int BatchCount { get; }
        public RuneData Output { get; }
        public IReadOnlyDictionary<RuneData, int> Ingredients { get; }
        public RuneFusionResult Result { get; }
        internal (RuneQuality, RuneBonusType) Group => (Rune.Quality, Rune.BonusType);
        internal ArmorySave Inventory { get; }
        internal long Revision { get; }

        internal RuneFusionQuote(RuneData rune, ArmorySave inventory, RuneFusionResult result,
            int availableCopies = 0, int cost = 0, int batches = 0, RuneData output = null,
            IReadOnlyDictionary<RuneData, int> ingredients = null)
        {
            Rune = rune;
            Inventory = inventory;
            Revision = inventory?.RuneInventoryRevision ?? 0;
            AvailableCopies = availableCopies;
            CopiesPerFusion = cost;
            BatchCount = batches;
            Output = output;
            Ingredients = ingredients;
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
        private static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => busy = false;

        public static RuneFusionQuote GetQuote(RuneData rune) => GetQuote(GameController.ArmoryManager?.Bag?.Save, rune);

        internal static IEnumerable<RuneFusionQuote> QuickSelection(IEnumerable<RuneFusionQuote> options) =>
            options.Where(quote => quote.Result == RuneFusionResult.Ready)
                .GroupBy(quote => quote.Group)
                .Select(group => group.OrderByDescending(quote => quote.BatchCount)
                    .ThenByDescending(quote => quote.AvailableCopies).First());

        internal static RuneFusionQuote GetQuote(ArmorySave inventory, RuneData rune)
        {
            if (rune == null || inventory?.IsInitialized != true || RuneInventory.Find(rune.Id) != rune ||
                RuneAvailabilitySettings.IsBanned(rune) || !Enum.IsDefined(typeof(RuneQuality), rune.Quality))
                return new RuneFusionQuote(rune, inventory, RuneFusionResult.InvalidSelection);

            int copies = inventory.AvailableRuneAmount(rune.Id);
            if (rune.Quality == RuneQuality.Mythic)
                return new RuneFusionQuote(rune, inventory, RuneFusionResult.MaxQuality, copies);
            if (copies <= 0) return new RuneFusionQuote(rune, inventory, RuneFusionResult.InsufficientCopies);

            var slot = rune.TargetSlot.ToItemType().ToEquipmentSlot();
            var output = RuneInventory.Resolve(slot, rune.BonusType, rune.Quality + 1);
            int cost = RuneBalanceSettings.FusionCost(rune.Quality);
            if (cost < 2 || output == null || RuneAvailabilitySettings.IsBanned(output))
                return new RuneFusionQuote(rune, inventory, RuneFusionResult.RewardUnavailable, copies);

            // Spend the selected stack first, then the largest spare stacks. A batch
            // always needs a primary copy, so a rare slot cannot be cloned for free.
            var stacks = RuneInventory.UnbannedDefinitions
                .Where(other => other.BonusType == rune.BonusType && other.Quality == rune.Quality)
                .Select(other => (Rune: other, Count: inventory.AvailableRuneAmount(other.Id)))
                .Where(stack => stack.Count > 0)
                .OrderByDescending(stack => stack.Rune == rune)
                .ThenByDescending(stack => stack.Count).ToArray();
            int batches = (int)Math.Min(copies, stacks.Sum(stack => (long)stack.Count) / cost);
            if (batches == 0) return new RuneFusionQuote(rune, inventory, RuneFusionResult.InsufficientCopies, copies, cost);

            var inputs = new Dictionary<RuneData, int>();
            long remaining = (long)batches * cost;
            foreach (var stack in stacks)
            {
                int used = (int)Math.Min(remaining, stack.Count);
                inputs.Add(stack.Rune, used);
                remaining -= used;
                if (remaining == 0) break;
            }
            return new RuneFusionQuote(rune, inventory, RuneFusionResult.Ready, copies, cost, batches, output, inputs);
        }

        public static RuneFusionResult TryFuse(IReadOnlyCollection<RuneFusionQuote> quotes, out IReadOnlyList<RuneFusionReward> rewards)
        {
            var armory = GameController.ArmoryManager;
            return TryFuse(armory?.Bag?.Save, GameController.SaveManager, quotes,
                () => armory.NotifyRuneInventoryChanged(), out rewards);
        }

        internal static RuneFusionResult TryFuse(ArmorySave inventory, ISaveManager persistence,
            IReadOnlyCollection<RuneFusionQuote> quotes, Action onCommitted,
            out IReadOnlyList<RuneFusionReward> rewards)
        {
            rewards = Array.Empty<RuneFusionReward>();
            if (busy) return RuneFusionResult.Busy;
            if (inventory?.IsInitialized != true || persistence == null ||
                (persistence as SaveManager)?.IsGameplayWriteDeferred == true || quotes == null || quotes.Count == 0)
                return RuneFusionResult.InvalidSelection;

            long revision = inventory.RuneInventoryRevision;
            var consumed = new Dictionary<RuneData, int>();
            var planned = new Dictionary<RuneData, int>();
            foreach (var quote in quotes)
            {
                if (quote.Result != RuneFusionResult.Ready || quote.Rune == null || quote.Ingredients == null)
                    return RuneFusionResult.InvalidSelection;
                if (quote.Inventory != inventory || quote.Revision != revision) return RuneFusionResult.Stale;

                // Re-check the entire preview, including any settings changed in the Inspector.
                var current = GetQuote(inventory, quote.Rune);
                if (current.Result != RuneFusionResult.Ready || current.Output != quote.Output ||
                    current.BatchCount != quote.BatchCount || current.Ingredients.Count != quote.Ingredients.Count)
                    return RuneFusionResult.Stale;
                foreach (var item in current.Ingredients)
                {
                    if (!quote.Ingredients.TryGetValue(item.Key, out var shown) || shown != item.Value)
                        return RuneFusionResult.Stale;
                    if (!consumed.TryAdd(item.Key, item.Value)) return RuneFusionResult.InvalidSelection;
                }
                if (!planned.TryAdd(current.Output, current.BatchCount)) return RuneFusionResult.InvalidSelection;
            }

            busy = true;
            try
            {
                foreach (var reward in planned)
                {
                    consumed.TryGetValue(reward.Key, out int outgoing);
                    if (reward.Value > inventory.RuneFusionCreditCapacity(reward.Key, outgoing))
                        return RuneFusionResult.RewardUnavailable;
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
    }
}
