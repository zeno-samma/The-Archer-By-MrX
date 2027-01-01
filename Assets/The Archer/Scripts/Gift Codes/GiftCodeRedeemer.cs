using System;
using System.Collections;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Currency;
using MrX.Progression;
using MrX.Rewards;
using UnityEngine;

namespace MrX.GiftCodes
{
    public enum GiftCodeStatus
    {
        Success,
        Empty,
        NoNetwork,
        MustWait,
        Unknown,
        NotStarted,
        Expired,
        AlreadyUsed,
        UsedToday,
        GroupUsed,
        LevelTooLow,
        LevelTooHigh,
        WrongVersion,
        CannotDeliver
    }

    public readonly struct GiftCodeResult
    {
        public readonly GiftCodeStatus Status;
        /// <summary>The start, the end or the next reset in UTC, depending on the status.</summary>
        public readonly DateTime Time;
        /// <summary>The required account level or the seconds to wait, depending on the status.</summary>
        public readonly int Number;
        public readonly GiftCode Gift;
        public readonly IReadOnlyList<LuckyGrant> Grants;

        internal GiftCodeResult(GiftCodeStatus status, GiftCode gift = null, DateTime time = default, int number = 0,
            IReadOnlyList<LuckyGrant> grants = null)
        {
            Status = status;
            Gift = gift;
            Time = time;
            Number = number;
            Grants = grants ?? Array.Empty<LuckyGrant>();
        }
    }

    /// <summary>Codes a player types in Settings. Every try reads the real time from the network first.</summary>
    public static class GiftCodeRedeemer
    {
        public const string SaveKey = "Gift Codes";

        private static GiftCodeDatabase database;
        private static int wrongTries;
        private static float waitUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            database = null;
            wrongTries = 0;
            waitUntil = 0f;
        }

        public static GiftCodeDatabase Database =>
            database ? database : database = Resources.Load<GiftCodeDatabase>(GiftCodeDatabase.ResourcePath);

        public static bool IsOpen => Database != null && Database.IsOpen;

        /// <summary>Nothing is given before the network answers, so stopping this coroutine early is safe.</summary>
        public static IEnumerator Redeem(string typed, Action<GiftCodeResult> done)
        {
            string code = GiftCodeDatabase.Normalize(typed);
            int wait = Mathf.CeilToInt(waitUntil - Time.realtimeSinceStartup);
            if (code.Length == 0 || wait > 0)
            {
                done(new GiftCodeResult(code.Length == 0 ? GiftCodeStatus.Empty : GiftCodeStatus.MustWait, number: Mathf.Max(0, wait)));
                yield break;
            }

            bool confirmed = false;
            yield return TrustedClock.CheckNow(answer => confirmed = answer);
            if (!confirmed)
            {
                done(new GiftCodeResult(GiftCodeStatus.NoNetwork));
                yield break;
            }

            var result = RedeemNow(code);
            CountWrongTries(result.Status);
            done(result);
        }

        private static GiftCodeResult RedeemNow(string code)
        {
            var persistence = GameController.SaveManager;
            var profile = persistence?.GetSave<GiftCodeSave>(SaveKey);
            if (profile == null || !IsOpen || (persistence as Save.SaveManager)?.IsGameplayWriteDeferred == true)
                return new GiftCodeResult(GiftCodeStatus.CannotDeliver);

            var now = TrustedClock.UtcNow;
            var result = Evaluate(Database, profile, code, now, PlayerProgression.Current.Level, Application.version);
            if (result.Status != GiftCodeStatus.Success) return result;

            if (!TryDeliver(result.Gift, Database.GemsPerUnusableCard, GameController.ArmoryManager, GameController.CurrenciesManager,
                    () => profile.Record(result.Gift, now), out var grants))
                return new GiftCodeResult(GiftCodeStatus.CannotDeliver, result.Gift);

            persistence.Save(false);
            return new GiftCodeResult(GiftCodeStatus.Success, result.Gift, grants: grants);
        }

        internal static GiftCodeResult Evaluate(GiftCodeDatabase database, GiftCodeSave profile, string code, DateTime utcNow, int level, string version)
        {
            var gift = database.Find(code);
            DateTime start = default, end = default;
            // A date that does not exist closes the code instead of leaving it open forever.
            if (gift == null || (gift.HasStart && !gift.StartsAt.TryGetUtc(out start)) || (gift.HasEnd && !gift.EndsAt.TryGetUtc(out end)))
                return new GiftCodeResult(GiftCodeStatus.Unknown);

            if (gift.HasStart && utcNow < start) return new GiftCodeResult(GiftCodeStatus.NotStarted, gift, start);
            if (gift.HasEnd && utcNow >= end) return new GiftCodeResult(GiftCodeStatus.Expired, gift, end);
            if (!RunsIn(gift, version)) return new GiftCodeResult(GiftCodeStatus.WrongVersion, gift);
            if (!profile.HasUsesLeft(gift, utcNow))
                return gift.Repeat == GiftCodeRepeat.Daily
                    ? new GiftCodeResult(GiftCodeStatus.UsedToday, gift, utcNow.Date.AddDays(1))
                    : new GiftCodeResult(GiftCodeStatus.AlreadyUsed, gift);
            if (profile.UsedAnotherInGroup(gift)) return new GiftCodeResult(GiftCodeStatus.GroupUsed, gift);
            if (level < gift.MinimumAccountLevel)
                return new GiftCodeResult(GiftCodeStatus.LevelTooLow, gift, number: gift.MinimumAccountLevel);
            if (gift.MaximumAccountLevel > 0 && level > gift.MaximumAccountLevel)
                return new GiftCodeResult(GiftCodeStatus.LevelTooHigh, gift, number: gift.MaximumAccountLevel);
            return new GiftCodeResult(GiftCodeStatus.Success, gift);
        }

