using System;
using System.Collections.Generic;
using MrX.Enemy;
using UnityEngine;

namespace MrX.Combat
{
    internal sealed class PcEnemyCombatStats
    {
        private readonly PcEnemyStatsData data;
        private readonly StageData stage;
        private readonly StageDifficulty difficulty;
        private readonly int npcLevel;
        private readonly Dictionary<(EnemyType, bool, WuxingElement), Profile> profiles = new();

        public PcEnemyCombatStats(PcEnemyStatsData data, StageData stage, StageDifficulty difficulty, int npcLevel)
        {
            this.data = data;
            this.stage = stage;
            this.difficulty = difficulty;
            this.npcLevel = npcLevel;
        }

        public Profile GetProfile(EnemyType enemyType, bool isBoss, WuxingElement element)
        {
            var key = (stage.ScaleEnemiesToPlayerLevel ? enemyType : default, isBoss, element);
            if (profiles.TryGetValue(key, out var profile)) return profile;

            if (data.TryGetStageUnityBase(stage, difficulty, enemyType, isBoss, npcLevel, element, out var baseline))
            {
                profile = new Profile(baseline, stage.EnemyAccuracyBonus, stage.EnemyDefenceBonus);
            }

            profiles.Add(key, profile);
            return profile;
        }

        internal sealed class Profile
        {
            public const float RecoveryInterval = 5f;
            private const float ResistancePointsPerPercent = 10f;
            private const float MaxResistancePercent = 85f;
            private readonly PcNpcStats current;
            private readonly int stageAccuracy;
            private readonly int stageDefence;

            internal Profile(PcEnemyStatsData.Baseline baseline, int stageAccuracy, int stageDefence)
            {
                current = baseline.Source;
                this.stageAccuracy = stageAccuracy;
                this.stageDefence = stageDefence;
                BaseHealth = baseline.Health;
                BaseDamage = baseline.Damage;
                RecoveryFraction = Mathf.Clamp01(current.LifeReplenish / Mathf.Max(1f, current.Life));
            }

            public float BaseHealth { get; }
            public float BaseDamage { get; }
            public int Level => current.Level;
            public float RecoveryFraction { get; }
            public int GetAccuracy(int bonus) => ClampRating((long)current.Accuracy + stageAccuracy + bonus);
            public int GetDefence(int bonus) => ClampRating((long)current.Defense + stageDefence + bonus);

            public static float GetDodgingChance(float attackerAccuracy, int defence)
            {
                return Mathf.Min(0.85f, defence / (100f + Mathf.Max(0f, attackerAccuracy) + defence));
            }

            public float GetResistanceMultiplier(DamageType damageType, WuxingElement magicElement,
                Enemy.EnemyStatBonuses bonuses)
            {
                var channel = damageType == DamageType.Magic ? PcEnemyStatsData.ChannelForElement(magicElement) : damageType;
                float points = (float)current.Resistance(channel) + bonuses.GetResistance(channel);
                float percent = Mathf.Clamp(points / ResistancePointsPerPercent,
                    -MaxResistancePercent, MaxResistancePercent);
                return 1f - percent / 100f;
            }

            private static int ClampRating(long points) => (int)Math.Max(0L, Math.Min(int.MaxValue, points));
        }
    }
}
