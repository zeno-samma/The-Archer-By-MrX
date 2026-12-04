using System;
using System.Collections.Generic;
using MrX.Crafting;
using MrX.Currency;
using MrX.Save;

namespace MrX.Armory
{
    public enum ForgeResult
    {
        Ready, Success, Locked, MaxLevel, InvalidData, InsufficientFunds, StaleLevel, Busy, InsufficientStones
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

        public string BlockReason => result switch
        {
            ForgeResult.Ready or ForgeResult.Success => null,
            ForgeResult.InsufficientFunds => "Not enough currency to upgrade.",
            ForgeResult.InsufficientStones => "Not enough enhancement stones.",
            ForgeResult.MaxLevel => "MAX LEVEL",
            _ => "Upgrade unavailable. Please check the current level."
        };
    }

    // Paid level upgrades in Stage/Armory popups. Equipment creation is handled
    // separately by Crafting.EquipmentCrafting; ItemLevels remain authoritative.
    public sealed class EquipmentForge
    {
        internal const CraftingMaterial StoneMaterial = CraftingMaterial.RefinementEssence;
        private static readonly string StoneKey = CraftingInventorySave.MaterialKey(StoneMaterial);
        private readonly Dictionary<string, ItemData> items = new Dictionary<string, ItemData>(StringComparer.Ordinal);
        private readonly ArmorySave armory;
        private readonly ICurrenciesManager currencies;
        private readonly ISaveManager saves;
        private readonly CraftingInventorySave inventory;
        private readonly EquipmentCrafting crafting;
        private bool upgrading;

        public EquipmentForge(ArmoryDatabase database, ArmorySave save, ICurrenciesManager wallets, ISaveManager persistence,
            EquipmentCrafting crafting = null)
        {
            armory = save; currencies = wallets; saves = persistence;
            this.crafting = crafting;
            inventory = crafting?.Inventory ?? saves.GetSave<CraftingInventorySave>(CraftingInventorySave.SaveKey);
            foreach (var item in database.Items)
                if (item != null && !string.IsNullOrEmpty(item.Id) && !items.ContainsKey(item.Id)) items.Add(item.Id, item);
        }

        public ForgeQuote GetQuote(string id)
        {
            var quote = new ForgeQuote { result = ForgeResult.InvalidData };
            if (string.IsNullOrEmpty(id) || !items.TryGetValue(id, out quote.item) || armory == null || !armory.IsInitialized) return quote;
            quote.save = armory.GetItem(id);
            if (quote.save == null) { quote.result = ForgeResult.Locked; return quote; }
            quote.level = quote.save.Level;
            if (quote.level < 0 || quote.item.ItemLevels == null || quote.level >= quote.item.ItemLevelCount) return quote;
            quote.ownedStones = inventory.Count(StoneKey);
            quote.current = quote.save.ResolveLevel(quote.item, quote.level);
            if (quote.current == null || quote.current.Stats == null) return quote;
            if (quote.level == quote.item.ItemLevelCount - 1) { quote.result = ForgeResult.MaxLevel; return quote; }
            quote.next = quote.save.ResolveLevel(quote.item, quote.level + 1);
            if (quote.next == null || quote.next.Stats == null) return quote;
            quote.price = quote.next.Price;
            if (quote.price == null || quote.price.Amount < 0 || string.IsNullOrWhiteSpace(quote.price.CurrencyId)) return quote;
            quote.wallet = currencies.GetCurrency(quote.price.CurrencyId, false);
            if (quote.wallet == null) return quote;
            quote.requiredStones = quote.level + 1;
            quote.result = !quote.wallet.CanAfford(quote.price.Amount) ? ForgeResult.InsufficientFunds :
                quote.ownedStones < quote.requiredStones ? ForgeResult.InsufficientStones : ForgeResult.Ready;
            return quote;
        }

        public ForgeResult TryUpgrade(string id, int expectedLevel)
        {
            if (upgrading) return ForgeResult.Busy;
            var quote = GetQuote(id);
            if (quote.save != null && quote.level != expectedLevel) return ForgeResult.StaleLevel;
            if (quote.result != ForgeResult.Ready) return quote.result;
            upgrading = true;
            var charged = false;
            try
            {
                // Both costs and the level are committed before any observer runs.
                var paid = quote.wallet.TryWithdrawAndCommit(quote.price.Amount, () =>
                {
                    inventory.SpendValidated(StoneKey, quote.requiredStones);
                    charged = true;
                    quote.save.Level = quote.level + 1;
                });
                return paid ? ForgeResult.Success : ForgeResult.InsufficientFunds;
            }
            finally
            {
                try
                {
                    if (charged)
                    {
                        try
                        {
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
