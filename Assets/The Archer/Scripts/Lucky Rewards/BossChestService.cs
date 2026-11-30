using System;
using System.Collections.Generic;
using MrX.Save;
using UnityEngine;

namespace MrX.Rewards
{
    [Serializable] public sealed class BossChestReceipt
    {
        public string key, runToken;
        public LuckyGrant grant;
        public bool missedDrop;
        // claimed is the old persisted grant flag. Never re-grant legacy receipts.
        public bool claimed, collected;
        public bool settlementRequested;
        public int maxLevelDuplicateGold = 100;
    }
    [Serializable] public sealed class BossChestSave : ISave
    {
        public string runToken;
        public List<BossChestReceipt> receipts = new List<BossChestReceipt>();
        public void Flush() { }
    }
    public sealed class BossChestService
    {
        private readonly ILuckyRewardDelivery delivery;
        private readonly ArmoryManager armory;
        private readonly BossChestSave save;
        private readonly ISaveManager saves;
        private bool busy;
        public BossChestService(ArmoryManager armory, ILuckyRewardDelivery delivery, ISaveManager saves)
        {
            this.armory = armory; this.delivery = delivery; this.saves = saves; save = saves.GetSave<BossChestSave>("Boss Chests");
            if (save.receipts == null) save.receipts = new List<BossChestReceipt>();
            foreach (var receipt in save.receipts) if (receipt != null && string.IsNullOrEmpty(receipt.runToken)) receipt.runToken = save.runToken;
        }
        public BossChestReceipt Prepare(string runToken, string key, BossChestRewards table, double roll, double quantity)
        {
            if (!CanPrepare(runToken, key, roll, quantity)) return null;
            var previous = FindReceipt(runToken, key);
            if (previous != null) return previous.missedDrop ? null : previous;
            if (table == null || !(table.dropChance > 0) || table.dropChance > 100) return null;

            double chestChance = table.dropChance / 100d;
            if (chestChance < 1 && roll >= chestChance)
            {
                if (table.IsValid(out _)) RecordMiss(runToken, key);
                return null;
            }
            return PreparePrize(runToken, key, table.Pick(roll / chestChance), quantity);
        }

        // Stage Creator Chance is an absolute percentage until the total reaches 100.
        // Above 100, normalize the weights and still create at most one chest.
        public BossChestReceipt PrepareFromDrops(string token, string key, List<EnemyDropData> drops, float hp, double roll, double quantity)
        {
            if (!CanPrepare(token, key, roll, quantity)) return null;
            var previous = FindReceipt(token, key);
            if (previous != null) return previous.missedDrop ? null : previous;
            if (drops == null) return null;

            double total = 0;
            EnemyDropData last = null;
            foreach (var drop in drops)
            {
                float chance = GetEquipmentChance(drop, hp);
                if (chance <= 0) continue;
                total += chance;
                last = drop;
            }
            if (last == null) return null;

            double target = roll * Math.Max(100d, total);
            if (total < 100 && target >= total)
            {
                // The same boss can be fought again when resuming an unfinished wave.
                // Store its miss so reloading cannot turn it into a new loot roll.
                RecordMiss(token, key);
                return null;
            }

            double sum = 0;
            var selected = last;
            foreach (var drop in drops)
            {
                float chance = GetEquipmentChance(drop, hp);
                if (chance <= 0) continue;
                sum += chance;
                if (target < sum)
                {
                    selected = drop;
                    break;
                }
            }
            return PreparePrize(token, key, new LuckyPrize { kind = LuckyRewardKind.Equipment, item = selected.ItemData }, quantity);
        }

        private bool CanPrepare(string token, string key, double roll, double quantity) =>
            !busy && !string.IsNullOrEmpty(token) && !string.IsNullOrEmpty(key) &&
            roll >= 0 && roll <= 1 && quantity >= 0 && quantity <= 1;

        private BossChestReceipt FindReceipt(string token, string key) =>
            save.receipts.Find(receipt => receipt != null && receipt.runToken == token && receipt.key == key);

        private void RecordMiss(string token, string key) =>
            AddReceipt(new BossChestReceipt { key = key, runToken = token, missedDrop = true });

