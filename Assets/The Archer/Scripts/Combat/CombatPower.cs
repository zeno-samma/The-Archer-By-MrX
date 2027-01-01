using MrX.Player;
using MrX.Skills;
using UnityEngine;

namespace MrX.Combat
{
    /// <summary>The parts are whole numbers, so what the player reads always adds up to the total.</summary>
    public readonly struct CombatPowerScore
    {
        public readonly int Attack;
        public readonly int Toughness;
        public readonly int Other;
        public int Total => Attack + Toughness + Other;

        public CombatPowerScore(float attack, float toughness, float other)
        {
            Attack = Whole(attack);
            Toughness = Whole(toughness);
            Other = Whole(other);
        }

        // Three parts at the ceiling still fit in an int.
        private static int Whole(float value) =>
            float.IsFinite(value) ? Mathf.RoundToInt(Mathf.Clamp(value, 0f, 500_000_000f)) : 0;
    }

    /// <summary>One number for how strong the profile is between runs. It never feeds back into combat.</summary>
    public static class CombatPower
    {
        private static readonly DamageType[] Resistances =
            { DamageType.Physical, DamageType.Burning, DamageType.Freezing, DamageType.Poison, DamageType.Shock };

        private static CombatPowerDatabase database;

        public static CombatPowerDatabase Database => database != null
            ? database : database = Resources.Load<CombatPowerDatabase>(CombatPowerDatabase.ResourcePath);

        /// <summary>Scores the stats of the hero in use, as built by ArmoryStatsSnapshot.</summary>
        public static CombatPowerScore Current(PlayerStatsHandler stats)
        {
            var armory = GameController.ArmoryManager;
            var hero = armory?.EquippedHero;
            int heroLevel = hero != null ? armory.GetHeroSave(hero.Id).Level + 1 : 0;
            return Calculate(Database, stats, heroLevel, SkillTree.SpentPoints);
        }

        public static CombatPowerScore Calculate(CombatPowerDatabase rules, PlayerStatsHandler stats, int heroLevel, int skillPoints)
        {
            float resistance = 0f;
            foreach (var type in Resistances) resistance += stats.GetResistancePoints(type);
            resistance /= Resistances.Length;

            return new CombatPowerScore(
                rules.AttackWeight * DamagePerSecond(stats),
                rules.ToughnessWeight * EffectiveHealth(stats),
                rules.AccuracyWeight * stats.Accuracy + rules.DodgeWeight * stats.DodgeChancePercent +
                rules.ResistanceWeight * resistance + rules.HeroLevelWeight * heroLevel +
                rules.SkillPointWeight * skillPoints);
        }

        internal static float DamagePerSecond(PlayerStatsHandler stats) =>
            stats.AttackDamageStat.Value * stats.AttackSpeedStat.Value *
            Mathf.Lerp(1f, stats.CritDamageMultiplierStat.Value, Mathf.Clamp01(stats.CriticalChance / 100f));

        internal static float EffectiveHealth(PlayerStatsHandler stats) =>
            stats.MaxHPStat.Value / Mathf.Clamp(stats.DamageReduction.Value, 0.5f, 1f);
    }
}
