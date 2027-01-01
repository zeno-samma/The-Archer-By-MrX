using System;
using System.Collections.Generic;
using MrX.Quests;
using MrX.Save;
using UnityEngine;

namespace MrX.GiftCodes
{
    /// <summary>Which codes this profile has used. Entries stay after a code leaves the database.</summary>
    [Serializable]
    public sealed class GiftCodeSave : ISave
    {
        [Serializable]
        private sealed class Entry
        {
            public string code, group;
            public int uses;
            // Calendar day counted by DailyResetClock, and the uses made on it.
            public int lastDay, usesOnLastDay;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        internal bool HasUsesLeft(GiftCode gift, DateTime utcNow)
        {
            if (gift.UsesPerPlayer <= 0) return true;
            var entry = Find(gift.Code);
            if (entry == null) return true;
            if (gift.Repeat == GiftCodeRepeat.Never) return entry.uses < gift.UsesPerPlayer;
            return entry.lastDay < DailyResetClock.GetDay(utcNow) || entry.usesOnLastDay < gift.UsesPerPlayer;
        }

        internal bool UsedAnotherInGroup(GiftCode gift) =>
            gift.Group.Length > 0 && entries.Exists(entry => entry.group == gift.Group && entry.code != gift.Code);

        internal void Record(GiftCode gift, DateTime utcNow)
        {
            var entry = Find(gift.Code);
            if (entry == null) entries.Add(entry = new Entry { code = gift.Code });
            int day = DailyResetClock.GetDay(utcNow);
            entry.usesOnLastDay = entry.lastDay == day ? entry.usesOnLastDay + 1 : 1;
            entry.lastDay = day;
            entry.uses++;
            entry.group = gift.Group;
        }

        private Entry Find(string code) => entries.Find(entry => entry.code == code);

        public void Flush() { }
    }
}
