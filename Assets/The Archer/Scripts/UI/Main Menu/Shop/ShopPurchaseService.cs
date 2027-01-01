using System;
using MrX.Armory;
using MrX.Currency;
using MrX.Rewards;
using MrX.Save;
using UnityEngine;

namespace MrX.Shop
{
    public enum ShopPurchaseResult { Ready, Success, InsufficientFunds, Unavailable, Expired, Busy }

    public sealed class ShopPurchaseService
    {
        private const int MaxPacksPerPurchase = 99;

        private readonly ShopCatalog catalog;
        private readonly ArmoryManager armory;
        private readonly ICurrenciesManager wallets;
        private readonly ISaveManager saves;
        private readonly ILuckyRewardDelivery delivery;
        private readonly Func<DateTime> utcNow;
        private bool purchasing;

        public ShopPurchaseService(ShopCatalog catalog, ArmoryManager armory, ICurrenciesManager wallets, ISaveManager saves)
            : this(catalog, armory, wallets, saves, new LuckyRewardDelivery(armory, wallets), () => TrustedClock.UtcNow) { }

        internal ShopPurchaseService(ShopCatalog catalog, ArmoryManager armory, ICurrenciesManager wallets,
            ISaveManager saves, ILuckyRewardDelivery delivery, Func<DateTime> utcNow)
        {
            this.catalog = catalog;
            this.armory = armory;
            this.wallets = wallets;
            this.saves = saves;
            this.delivery = delivery;
            this.utcNow = utcNow;
        }

        public int Balance(string currencyId) => Wallet(currencyId)?.Amount ?? 0;
        public Sprite CurrencyIcon(string currencyId) => Wallet(currencyId)?.Data?.Icon;

        private CurrencySave Wallet(string currencyId) =>
            currencyId is "gold" or "gem" ? wallets?.GetCurrency(currencyId, false) : null;

        public bool IsVisible(ShopOffer offer) =>
            catalog != null && offer != null && catalog.Contains(offer) && offer.IsConfigured && offer.IsInTimeWindow(utcNow());

        public ShopPurchaseResult GetState(ShopOffer offer, int packs = 1) =>
            Prepare(offer, packs, out _, out _, out _);

        public int GetMaxPacks(ShopOffer offer)
        {
            if (ResolveOffer(offer, out var wallet, out var prize) != ShopPurchaseResult.Ready) return 0;

            int maximum = prize.kind == LuckyRewardKind.Equipment ? 1 : MaxPacksPerPurchase;
            maximum = Math.Min(maximum, Math.Min(wallet.Amount / offer.PriceAmount, int.MaxValue / offer.Quantity));
            int available = 0;

            // Delivery capacity is monotonic: if a quantity does not fit, a larger one cannot fit either.
            while (available < maximum)
            {
                int packs = (available + maximum + 1) / 2;
                if (ResolveDelivery(prize, offer.Quantity * packs, out _)) available = packs;
                else maximum = packs - 1;
            }

            return available;
        }

        public ShopPurchaseResult TryPurchase(ShopOffer offer, int packs = 1)
        {
            var state = Prepare(offer, packs, out var wallet, out var grant, out int totalPrice);
            if (state != ShopPurchaseResult.Ready) return state;

            purchasing = true;
            bool committed = false;
            try
            {
                bool paid = wallet.TryWithdrawAndCommit(totalPrice, () =>
                {
                    if (grant.kind == LuckyRewardKind.Equipment) grant.equipmentRollSeed = ItemSaveData.NewRollSeed();
                    committed = true;
                    delivery.Grant(grant);
                });
                return paid ? ShopPurchaseResult.Success : ShopPurchaseResult.InsufficientFunds;
            }
            finally
            {
                try
                {
                    if (committed) saves.Save(false);
                }
                finally { purchasing = false; }
            }
        }

        private ShopPurchaseResult Prepare(ShopOffer offer, int packs, out CurrencySave wallet, out LuckyGrant grant,
            out int totalPrice)
        {
            grant = null;
            totalPrice = 0;
            var state = ResolveOffer(offer, out wallet, out var prize);
            if (state != ShopPurchaseResult.Ready) return state;
            if (packs < 1 || packs > MaxPacksPerPurchase || (prize.kind == LuckyRewardKind.Equipment && packs != 1) ||
                packs > int.MaxValue / offer.Quantity || packs > int.MaxValue / offer.PriceAmount)
                return ShopPurchaseResult.Unavailable;

            if (!ResolveDelivery(prize, offer.Quantity * packs, out grant)) return ShopPurchaseResult.Unavailable;
            totalPrice = offer.PriceAmount * packs;
            return wallet.CanAfford(totalPrice) ? ShopPurchaseResult.Ready : ShopPurchaseResult.InsufficientFunds;
        }

        private ShopPurchaseResult ResolveOffer(ShopOffer offer, out CurrencySave wallet, out LuckyPrize prize)
        {
            wallet = null;
            prize = null;
            if (purchasing) return ShopPurchaseResult.Busy;
            if (catalog == null || armory == null || saves == null || offer == null ||
                !catalog.Contains(offer) || !offer.IsConfigured) return ShopPurchaseResult.Unavailable;
            if (!offer.IsInTimeWindow(utcNow())) return ShopPurchaseResult.Expired;

            wallet = Wallet(offer.CurrencyId);
            if (wallet == null) return ShopPurchaseResult.Unavailable;
            prize = offer.CreatePrize();
            if (prize.kind == LuckyRewardKind.Equipment && armory.IsItemUnlocked(prize.item)) return ShopPurchaseResult.Unavailable;
            return ShopPurchaseResult.Ready;
        }

        private bool ResolveDelivery(LuckyPrize prize, int quantity, out LuckyGrant grant) =>
            delivery.Resolve(prize, quantity, 0, out grant) && grant != null && !grant.queuedEquipment;
    }
}
