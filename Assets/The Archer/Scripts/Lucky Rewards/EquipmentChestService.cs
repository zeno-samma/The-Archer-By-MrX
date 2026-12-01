using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Currency;
using MrX.Save;
using UnityEngine;

namespace MrX.Rewards
{
    public enum EquipmentChestPurchaseResult
    {
        Ready,
        Success,
        InsufficientFunds,
        InvalidConfiguration,
        PendingReward,
        Busy,
        RewardUnavailable
    }

    [Serializable]
    public sealed class EquipmentChestReward
    {
        [SerializeField] private string itemId;
        [SerializeField] private string title;
        [SerializeField] private ItemRarityType rarity;
        [SerializeField] private int level;
        [SerializeField] private bool queued;
        [SerializeField] private int compensationGold;

        public string ItemId => itemId;
        public string Title => title;
        public ItemRarityType Rarity => rarity;
        public int Level => level;
        public bool Queued => queued;
        public int CompensationGold => compensationGold;

        internal EquipmentChestReward(ItemData item, ItemRarityType rarity, int level, bool queued, int compensationGold)
        {
            itemId = item.Id;
            title = item.ItemName;
            this.rarity = rarity;
            this.level = level;
            this.queued = queued;
            this.compensationGold = compensationGold;
        }
    }

    [Serializable]
    public sealed class EquipmentChestReceipt
    {
        [SerializeField] private string tableId;
        [SerializeField] private long sequence;
        [SerializeField] private EquipmentChestReward[] rewards;
        [SerializeField] private bool acknowledged;

        public string TableId => tableId;
        public long Sequence => sequence;
        public IReadOnlyList<EquipmentChestReward> Rewards => rewards;
        internal bool IsUnseen => !acknowledged && sequence > 0 && !string.IsNullOrEmpty(tableId) &&
            rewards != null && (rewards.Length == 1 || rewards.Length == 10) &&
            Array.TrueForAll(rewards, reward => reward != null && !string.IsNullOrEmpty(reward.ItemId));

        internal EquipmentChestReceipt(string tableId, long sequence, EquipmentChestReward[] rewards)
        {
            this.tableId = tableId;
            this.sequence = sequence;
            this.rewards = rewards;
        }

        internal void Acknowledge() => acknowledged = true;
    }

    [Serializable]
    public sealed class EquipmentChestSave : ISave
    {
        [Serializable]
        private sealed class Progress
        {
            public string tableId;
            public int misses;
        }

        [SerializeField] private List<Progress> progress = new List<Progress>();
        [SerializeField] private long sequence;
        [SerializeField] private EquipmentChestReceipt latestReceipt;

        internal long Sequence => sequence;
        internal bool Busy { get; set; }
        internal EquipmentChestReceipt UnseenReceipt =>
            latestReceipt != null && latestReceipt.IsUnseen && latestReceipt.Sequence == sequence ? latestReceipt : null;

        internal int Misses(string tableId)
        {
            var entry = progress?.Find(value => value != null && value.tableId == tableId);
            return Mathf.Clamp(entry?.misses ?? 0, 0, EquipmentChestData.GuaranteeDraws - 1);
        }

        internal void Commit(EquipmentChestReceipt receipt, int misses)
        {
            progress ??= new List<Progress>();
            var entry = progress.Find(value => value != null && value.tableId == receipt.TableId);
            if (entry == null)
            {
                entry = new Progress { tableId = receipt.TableId };
                progress.Add(entry);
            }
            entry.misses = misses;
            sequence = receipt.Sequence;
            latestReceipt = receipt;
        }

        public void Flush() { }
    }

    public sealed class EquipmentChestService
    {
        private readonly ICurrenciesManager wallets;
        private readonly ISaveManager persistence;
        private readonly ArmoryManager armory;
        private readonly EquipmentChestSave save;
        private readonly Func<int, int> roll;

        public event Action Changed;
        public EquipmentChestReceipt UnseenReceipt => save.UnseenReceipt;

        public EquipmentChestService(ICurrenciesManager wallets, ISaveManager persistence, ArmoryManager armory)
            : this(wallets, persistence, armory, max => UnityEngine.Random.Range(0, max)) { }

        internal EquipmentChestService(ICurrenciesManager wallets, ISaveManager persistence, ArmoryManager armory, Func<int, int> roll)
        {
            this.wallets = wallets;
            this.persistence = persistence;
            this.armory = armory;
            this.roll = roll;
            save = persistence.GetSave<EquipmentChestSave>("Equipment Chests");
        }

        public int RemainingUntilGuarantee(EquipmentChestData table) =>
            EquipmentChestData.GuaranteeDraws - save.Misses(table != null ? table.Id : null);

        public (int Keys, int CurrencyAmount) GetPayment(EquipmentChestData table, int count)
        {
            if (table == null || (count != 1 && count != 10)) return default;

            int keys = Mathf.Clamp(GetKeyWallet(table)?.Amount ?? 0, 0, count);
            long configuredPrice = count == 1 ? table.SinglePrice : table.TenPrice;
            // Keep the configured batch discount even if keys pay for part of the batch.
            int currencyAmount = (int)((configuredPrice * (count - keys) + count - 1) / count);
            return (keys, currencyAmount);
        }

