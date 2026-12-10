using System;
using MrX.Enemy;
using MrX.Progression;
using UnityEngine;

namespace MrX.Combat
{
    public sealed class PcEnemyStatsData : ScriptableObject
    {
        public const string EnemyProfileKey = "intensity0";
        public const string BossProfileKey = "cangbaotuboss2";
        public const int ReferenceLevel = 10;

        private const int CampaignEnemyLevelOffset = 20;
        private const int CampaignBossLevelOffset = 40;
        private const int CampaignEnemyGrowthAnchor = 1;
        private const int CampaignBossGrowthAnchor = 6;

        [SerializeField] private PcNpcTables tables = new();
        [SerializeField, Min(1f)] private float enemyHealthAtReferenceLevel = 21f;
        [SerializeField, Min(0f)] private float enemyDamageAtReferenceLevel = 4f;
        [SerializeField, Min(1f)] private float bossHealthAtReferenceLevel = 1500f;
        [SerializeField, Min(0f)] private float bossDamageAtReferenceLevel = 14f;
        [SerializeField] private TextAsset npcGrowthTable;
        [SerializeField, Min(0)] private int nightmareBossNpcId;
        [SerializeField] private NpcBinding[] npcBindings = Array.Empty<NpcBinding>();
        [SerializeField, Min(0)] private int campaignReferenceBossNpcId;
        [SerializeField] private NpcBinding[] campaignBossBindings = Array.Empty<NpcBinding>();
        [SerializeField, Min(1f)] private float scaledEnemyHealthAtLevelOne = 75f;
        [SerializeField, Min(0f)] private float scaledEnemyAttackAtLevelOne = 4f;
        [SerializeField, Min(1f)] private float scaledBossHealthAtLevelOne = 1500f;
        [SerializeField, Min(0f)] private float scaledBossAttackAtLevelOne = 14f;

        private PcNpcGrowthReference npcGrowth;

        [Serializable]
        private struct NpcBinding
        {
            public EnemyType enemyType;
            public int npcId;
        }

        public bool TryEvaluateProfile(string profileKey, int level, WuxingElement element, out PcNpcStats stats) =>
            tables.TryEvaluateProfile(profileKey, level, element, out stats);

        public bool TryGetUnityBase(bool isBoss, int level, WuxingElement element, out Baseline baseline)
        {
            baseline = default;
            string key = isBoss ? BossProfileKey : EnemyProfileKey;
            if (!TryEvaluateProfile(key, level, element, out var current) ||
                !TryEvaluateProfile(key, ReferenceLevel, element, out var reference)) return false;

            var channel = ChannelForElement(element);
            float healthAtReference = isBoss ? bossHealthAtReferenceLevel : enemyHealthAtReferenceLevel;
            float damageAtReference = isBoss ? bossDamageAtReferenceLevel : enemyDamageAtReferenceLevel;
            float health = healthAtReference * (Mathf.Max(1f, current.Life) / Mathf.Max(1f, reference.Life));
            float damage = damageAtReference *
                (Mathf.Max(1f, current.DamageBase(channel)) / Mathf.Max(1f, reference.DamageBase(channel)));
            baseline = new Baseline(health, damage, current);
            return true;
        }

        public bool TryGetUnityBase(EnemyType enemyType, bool isBoss, int level, WuxingElement element, out Baseline baseline)
        {
            var binding = Array.Find(npcBindings, entry => entry.enemyType == enemyType);
            return TryGetGrowthBaseline(binding.npcId, isBoss, true, level, element, out baseline) ||
                TryGetUnityBase(isBoss, Mathf.Clamp(level, 1, ReferenceLevel), element, out baseline);
        }

        public bool TryGetStageUnityBase(StageData stage, StageDifficulty difficulty, EnemyType enemyType, bool isBoss,
            int level, WuxingElement element, out Baseline baseline)
        {
            if (stage.CampaignNumber > 0 && stage.ScaleEnemiesToPlayerLevel)
            {
                level = GetCampaignEnemyLevel(level, isBoss);
                if (TryGetCampaignBaseline(stage, enemyType, isBoss, level, element, out baseline)) return true;
            }

            if (isBoss && difficulty == StageDifficulty.Nightmare && nightmareBossNpcId > 0 &&
                TryGetGrowthBaseline(nightmareBossNpcId, true, false, level, element, out baseline)) return true;

            return stage.ScaleEnemiesToPlayerLevel
                ? TryGetUnityBase(enemyType, isBoss, level, element, out baseline)
                : TryGetUnityBase(isBoss, level, element, out baseline);
        }

