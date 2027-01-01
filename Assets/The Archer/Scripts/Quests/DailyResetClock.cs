using System;

namespace MrX.Quests
{
    /// <summary>The one place that decides when a day starts: 00:00 UTC for every daily feature.</summary>
    internal static class DailyResetClock
    {
        internal static int GetDay(DateTime utcNow) =>
            (int)(utcNow.Date.Ticks / TimeSpan.TicksPerDay);

        internal static TimeSpan TimeUntilReset(int activeDay, DateTime utcNow)
        {
            var nextDay = new DateTime(((long)activeDay + 1) * TimeSpan.TicksPerDay);
            var remaining = nextDay - utcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        /// <summary>
        /// Moves a saved day to today and returns true when the save changed. Only a new day may clear progress and
        /// claims. A day saved ahead of time came from a changed device clock or the old UTC+7 reset, so it becomes today
        /// with its claims kept.
        /// A day opened before the clock was confirmed also continues as today.
        /// </summary>
        internal static bool Advance(ref int activeDay, DateTime utcNow, out bool newDay)
        {
            newDay = false;
            int day = GetDay(utcNow);
            if (activeDay == day || (activeDay >= 0 && !TrustedClock.IsReal(utcNow))) return false;

            int firstRealDay = GetDay(TrustedClock.Unconfirmed) + 1;
            newDay = activeDay < 0 || (activeDay < day && activeDay >= firstRealDay);
            activeDay = day;
            return true;
        }
    }
}
