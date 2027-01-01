using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Quests;
using UnityEngine;

namespace MrX.LoginGifts
{
    /// <summary>What one reward gives right now, after replacing hero cards nobody can use and picking the hero's own weapon.</summary>
    public readonly struct LoginGiftGrant
    {
        public readonly LoginGiftRewardKind Kind;
        public readonly string CurrencyId;
        public readonly int Amount;
        public readonly Sprite Icon;
        public readonly ItemData Item;

        internal LoginGiftGrant(LoginGiftRewardKind kind, string currencyId, int amount, Sprite icon, ItemData item = null)
        {
            Kind = kind;
            CurrencyId = currencyId;
            Amount = amount;
            Icon = icon;
            Item = item;
        }
    }

    /// <summary>One gift per calendar day, once per player. Days come from <see cref="TrustedClock"/>.</summary>
    public static class LoginGift
    {
        public const string SaveKey = "Login Gift";
        internal const string GemCurrencyId = "gem";

        private static LoginGiftDatabase database;
        private static bool claiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            database = null;
            claiming = false;
        }

        public static LoginGiftDatabase Database =>
            database ? database : database = Resources.Load<LoginGiftDatabase>(LoginGiftDatabase.ResourcePath);

        private static LoginGiftSave Profile => GameController.SaveManager?.GetSave<LoginGiftSave>(SaveKey);

        public static int ClaimedDays => Profile?.ClaimedDays ?? 0;

        public static LoginGiftState State
        {
            get
            {
                var profile = Profile;
                return profile == null || Database == null || !Database.IsOpen ? LoginGiftState.Finished
                    : profile.GetState(Database.Days.Count, TrustedClock.UtcNow);
            }
        }

        public static TimeSpan TimeUntilNextDay
        {
            get
            {
                var now = TrustedClock.UtcNow;
                return DailyResetClock.TimeUntilReset(DailyResetClock.GetDay(now), now);
            }
        }

        /// <summary>True once per day while a gift is waiting, so the board opens by itself only one time.</summary>
        public static bool ShouldOpenItself =>
            State == LoginGiftState.Ready && !Profile.WasShown(TrustedClock.UtcNow);

        public static void MarkShown()
        {
            if (State != LoginGiftState.Ready) return;
            Profile.MarkShown(TrustedClock.UtcNow);
            GameController.SaveManager.Save(false);
        }

        public static LoginGiftGrant Resolve(LoginGiftReward reward)
        {
            if (reward.Kind == LoginGiftRewardKind.Equipment)
            {
                var armory = GameController.ArmoryManager;
                var item = armory != null ? armory.ForEquippedHero(reward.Item) : reward.Item;
                return new LoginGiftGrant(reward.Kind, null, 1, item ? item.Icon : null, item);
            }

            if (reward.Kind != LoginGiftRewardKind.HeroCards || CanUseHeroCards())
                return new LoginGiftGrant(reward.Kind, reward.CurrencyId, reward.Amount, reward.Icon);

            var gem = GameController.CurrenciesManager?.GetCurrency(GemCurrencyId, false);
            return new LoginGiftGrant(LoginGiftRewardKind.Currency, GemCurrencyId, reward.Amount * Database.GemsPerUnusableCard, gem?.Data?.Icon);
        }

        private static bool CanUseHeroCards()
        {
            var armory = GameController.ArmoryManager;
            var heroes = armory?.GetAllHeroDataList();
            if (heroes == null) return true;
            foreach (var hero in heroes)
                if (hero != null && armory.GetHeroSave(hero.Id)?.CanReceiveCardDrop(hero) == true) return true;
            return false;
        }

        public static bool TryClaim()
        {
            var persistence = GameController.SaveManager;
            var wallets = GameController.CurrenciesManager;
            var armory = GameController.ArmoryManager;
            if (claiming || State != LoginGiftState.Ready || wallets == null || armory?.Crafting == null ||
                (persistence as Save.SaveManager)?.IsGameplayWriteDeferred == true) return false;

            var profile = Profile;
            var deposits = new Dictionary<CurrencySave, int>();
            var equipment = new List<ItemData>();
            int cards = 0, stones = 0;
            foreach (var reward in Database.Days[profile.ClaimedDays].Rewards)
            {
                var grant = Resolve(reward);
                if (grant.Amount <= 0) return false;
                switch (grant.Kind)
                {
                    case LoginGiftRewardKind.Currency:
                        var wallet = wallets.GetCurrency(grant.CurrencyId, false);
                        if (wallet == null) return false;
                        deposits.TryGetValue(wallet, out int queued);
                        deposits[wallet] = queued + grant.Amount;
                        break;
                    case LoginGiftRewardKind.EnhancementStone: stones += grant.Amount; break;
                    case LoginGiftRewardKind.HeroCards: cards += grant.Amount; break;
                    case LoginGiftRewardKind.Equipment:
                        if (grant.Item == null || armory.GetItemData(grant.Item.Id) == null) return false;
                        equipment.Add(grant.Item);
                        break;
                    default: return false;
                }
            }

            claiming = true;
            try
            {
                // Everything that can fail comes first, so the day is marked only when all of it is delivered.
                if (!CurrencySave.TryDepositRewards(deposits, () =>
                    {
                        if (!StageStarRewards.TryRollHeroCards(armory, cards, out var grants) ||
                            (stones > 0 && !armory.Crafting.Service.AddLoot(
                                new CraftingLoot { material = CraftingMaterial.RefinementEssence, amount = stones }))) return false;

                        profile.MarkClaimed(TrustedClock.UtcNow);
                        foreach (var grant in grants)
                            if (grant.Value > 0) grant.Key.TryAddShards(grant.Value);
                        // A full bag queues the piece instead of losing it.
                        foreach (var item in equipment) armory.AddEquipmentLootToBag(item);
                        return true;
                    })) return false;

                persistence.Save(false);
                return true;
            }
            finally
            {
                claiming = false;
            }
        }
    }
}
