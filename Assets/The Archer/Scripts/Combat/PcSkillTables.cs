using System;

namespace MrX.Combat
{
    [Serializable]
    public sealed class PcSkillTable
    {
        public PcCombatLimits Limits;
        public PcSkillRow[] Skills = Array.Empty<PcSkillRow>();

        public bool TryGet(int id, out PcSkillRow skill)
        {
            skill = Array.Find(Skills, row => row.Id == id);
            return skill != null;
        }
    }

    [Serializable]
    public sealed class PcCombatLimits
    {
        public int HitPercentMin;
        public int HitPercentMax;
        public int DeadlyStrikeBaseRate;
        public int DeadlyStrikeDamagePercent;
        public int DefenceMaxPercent;
        public int FatallyStrikePercent;
        public int IgnoreResistMaxPercent;
        public int AttackFrameMin;
        public int AttackFrameMax;
        public int CastFrameMin;
        public int CastFrameMax;
        public int NpcAttackMotionFrames;
        public int SeriesTrimMax;
        public int SeriesTrimParam1;
        public int SeriesTrimParam2;
        public int SeriesTrimParam3;
        public int SeriesTrimParam4;
        public int SeriesTrimParam5;
        public int ExcessResistParameter;
        public int DefenceLevelConstValue;
        public int DefenceLevelConstValue2;
        public int FightPowerIncDamage;
        public int FightPowerDecDamage;
        public int WeakDamagePercent;
        public int SlowAllPercent;
        public int BurnDamagePercent;
    }

    [Serializable]
    public sealed class PcSkillRow
    {
        public int Id;
        public string Name;
        public string ClassName;
        public string Style;
        public string Relation;
        public int AttackRadius;
        public bool IsPhysical;
        public bool IsDamage;
        public bool IsMelee;
        public bool UsesAttackRating;
        public bool HasAppendDamagePercent;
        public int AppendDamagePercent;
        public int SkillCostType;
        public int CostValue;
        public int TimePerCast;
        public int RequiredLevel;
        public int MaxLevel;
        public int Series;
        public int ChildSkillId;
        public int HitSkillId;
        public int CollidSkillId;
        public string CurveSource;
        public PcSkillAttributeCurve[] Curves = Array.Empty<PcSkillAttributeCurve>();

        public bool TryGetAttribute(string attribute, int slot, int level, out double value)
        {
            foreach (var curve in Curves)
            {
                if (curve.Attribute == attribute && curve.Slot == slot)
                {
                    value = curve.Evaluate(level);
                    return true;
                }
            }

            value = 0;
            return false;
        }
    }

    [Serializable]
    public sealed class PcSkillAttributeCurve
    {
        public string Attribute;
        public int Slot;
        public string Unit;
        public double Constant;
        public PcNpcCurvePoint[] Points = Array.Empty<PcNpcCurvePoint>();

        public double Evaluate(int level) => PcNpcCurve.EvaluateValue(level, Constant, Points);
    }
}
