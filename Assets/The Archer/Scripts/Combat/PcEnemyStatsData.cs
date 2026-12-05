using UnityEngine;

namespace MrX.Combat
{
    public sealed class PcEnemyStatsData : ScriptableObject
    {
        public const string EnemyProfileKey = "intensity0";
        public const string BossProfileKey = "cangbaotuboss2";
        public const int ReferenceLevel = 10;

        [SerializeField] private PcNpcTables tables = new();
        [SerializeField, Min(1f)] private float enemyHealthAtReferenceLevel = 21f;
        [SerializeField, Min(0f)] private float enemyDamageAtReferenceLevel = 4f;
        [SerializeField, Min(1f)] private float bossHealthAtReferenceLevel = 1500f;
        [SerializeField, Min(0f)] private float bossDamageAtReferenceLevel = 14f;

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
            internal PcNpcStats Source { get; }
        }
    }
}
