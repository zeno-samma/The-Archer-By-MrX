using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Currency;
using MrX.Rewards;
using UnityEngine;

namespace MrX
{
    [Serializable]
    public sealed class StageClearReward
    {
        [InspectorName("Thẻ hero")]
        [SerializeField, Min(0)] private int heroCards;
        [InspectorName("Búa đục lỗ")]
        [SerializeField, Min(0)] private int hammers;
        [InspectorName("Rune phẩm Thường")]
        [SerializeField, Min(0)] private int commonRunes;

        public int HeroCards => Mathf.Max(0, heroCards);
        public int Hammers => Mathf.Max(0, hammers);
        public int CommonRunes => Mathf.Max(0, commonRunes);

        public StageClearReward(int heroCards, int hammers, int commonRunes)
        {
            this.heroCards = heroCards;
            this.hammers = hammers;
            this.commonRunes = commonRunes;
        }

        internal bool TryGrant(ArmoryManager armory, ICurrenciesManager wallets, out List<LuckyGrant> grants)
        {
            grants = new List<LuckyGrant>();
            var deposits = new Dictionary<CurrencySave, int>();
            if (Hammers > 0)
            {
                var wallet = wallets?.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false);
                if (wallet == null) return false;
                deposits.Add(wallet, Hammers);
            }

            var inventory = armory?.Bag?.Save;
            if (!StageStarRewards.TryRollHeroCards(armory, HeroCards, out var cardRoll) ||
                !TryRollCommonRunes(inventory, CommonRunes, out var runeRoll)) return false;

            if (!CurrencySave.TryDepositRewards(deposits, () =>
                {
                    foreach (var cards in cardRoll)
                        if (cards.Value > 0) cards.Key.TryAddShards(cards.Value);
                    foreach (var runes in runeRoll)
                        inventory.TryReceiveRune(runes.Key, runes.Value);
                    return true;
                })) return false;

            foreach (var cards in cardRoll)
            {
                if (cards.Value == 0) continue;
                var hero = armory.GetHeroData(cards.Key.Id);
                grants.Add(new LuckyGrant
                {
                    kind = LuckyRewardKind.HeroShard,
                    heroId = cards.Key.Id,
                    title = hero.Name + " Hero Cards",
                    amount = cards.Value
                });
            }
            if (Hammers > 0)
                grants.Add(new LuckyGrant
                {
                    kind = LuckyRewardKind.Currency,
                    currencyId = EquipmentRuneSockets.HammerCurrencyId,
                    title = "Socket Hammer",
                    amount = Hammers
                });
            foreach (var runes in runeRoll)
                grants.Add(new LuckyGrant
                {
                    kind = LuckyRewardKind.Rune,
                    runeId = runes.Key.Id,
                    title = runes.Key.Name,
                    amount = runes.Value
                });
            return true;
        }

        private static bool TryRollCommonRunes(ArmorySave inventory, int amount, out Dictionary<RuneData, int> grants)
        {
            grants = new Dictionary<RuneData, int>();
            if (amount == 0) return true;
            if (inventory == null) return false;

            var candidates = new List<RuneData>();
            bool hasAllowedRune = false;
            foreach (var rune in RuneInventory.RewardCandidates)
            {
                if (rune.Quality != RuneQuality.Standard || RuneBalanceSettings.DropWeight(rune.BonusType) <= 0) continue;
                hasAllowedRune = true;
                if (inventory.CanReceiveRune(rune, 1)) candidates.Add(rune);
            }
            // Keep other stage-clear rewards available when settings ban the entire rune pool.
            if (!hasAllowedRune) return true;

            for (int i = 0; i < amount; i++)
            {
                var rune = RuneInventory.Roll(candidates, max => UnityEngine.Random.Range(0, max));
                if (rune == null) return false;
                grants.TryGetValue(rune, out int count);
                grants[rune] = ++count;
                if (count == int.MaxValue || !inventory.CanReceiveRune(rune, count + 1)) candidates.Remove(rune);
            }
            return true;
        }
    }
}
