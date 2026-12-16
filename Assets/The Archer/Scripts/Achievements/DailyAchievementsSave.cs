using System;
using MrX.Quests;
using MrX.Save;
using UnityEngine;

namespace MrX.Achievements
{
    // Serialized indices. Append future goals without reordering the existing ones.
    public enum DailyAchievementType
    {
        BasicRunsPlayed = 0,
        EnemiesKilled = 1,
        RewardedAds = 2,
        EquipmentUpgrades = 3
    }

    public readonly struct DailyAchievementStatus
    {
        public int Day { get; }
        public int Progress { get; }
        public int Target { get; }
        public int GemReward { get; }
        public bool IsClaimed { get; }
        public bool CanClaim => Day >= 0 && Target > 0 && Progress >= Target && !IsClaimed;

        internal DailyAchievementStatus(int day, int progress, int target, int gemReward, bool claimed)
        {
            Day = day;
            Progress = progress;
            Target = target;
            GemReward = gemReward;
            IsClaimed = claimed;
        }
    }

    [Serializable]
    public sealed class DailyAchievementsSave : ISave
    {
        private const int GoalCount = 4;
        private const int LegacyResetUtcOffsetHours = 7;
        [SerializeField] private int activeDay = -1;
        [SerializeField] private int[] progress = new int[GoalCount];
        [SerializeField] private int claimed;
        [SerializeField] private bool usesUtcReset;
        [SerializeField] private AchievementsSave tierProgress;

        public int ActiveDay => activeDay;
        internal bool HasClaimableReward
        {
            get
            {
                for (int i = 0; i < GoalCount; i++)
                    if (GetStatus((DailyAchievementType)i).CanClaim) return true;
                return false;
            }
        }

        internal AchievementsSave TierProgress => tierProgress ??= new AchievementsSave();

        internal TimeSpan TimeUntilReset(DateTime utcNow) => DailyResetClock.TimeUntilReset(activeDay, utcNow, 0);

        internal bool EnsureDay(DateTime utcNow)
        {
            int day = DailyResetClock.GetDay(utcNow, 0);
            bool migrated = !usesUtcReset;
            if (migrated)
            {
                // The old UTC+7 clock can be a day ahead. Keep its progress and claim flags until UTC midnight.
                if (activeDay > day && activeDay == DailyResetClock.GetDay(utcNow, LegacyResetUtcOffsetHours))
                    activeDay = day;
                usesUtcReset = true;
            }

            if (day <= activeDay)
            {
                if (tierProgress != null) return migrated;
                tierProgress = new AchievementsSave();
                return true;
            }

            activeDay = day;
            progress = new int[GoalCount];
            claimed = 0;
            tierProgress = new AchievementsSave();
            return true;
        }

        internal DailyAchievementStatus GetStatus(DailyAchievementType type)
        {
            var (target, reward) = type switch
            {
                DailyAchievementType.BasicRunsPlayed => (1, 20),
                DailyAchievementType.EnemiesKilled => (500, 40),
                DailyAchievementType.RewardedAds => (3, 150),
                DailyAchievementType.EquipmentUpgrades => (1, 30),
                _ => (0, 0)
            };
            if (target == 0) return default;

            int index = (int)type;
            int amount = progress != null && index < progress.Length ? progress[index] : 0;
            return new DailyAchievementStatus(activeDay, Math.Max(0, Math.Min(target, amount)),
                target, reward, (claimed & (1 << index)) != 0);
        }

        internal bool AddProgress(DailyAchievementType type, int amount)
        {
            var status = GetStatus(type);
            if (amount <= 0 || status.Target <= status.Progress) return false;

            if (progress == null || progress.Length < GoalCount) Array.Resize(ref progress, GoalCount);
            progress[(int)type] = (int)Math.Min(status.Target, (long)status.Progress + amount);
            return true;
        }

        internal bool TryMarkClaimed(DailyAchievementType type, int expectedDay)
        {
            var status = GetStatus(type);
            if (status.Day != expectedDay || !status.CanClaim) return false;

            claimed |= 1 << (int)type;
            return true;
        }

        public void Flush() => tierProgress?.Flush();
    }
}
