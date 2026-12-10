using System;
using System.Collections.Generic;
using MrX.Crafting;
using MrX.Currency;
using MrX.Save;
using UnityEngine;

namespace MrX.Armory
{
    public enum ForgeResult
    {
        Ready, Success, Locked, MaxLevel, InvalidData, InsufficientFunds, StaleLevel, Busy, InsufficientStones,
        BelowMinimumChance, GuaranteedChanceRequired, ExcessStones, RollFailed
    }

    public struct ForgeQuote
    {
        public ItemData item;
        public ItemSaveData save;
        public ItemLevel current;
        public ItemLevel next;
        public CurrencySave wallet;
        public Price price;
        public ForgeResult result;
        public int level;
        public int requiredStones;
        public long ownedStones;
        public int successChance;
        public long rawChance;
        public long stoneValue;
        public long requiredStoneValue;
        public int minimumChance;
        public int guaranteedFromLevel;

        public string BlockReason => result switch
        {
            ForgeResult.Ready or ForgeResult.Success => null,
            ForgeResult.InsufficientFunds => "Not enough currency to upgrade.",
            ForgeResult.InsufficientStones => "Not enough enhancement stones.",
            ForgeResult.BelowMinimumChance => $"Enhancement requires at least {minimumChance}% success.",
            ForgeResult.GuaranteedChanceRequired => $"Enhancement from +{guaranteedFromLevel} requires 100% success.",
            ForgeResult.ExcessStones => "Too many enhancement stones selected.",
            ForgeResult.MaxLevel => "MAX LEVEL",
            _ => "Upgrade unavailable. Please check the current level."
        };
    }

    public readonly struct EnhancementStone
    {
        public int Grade { get; }
        public bool IsBound { get; }
        public int ItemValue => EquipmentEnhancementRules.Settings?.GetStoneValue(Grade, IsBound) ?? 0;
        public CraftingMaterial Material { get; }

        internal EnhancementStone(int grade, bool isBound, CraftingMaterial material)
        {
            Grade = grade;
            IsBound = isBound;
            Material = material;
        }
    }

    public static class EquipmentEnhancementRules
    {
        public static IReadOnlyList<EnhancementStone> Stones { get; } = CreateStones();

        private static EquipmentEnhancementSettings settings;
        internal static EquipmentEnhancementSettings Settings => settings != null
            ? settings : settings = Resources.Load<EquipmentEnhancementSettings>(EquipmentEnhancementSettings.ResourcePath);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSettings() => settings = null;

        public static int MaximumLevel(ItemData item)
        {
            if (item == null || item.ItemLevelCount == 0) return 0;
            int tier = item.EquipmentSet?.Tier ?? ((int)(item.ItemLevels[0]?.ItemRarity ?? ItemRarityType.Common) + 1);
            return Math.Min(item.ItemLevelCount - 1, Settings?.LevelCap(tier) ?? 0);
        }

        public static Price GetPrice(ItemType type, int targetLevel)
        {
            var cost = Settings?.Cost(type, targetLevel);
            return cost is { StoneValue: > 0 } value ? new Price(EquipmentEnhancementSettings.CurrencyId, value.Fee) : null;
        }

        private static IReadOnlyList<EnhancementStone> CreateStones()
        {
            const int grades = EquipmentEnhancementSettings.StoneGrades;
            var stones = new EnhancementStone[2 * grades];
            for (int i = 0; i < stones.Length; i++)
            {
                int grade = i % grades + 1;
                var material = (CraftingMaterial)((int)CraftingMaterial.RefinementEssence + i);
                stones[i] = new EnhancementStone(grade, i >= grades, material);
            }
            return Array.AsReadOnly(stones);
        }
    }

