using System.Collections.Generic;
using MrX.Enemy;
using MrX.Player;
using UnityEngine;

namespace MrX
{
    /// <summary>Area hits shared by hero skills and by weapons that strike without a projectile.</summary>
    internal static class HeroStrikes
    {
        private const float CastHeight = 1.1f;
        private const float BlockRadius = 0.25f;
        private static readonly Collider[] Overlaps = new Collider[64];

        internal static bool CanHit(EnemyBehavior enemy) => enemy != null && enemy.IsAlive && enemy.IsColliderEnabled;

        /// <summary>Fills the list with every living enemy touching the circle.</summary>
        internal static void Collect(Vector3 center, float radius, List<EnemyBehavior> results)
        {
            results.Clear();
            var top = center + Vector3.up * CastHeight;
            int count = Physics.OverlapCapsuleNonAlloc(center, top, radius, Overlaps,
                LayerMask.GetMask("Enemy"), QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var target = Overlaps[i].GetComponentInParent<EnemyBehavior>();
                if (!CanHit(target) || results.Contains(target)) continue;

                var nearest = Overlaps[i].ClosestPoint(top);
                nearest.y = top.y;
                if ((nearest - top).sqrMagnitude <= radius * radius) results.Add(target);
            }
        }

        /// <summary>Fills the list with every living enemy touching the box.</summary>
        internal static void CollectBox(Vector3 center, Vector3 halfExtents, Quaternion rotation, List<EnemyBehavior> results)
        {
            results.Clear();
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, Overlaps, rotation,
                LayerMask.GetMask("Enemy"), QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var target = Overlaps[i].GetComponentInParent<EnemyBehavior>();
                if (CanHit(target) && !results.Contains(target)) results.Add(target);
            }
        }

        /// <summary>How far a hit can travel before a wall or an obstacle stops it.</summary>
        internal static float GetClearDistance(Vector3 origin, Vector3 direction, float distance) =>
            Physics.SphereCast(origin + Vector3.up * CastHeight, BlockRadius, direction, out var wall, distance,
                LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore) ? wall.distance : distance;

        /// <summary>One hit with its own critical roll. Returns the damage before the enemy's resistance. The bonus critical chance is in percent.</summary>
        internal static float Hit(PlayerBehavior player, EnemyBehavior target, float damage, float bonusCriticalChance = 0f)
        {
            bool critical = Random.value * 100f < player.Stats.CriticalChance + bonusCriticalChance;
            if (critical) damage *= player.Stats.CritDamageMultiplierStat.Value;
            target.TakeDamage(damage, player.Stats.UsesMagicAttack ? DamageType.Magic : DamageType.Physical, critical);
            return damage;
        }
    }
}
