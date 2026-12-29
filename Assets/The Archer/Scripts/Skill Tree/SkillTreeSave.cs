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

        [SerializeField] private bool unlocked;
        [SerializeField] private List<Entry> ranks = new List<Entry>();

        internal bool Unlocked { get => unlocked; set => unlocked = value; }

        internal int GetRank(string id)
        {
            foreach (var entry in ranks)
                if (entry.id == id) return Mathf.Max(0, entry.rank);
            return 0;
        }

        internal void SetRank(string id, int rank)
        {
            var next = new Entry { id = id, rank = rank };
            int index = ranks.FindIndex(entry => entry.id == id);
            if (index < 0) ranks.Add(next);
            else ranks[index] = next;
        }

        internal void ClearRanks() => ranks.Clear();

        public void Flush() { }
    }
}
