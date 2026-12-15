#if UNITY_EDITOR
using System;
using System.Linq;
using MrX.Armory;
using MrX.Save;

namespace MrX.EditorTools
{
    // Use the same internal transaction as the workshop, without changing the player's save.
    public static class RuneFusionVerification
    {
        private sealed class MemorySaves : ISaveManager
        {
            public int Writes { get; private set; }
            public T GetSave<T>(int key) where T : ISave, new() => throw new NotSupportedException();
            public T GetSave<T>(string key) where T : ISave, new() => throw new NotSupportedException();
            public void Save(bool multithreading = false) => Writes++;
        }

        private static void Check(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException(message);
        }

        public static string Verify()
        {
            var saves = new MemorySaves();
            int[] costs = { 3, 3, 4, 4, 5 };
            int checkedRecipes = 0;
            foreach (var primary in RuneInventory.Available)
            {
                Check(primary.BonusType != RuneBonusType.ExtraFrontArrow, "Disabled rune in fusion list.");
                var bag = new ArmorySave();
                bag.Init();
                Check(bag.TryReceiveRune(primary, 1), "Could not grant primary.");
                if (primary.Quality == RuneQuality.Mythic)
                {
                    Check(RuneFusion.GetQuote(bag, primary).Result == RuneFusionResult.MaxQuality, "Mythic must not upgrade.");
                    continue;
                }

                int cost = costs[(int)primary.Quality];
                var other = RuneInventory.Available.First(r => r.BonusType == primary.BonusType &&
                    r.Quality == primary.Quality && r.TargetSlot != primary.TargetSlot);
                Check(bag.TryReceiveRune(other, cost - 1), "Could not grant ingredients.");
                bag.SetSocketedRuneId(other.TargetSlot, 0, other.Id);
                Check(RuneFusion.GetQuote(bag, primary).Result == RuneFusionResult.InsufficientCopies,
                    "Fusion counted a socketed copy.");
                Check(bag.TryReceiveRune(other, 1), "Could not grant spare copy.");
                var quote = RuneFusion.GetQuote(bag, primary);
                Check(quote.Result == RuneFusionResult.Ready && quote.CopiesPerFusion == cost &&
                    quote.BatchCount == 1 && quote.Ingredients[primary] == 1 && quote.Ingredients[other] == cost - 1,
                    "Incorrect material preview.");
                Check(RuneFusion.TryFuse(bag, saves, new[] { quote }, null, out var rewards) == RuneFusionResult.Success,
                    "Cross-slot fusion failed.");
                var reward = rewards.Single();
                Check(reward.Rune == quote.Output && reward.Amount == 1 && reward.Rune.TargetSlot == primary.TargetSlot &&
                    reward.Rune.Quality == primary.Quality + 1 && reward.Rune.BonusType == primary.BonusType &&
                    bag.AvailableRuneAmount(reward.Rune.Id) == 1, "Reward differs from preview.");
                Check(bag.RuneAmount(primary.Id) == 0 && bag.RuneAmount(other.Id) == 1 &&
                    bag.GetSocketedRuneId(other.TargetSlot, 0) == other.Id, "Wrong input debit.");
                Check(RuneFusion.TryFuse(bag, saves, new[] { quote }, null, out _) == RuneFusionResult.Stale,
                    "An old quote could be spent twice.");
                checkedRecipes++;
            }

            var mixed = new ArmorySave();
            mixed.Init();
            var attack = RuneInventory.UnbannedDefinitions.Where(r => r.BonusType == RuneBonusType.AttackDamage &&
                r.TargetSlot == EquipmentSlot.Weapon && r.Quality == RuneQuality.Standard).ToArray();
            Check(attack.Length >= 2 && mixed.TryReceiveRune(attack[0], 1) && mixed.TryReceiveRune(attack[1], 5),
                "Expected the two attack IDs from legacy saves.");
            var hp = RuneInventory.Resolve(EquipmentSlot.Armor, RuneBonusType.MaxHealth, RuneQuality.Standard);
            Check(mixed.TryReceiveRune(hp, 3), "Could not grant second group.");
            var stale = RuneInventory.Find("fusion-rune:0:2:1");
            Check(!mixed.TryReceiveRune(stale, 3) && RuneFusion.GetQuote(mixed, stale).Result == RuneFusionResult.InvalidSelection,
                "Disabled arrow rune was eligible.");
            var options = RuneInventory.InBag(mixed).Select(r => RuneFusion.GetQuote(mixed, r)).ToArray();
            var selected = RuneFusion.QuickSelection(options).ToArray();
            Check(selected.Length == 2 && selected.Sum(q => q.BatchCount) == 3 &&
                selected.SelectMany(q => q.Ingredients).Sum(pair => pair.Value) == 9, "Quick selection overlaps or lost inputs.");
            Check(RuneFusion.TryFuse(mixed, saves, options, null, out _) == RuneFusionResult.InvalidSelection &&
                mixed.RuneAmount(attack[0].Id) == 1, "Overlapping selections must fail atomically.");
            Check(RuneFusion.TryFuse(mixed, saves, selected, null, out var outputs) == RuneFusionResult.Success &&
                outputs.Sum(reward => reward.Amount) == 3 && saves.Writes == checkedRecipes + 1, "Quick fusion must save once.");
            return $"Verified {checkedRecipes} fusion recipes, socket protection, aliases, preview, quick selection and stale quotes.";
        }
    }
}
#endif
