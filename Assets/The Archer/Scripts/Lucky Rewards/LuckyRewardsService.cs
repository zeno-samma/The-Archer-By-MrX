using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Save;
using UnityEngine;

namespace MrX.Rewards
{
    [Serializable] public sealed class LuckyGrant
    {
        public LuckyRewardKind kind;
        public string currencyId, itemId, title;
        public string heroId;
        public string runeId;
        public CraftingMaterial material;
        public int amount;
        public bool queuedEquipment;
        public bool pendingDelivery;
        public int equipmentRollSeed;

        public string DisplayTitle
        {
            get
            {
                // Older receipts store the previous hero reward label.
                const string previousSuffix = " shards";
                return kind == LuckyRewardKind.HeroShard && title != null &&
                    title.EndsWith(previousSuffix, StringComparison.OrdinalIgnoreCase)
                    ? title.Substring(0, title.Length - previousSuffix.Length) + " Hero Cards"
                    : title;
            }
        }
    }
    [Serializable] public sealed class LuckyReceipt
    {
        public long sequence;
        public string tableId, prizeId;
        public int prizeIndex;
        public bool acknowledged;
        public LuckyGrant grant;
        public LuckyGrant milestoneGrant;
        public int milestoneSpins;
    }
    [Serializable] public sealed class LuckyRewardsSave : ISave
    {
        public long sequence;
        public LuckyReceipt lastReceipt;
        [SerializeField] private List<LuckyWheelEventSave> wheelEvents = new List<LuckyWheelEventSave>();
        internal bool Purchasing { get; set; }
        // Unity can deserialize an inline null class as a default-valued object.
        // A receipt exists only after a positive, committed purchase sequence.
        public bool HasUnseen => lastReceipt != null && lastReceipt.sequence > 0 && lastReceipt.sequence <= sequence &&
            !string.IsNullOrEmpty(lastReceipt.tableId) && !string.IsNullOrEmpty(lastReceipt.prizeId) &&
            lastReceipt.grant != null && lastReceipt.grant.amount > 0 && !lastReceipt.acknowledged;

        internal LuckyWheelEventSave FindWheel(string tableId) =>
            wheelEvents?.Find(value => value != null && value.tableId == tableId);

        internal LuckyWheelEventSave GetWheel(string tableId)
        {
            var existing = FindWheel(tableId);
            if (existing != null) return existing;
            wheelEvents ??= new List<LuckyWheelEventSave>();
            var added = new LuckyWheelEventSave { tableId = tableId };
            wheelEvents.Add(added);
            return added;
        }

        public void Flush() { }
    }
    public interface ILuckyRewardDelivery
    {
        bool Resolve(LuckyPrize prize, int amount, int gemCost, out LuckyGrant grant);
        void Grant(LuckyGrant grant);
        Sprite Icon(LuckyGrant grant);
    }
    public enum LuckyPurchaseResult { Ready, Success, InsufficientGems, InvalidConfiguration, PendingReward, Busy, RewardUnavailable, NoAdSpinsRemaining, AdRequired, TimeUnconfirmed }
    public sealed class LuckyRewardsService
    {
        public LuckyRewardsSave Save { get; }
        public ILuckyRewardDelivery Delivery { get; }
        public event Action Changed;
        private readonly ICurrenciesManager wallets;
        private readonly ISaveManager persistence;
        private readonly Func<DateTime> utcNow;

        public LuckyRewardsService(ICurrenciesManager wallets, ISaveManager persistence, ILuckyRewardDelivery delivery)
            : this(wallets, persistence, delivery, () => TrustedClock.UtcNow) { }

        internal LuckyRewardsService(ICurrenciesManager wallets, ISaveManager persistence, ILuckyRewardDelivery delivery,
            Func<DateTime> utcNow)
        {
            this.wallets = wallets;
            this.persistence = persistence;
            this.utcNow = utcNow;
            Delivery = delivery;
            Save = persistence.GetSave<LuckyRewardsSave>("Lucky Rewards");
        }

        public LuckyWheelProgress WheelProgress(LuckyRewardTable table)
        {
            var settings = GetEvent(table);
            if (settings == null || !settings.IsValid()) return default;
            var progress = ProgressAt(table, settings, utcNow());
            return new LuckyWheelProgress(progress.spins, settings.adSpinsPerDay - progress.ads, settings.EndOfSeason(progress.season));
        }

        public LuckyPurchaseResult State(LuckyRewardTable table) => EvaluateState(table, false, utcNow(), out _);
        public LuckyPurchaseResult AdSpinState(LuckyRewardTable table) => EvaluateState(table, true, utcNow(), out _);

