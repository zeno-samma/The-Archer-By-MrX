using System;

namespace MrX.Quests
{
    internal static class DailyResetClock
    {
        internal static int GetDay(DateTime utcNow, int utcOffsetHours) =>
            (int)(utcNow.AddHours(utcOffsetHours).Date.Ticks / TimeSpan.TicksPerDay);

        internal static TimeSpan TimeUntilReset(int activeDay, DateTime utcNow, int utcOffsetHours)
        {
            var nextDay = new DateTime(((long)activeDay + 1) * TimeSpan.TicksPerDay);
            var remaining = nextDay - utcNow.AddHours(utcOffsetHours);
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }
}
