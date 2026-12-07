using System;

namespace MrX.Combat
{
    [Serializable]
    public sealed class PcNpcGrowthReference
    {
        public int minLevel, maxLevel;
        public string[] series, statKeys;
        public Entry[] entries;
        public Profile[] profiles;
        public Curve[] curves;

        [Serializable]
        public sealed class Entry
        {
            public int id, tier, spawnLevel, previewSeries, profileIndex;
            public string name, preset;
            public bool boss;
        }

        [Serializable] public sealed class Profile { public int[] curveIndices; }
        [Serializable] public sealed class Curve { public int[] values; }

        public int Value(Entry entry, int stat, int element, int level)
        {
            int curveIndex = profiles[entry.profileIndex].curveIndices[stat * series.Length + element];
            return curves[curveIndex].values[level - minLevel];
        }

        internal Entry Find(int npcId) => entries == null ? null : Array.Find(entries, entry => entry.id == npcId);

        internal PcNpcStats Evaluate(Entry entry, int level, WuxingElement element)
        {
            int seriesIndex = SeriesIndex(element);
            level = Math.Clamp(level, minLevel, maxLevel);
            int Read(int stat) => Value(entry, stat, seriesIndex, level);
            int[] Channels(int first) => new[] { Read(first), Read(first + 1), Read(first + 2), Read(first + 3), Read(first + 4) };

            return new PcNpcStats(level, element, Read(0), Read(1), Read(2), Read(3), Read(4), Read(5),
                Channels(6), Channels(11), Channels(16));
        }

        internal (float Health, float Attack) GetGrowth(Entry entry, Entry normal, int level, WuxingElement element)
        {
            var growth = GetLevelGrowth(entry, normal, level, SeriesIndex(element));
            return (growth.Health * (1f + (entry.tier - 1) * 0.12f),
                growth.Attack * (1f + (entry.tier - 1) * 0.07f));
        }

        internal (float Health, float Attack) GetCampaignGrowth(Entry entry, Entry normal, Entry reference,
            int stageLevel, int accountLevel, int startingLevel, WuxingElement element)
        {
            int series = SeriesIndex(element);
            int referenceLevel = entry.boss ? reference.spawnLevel : PcEnemyStatsData.ReferenceLevel;
            referenceLevel = Math.Clamp(referenceLevel, minLevel, maxLevel);
            stageLevel = Math.Clamp(stageLevel, referenceLevel, maxLevel);

            int attackStat = 11 + Math.Max(0, series - 1);
            float stageHealth = (float)PeakValue(entry, 0, series, stageLevel, referenceLevel) /
                Math.Max(1, ReadValue(reference, 0, series, referenceLevel));
            float stageAttack = (float)PeakValue(entry, attackStat, series, stageLevel, referenceLevel) /
                Math.Max(1, ReadValue(reference, attackStat, series, referenceLevel));

            var growth = GetLevelGrowth(entry, normal, accountLevel, series);
            var starting = GetLevelGrowth(entry, normal, startingLevel, series);
            float health = growth.Health / starting.Health * MathF.Pow(stageHealth, 0.06f);
            float attack = growth.Attack / starting.Attack * MathF.Pow(stageAttack, 0.08f);
            return entry.boss
                ? (health, attack)
                : (health * (1f + (entry.tier - 1) * 0.12f), attack * (1f + (entry.tier - 1) * 0.07f));
        }

        private (float Health, float Attack) GetLevelGrowth(Entry entry, Entry normal, int level, int seriesIndex)
        {
            level = Math.Clamp(level, minLevel, maxLevel);
            int anchor = entry.boss ? Math.Clamp(PcEnemyStatsData.ReferenceLevel, minLevel, maxLevel) : minLevel;
            float normalHealth = PeakRatio(normal, 0, seriesIndex, level, minLevel);
            float enemyHealth = PeakRatio(entry, 0, seriesIndex, level, anchor);
            float normalAttack = PeakRatio(normal, 11 + Math.Max(0, seriesIndex - 1), seriesIndex, level, minLevel);
            float enemyAttack = PeakRatio(entry, 11 + Math.Max(0, seriesIndex - 1), seriesIndex, level, anchor);

            // Compress the PC multipliers into ArcBorn's health/damage scale. The
            // ordinary growth curve is the floor for bosses with flat or falling PC values.
            float health = MathF.Pow(Math.Max(normalHealth, enemyHealth), 0.35f);
            float attack = MathF.Pow(Math.Max(normalAttack, enemyAttack), 0.28f);
            return (health, attack);
        }

        private float PeakRatio(Entry entry, int stat, int element, int level, int anchor)
        {
            int initial = Math.Max(1, ReadValue(entry, stat, element, anchor));
            return (float)PeakValue(entry, stat, element, level, anchor) / initial;
        }

        private int PeakValue(Entry entry, int stat, int element, int level, int anchor)
        {
            int peak = Math.Max(1, ReadValue(entry, stat, element, anchor));
            for (int sample = anchor + 1; sample <= level; sample++)
                peak = Math.Max(peak, ReadValue(entry, stat, element, sample));
            return peak;
        }

        private int ReadValue(Entry entry, int stat, int element, int level)
        {
            int value = Value(entry, stat, element, level);
            if (stat == 0 || value > 0) return value;
            for (int channel = 11; channel <= 15; channel++)
                value = Math.Max(value, Value(entry, channel, element, level));
            return value;
        }

        private static int SeriesIndex(WuxingElement element) => element switch
        {
            WuxingElement.Metal => 1,
            WuxingElement.Wood => 2,
            WuxingElement.Water => 3,
            WuxingElement.Fire => 4,
            WuxingElement.Earth => 5,
            _ => 0
        };
    }
}
