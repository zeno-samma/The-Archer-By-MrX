using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Development;
using UnityEngine;

namespace MrX.Rewards
{
    public enum LuckyRewardKind
    {
        Currency = 0,
        Equipment = 1,
        Fragments = 2,
        Material = 3,
        HeroShard = 4,
        RandomHeroShard = 5,
        RandomGoodRune = 6,
        MysteryGift = 7,
        Rune = 8
    }

    [Serializable]
    public sealed class LuckyGiftReward
    {
        public LuckyRewardKind kind;
        public string currencyId = "gold";
        public CraftingMaterial material;
        [Min(1)] public int amount = 1;
    }

    [Serializable]
    public sealed class LuckyPrize
    {
        public string id;
        public bool enabled = true;
        public string title;
        public Sprite icon;
        [Min(0)] public float weight = 1;
        public LuckyRewardKind kind;
        public string currencyId = "gold";
        public ItemData item;
        [NonSerialized] public HeroShardDefinition heroShard;
        [NonSerialized] public RuneData rune;
        public CraftingMaterial material;
        public List<LuckyGiftReward> giftRewards;
        [Min(1)] public int minimumAmount = 1, maximumAmount = 1;
    }
    [CreateAssetMenu(menuName = "MrX Studio/Lucky Rewards/Reward Table", fileName = "Lucky Reward Table")]
    public sealed class LuckyRewardTable : ScriptableObject
    {
        [Tooltip("Stable save identity. Do not change to rename the popup.")]
        public string id;
        public string title = "LUCKY WHEEL";
        public Price price = new Price("gem", 10);
        public List<LuckyPrize> prizes = new List<LuckyPrize>();
        [Min(.1f)] public float animationSeconds = 3.5f;
        public LuckyWheelEventSettings wheelEvent = new LuckyWheelEventSettings();
        public bool IsAdOnly => wheelEvent?.enabled == true;

        public bool IsValid(out double total)
        {
            total = 0;
            if (string.IsNullOrEmpty(id) || prizes == null ||
                (!IsAdOnly && (price == null || price.CurrencyId != "gem" || price.Amount < 1))) return false;
            var identities = new HashSet<string>(StringComparer.Ordinal);
            foreach (var prize in prizes)
            {
                if (prize == null || !prize.enabled) continue;
                if (float.IsNaN(prize.weight) || float.IsInfinity(prize.weight) || prize.weight < 0) return false;
                if (prize.weight == 0) continue;
                if (string.IsNullOrEmpty(prize.id) || !identities.Add(prize.id) || prize.minimumAmount < 1 || prize.maximumAmount < prize.minimumAmount || prize.maximumAmount > 1000000) return false;
                if (!Enum.IsDefined(typeof(LuckyRewardKind), prize.kind) ||
                    prize.kind == LuckyRewardKind.HeroShard || prize.kind == LuckyRewardKind.Rune) return false;
                if (prize.kind == LuckyRewardKind.Equipment && (prize.minimumAmount != 1 || prize.maximumAmount != 1)) return false;
                if ((prize.kind == LuckyRewardKind.RandomGoodRune || prize.kind == LuckyRewardKind.MysteryGift) &&
                    (prize.minimumAmount != 1 || prize.maximumAmount != 1)) return false;
                if (prize.kind == LuckyRewardKind.MysteryGift && !IsGiftValid(prize.giftRewards)) return false;
                total += prize.weight;
            }
            return total > 0 && !double.IsInfinity(total) &&
                (wheelEvent == null || !wheelEvent.enabled || wheelEvent.IsValid());
        }

        private static bool IsGiftValid(List<LuckyGiftReward> rewards)
        {
            if (rewards == null || rewards.Count == 0) return false;
            foreach (var reward in rewards)
            {
                if (reward == null || reward.amount < 1 || reward.amount > 1000000) return false;
                if (reward.kind == LuckyRewardKind.Currency && !string.IsNullOrEmpty(reward.currencyId)) continue;
                if (reward.kind == LuckyRewardKind.Material &&
                    Enum.IsDefined(typeof(CraftingMaterial), reward.material)) continue;
                return false;
            }
            return true;
        }
        public int Pick(double roll) => Pick(roll, null);

        internal int Pick(double roll, Predicate<LuckyPrize> accepts)
        {
            if (!IsValid(out var total) || double.IsNaN(roll) || double.IsInfinity(roll) || roll < 0 || roll > 1) return -1;
            if (accepts != null)
            {
                total = 0;
                foreach (var prize in prizes)
                    if (prize != null && prize.enabled && prize.weight > 0 && accepts(prize)) total += prize.weight;
            }
            double cumulative = 0, target = roll * total; int last = -1;
            for (int i = 0; i < prizes.Count; i++)
            {
                var prize = prizes[i];
                if (prize == null || !prize.enabled || prize.weight <= 0 || (accepts != null && !accepts(prize))) continue;
                last = i;
                cumulative += prize.weight;
                if (target < cumulative) return i;
            }
            return last; // Unity Random.value may equal 1.
        }
    }
}
