using System;
using System.Collections.Generic;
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

        [Serializable]
        private sealed class HeroPeak
        {
            public string heroId;
            public Vector2 power;
        }
        [SerializeField] private List<HeroPeak> peaks = new();

        internal Vector2 GetPeak(string heroId) =>
            peaks?.Find(p => p != null && p.heroId == heroId)?.power ?? Vector2.zero;

        internal void RecordPeak(string heroId, Vector2 power)
        {
            if (string.IsNullOrEmpty(heroId)) return;
            peaks ??= new List<HeroPeak>();
            var peak = peaks.Find(p => p != null && p.heroId == heroId);
            if (peak == null) peaks.Add(new HeroPeak { heroId = heroId, power = power });
            else peak.power = Vector2.Max(peak.power, power);
        }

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