        private static bool RunsIn(GiftCode gift, string version)
        {
            bool limited = false;
            foreach (string allowed in gift.Versions)
            {
                if (string.IsNullOrWhiteSpace(allowed)) continue;
                if (allowed.Trim() == version) return true;
                limited = true;
            }
            return !limited;
        }

        /// <summary>Checks every reward first, so a code is used up only when all of it is delivered.</summary>
        internal static bool TryDeliver(GiftCode gift, int gemsPerCard, ArmoryManager armory, ICurrenciesManager wallets,
            Action markUsed, out List<LuckyGrant> grants)
        {
            grants = new List<LuckyGrant>();
            if (armory?.Crafting == null || wallets == null || gift.Rewards.Count == 0) return false;

            var delivery = new LuckyRewardDelivery(armory, wallets);
            int randomCards = 0;
            foreach (var reward in gift.Rewards)
            {
                if (reward.Amount < 1) return false;
                var prize = new LuckyPrize { currencyId = reward.CurrencyId, material = reward.Material, rune = reward.Rune };
                int amount = reward.Amount;
                switch (reward.Kind)
                {
                    case GiftCodeRewardKind.Currency: prize.kind = LuckyRewardKind.Currency; break;
                    case GiftCodeRewardKind.Material: prize.kind = LuckyRewardKind.Material; break;
                    case GiftCodeRewardKind.Rune: prize.kind = LuckyRewardKind.Rune; break;
                    case GiftCodeRewardKind.Equipment:
                        prize.kind = LuckyRewardKind.Equipment;
                        prize.item = reward.MatchEquippedHero ? armory.ForEquippedHero(reward.Item) : reward.Item;
                        // The delivery checks one piece at a time.
                        amount = 1;
                        break;
                    case GiftCodeRewardKind.HeroCards when armory.CanGrantHeroCards(reward.Hero, amount):
                        prize.kind = LuckyRewardKind.HeroShard;
                        prize.heroShard = reward.Hero.Shard;
                        break;
                    case GiftCodeRewardKind.RandomHeroCards when delivery.HasHeroCardTarget():
                        randomCards += amount;
                        continue;
                    case GiftCodeRewardKind.HeroCards when reward.Hero:
                    case GiftCodeRewardKind.RandomHeroCards:
                        prize.kind = LuckyRewardKind.Currency;
                        prize.currencyId = "gem";
                        amount *= gemsPerCard;
                        break;
                    default: return false;
                }
                if (!delivery.Resolve(prize, amount, 0, out var grant)) return false;
                if (grant.kind == LuckyRewardKind.Equipment) grant.amount = reward.Amount;
                Merge(grants, grant);
            }

            var deposits = new Dictionary<CurrencySave, int>();
            foreach (var grant in grants)
                if (grant.kind == LuckyRewardKind.Currency) deposits[wallets.GetCurrency(grant.currencyId, false)] = grant.amount;

            var delivered = grants;
            return CurrencySave.TryDepositRewards(deposits, () =>
            {
                if (!StageStarRewards.TryRollHeroCards(armory, randomCards, out var rolled)) return false;

                markUsed();
                foreach (var grant in delivered)
                {
                    if (grant.kind == LuckyRewardKind.Currency) continue;
                    int copies = grant.kind == LuckyRewardKind.Equipment ? grant.amount : 1;
                    for (int i = 0; i < copies; i++) delivery.Grant(grant);
                }
                foreach (var cards in rolled)
                {
                    if (cards.Value <= 0 || !cards.Key.TryAddShards(cards.Value)) continue;
                    Merge(delivered, new LuckyGrant
                    {
                        kind = LuckyRewardKind.HeroShard, heroId = cards.Key.Id, amount = cards.Value,
                        title = armory.GetHeroData(cards.Key.Id).Name + " Hero Cards"
                    });
                }
                return true;
            });
        }

        private static void Merge(List<LuckyGrant> grants, LuckyGrant added)
        {
            var same = grants.Find(grant => grant.kind == added.kind && grant.currencyId == added.currencyId && grant.material == added.material &&
                grant.itemId == added.itemId && grant.heroId == added.heroId && grant.runeId == added.runeId);
            if (same != null) same.amount += added.amount;
            else grants.Add(added);
        }

        private static void CountWrongTries(GiftCodeStatus status)
        {
            if (status != GiftCodeStatus.Unknown)
            {
                wrongTries = 0;
                return;
            }
            if (Database.WrongTriesBeforeWait <= 0 || ++wrongTries < Database.WrongTriesBeforeWait) return;
            wrongTries = 0;
            waitUntil = Time.realtimeSinceStartup + Database.WaitSeconds;
        }
    }
}
