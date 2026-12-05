using System;
using MrX.Save;
using UnityEngine;

namespace MrX
{
    public enum TowerEntryStatus
    {
        Available,
        DailyLimitReached,
        UnfinishedRun,
        NoWeapon,
        Unavailable
    }

    public sealed class TowerEntrySave : ISave
    {
        internal const string SaveKey = "Heavenly Tower Entry";
        [SerializeField] private long lastEntryUtcDay = -1;

        public bool CanEnter(DateTime utcNow) => utcNow.Date.Ticks / TimeSpan.TicksPerDay > lastEntryUtcDay;

        internal bool TryEnter(DateTime utcNow)
        {
            if (!CanEnter(utcNow)) return false;
            lastEntryUtcDay = utcNow.Date.Ticks / TimeSpan.TicksPerDay;
            return true;
        }

        public static TimeSpan TimeUntilReset(DateTime utcNow) => utcNow.Date.AddDays(1) - utcNow;

        public void Flush() { }
    }
}
