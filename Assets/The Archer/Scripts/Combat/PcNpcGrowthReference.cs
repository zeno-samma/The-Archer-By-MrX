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
            int seriesIndex = SeriesIndex(element);
            level = Math.Clamp(level, minLevel, maxLevel);
            int anchor = entry.boss ? Math.Clamp(PcEnemyStatsData.ReferenceLevel, minLevel, maxLevel) : minLevel;
            float normalHealth = PeakRatio(normal, 0, seriesIndex, level, minLevel);
            float enemyHealth = PeakRatio(entry, 0, seriesIndex, level, anchor);
            float normalAttack = PeakRatio(normal, 11 + Math.Max(0, seriesIndex - 1), seriesIndex, level, minLevel);
            float enemyAttack = PeakRatio(entry, 11 + Math.Max(0, seriesIndex - 1), seriesIndex, level, anchor);

            // Compress the PC multipliers into ArcBorn's health/damage scale. The
            // ordinary growth curve is the floor for bosses with flat or falling PC values.
            float health = MathF.Pow(Math.Max(normalHealth, enemyHealth), 0.35f) * (1f + (entry.tier - 1) * 0.12f);
            float attack = MathF.Pow(Math.Max(normalAttack, enemyAttack), 0.28f) * (1f + (entry.tier - 1) * 0.07f);
            return (health, attack);
        }

        private float PeakRatio(Entry entry, int stat, int element, int level, int anchor)
        {
            int Read(int sampleLevel)
            {
                int value = Value(entry, stat, element, sampleLevel);
                if (stat == 0 || value > 0) return value;
                for (int channel = 11; channel <= 15; channel++)
                    value = Math.Max(value, Value(entry, channel, element, sampleLevel));
                return value;
            }

            int initial = Math.Max(1, Read(anchor));
            int peak = initial;
            for (int sample = anchor + 1; sample <= level; sample++) peak = Math.Max(peak, Read(sample));
            return (float)peak / initial;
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
