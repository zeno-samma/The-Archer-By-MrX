using System;
using System.Collections.Generic;
using MrX.Armory;
using UnityEngine;

namespace MrX
{
    [Serializable]
    public sealed class StageStarReward
    {
        [SerializeField, Min(0)] private int heroShards;
        [SerializeField, Min(0)] private int gold;
        [SerializeField, Min(0)] private int gems;
        [SerializeField, Min(0)] private int hammers;

        public int HeroShards => Mathf.Max(0, heroShards);
        public int Gold => Mathf.Max(0, gold);
        public int Gems => Mathf.Max(0, gems);
        public int Hammers => Mathf.Max(0, hammers);
        public bool HasRewards => HeroShards > 0 || Gold > 0 || Gems > 0 || Hammers > 0;
    }

    [Serializable]
    public sealed class StageDifficultyStarRewards
    {
        [SerializeField] private StageStarReward oneStar = new StageStarReward();
        [SerializeField] private StageStarReward twoStars = new StageStarReward();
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

        internal static int CountStars(float hp, float maxHP)
        {
            if (maxHP <= 0f || float.IsNaN(maxHP) || float.IsInfinity(maxHP) ||
                float.IsNaN(hp) || float.IsInfinity(hp)) return 1;
            if (hp >= maxHP) return 3;
            return hp >= maxHP * .5f ? 2 : 1;
        }

        public static bool TryClaim(StageData stage, StageDifficulty difficulty, int star, HeroData hero = null)
        {
            if (claiming || stage == null || !Supports(difficulty)) return false;

            var reward = stage.GetStarReward(difficulty, star);
            var persistence = GameController.SaveManager;
            var wallets = GameController.CurrenciesManager;
            if (reward == null || !reward.HasRewards || persistence == null || wallets == null ||
                (persistence as Save.SaveManager)?.IsGameplayWriteDeferred == true) return false;

            var progress = persistence.GetSave<StageSave>("Stage");
            if (progress == null || progress.GetBestStars(stage, difficulty) < star ||
                progress.IsStarRewardClaimed(stage, difficulty, star)) return false;

            var armory = GameController.ArmoryManager;
            HeroSaveData recipient = null;
            if (reward.HeroShards > 0)
            {
                hero = hero != null ? hero : armory?.EquippedHero;
                if (hero == null || armory?.GetHeroData(hero.Id) != hero) return false;
                recipient = armory.GetHeroSave(hero.Id);
                if (recipient?.IsUnlocked != true || recipient.Shards > int.MaxValue - reward.HeroShards) return false;
            }

            var deposits = new Dictionary<CurrencySave, int>();
            bool QueueCurrency(string currencyId, int amount)
            {
                if (amount == 0) return true;
                var wallet = wallets.GetCurrency(currencyId, false);
                return wallet != null && deposits.TryAdd(wallet, amount);
            }

            if (!QueueCurrency("gold", reward.Gold) || !QueueCurrency("gem", reward.Gems) ||
                !QueueCurrency(EquipmentRuneSockets.HammerCurrencyId, reward.Hammers)) return false;

            claiming = true;
            try
            {
                if (!CurrencySave.TryDepositRewards(deposits, () =>
                    {
                        if (!progress.TryMarkStarRewardClaimed(stage, difficulty, star)) return false;
                        recipient?.TryAddShards(reward.HeroShards);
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