        private static float GetEquipmentChance(EnemyDropData drop, float hp)
        {
            if (drop == null || drop.DropType != Drop.DropType.Item || drop.ItemData == null) return 0;
            float chance = drop.GetChance(hp);
            return chance > 0 && !float.IsInfinity(chance) ? chance : 0;
        }

        private BossChestReceipt PreparePrize(string token, string key, LuckyPrize prize, double quantity)
        {
            if (prize == null || prize.item == null || prize.minimumAmount < 1 || prize.maximumAmount < prize.minimumAmount || prize.maximumAmount > 1000000) return null;
            if (prize.kind != LuckyRewardKind.Equipment && prize.kind != LuckyRewardKind.Fragments) return null;
            if (armory != null && armory.GetItemData(prize.item.Id) != prize.item) return null;
            if (prize.kind == LuckyRewardKind.Equipment && (prize.minimumAmount != 1 || prize.maximumAmount != 1)) return null;
            int amount = prize.minimumAmount + Math.Min(prize.maximumAmount - prize.minimumAmount, (int)(quantity * ((long)prize.maximumAmount - prize.minimumAmount + 1)));
            // Selection is run-local. Ownership/full-bag/MAX compensation is resolved
            // at settlement, not when the chest drops or is picked up.
            var grant = new LuckyGrant { kind = prize.kind, itemId = prize.item.Id, amount = amount, title = prize.item.ItemName + (prize.kind == LuckyRewardKind.Fragments ? " fragments" : "") };
            var receipt = new BossChestReceipt { key = key, runToken = token, grant = grant, maxLevelDuplicateGold = prize.maxLevelDuplicateGold };
            AddReceipt(receipt);
            return receipt;
        }

        private void AddReceipt(BossChestReceipt receipt)
        {
            if (save.runToken != receipt.runToken)
            {
                save.receipts.RemoveAll(r => r == null || r.runToken != receipt.runToken && (!r.collected || r.claimed));
                save.runToken = receipt.runToken;
            }
            save.receipts.Add(receipt);
        }
        public bool Claim(BossChestReceipt receipt)
        {
            if (busy || receipt == null || receipt.missedDrop || receipt.claimed || receipt.collected || receipt.grant == null || !save.receipts.Contains(receipt)) return false;
            receipt.collected = true; return true;
        }
        public List<LuckyGrant> GetCollected(string token)
        {
            var result = new List<LuckyGrant>();
            foreach (var receipt in save.receipts) if (receipt != null && !receipt.missedDrop && receipt.runToken == token && receipt.collected && receipt.grant != null) result.Add(receipt.grant);
            return result;
        }
        public void CommitRun(string token)
        {
            if (busy) return; busy = true;
            try
            {
                foreach (var receipt in save.receipts)
                {
                    if (receipt == null || receipt.missedDrop || receipt.runToken != token || !receipt.collected || receipt.claimed || receipt.grant == null) continue;
                    receipt.settlementRequested = true;
                    var prior = receipt.grant;
                    var p = new LuckyPrize { kind = prior.kind, item = !string.IsNullOrEmpty(prior.itemId) ? armory?.GetItemData(prior.itemId) : null, maxLevelDuplicateGold = receipt.maxLevelDuplicateGold };
                    if (!delivery.Resolve(p, prior.amount, 0, out var actual)) { prior.pendingDelivery = true; continue; }
                    receipt.claimed = true; receipt.grant = actual; delivery.Grant(actual);
                }
            }
            finally { busy = false; }
        }
        // Only retry rewards from an already finalized run (e.g. a capped wallet).
        // Ground loot and unfinished runs are never awarded on loading the menu.
        public void RecoverPending()
        {
            var tokens = new HashSet<string>(); int before = 0;
            foreach (var r in save.receipts) if (r != null)
            { if (r.claimed) before++; else if (r.collected && r.settlementRequested) tokens.Add(r.runToken); }
            foreach (var token in tokens) CommitRun(token);
            int after = 0; foreach (var r in save.receipts) if (r != null && r.claimed) after++;
            if (after != before) saves.Save(false);
        }
    }
}
