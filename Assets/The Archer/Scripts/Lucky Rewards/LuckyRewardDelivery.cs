using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Development;
using UnityEngine;

namespace MrX.Rewards
{
    public sealed class LuckyRewardDelivery : ILuckyRewardDelivery
    {
        private readonly ArmoryManager armory;
        private readonly ICurrenciesManager wallets;
        public LuckyRewardDelivery(ArmoryManager armory, ICurrenciesManager wallets) { this.armory = armory; this.wallets = wallets; }
        public bool Resolve(LuckyPrize prize, int amount, int gemCost, out LuckyGrant grant) =>
            Resolve(prize, amount, gemCost, 0, out grant);

        internal bool Resolve(LuckyPrize prize, int amount, int gemCost, double choiceRoll, out LuckyGrant grant)
        {
            grant = null; if (prize == null || amount < 1) return false;
            var output = new LuckyGrant { kind = prize.kind, amount = amount, currencyId = prize.currencyId, material = prize.material };
            switch (prize.kind)
            {
                case LuckyRewardKind.Currency:
                    var wallet = wallets?.GetCurrency(prize.currencyId, false); if (wallet == null) return false;
                    long remaining = (long)wallet.Amount - (prize.currencyId == "gem" ? gemCost : 0);
                    if (remaining + amount > int.MaxValue) return false;
                    output.title = wallet.Data != null ? wallet.Data.Name : prize.currencyId; break;
                case LuckyRewardKind.Equipment:
                case LuckyRewardKind.Fragments:
                    var item = prize.item;
                    if (item == null || armory.GetItemData(item.Id) != item || item.ItemLevelCount < 1) return false;
                    output.itemId = item.Id; output.title = item.ItemName;
                    if (prize.kind == LuckyRewardKind.Fragments)
                    {
                        if (item.Crafting == null || !item.Crafting.enabled || !item.Crafting.IsValid() || armory.Crafting == null) return false;
                        bool registered = false;
                        foreach (var recipe in armory.Crafting.Service.Recipes) if (recipe.Id == item.Id) { registered = true; break; }
                        if (!registered) return false;
                        if (armory.Crafting.Service.Inventory.Count(CraftingInventorySave.FragmentKey(item.Id)) > long.MaxValue - amount) return false;
                        output.title += " fragments";
                    }
                    else
                    {
                        if (amount != 1) return false;
                        output.queuedEquipment = !armory.Bag.Save.HasBagSpace;
                    }
                    break;
                case LuckyRewardKind.Material:
                    if (!Enum.IsDefined(typeof(CraftingMaterial), prize.material) || armory?.Crafting == null) return false;
                    var material = armory.Crafting.Database.Material(prize.material);
                    if (material == null || armory.Crafting.Service.Inventory.Count(CraftingInventorySave.MaterialKey(prize.material)) > long.MaxValue - amount) return false;
                    output.title = string.IsNullOrEmpty(material.title) ? prize.material.ToString() : material.title;
                    break;
                case LuckyRewardKind.HeroShard:
                    return ResolveHeroShard(prize.heroShard, amount, out grant);
                case LuckyRewardKind.RandomHeroShard:
                    var shards = new List<LuckyGrant>();
                    var heroes = armory?.GetAllHeroDataList();
                    if (heroes == null) return false;
                    foreach (var hero in heroes)
                        if (CanRollHeroCards(hero) &&
                            ResolveHeroShard(hero.Shard, amount, out var shard)) shards.Add(shard);
                    return Select(shards, choiceRoll, out grant);
                case LuckyRewardKind.Rune:
                case LuckyRewardKind.RandomGoodRune:
                    var inventory = armory?.Bag?.Save;
                    if (inventory == null) return false;
                    if (prize.kind == LuckyRewardKind.Rune)
                        return ResolveRune(inventory, prize.rune, amount, out grant);

                    if (double.IsNaN(choiceRoll) || choiceRoll < 0 || choiceRoll > 1) return false;
                    var runes = new List<RuneData>();
                    foreach (var rune in RuneInventory.RewardCandidates)
                        if (rune.Quality == RuneQuality.Good && inventory.CanReceiveRune(rune, amount))
                            runes.Add(rune);
                    // Keep the wheel deterministic. Reuse the fractional remainder, not the
                    // original sample, when choosing the slot within the selected effect.
                    int Draw(int max)
                    {
                        double scaled = choiceRoll * max;
                        int index = Math.Min(max - 1, (int)scaled);
                        choiceRoll = scaled - index;
                        return index;
                    }
                    return ResolveRune(inventory, RuneInventory.Roll(runes, Draw), amount, out grant);
                case LuckyRewardKind.MysteryGift:
                    var gifts = new List<LuckyGrant>();
                    if (amount != 1 || prize.giftRewards == null) return false;
                    foreach (var entry in prize.giftRewards)
                    {
                        if (entry == null || (entry.kind != LuckyRewardKind.Currency && entry.kind != LuckyRewardKind.Material)) continue;
                        var gift = new LuckyPrize { kind = entry.kind, currencyId = entry.currencyId, material = entry.material };
                        if (Resolve(gift, entry.amount, gemCost, out var resolved)) gifts.Add(resolved);
                    }
                    return Select(gifts, choiceRoll, out grant);
                default: return false;
            }
            grant = output; return true;
        }

