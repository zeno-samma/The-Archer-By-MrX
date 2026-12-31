using System;
using System.Collections.Generic;
using MrX.Armory;
using UnityEngine;
using UnityEngine.Serialization;

namespace MrX
{
    [Serializable]
    public sealed class StageStarReward
    {
        [InspectorName("Thẻ hero")]
        [SerializeField, Min(0), FormerlySerializedAs("heroShards")] private int heroCards;
        [InspectorName("Vàng")]
        [SerializeField, Min(0)] private int gold;
        [InspectorName("Ngọc")]
        [SerializeField, Min(0)] private int gems;
        [InspectorName("Búa đục lỗ")]
        [SerializeField, Min(0)] private int hammers;
        [InspectorName("Chìa bạc")]
        [SerializeField, Min(0)] private int silverKeys;
        [InspectorName("Chìa vàng")]
        [SerializeField, Min(0)] private int goldKeys;

        public int HeroCards => Mathf.Max(0, heroCards);
        public int Gold => Mathf.Max(0, gold);
        public int Gems => Mathf.Max(0, gems);
        public int Hammers => Mathf.Max(0, hammers);
        public int SilverKeys => Mathf.Max(0, silverKeys);
        public int GoldKeys => Mathf.Max(0, goldKeys);
        public bool HasRewards => HeroCards > 0 || Gold > 0 || Gems > 0 || Hammers > 0 || SilverKeys > 0 || GoldKeys > 0;
    }

    [Serializable]
    public sealed class StageDifficultyStarRewards
    {
        [InspectorName("Thưởng 1 sao")]
        [SerializeField] private StageStarReward oneStar = new StageStarReward();
        [InspectorName("Thưởng 2 sao")]
        [SerializeField] private StageStarReward twoStars = new StageStarReward();
        [InspectorName("Thưởng 3 sao")]
        [SerializeField] private StageStarReward threeStars = new StageStarReward();

        public StageStarReward GetReward(int star) => star switch
        {
            1 => oneStar,
            2 => twoStars,
            3 => threeStars,
            _ => null
        };
    }

    public static class StageStarRewards
    {
        private static bool claiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetClaimState() => claiming = false;

        public static bool Supports(StageDifficulty difficulty) =>
            difficulty >= StageDifficulty.Basic && difficulty <= StageDifficulty.Hard;

        internal static int GetClearChestTier(StageDifficulty difficulty) => (int)difficulty + 1;

        internal static int CountStars(float hp, float maxHP)
        {
            if (maxHP <= 0f || float.IsNaN(maxHP) || float.IsInfinity(maxHP) ||
                float.IsNaN(hp) || float.IsInfinity(hp)) return 1;
            if (hp >= maxHP) return 3;
            return hp >= maxHP * .5f ? 2 : 1;
        }

        public static bool TryClaim(StageData stage, StageDifficulty difficulty, int star)
        {
            if (claiming || stage == null || !Supports(difficulty)) return false;

            var reward = stage.GetStarReward(difficulty, star);
            var persistence = GameController.SaveManager;
            var wallets = GameController.CurrenciesManager;
            if (reward == null || !reward.HasRewards || persistence == null || wallets == null ||
                (persistence as Save.SaveManager)?.IsGameplayWriteDeferred == true) return false;

            var progress = persistence.GetSave<StageSave>("Stage");
            if (progress == null || !progress.IsDifficultyCompleted(stage, difficulty) ||
                progress.IsStarRewardClaimed(stage, difficulty, star)) return false;

            var deposits = new Dictionary<CurrencySave, int>();
            bool QueueCurrency(string currencyId, int amount)
            {
                if (amount == 0) return true;
                var wallet = wallets.GetCurrency(currencyId, false);
                return wallet != null && deposits.TryAdd(wallet, amount);
            }

            if (!QueueCurrency("gold", reward.Gold) || !QueueCurrency("gem", reward.Gems) ||
                !QueueCurrency(EquipmentRuneSockets.HammerCurrencyId, reward.Hammers) ||
                !QueueCurrency("silver_chest_key", reward.SilverKeys) || !QueueCurrency("gold_chest_key", reward.GoldKeys)) return false;

            claiming = true;
            try
            {
                if (!CurrencySave.TryDepositRewards(deposits, () =>
                    {
                        if (!TryRollHeroCards(GameController.ArmoryManager, reward.HeroCards, out var cards) ||
                            !progress.TryMarkStarRewardClaimed(stage, difficulty, star)) return false;

                        foreach (var grant in cards)
                            if (grant.Value > 0) grant.Key.TryAddShards(grant.Value);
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

        internal static bool TryRollHeroCards(ArmoryManager armory, int amount, out Dictionary<HeroSaveData, int> grants)
        {
            grants = new Dictionary<HeroSaveData, int>();
            if (amount == 0) return true;

            var heroes = armory?.GetAllHeroDataList();
            if (heroes == null) return false;

            var eligible = new List<HeroSaveData>();
            long availableSpace = 0;
            bool hasUnlocked = false;
            bool hasUpgradeable = false;
            foreach (var hero in heroes)
            {
                if (hero == null || string.IsNullOrEmpty(hero.Id)) continue;

                var save = armory.GetHeroSave(hero.Id);
                if (save?.IsUnlocked != true || hero.HeroLevelCount == 0) continue;
                hasUnlocked = true;
                if (!save.CanReceiveCardDrop(hero)) continue;
                hasUpgradeable = true;
                if (save.Shards == int.MaxValue || !grants.TryAdd(save, 0)) continue;

                eligible.Add(save);
                availableSpace += int.MaxValue - (long)save.Shards;
            }
            // An exhausted roster skips only the cards. Invalid saves and overflow must still fail atomically.
            if (!hasUpgradeable) return hasUnlocked;
            if (availableSpace < amount) return false;

            while (amount > 0 && eligible.Count > 1)
            {
                int index = UnityEngine.Random.Range(0, eligible.Count);
                var hero = eligible[index];
                int count = ++grants[hero];
                amount--;
                if (count == int.MaxValue - (long)hero.Shards) eligible.RemoveAt(index);
            }

            if (amount > 0) grants[eligible[0]] += amount;
            return true;
        }
    }
}
