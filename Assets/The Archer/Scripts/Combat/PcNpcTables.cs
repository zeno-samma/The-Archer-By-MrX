using System;

namespace MrX.Combat
{
    [Serializable]
    public sealed class PcNpcTables
    {
        public PcNpcRow[] npcs = Array.Empty<PcNpcRow>();
        public PcNpcProfile[] profiles = Array.Empty<PcNpcProfile>();
        public PcNpcSkillProfile[] skillProfiles = Array.Empty<PcNpcSkillProfile>();
        public PcNpcRankRow[] resistanceRanks = Array.Empty<PcNpcRankRow>();
        public PcNpcRankRow[] attackRanks = Array.Empty<PcNpcRankRow>();
        public PcNpcRankCurveSet[] rankCurveSets = Array.Empty<PcNpcRankCurveSet>();

        public bool TryEvaluate(int npcId, int level, WuxingElement series, out PcNpcStats stats)
        {
            stats = null;
            var row = Array.Find(npcs, npc => npc.id == npcId);
            if (row == null) return false;

            var skills = Array.Find(skillProfiles, value => value.key == row.skillProfile);
            return skills != null && TryEvaluateProfile(row.propertyProfile, level, series, row, skills, out stats);
        }

        public bool TryEvaluateProfile(string profileKey, int level, WuxingElement series, out PcNpcStats stats) =>
            TryEvaluateProfile(profileKey, level, series, null, null, out stats);

        private bool TryEvaluateProfile(string profileKey, int level, WuxingElement series,
            PcNpcRow row, PcNpcSkillProfile skills, out PcNpcStats stats)
        {
            stats = null;
            int seriesIndex = GetPcSeriesIndex(series);
            if (seriesIndex < 0 || level < 1 || string.IsNullOrEmpty(profileKey)) return false;

            var profile = Array.Find(profiles, value => value.key == profileKey);
            if (profile == null) return false;
            stats = new PcNpcStats(row, level, series, profile, skills,
                resistanceRanks[seriesIndex].values, attackRanks[seriesIndex].values, seriesIndex, rankCurveSets);
            return true;
        }

        private static int GetPcSeriesIndex(WuxingElement series) => series switch
        {
            WuxingElement.None => 0,
            WuxingElement.Metal => 1,
            WuxingElement.Wood => 2,
            WuxingElement.Water => 3,
            WuxingElement.Fire => 4,
            WuxingElement.Earth => 5,
            _ => -1
        };
    }

    [Serializable]
    public sealed class PcNpcRow
    {
        public int id;
        public string name;
        public int kind;
        public string aiProfile;
        public string skillProfile;
        public string propertyProfile;
        public string scriptProfile;
        public int walkSpeed;
        public int runSpeed;
        public int visionRadius;
        public int activeRadius;
        public int attackFrames;
    }

    [Serializable]
    public sealed class PcNpcRankRow
    {
        public int[] values = Array.Empty<int>();
    }

    [Serializable]
    public sealed class PcNpcProfile
    {
        public string key;
        public PcNpcCurve life;
        public PcNpcCurve lifeReplenish;
        public PcNpcCurve accuracy;
        public PcNpcCurve defense;
        public PcNpcCurve minDamage;
        public PcNpcCurve maxDamage;
        public PcNpcElementValue[] resistance;
        public PcNpcElementValue[] damageBase;
        public PcNpcElementValue[] magicBase;
    }

    [Serializable]
    public sealed class PcNpcElementValue
    {
        public PcNpcCurve direct;
        public string rankCurveSet;
        public double rankMultiplier = 1;

        internal int Evaluate(int level, int rank, PcNpcRankCurveSet[] rankCurveSets)
        {
            if (string.IsNullOrEmpty(rankCurveSet)) return direct.Evaluate(level);
            if (rank == 0) return 0;
            var set = Array.Find(rankCurveSets, value => value.key == rankCurveSet);
            return checked((int)Math.Floor(set.curves[rank - 1].EvaluateValue(level) * rankMultiplier));
        }
    }

    [Serializable]
    public sealed class PcNpcRankCurveSet
    {
        public string key;
        public PcNpcCurve[] curves;
    }

    [Serializable]
    public sealed class PcNpcSkillProfile
    {
        public string key;
        public PcNpcSkillEntry[] entries = Array.Empty<PcNpcSkillEntry>();
    }

    [Serializable]
    public sealed class PcNpcSkillEntry
    {
        public int slot;
        public int fixedId;
        public int[] idsBySeries;
        public PcNpcCurve level;

        public int IdForSeries(int seriesIndex) => idsBySeries == null || idsBySeries.Length == 0
            ? fixedId
            : seriesIndex < idsBySeries.Length ? idsBySeries[seriesIndex] : 0;
    }

    [Serializable]
    public sealed class PcNpcCurve
    {
        public double constant;
        public PcNpcCurvePoint[] points;

        public int Evaluate(int level) => checked((int)EvaluateValue(level));

        public double EvaluateValue(int level) => EvaluateValue(level, constant, points);

