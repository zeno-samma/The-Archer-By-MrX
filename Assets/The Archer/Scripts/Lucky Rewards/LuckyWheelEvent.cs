using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Rewards
{
    [Serializable]
    public sealed class LuckyWheelMilestone
    {
        [InspectorName("Số lượt quay cần đạt")]
        [Min(1)] public int spins;
        [InspectorName("Phần thưởng")]
        public LuckyPrize prize;
    }

    [Serializable]
    public sealed class LuckyWheelEventSettings
    {
        private static readonly DateTime SeasonEpoch = new DateTime(1970, 1, 5);

        [InspectorName("Bật sự kiện")]
        public bool enabled;
        [InspectorName("Lượt quay qua quảng cáo mỗi ngày")]
        [Range(1, 10)] public int adSpinsPerDay = 3;
        [InspectorName("Số ngày mỗi mùa")]
        [Range(1, 28)] public int seasonDays = 7;
        [InspectorName("Mã quảng cáo có thưởng trên Android"), Tooltip("Mã thật cho bản phát hành. Unity và bản Development luôn dùng mã mẫu của Google.")]
        public string androidRewardedAdUnitId;
        [InspectorName("Mốc thưởng theo số lượt quay")]
        public List<LuckyWheelMilestone> milestones = new List<LuckyWheelMilestone>();

        internal bool IsValid()
        {
            if (adSpinsPerDay < 1 || adSpinsPerDay > 10 || seasonDays < 1 || seasonDays > 28 ||
                milestones == null) return false;

            int previous = 0;
            foreach (var milestone in milestones)
            {
                var prize = milestone?.prize;
                if (milestone == null || milestone.spins <= previous || prize == null || !prize.enabled ||
                    prize.minimumAmount < 1 || prize.maximumAmount != prize.minimumAmount ||
                    prize.maximumAmount > 1000000 ||
                    (prize.kind != LuckyRewardKind.Currency && prize.kind != LuckyRewardKind.Material &&
                        prize.kind != LuckyRewardKind.RandomHeroShard))
                    return false;
                previous = milestone.spins;
            }
            return true;
        }

        internal int DayAt(DateTime utcNow) =>
            Quests.DailyResetClock.GetDay(utcNow) - Quests.DailyResetClock.GetDay(SeasonEpoch);

        internal int SeasonAt(int day) => (int)Math.Floor((double)day / seasonDays);

        internal DateTime EndOfSeason(int season) =>
            DateTime.SpecifyKind(SeasonEpoch.AddDays(((long)season + 1) * seasonDays), DateTimeKind.Utc);

        internal LuckyWheelMilestone AtSpin(int spins) => milestones.Find(value => value.spins == spins);
    }

    public readonly struct LuckyWheelProgress
    {
        public readonly int Spins;
        public readonly int AdSpinsRemaining;
        public readonly DateTime SeasonEndsAtUtc;

        internal LuckyWheelProgress(int spins, int adSpinsRemaining, DateTime seasonEndsAtUtc)
        {
            Spins = spins;
            AdSpinsRemaining = adSpinsRemaining;
            SeasonEndsAtUtc = seasonEndsAtUtc;
        }

        public bool IsEarned(int spins) => spins > 0 && Spins >= spins;
    }

    [Serializable]
    internal sealed class LuckyWheelEventSave
    {
        public string tableId;
        public int season = int.MinValue;
        public int spins;
        public int adDay = int.MinValue;
        public int adSpins;

        /// <summary>A future day or season came from a changed device clock. It counts as the current one.</summary>
        internal bool AlignWith(int day, int activeSeason)
        {
            if (adDay <= day && season <= activeSeason) return false;
            adDay = Math.Min(adDay, day);
            season = Math.Min(season, activeSeason);
            return true;
        }

        internal int SpinsIn(int activeSeason) => season == activeSeason ? Math.Max(0, spins) : 0;
        internal int AdsIn(int activeDay, int limit) => adDay == activeDay ? Mathf.Clamp(adSpins, 0, limit) : 0;

        internal void Record(int activeSeason, int activeDay, bool usedAd, int adLimit)
        {
            int previousSpins = SpinsIn(activeSeason);
            spins = previousSpins < int.MaxValue ? previousSpins + 1 : int.MaxValue;
            season = activeSeason;
            int previousAds = AdsIn(activeDay, adLimit);
            adSpins = previousAds + (usedAd ? 1 : 0);
            adDay = activeDay;
        }
    }
}
