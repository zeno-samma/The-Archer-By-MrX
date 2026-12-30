using System;
using System.Collections.Generic;
using MrX.Save;
using UnityEngine;

namespace MrX.Skills
{
    [Serializable]
    public sealed class SkillTreeSave : ISave
    {
        [Serializable]
        private struct Entry
        {
            public string id;
            public int rank;
        }

        [Serializable]
        private sealed class HeroRanks
        {
            public string heroId;
            public List<Entry> ranks = new List<Entry>();
        }

        [SerializeField] private bool unlocked;
        // The default hero keeps the original list, so points spent before heroes had their own trees stay with Ranger.
        [SerializeField] private List<Entry> ranks = new List<Entry>();
        [SerializeField] private List<HeroRanks> heroes = new List<HeroRanks>();
        // Both stay false in older saves, so an account that already opened the tree gets no late message.
        [SerializeField] private bool halfwayNoticeSeen, unlockNoticePending;

        internal bool Unlocked { get => unlocked; set => unlocked = value; }
        internal bool HalfwayNoticeSeen { get => halfwayNoticeSeen; set => halfwayNoticeSeen = value; }
        internal bool UnlockNoticePending { get => unlockNoticePending; set => unlockNoticePending = value; }

        /// <param name="heroId">Empty for the default hero.</param>
        internal int GetRank(string heroId, string id)
        {
            var list = Find(heroId);
            if (list == null) return 0;
            foreach (var entry in list)
                if (entry.id == id) return Mathf.Max(0, entry.rank);
            return 0;
        }

        internal void SetRank(string heroId, string id, int rank)
        {
            var list = Find(heroId);
            if (list == null)
            {
                var hero = new HeroRanks { heroId = heroId };
                heroes.Add(hero);
                list = hero.ranks;
            }
            var next = new Entry { id = id, rank = rank };
            int index = list.FindIndex(entry => entry.id == id);
            if (index < 0) list.Add(next);
            else list[index] = next;
        }

        internal void ClearRanks(string heroId) => Find(heroId)?.Clear();

        private List<Entry> Find(string heroId) =>
            string.IsNullOrEmpty(heroId) ? ranks : heroes.Find(hero => hero.heroId == heroId)?.ranks;

        public void Flush() { }
    }
}