        public static double EvaluateValue(int level, double constant, PcNpcCurvePoint[] points)
        {
            if (points == null || points.Length == 0) return constant;
            if (points.Length == 1) throw new InvalidOperationException("A PC NPC curve requires at least two points.");

            // Lib.Calc:Link extrapolates on the first or last segment and floors after evaluation.
            int rightIndex = points.Length - 1;
            var mode = points[rightIndex].mode;
            for (int i = 0; i < points.Length; i++)
            {
                if (level >= points[i].level) continue;
                rightIndex = Math.Max(1, i);
                mode = points[i].mode;
                break;
            }

            var left = points[rightIndex - 1];
            var right = points[rightIndex];
            return Math.Floor(Interpolate(level, left, right, mode));
        }

        private static double Interpolate(int level, PcNpcCurvePoint left, PcNpcCurvePoint right, PcNpcCurveMode mode)
        {
            if (mode != PcNpcCurveMode.Line && (left.level < 0 || right.level < 0)) return 0;
            if (left.level == right.level) return right.value;

            double from = Transform(left.level, mode);
            double to = Transform(right.level, mode);
            return (right.value - left.value) * (Transform(level, mode) - from) / (to - from) + left.value;
        }

        private static double Transform(double level, PcNpcCurveMode mode) => mode switch
        {
            PcNpcCurveMode.Line => level,
            PcNpcCurveMode.Conic => level * level,
            PcNpcCurveMode.Extrac => Math.Sqrt(level),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
    }

    [Serializable]
    public struct PcNpcCurvePoint
    {
        public int level;
        public double value;
        public PcNpcCurveMode mode;
    }

    public enum PcNpcCurveMode { Line, Conic, Extrac }

    public sealed class PcNpcStats
    {
        private readonly int[] resistances;
        private readonly int[] damageBase;
        private readonly int[] magicBase;
        private readonly PcNpcSkill[] skills;

        public PcNpcRow Row { get; }
        public int Level { get; }
        public WuxingElement Series { get; }
        public int Life { get; }
        public int LifeReplenish { get; }
        public int Accuracy { get; }
        public int Defense { get; }
        public int MinDamage { get; }
        public int MaxDamage { get; }
        public int SkillId => skills.Length > 0 ? skills[0].Id : 0;
        public int SkillLevel => skills.Length > 0 ? skills[0].Level : 0;
        public int PhysicalDamageBase => damageBase[0];

        internal PcNpcStats(int level, WuxingElement series, int life, int lifeReplenish, int accuracy, int defense,
            int minDamage, int maxDamage, int[] resistances, int[] damageBase, int[] magicBase)
        {
            Level = level;
            Series = series;
            Life = life;
            LifeReplenish = lifeReplenish;
            Accuracy = accuracy;
            Defense = defense;
            MinDamage = minDamage;
            MaxDamage = maxDamage;
            this.resistances = resistances;
            this.damageBase = damageBase;
            this.magicBase = magicBase;
            skills = Array.Empty<PcNpcSkill>();
        }

        internal PcNpcStats(PcNpcRow row, int level, WuxingElement series, PcNpcProfile profile,
            PcNpcSkillProfile skillProfile, int[] resistanceRanks, int[] attackRanks, int seriesIndex,
            PcNpcRankCurveSet[] rankCurveSets)
        {
            Row = row;
            Level = level;
            Series = series;
            Life = profile.life.Evaluate(level);
            LifeReplenish = profile.lifeReplenish.Evaluate(level);
            Accuracy = profile.accuracy.Evaluate(level);
            Defense = profile.defense.Evaluate(level);
            MinDamage = profile.minDamage.Evaluate(level);
            MaxDamage = profile.maxDamage.Evaluate(level);
            resistances = EvaluateChannels(profile.resistance, resistanceRanks, level, rankCurveSets);
            damageBase = EvaluateChannels(profile.damageBase, attackRanks, level, rankCurveSets);
            magicBase = EvaluateChannels(profile.magicBase, attackRanks, level, rankCurveSets);
            skills = skillProfile == null
                ? Array.Empty<PcNpcSkill>()
                : Array.ConvertAll(skillProfile.entries, skill =>
                    new PcNpcSkill(skill.slot, skill.IdForSeries(seriesIndex), skill.level.Evaluate(level)));
        }

        public int Resistance(DamageType channel) => resistances[ChannelIndex(channel)];
        public int DamageBase(DamageType channel) => damageBase[ChannelIndex(channel)];
        public int MagicBase(DamageType channel) => magicBase[ChannelIndex(channel)];

        public PcNpcSkill GetSkill(int slot) => Array.Find(skills, skill => skill.Slot == slot);

        private static int[] EvaluateChannels(PcNpcElementValue[] values, int[] ranks, int level,
            PcNpcRankCurveSet[] rankCurveSets)
        {
            var result = new int[values.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = values[i].Evaluate(level, ranks[i], rankCurveSets);
            return result;
        }

        private static int ChannelIndex(DamageType channel) => channel switch
        {
            DamageType.Physical => 0,
            DamageType.Poison => 1,
            DamageType.Freezing => 2,
            DamageType.Burning => 3,
            DamageType.Shock => 4,
            _ => throw new ArgumentOutOfRangeException(nameof(channel))
        };
    }

    public readonly struct PcNpcSkill
    {
        public int Slot { get; }
        public int Id { get; }
        public int Level { get; }

        internal PcNpcSkill(int slot, int id, int level)
        {
            Slot = slot;
            Id = id;
            Level = level;
        }
    }
}