        public bool IsPrizeAvailable(LuckyPrize prize)
        {
            if (prize == null || !prize.enabled) return false;
            if (prize.kind == LuckyRewardKind.Rune)
                return prize.rune != null && !RuneAvailabilitySettings.IsBanned(prize.rune);
            if (prize.kind == LuckyRewardKind.RandomGoodRune)
            {
                foreach (var rune in RuneInventory.RewardCandidates)
                    if (rune.Quality == RuneQuality.Good && RuneBalanceSettings.DropWeight(rune.BonusType) > 0) return true;
                return false;
            }
            return prize.kind != LuckyRewardKind.RandomHeroShard ||
                !(Delivery is LuckyRewardDelivery delivery) || delivery.HasHeroCardTarget();
        }

        private LuckyPurchaseResult EvaluateState(LuckyRewardTable table, bool usedAd, DateTime now, out LuckyWheelMilestone milestone)
        {
            milestone = null;
            if (Save.Purchasing) return LuckyPurchaseResult.Busy;
            if (table == null || !table.IsValid(out _) || Save.sequence == long.MaxValue) return LuckyPurchaseResult.InvalidConfiguration;
            if (Save.HasUnseen) return LuckyPurchaseResult.PendingReward;
            var settings = GetEvent(table);
            if (usedAd && settings == null) return LuckyPurchaseResult.InvalidConfiguration;
            if (!usedAd && settings != null) return LuckyPurchaseResult.AdRequired;
            if (settings != null && !TrustedClock.IsReal(now)) return LuckyPurchaseResult.TimeUnconfirmed;
            var progress = ProgressAt(table, settings, now);
            if (usedAd && progress.ads >= settings.adSpinsPerDay) return LuckyPurchaseResult.NoAdSpinsRemaining;
            if (settings != null && progress.spins < int.MaxValue) milestone = settings.AtSpin(progress.spins + 1);
            if (milestone != null && !IsPrizeAvailable(milestone.prize)) milestone = null;

            int gemCost = usedAd ? 0 : table.price.Amount;
            var wallet = usedAd ? null : wallets.GetCurrency(table.price.CurrencyId, false);
            if (!usedAd && wallet == null) return LuckyPurchaseResult.InvalidConfiguration;
            if (!TryResolveMilestone(milestone, gemCost, out var milestoneGrant)) return LuckyPurchaseResult.RewardUnavailable;
            bool hasPrize = false;
            foreach (var prize in table.prizes)
            {
                if (!IsPrizeAvailable(prize) || prize.weight <= 0) continue;
                hasPrize = true;
                if (!TryResolvePrize(prize, prize.maximumAmount, gemCost, milestoneGrant, out _))
                    return LuckyPurchaseResult.RewardUnavailable;
            }
            if (!hasPrize) return LuckyPurchaseResult.RewardUnavailable;
            return usedAd || wallet.CanAfford(gemCost) ? LuckyPurchaseResult.Ready : LuckyPurchaseResult.InsufficientGems;
        }

        public LuckyPurchaseResult TryPurchase(LuckyRewardTable table, double selectionRoll, double amountRoll, out LuckyReceipt receipt)
            => TrySpin(table, false, selectionRoll, amountRoll, out receipt);

        internal LuckyPurchaseResult TryAdSpin(LuckyRewardTable table, double selectionRoll, double amountRoll, out LuckyReceipt receipt)
            => TrySpin(table, true, selectionRoll, amountRoll, out receipt);