        public static int GetCampaignEnemyLevel(int accountLevel, bool isBoss)
        {
            int level = Mathf.Clamp(accountLevel, 1, PlayerXpCurve.MaxLevel);
            return level + (isBoss ? CampaignBossLevelOffset : CampaignEnemyLevelOffset);
        }

        private bool TryGetCampaignBaseline(StageData stage, EnemyType enemyType, bool isBoss,
            int level, WuxingElement element, out Baseline baseline)
        {
            baseline = default;
            if (npcGrowthTable == null) return false;
            npcGrowth ??= JsonUtility.FromJson<PcNpcGrowthReference>(npcGrowthTable.text);
            if (npcGrowth?.entries == null) return false;

            var normal = Array.Find(npcGrowth.entries, npc => !npc.boss && npc.tier == 1);
            var binding = Array.Find(isBoss ? campaignBossBindings : npcBindings, entry => entry.enemyType == enemyType);
            var source = binding.npcId == 0 ? null : npcGrowth.Find(binding.npcId);
            var profile = isBoss ? source : source ?? normal;
            var reference = isBoss ? npcGrowth.Find(campaignReferenceBossNpcId) : normal;
            if (normal == null || profile == null || profile.boss != isBoss || reference == null) return false;

            int stageLevel = isBoss ? profile.spawnLevel : stage.EnemyPcLevel;
            // Keep the original reference levels so the offset increases the actual baseline.
            int growthAnchor = isBoss ? CampaignBossGrowthAnchor : CampaignEnemyGrowthAnchor;
            var growth = npcGrowth.GetCampaignGrowth(profile, normal, reference, stageLevel, level, growthAnchor, element);
            float health = isBoss ? scaledBossHealthAtLevelOne : scaledEnemyHealthAtLevelOne;
            float damage = isBoss ? scaledBossAttackAtLevelOne : scaledEnemyAttackAtLevelOne;
            baseline = new Baseline(health * growth.Health, damage * growth.Attack, npcGrowth.Evaluate(profile, level, element));
            return true;
        }

        private bool TryGetGrowthBaseline(int npcId, bool isBoss, bool allowDefaultNpc, int level,
            WuxingElement element, out Baseline baseline)
        {
            baseline = default;
            if (npcGrowthTable == null) return false;

            npcGrowth ??= JsonUtility.FromJson<PcNpcGrowthReference>(npcGrowthTable.text);
            if (npcGrowth?.entries == null) return false;

            var normal = Array.Find(npcGrowth.entries, npc => !npc.boss && npc.tier == 1);
            if (normal == null) return false;

            var entry = npcId == 0 ? null : npcGrowth.Find(npcId);
            if (entry == null || entry.boss != isBoss)
            {
                if (!allowDefaultNpc) return false;
                entry = isBoss ? Array.Find(npcGrowth.entries, npc => npc.boss && npc.tier == 1) : normal;
                if (entry == null) return false;
            }

            var stats = npcGrowth.Evaluate(entry, level, element);
            var growth = npcGrowth.GetGrowth(entry, normal, level, element);
            float health = isBoss ? scaledBossHealthAtLevelOne : scaledEnemyHealthAtLevelOne;
            float damage = isBoss ? scaledBossAttackAtLevelOne : scaledEnemyAttackAtLevelOne;
            baseline = new Baseline(health * growth.Health, damage * growth.Attack, stats);
            return true;
        }

#if UNITY_EDITOR
        private void OnValidate() => npcGrowth = null;
#endif

        internal static DamageType ChannelForElement(WuxingElement element) => element switch
        {
            WuxingElement.Wood => DamageType.Poison,
            WuxingElement.Water => DamageType.Freezing,
            WuxingElement.Fire => DamageType.Burning,
            WuxingElement.Earth => DamageType.Shock,
            _ => DamageType.Physical,
        };

        public readonly struct Baseline
        {
            internal Baseline(float health, float damage, PcNpcStats source)
            {
                Health = health;
                Damage = damage;
                Source = source;
            }

            public float Health { get; }
            public float Damage { get; }
            public int Level => Source?.Level ?? 0;
            internal PcNpcStats Source { get; }
        }
    }
}