        private static bool ResolveRune(ArmorySave inventory, RuneData rune, int amount, out LuckyGrant grant)
        {
            grant = null;
            if (rune == null || RuneAvailabilitySettings.IsBanned(rune) || !inventory.CanReceiveRune(rune, amount)) return false;
            grant = new LuckyGrant { kind = LuckyRewardKind.Rune, runeId = rune.Id, title = rune.Name, amount = amount };
            return true;
        }

        private bool CanRollHeroCards(HeroData hero) =>
            hero != null && armory.GetHeroSave(hero.Id)?.CanReceiveCardDrop(hero) == true;

        internal bool HasHeroCardTarget()
        {
            var heroes = armory?.GetAllHeroDataList();
            if (heroes == null) return false;
            foreach (var hero in heroes)
                if (CanRollHeroCards(hero)) return true;
            return false;
        }

        private bool ResolveHeroShard(HeroShardDefinition shard, int amount, out LuckyGrant grant)
        {
            grant = null;
            var hero = shard != null ? shard.Hero : null;
            if (hero == null || string.IsNullOrEmpty(hero.Id) || hero.Shard != shard || armory?.GetHeroData(hero.Id) != hero) return false;
            if (!CanReceiveHeroShards(hero.Id, amount)) return false;
            grant = new LuckyGrant { kind = LuckyRewardKind.HeroShard, heroId = hero.Id, title = hero.Name + " Hero Cards", amount = amount };
            return true;
        }

        internal bool CanReceiveHeroShards(string id, long amount)
        {
            var heroSave = armory?.GetHeroSave(id);
            return heroSave != null && amount > 0 && amount <= int.MaxValue - (long)heroSave.Shards;
        }

        private static bool Select(List<LuckyGrant> options, double roll, out LuckyGrant grant)
        {
            grant = null;
            if (options.Count == 0 || double.IsNaN(roll) || roll < 0 || roll > 1) return false;
            grant = options[Math.Min(options.Count - 1, (int)(roll * options.Count))];
            return true;
        }

        public void Grant(LuckyGrant grant)
        {
            switch (grant.kind)
            {
                case LuckyRewardKind.Currency: wallets.GetCurrency(grant.currencyId, false).Deposit(grant.amount); break;
                case LuckyRewardKind.Equipment:
                    var item = armory.GetItemData(grant.itemId);
                    if (item != null)
                        grant.queuedEquipment = !armory.AddEquipmentLootToBag(item, grant.equipmentRollSeed);
                    break;
                case LuckyRewardKind.Fragments: armory.Crafting.Service.AddLoot(new CraftingLoot { isFragment = true, itemId = grant.itemId, amount = grant.amount }); break;
                case LuckyRewardKind.Material: armory.Crafting.Service.AddLoot(new CraftingLoot { material = grant.material, amount = grant.amount }); break;
                case LuckyRewardKind.HeroShard:
                    var hero = !string.IsNullOrEmpty(grant.heroId) ? armory.GetHeroData(grant.heroId) : null;
                    if (hero != null) armory.GetHeroSave(hero.Id)?.TryAddShards(grant.amount);
                    break;
                case LuckyRewardKind.Rune:
                    if (armory?.Bag?.Save?.TryReceiveRune(RuneInventory.Find(grant.runeId), grant.amount) == true)
                        armory.NotifyRuneInventoryChanged();
                    break;
            }
        }
        public Sprite Icon(LuckyGrant grant)
        {
            if (grant == null) return null;
            if (grant.kind == LuckyRewardKind.Currency) return wallets.GetCurrency(grant.currencyId, false)?.Data?.Icon;
            if (grant.kind == LuckyRewardKind.Equipment || grant.kind == LuckyRewardKind.Fragments) return armory.GetItemData(grant.itemId)?.Icon;
            if (grant.kind == LuckyRewardKind.HeroShard)
            {
                var hero = !string.IsNullOrEmpty(grant.heroId) ? armory.GetHeroData(grant.heroId) : null;
                return hero?.Shard?.Icon ?? hero?.Icon;
            }
            if (grant.kind == LuckyRewardKind.Rune) return RuneInventory.Find(grant.runeId)?.Icon;
            if (grant.kind == LuckyRewardKind.Material) return armory?.Crafting?.Database.Material(grant.material)?.icon;
            return null;
        }
    }
}