        private LuckyPurchaseResult TrySpin(LuckyRewardTable table, bool usedAd, double selectionRoll, double amountRoll, out LuckyReceipt receipt)
        {
            receipt = null;
            var now = utcNow();
            var state = EvaluateState(table, usedAd, now, out var milestone);
            if (state != LuckyPurchaseResult.Ready) return state;
            if (double.IsNaN(amountRoll) || double.IsInfinity(amountRoll) || amountRoll < 0 || amountRoll > 1) return LuckyPurchaseResult.InvalidConfiguration;
            int index = table.Pick(selectionRoll, IsPrizeAvailable);
            if (index < 0) return LuckyPurchaseResult.InvalidConfiguration;
            var prize = table.prizes[index];
            int amount = Math.Min(prize.maximumAmount, prize.minimumAmount + (int)(amountRoll * (prize.maximumAmount - prize.minimumAmount + 1)));
            int gemCost = usedAd ? 0 : table.price.Amount;
            if (!TryResolveMilestone(milestone, gemCost, out var milestoneGrant, amountRoll) ||
                !TryResolvePrize(prize, amount, gemCost, milestoneGrant, out var grant, amountRoll)) return LuckyPurchaseResult.RewardUnavailable;
            var selected = new LuckyReceipt
            {
                sequence = Save.sequence + 1,
                tableId = table.id,
                prizeId = prize.id,
                prizeIndex = index,
                grant = grant,
                milestoneGrant = milestoneGrant,
                milestoneSpins = milestone?.spins ?? 0
            };
            var settings = GetEvent(table);
            var progress = ProgressAt(table, settings, now);
            Save.Purchasing = true;
            bool committed = false;
            void Commit()
            {
                // Save the receipt and advance both counters in the same transaction as delivery.
                if (settings != null)
                    Save.GetWheel(table.id).Record(progress.season, progress.day, usedAd, settings.adSpinsPerDay);
                Save.sequence = selected.sequence;
                Save.lastReceipt = selected;
                committed = true;
                try { Delivery.Grant(grant); }
                finally { if (milestoneGrant != null) Delivery.Grant(milestoneGrant); }
            }
            try
            {
                if (usedAd) Commit();
                else if (!wallets.GetCurrency(table.price.CurrencyId, false).TryWithdrawAndCommit(gemCost, Commit))
                    return LuckyPurchaseResult.InsufficientGems;
                receipt = selected; return LuckyPurchaseResult.Success;
            }
            finally
            {
                try { if (committed) { try { persistence.Save(false); } finally { Changed?.Invoke(); } } }
                finally { Save.Purchasing = false; }
            }
        }

        private bool TryResolveMilestone(LuckyWheelMilestone milestone, int gemCost, out LuckyGrant grant, double choiceRoll = 0)
        {
            grant = null;
            return milestone == null || TryResolvePrize(milestone.prize, milestone.prize.minimumAmount, gemCost, null, out grant, choiceRoll);
        }

        private bool TryResolvePrize(LuckyPrize prize, int amount, int gemCost, LuckyGrant milestone, out LuckyGrant grant,
            double choiceRoll = 0)
        {
            bool resolved = Delivery is LuckyRewardDelivery wheelDelivery
                ? wheelDelivery.Resolve(prize, amount, gemCost, choiceRoll, out grant)
                : Delivery.Resolve(prize, amount, gemCost, out grant);
            if (!resolved) return false;
            if (milestone == null || milestone.kind != grant.kind) return true;
            long combined = (long)grant.amount + milestone.amount;
            if (grant.kind == LuckyRewardKind.Currency && milestone.currencyId == grant.currencyId)
            {
                var wallet = wallets.GetCurrency(grant.currencyId, false);
                return wallet != null &&
                    (long)wallet.Amount - (grant.currencyId == "gem" ? gemCost : 0) + combined <= int.MaxValue;
            }
            if (grant.kind == LuckyRewardKind.Material && milestone.material == grant.material)
                return combined <= int.MaxValue && Delivery.Resolve(
                    new LuckyPrize { kind = LuckyRewardKind.Material, material = grant.material },
                    (int)combined, gemCost, out _);
            if (grant.kind == LuckyRewardKind.HeroShard && milestone.heroId == grant.heroId &&
                Delivery is LuckyRewardDelivery heroDelivery)
                return heroDelivery.CanReceiveHeroShards(grant.heroId, combined);
            return true;
        }

        private static LuckyWheelEventSettings GetEvent(LuckyRewardTable table) =>
            table != null && table.wheelEvent != null && table.wheelEvent.enabled ? table.wheelEvent : null;

        private (int season, int day, int spins, int ads) ProgressAt(LuckyRewardTable table, LuckyWheelEventSettings settings, DateTime now)
        {
            if (settings == null) return default;
            int day = settings.DayAt(now);
            int season = settings.SeasonAt(day);
            var stored = Save.FindWheel(table.id);
            if (stored != null && !TrustedClock.IsReal(now)) { day = stored.adDay; season = stored.season; }
            else if (stored?.AlignWith(day, season) == true) persistence.Save(false);
            return (season, day, stored?.SpinsIn(season) ?? 0, stored?.AdsIn(day, settings.adSpinsPerDay) ?? 0);
        }

        public bool Acknowledge(long sequence)
        {
            if (Save.Purchasing || !Save.HasUnseen || Save.lastReceipt.sequence != sequence) return false;
            Save.lastReceipt.acknowledged = true; persistence.Save(false); Changed?.Invoke(); return true;
        }
    }
}
