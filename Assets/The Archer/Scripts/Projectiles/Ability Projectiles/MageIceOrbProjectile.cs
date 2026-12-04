using System.Collections.Generic;
using MrX.Audio;
using MrX.Enemy;
using UnityEngine;

namespace MrX.Projectile
{
    public sealed class MageIceOrbProjectile : AbstractProjectile
    {
        private const float CastHeight = 1.1f;
        private const float ContactRadius = 0.55f;
        private const float ImpactVfxBaseRadius = 2.5f;
        [SerializeField] private GameObject impactParticlePrefab;
        [SerializeField] private AudioData impactSound;

        private readonly HashSet<EnemyBehavior> hitEnemies = new HashSet<EnemyBehavior>();
        private RoomBehavior launchRoom;
        private RoomData launchRoomData;
        private int launchRoomIndex;
        private PlayerBehavior caster;
        private Vector3 destination;
        private float blastRadius;
        private float speed;
        private float criticalChance;
        private float criticalMultiplier;
        private int enemyMask;
        private int obstacleMask;
        private bool flying;

        private void Awake()
        {
            enemyMask = LayerMask.GetMask("Enemy");
            obstacleMask = LayerMask.GetMask("Obstacle");
        }

        private void Start()
        {
            if (impactParticlePrefab != null)
                StageController.ParticlesManager?.RegisterParticle(impactParticlePrefab);
        }

        public static bool CanLaunchAt(PlayerBehavior player, EnemyBehavior target)
        {
            if (player == null || !player.IsPlaying || !player.IsAlive || target == null ||
                !target.gameObject.activeInHierarchy || !target.IsAlive || !target.IsColliderEnabled ||
                !StageController.CanCastHeroSkill || WuxingEncounter.IsPreviewing)
                return false;

            var origin = GetOrigin(player);
            var targetPoint = GetDestination(target, origin.y);
            return !Physics.Linecast(origin, targetPoint, LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore);
        }

        public bool LaunchAt(PlayerBehavior player, EnemyBehavior target, float rawDamage, float critChancePercent,
            float critMultiplier, float radius, float travelSpeed)
        {
            if (!CanLaunchAt(player, target))
            {
                Clear();
                return false;
            }

            var origin = GetOrigin(player);
            destination = GetDestination(target, origin.y);
            var direction = destination - origin;
            transform.SetPositionAndRotation(origin,
                direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction) : player.transform.rotation);
            launchRoom = StageController.Room;
            launchRoomData = launchRoom.RoomData;
            launchRoomIndex = StageController.CurrentRoomIndex;
            caster = player;
            blastRadius = Mathf.Max(0.1f, radius);
            speed = Mathf.Max(0.1f, travelSpeed);
            criticalChance = Mathf.Clamp(critChancePercent, 0f, 100f);
            criticalMultiplier = Mathf.Max(1f, critMultiplier);
            Launch(rawDamage);
            flying = true;
            return true;
        }

        private void Update()
        {
            if (!flying) return;
            if (!StageController.CanCastHeroSkill || launchRoom != StageController.Room ||
                launchRoom.RoomData != launchRoomData || StageController.CurrentRoomIndex != launchRoomIndex ||
                caster == null || !caster.IsAlive)
            {
                Clear();
                return;
            }
            if (Time.deltaTime <= 0f) return;

            var position = transform.position;
            var next = Vector3.MoveTowards(position, destination, speed * Time.deltaTime);
            var step = next - position;
            float distance = step.magnitude;
            if (distance > 0f)
            {
                var forward = step / distance;
                bool blocked = Physics.SphereCast(position, ContactRadius, forward,
                    out var wallHit, distance, obstacleMask, QueryTriggerInteraction.Ignore);
                float travel = blocked ? wallHit.distance : distance;
                if (Physics.SphereCast(position, ContactRadius, forward,
                        out var enemyHit, travel, enemyMask, QueryTriggerInteraction.Collide))
                {
                    Detonate(position + forward * enemyHit.distance);
                    return;
                }
                if (blocked)
                {
                    Detonate(position + forward * travel);
                    return;
                }
            }

            transform.position = next;
            if (next == destination)
                Detonate(next);
        }

        private void Detonate(Vector3 center)
        {
            flying = false;
            var floor = center - Vector3.up * CastHeight;
            PlayImpact(floor);

            var overlaps = Physics.OverlapCapsule(floor, center, blastRadius, enemyMask, QueryTriggerInteraction.Collide);
            float radiusSquared = blastRadius * blastRadius;
            foreach (var overlap in overlaps)
            {
                var target = overlap.GetComponentInParent<EnemyBehavior>();
                if (target == null || !target.IsAlive || !target.IsColliderEnabled) continue;

                var nearest = overlap.ClosestPoint(center);
                nearest.y = center.y;
                if ((nearest - center).sqrMagnitude > radiusSquared ||
                    Physics.Linecast(center, nearest, obstacleMask, QueryTriggerInteraction.Ignore) ||
                    !hitEnemies.Add(target))
                    continue;

                bool critical = criticalChance >= 100f || (criticalChance > 0f && Random.value * 100f < criticalChance);
                float damage = Damage * (critical ? criticalMultiplier : 1f);
                damage *= WuxingEncounter.GetBossDamageMultiplier(WuxingElement.Water, target);
                target.TakeDamage(damage, DamageType.Freezing, critical);
                var direction = target.Position - center;
                direction.y = 0f;
                target.ShowHitEffect(direction.normalized, false);
                InvokeOnDamageDealtToTargetEvent(damage);
            }

            Hide();
        }

        private void PlayImpact(Vector3 position)
        {
            if (impactSound != null)
                GameController.AudioManager?.PlayAudio(impactSound);
            if (impactParticlePrefab == null) return;

            var particle = StageController.ParticlesManager?.GetParticle(impactParticlePrefab);
            if (particle == null) return;

            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.transform.SetPositionAndRotation(position, Quaternion.identity);
            particle.transform.localScale = Vector3.one * (blastRadius / ImpactVfxBaseRadius);
            particle.Play();
        }

        private static Vector3 GetOrigin(PlayerBehavior player) => player.Position + Vector3.up * CastHeight;

        private static Vector3 GetDestination(EnemyBehavior target, float height)
        {
            var position = target.Position;
            position.y = height;
            return position;
        }

        public override void Launch(float damage) => Damage = damage;

        public override void SetBounceData(int maxBounceCount, float bounceDamageMultiplier) { }
        public override void SetRicochetData(int maxRecochetCount, float recochetDamageMultiplier) { }
        protected override float GetDamageDistanceMultiplier() => 1f;

        protected override void OnAllEnemiesDefeated()
        {
            // Damage callbacks can end the wave during the explosion.
            if (flying) Clear();
        }

        public override void Hide()
        {
            base.Hide();
            gameObject.SetActive(false);
        }

        public override void Clear()
        {
            base.Clear();
            gameObject.SetActive(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            flying = false;
            caster = null;
            launchRoom = null;
            launchRoomData = null;
            hitEnemies.Clear();
        }
    }
}