    // Paid level upgrades in Stage/Armory popups. Equipment creation is handled
    // separately by Crafting.EquipmentCrafting; ItemLevels remain authoritative.
    public sealed class EquipmentForge
    {
        internal const CraftingMaterial StoneMaterial = CraftingMaterial.RefinementEssence;
        private readonly Dictionary<string, ItemData> items = new Dictionary<string, ItemData>(StringComparer.Ordinal);
        private readonly ArmorySave armory;
        private readonly ICurrenciesManager currencies;
        private readonly ISaveManager saves;
        private readonly CraftingInventorySave inventory;
        private readonly EquipmentCrafting crafting;
        private readonly Func<int> rollPercent;
        private bool upgrading;

        public EquipmentForge(ArmoryDatabase database, ArmorySave save, ICurrenciesManager wallets, ISaveManager persistence,
            EquipmentCrafting crafting = null)
            : this(database, save, wallets, persistence, crafting, () => UnityEngine.Random.Range(1, EquipmentEnhancementSettings.MaxChance + 1)) { }

        internal EquipmentForge(ArmoryDatabase database, ArmorySave save, ICurrenciesManager wallets, ISaveManager persistence,
            EquipmentCrafting crafting, Func<int> rollPercent)
        {
            armory = save; currencies = wallets; saves = persistence;
            this.crafting = crafting;
            this.rollPercent = rollPercent;
            inventory = crafting?.Inventory ?? saves.GetSave<CraftingInventorySave>(CraftingInventorySave.SaveKey);
            foreach (var item in database.Items)
                if (item != null && !string.IsNullOrEmpty(item.Id) && !items.ContainsKey(item.Id)) items.Add(item.Id, item);
        }

        public long GetStoneCount(int index) => index >= 0 && index < EquipmentEnhancementRules.Stones.Count
            ? inventory.Count(StoneKey(index)) : 0;

        private static string StoneKey(int index) =>
            CraftingInventorySave.MaterialKey(EquipmentEnhancementRules.Stones[index].Material);

        public ForgeQuote GetQuote(string id, IReadOnlyList<int> selectedStones = null) =>
            GetQuote(id, armory?.IsInitialized == true ? armory.GetItem(id) : null, selectedStones);

        internal ForgeQuote GetQuoteForItem(ItemSaveData item, IReadOnlyList<int> selectedStones = null) =>
            GetQuote(item?.Id, item, selectedStones);

        private ForgeQuote GetQuote(string id, ItemSaveData owned, IReadOnlyList<int> selectedStones)
        {
            var quote = new ForgeQuote { result = ForgeResult.InvalidData };
            if (string.IsNullOrEmpty(id) || !items.TryGetValue(id, out quote.item) || armory?.IsInitialized != true) return quote;
            if (owned == null || !armory.GetItems().Contains(owned)) { quote.result = ForgeResult.Locked; return quote; }
            quote.save = owned;
            quote.level = quote.save.Level;
            if (quote.level < 0 || quote.item.ItemLevels == null || quote.level >= quote.item.ItemLevelCount) return quote;
            quote.current = quote.save.ResolveLevel(quote.item, quote.level);
            if (quote.current == null || quote.current.Stats == null) return quote;
            var rules = EquipmentEnhancementRules.Settings;
            if (rules == null || !rules.HasValidRules) return quote;
            if (quote.level >= EquipmentEnhancementRules.MaximumLevel(quote.item))
            { quote.result = ForgeResult.MaxLevel; return quote; }
            int targetLevel = quote.level + 1;
            quote.next = quote.save.ResolveLevel(quote.item, targetLevel);
            if (quote.next == null || quote.next.Stats == null) return quote;
            var cost = rules.Cost(quote.item.ItemType, targetLevel);
            if (cost.StoneValue <= 0) return quote;
            quote.requiredStoneValue = (long)decimal.Ceiling(cost.StoneValue);
            quote.minimumChance = rules.MinimumChance;
            quote.guaranteedFromLevel = rules.GuaranteedFromLevel;
            quote.price = new Price(EquipmentEnhancementSettings.CurrencyId, cost.Fee);
            quote.wallet = currencies.GetCurrency(quote.price.CurrencyId, false);
            if (quote.wallet == null) return quote;
            var stones = EquipmentEnhancementRules.Stones;
            if (selectedStones != null && selectedStones.Count != stones.Count) return quote;
            for (int i = 0; i < stones.Count; i++)
            {
                long count = GetStoneCount(i);
                quote.ownedStones += Math.Min(long.MaxValue - quote.ownedStones, count);
                int selected = selectedStones?[i] ?? 0;
                if (selected < 0 || selected > int.MaxValue - quote.requiredStones) return quote;
                quote.requiredStones += selected;
                if (selected > count) { quote.result = ForgeResult.InsufficientStones; return quote; }
                if (selected == 0) continue;
                int value = stones[i].ItemValue;
                if (value <= 0) return quote;
                quote.stoneValue += (long)selected * value;
            }
            quote.result = quote.requiredStones == 0 ? ForgeResult.InsufficientStones :
                rules.CheckChance(targetLevel, quote.stoneValue, cost.StoneValue,
                    out quote.rawChance, out quote.successChance);
            if (quote.result == ForgeResult.Ready && !quote.wallet.CanAfford(quote.price.Amount))
                quote.result = ForgeResult.InsufficientFunds;
            return quote;
        }