        private CurrencySave GetKeyWallet(EquipmentChestData table) =>
            string.IsNullOrWhiteSpace(table.KeyCurrencyId) ? null : wallets.GetCurrency(table.KeyCurrencyId, false);

        public EquipmentChestPurchaseResult State(EquipmentChestData table, int count)
        {
            if (save.Busy) return EquipmentChestPurchaseResult.Busy;
            if (UnseenReceipt != null) return EquipmentChestPurchaseResult.PendingReward;
            if ((count != 1 && count != 10) || table == null || armory == null || armory.Bag == null ||
                save.Sequence == long.MaxValue || !table.IsValid(armory)) return EquipmentChestPurchaseResult.InvalidConfiguration;
            var wallet = wallets.GetCurrency(table.CurrencyId, false);
            if (wallet == null) return EquipmentChestPurchaseResult.InvalidConfiguration;
            return wallet.CanAfford(GetPayment(table, count).CurrencyAmount)
                ? EquipmentChestPurchaseResult.Ready : EquipmentChestPurchaseResult.InsufficientFunds;
        }

        public EquipmentChestPurchaseResult TryPurchase(EquipmentChestData table, int count, out EquipmentChestReceipt receipt)
        {
            receipt = null;
            var state = State(table, count);
            if (state != EquipmentChestPurchaseResult.Ready) return state;

            save.Busy = true;
            bool committed = false;
            try
            {
                var wallet = wallets.GetCurrency(table.CurrencyId, false);
                var keyWallet = GetKeyWallet(table);
                var payment = GetPayment(table, count);
                if (!TryPlanRewards(table, count, out var rewards, out var equipment, out int misses, out long compensation))
                    return EquipmentChestPurchaseResult.InvalidConfiguration;

                var gold = wallets.GetCurrency("gold", false);
                long goldCost = (ReferenceEquals(wallet, gold) ? payment.CurrencyAmount : 0L) +
                    (ReferenceEquals(keyWallet, gold) ? payment.Keys : 0L);
                if (compensation > 0 && (gold == null || compensation > int.MaxValue ||
                    gold.Amount - goldCost + compensation > int.MaxValue))
                    return EquipmentChestPurchaseResult.RewardUnavailable;

                var selected = new EquipmentChestReceipt(table.Id, save.Sequence + 1, rewards);
                if (!wallet.TryWithdrawAndCommit(payment.CurrencyAmount, keyWallet, payment.Keys, () =>
                {
                    armory.GrantEquipmentLoot(equipment, () =>
                    {
                        save.Commit(selected, misses);
                        committed = true;
                        if (compensation > 0) gold.Deposit((int)compensation);
                    });
                })) return EquipmentChestPurchaseResult.InsufficientFunds;

                receipt = selected;
                return EquipmentChestPurchaseResult.Success;
            }
            finally
            {
                try { if (committed) persistence.Save(false); }
                finally
                {
                    save.Busy = false;
                    if (committed) Changed?.Invoke();
                }
            }
        }

        private bool TryPlanRewards(EquipmentChestData table, int count, out EquipmentChestReward[] rewards,
            out List<ItemData> equipment, out int misses, out long compensation)
        {
            rewards = new EquipmentChestReward[count];
            equipment = new List<ItemData>(count);
            misses = save.Misses(table.Id);
            compensation = 0;
            var bag = armory.Bag.Save;
            int freeSlots = bag.BagCapacity - bag.UsedSlots;
            var projected = new Dictionary<string, (int level, bool queued)>();

            for (int i = 0; i < count; i++)
            {
                bool guaranteed = misses == EquipmentChestData.GuaranteeDraws - 1;
                if (!table.TryDraw(guaranteed, roll, out var item, out var rarity)) return false;
                misses = (int)rarity >= (int)table.GuaranteeRarity ? 0 : misses + 1;

                if (!projected.TryGetValue(item.Id, out var current))
                {
                    var owned = bag.GetItem(item.Id);
                    current = (owned?.Level ?? -1, owned == null && freeSlots <= 0);
                    if (current.queued)
                    {
                        var pending = bag.PendingEquipment.Find(entry => entry.id == item.Id);
                        current.level = pending != null ? pending.amount - 1 : -1;
                    }
                    else if (owned == null)
                    {
                        freeSlots--;
                    }
                }

                int maxLevel = item.ItemLevelCount - 1;
                if (current.level >= maxLevel)
                {
                    compensation += table.MaxLevelDuplicateGold;
                    rewards[i] = new EquipmentChestReward(item, rarity, maxLevel, false, table.MaxLevelDuplicateGold);
                    continue;
                }

                current.level++;
                projected[item.Id] = current;
                equipment.Add(item);
                rewards[i] = new EquipmentChestReward(item, rarity, current.level, current.queued, 0);
            }
            return true;
        }

        public Sprite Icon(EquipmentChestReward reward)
        {
            if (reward == null) return null;
            if (reward.CompensationGold > 0) return wallets.GetCurrency("gold", false)?.Data?.Icon;
            return armory.GetItemData(reward.ItemId)?.Icon;
        }

        public bool Acknowledge(long sequence)
        {
            var receipt = UnseenReceipt;
            if (save.Busy || receipt == null || receipt.Sequence != sequence) return false;
            receipt.Acknowledge();
            persistence.Save(false);
            Changed?.Invoke();
            return true;
        }
    }
}
