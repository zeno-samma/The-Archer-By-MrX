using System;
using MrX.Quests;
using MrX.Save;
using UnityEngine;

namespace MrX.LoginGifts
{
    public enum LoginGiftState
    {
        Finished,
        Ready,
        ClaimedToday,
        TimeUnconfirmed
    }

    [Serializable]
    public sealed class LoginGiftSave : ISave
    {
        [SerializeField] private int claimedDays;
        // Calendar days counted by DailyResetClock. Zero means never.
        [SerializeField] private int lastClaimDay, lastShownDay;

        internal int ClaimedDays => Math.Max(0, claimedDays);

        /// <summary>A missed day only delays the next gift, so the chain never restarts.</summary>
        internal LoginGiftState GetState(int totalDays, DateTime utcNow)
        {
            if (ClaimedDays >= totalDays) return LoginGiftState.Finished;
            if (!TrustedClock.IsReal(utcNow)) return LoginGiftState.TimeUnconfirmed;
            // A claim made under the old UTC+7 reset can be one day ahead. It still counts, so the gift cannot be taken twice.
            return lastClaimDay >= DailyResetClock.GetDay(utcNow) ? LoginGiftState.ClaimedToday : LoginGiftState.Ready;
        }

        internal void MarkClaimed(DateTime utcNow)
        {
            claimedDays = ClaimedDays + 1;
            lastClaimDay = DailyResetClock.GetDay(utcNow);
        }

        internal bool WasShown(DateTime utcNow) => lastShownDay == DailyResetClock.GetDay(utcNow);
        internal void MarkShown(DateTime utcNow) => lastShownDay = DailyResetClock.GetDay(utcNow);

        public void Flush() { }
    }
}