        public ForgeResult TryUpgrade(string id, int expectedLevel, IReadOnlyList<int> selectedStones = null) =>
            TryUpgrade(id, armory?.IsInitialized == true ? armory.GetItem(id) : null, expectedLevel, selectedStones);

        internal ForgeResult TryUpgradeItem(ItemSaveData item, int expectedLevel, IReadOnlyList<int> selectedStones) =>
            TryUpgrade(item?.Id, item, expectedLevel, selectedStones);

        private ForgeResult TryUpgrade(string id, ItemSaveData owned, int expectedLevel, IReadOnlyList<int> selectedStones)
        {
            if (upgrading || (saves as SaveManager)?.IsGameplayWriteDeferred == true) return ForgeResult.Busy;
            int[] selection = null;
            if (selectedStones != null && selectedStones.Count == EquipmentEnhancementRules.Stones.Count)
            {
                selection = new int[selectedStones.Count];
                for (int i = 0; i < selection.Length; i++) selection[i] = selectedStones[i];
                selectedStones = selection;
            }
            var quote = GetQuote(id, owned, selectedStones);
            if (quote.save != null && quote.level != expectedLevel) return ForgeResult.StaleLevel;
            if (quote.result != ForgeResult.Ready) return quote.result;
            upgrading = true;
            var charged = false;
            var succeeded = false;
            try
            {
                // Debit both costs before the roll. Observers see the final outcome and balances.
                var paid = quote.wallet.TryWithdrawAndCommit(quote.price.Amount, () =>
                {
                    bool usesBoundStone = false;
                    for (int i = 0; i < selection.Length; i++)
                    {
                        if (selection[i] == 0) continue;
                        inventory.SpendValidated(StoneKey(i), selection[i]);
                        usesBoundStone |= EquipmentEnhancementRules.Stones[i].IsBound;
                    }
                    quote.save.RecordEnhancementSpend(quote.price.Amount, selection);
                    charged = true;
                    succeeded = rollPercent() <= quote.successChance;
                    if (succeeded)
                    {
                        if (usesBoundStone) quote.save.BindFromEnhancement();
                        quote.save.Level = quote.level + 1;
                    }
                });
                return !paid ? ForgeResult.InsufficientFunds : succeeded ? ForgeResult.Success : ForgeResult.RollFailed;
            }
            finally
            {
                try
                {
                    if (charged)
                    {
                        try
                        {
                            if (succeeded)
                                GameController.AchievementsManager?.RecordDaily(Achievements.DailyAchievementType.EquipmentUpgrades);
                        }
                        finally
                        {
                            saves.Save(false);
                            crafting?.PublishInventoryChanged(saved: true);
                        }
                    }
                }
                finally { upgrading = false; }
            }
        }
    }
}
