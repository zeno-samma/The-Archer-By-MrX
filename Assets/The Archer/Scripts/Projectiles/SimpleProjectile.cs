using MrX.Audio;
using MrX.Enemy;
using MrX.Extensions;
using MrX.StatusEffects;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Projectile
{
    public class SimpleProjectile : AbstractProjectile
    {
        internal const float MetalKnockbackMultiplier = 1.4f;
        private const float BounceSurfaceClearance = 0.01f;
        private WuxingElement weaponSealElement;
        private StatusEffect weaponSealEffect;
        private Collider projectileCollider;
        private Vector3 previousPhysicsPosition;
        private Vector3 bounceSweepOrigin;
        private Collider lastBouncedCollider;
        private float lastBounceFixedTime;

        public IProjectileTarget TargetToIgnore { get; set; }

        public float Speed { get; set; }
        public float Magnetism { get; set; }

        [SerializeField] protected float lifetime = 10;
        [SerializeField] protected float speed = 10;

        [Space]
        [SerializeField] protected bool ignoreGround = false;
        [SerializeField] protected bool useYAxisInCalculations = true;

        [Header("Magnetism")]
        [SerializeField] protected float magnetism = 0;
        [SerializeField] protected float magnetismStrongestDistance = 0f;
        [SerializeField] protected float magnetismWeakestDistance = 5f;

        [Header("VFX")]
        [SerializeField] protected GameObject onDeathParticlePrefab;
        [SerializeField] protected GameObject splitProjectilePrefab;
        [SerializeField] protected List<TrailRenderer> trailsToDisableOnHit;

        [Space]
        [SerializeField] protected bool blockTargetsHitSound;
        [SerializeField] protected AudioData projectileHitTargetSound;
        [SerializeField] protected AudioData projectileHitObstacleSound;

        protected float launchTime;

        protected float BounceDamageMultiplier { get; set; }
        protected float MaxBouncesCount { get; set; }

        protected float RicochetDamageMultiplier { get; set; }
        protected float MaxRicochetCount { get; set; }

        protected float BouncesCount { get; set; }
        protected float RicochetCount { get; set; }

        public float SplitDamageMultiplier { get; set; }
        public int SplitCount { get; set; }

        public bool IsCriticalHit { get; set; }
        internal bool IsBasicWeaponAttack { private get; set; }
        internal DamageType WeaponDamageType { private get; set; }

        public bool IsLaunched { get; protected set; }
        protected virtual bool ShowExtraProjectileEffects => GraphicsEffectsSettings.IsHigh;

        protected virtual void Awake()
        {
            projectileCollider = GetComponent<Collider>();
            ResetOverrides();

            for (int i = 0; i < trailsToDisableOnHit.Count; i++)
            {
                trailsToDisableOnHit[i].Clear();
                trailsToDisableOnHit[i].enabled = false;
            }
        }

        protected virtual void Start()
        {
            RegisterHitEffect();
            if (splitProjectilePrefab != null) StageController.ProjectilesManager.RegisterProjectile(splitProjectilePrefab);
        }

        /// <summary>
        /// Can be called on the prefab, so the effect is ready before the first shot.
        /// </summary>
        internal void RegisterHitEffect()
        {
            if (onDeathParticlePrefab != null) StageController.ParticlesManager.RegisterParticle(onDeathParticlePrefab);
        }

        public override void Launch(float damage)
        {
            Damage = damage;
            launchTime = Time.time;

            BouncesCount = 0;
            RicochetCount = 0;
            previousPhysicsPosition = transform.position;
            bounceSweepOrigin = previousPhysicsPosition;

            IsLaunched = true;

            for (int i = 0; i < trailsToDisableOnHit.Count; i++)
            {
                trailsToDisableOnHit[i].Clear();
                trailsToDisableOnHit[i].enabled = true;
            }
        }

        protected override void RefreshProjectileGraphics()
        {
            base.RefreshProjectileGraphics();
            foreach (var trail in trailsToDisableOnHit)
                if (trail != null) trail.enabled = IsLaunched;
        }

        public override void Hide()
        {
            base.Hide();

            if (ShowExtraProjectileEffects && onDeathParticlePrefab != null)
            {
                StageController.ParticlesManager.PlayParticle(onDeathParticlePrefab, transform.position);
            }

            gameObject.SetActive(false);
            ResetOverrides();

            for (int i = 0; i < trailsToDisableOnHit.Count; i++)
            {
                trailsToDisableOnHit[i].Clear();
                trailsToDisableOnHit[i].enabled = false;
            }
        }

        public override void SetBounceData(int maxBounceCount, float bounceDamageMultiplier)
        {
            BounceDamageMultiplier = bounceDamageMultiplier;
            MaxBouncesCount = maxBounceCount;
        }

        public override void SetRicochetData(int maxRecochetCount, float recochetDamageMultiplier)
        {
            RicochetDamageMultiplier = recochetDamageMultiplier;
            MaxRicochetCount = maxRecochetCount;
        }

        public void SetWeaponSeal(WuxingElement element, StatusEffect effect)
        {
            weaponSealElement = element;
            weaponSealEffect = effect;
        }

        public virtual void ResetOverrides()
        {
            Target = null;
            TargetToIgnore = null;
            IsPiercingEnabled = false;
            IgnoresObstacles = false;
            Lifetime = lifetime;
            Speed = speed;
            Magnetism = magnetism;

            MaxBouncesCount = 0;
            BounceDamageMultiplier = 0;
            lastBouncedCollider = null;

            MaxRicochetCount = 0;
            RicochetDamageMultiplier = 0;

            SplitDamageMultiplier = 0;
            SplitCount = 0;

            DamageWithDistanceMultiplier = null;

            IsCriticalHit = false;
            IsBasicWeaponAttack = false;
            WeaponDamageType = DamageType.Physical;

            IsLaunched = false;
            weaponSealElement = WuxingElement.None;
            weaponSealEffect = null;
        }

        protected virtual void TryRicochet(IProjectileTarget target)
        {
            if (RicochetCount < MaxRicochetCount)
            {
                var colliders = Physics.OverlapSphere(target.Position, 20, 1 << target.Layer);

#pragma warning disable CS0253 // Possible unintended reference comparison; right hand side needs cast
                IProjectileTarget closestNewTarget = StageController.Room.GetClosestEnemy(target.Position, (enemy) => enemy != target);
#pragma warning restore CS0253

                if (closestNewTarget != null)
                {
                    transform.position = target.Position.SetY(transform.position.y);
                    transform.forward = transform.position.DirectionToXZ(closestNewTarget.Position);
                    RicochetCount++;
                    Damage *= RicochetDamageMultiplier;
                }
                else
                {
                    if (!IsPiercingEnabled)
                    {
                        TrySplitArrow(target.Position.SetY(transform.position.y), target);
                        Hide();
                    }
                }
            }
            else
            {
                if (!IsPiercingEnabled)
                {
                    TrySplitArrow(target.Position.SetY(transform.position.y), target);
                    Hide();
                }
            }
        }

        protected virtual void TryBounce(Collider obstacle)
        {
            if (lastBouncedCollider == obstacle && lastBounceFixedTime == Time.fixedTime) return;

            var incoming = transform.forward.SetY(0).normalized;
            var normal = Vector3.zero;
            float separation = 0f;
            bool hasSurface = MaxBouncesCount > 0 && TryGetBounceSurface(obstacle, incoming, out normal, out separation);
            if (hasSurface && Vector3.Dot(incoming, normal) >= 0f) return;

            GameController.AudioManager.PlayAudio(projectileHitObstacleSound);

            if (!hasSurface || BouncesCount >= MaxBouncesCount)
            {
                TrySplitArrow(transform.position - transform.forward * 0.1f, null);
                Hide();
                return;
            }

            var impactPosition = transform.position;
            transform.forward = Vector3.Reflect(incoming, normal);
            transform.position += normal * Mathf.Max(0f, separation);
            lastBouncedCollider = obstacle;
            lastBounceFixedTime = Time.fixedTime;
            BouncesCount++;
            Damage *= BounceDamageMultiplier;

            if (ShowExtraProjectileEffects && onDeathParticlePrefab != null)
            {
                StageController.ParticlesManager.PlayParticle(onDeathParticlePrefab, impactPosition);
            }
        }

        private bool TryGetBounceSurface(Collider obstacle, Vector3 incoming, out Vector3 normal, out float separation)
        {
            var position = transform.position;
            var sweep = (previousPhysicsPosition - bounceSweepOrigin).SetY(0);
            float traveled = sweep.magnitude;
            var direction = traveled > 0f ? sweep / traveled : incoming;
            float reach = projectileCollider != null ? projectileCollider.bounds.extents.magnitude : 0f;

            // The collider can touch the wall before the projectile's center reaches its surface.
            var ray = new Ray(bounceSweepOrigin.SetY(position.y), direction);
            if (obstacle.Raycast(ray, out var hit, traveled + reach + BounceSurfaceClearance))
            {
                normal = hit.normal.SetY(0).normalized;
                separation = Vector3.Dot(hit.point - position, normal) + reach + BounceSurfaceClearance;
                if (normal != Vector3.zero) return true;
            }

            if (projectileCollider != null && Physics.ComputePenetration(projectileCollider, position, transform.rotation,
                obstacle, obstacle.transform.position, obstacle.transform.rotation, out var directionOut, out float depth))
            {
                normal = directionOut.SetY(0).normalized;
                separation = depth + reach + BounceSurfaceClearance;
                return normal != Vector3.zero;
            }

            normal = Vector3.zero;
            separation = 0f;
            return false;
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            if (!IsLaunched) return;

            if (StageController.Room == null || StageController.Room.AliveEnemiesCount == 0)
            {
                Hide();
                return;
            }

            var target = other.GetComponent<IProjectileTarget>();
            if (target != null)
            {
                if (target == TargetToIgnore) return;

                float directDamage = GetDamage();
                var element = weaponSealElement;
                var sealEffect = weaponSealEffect;
                var enemy = target as EnemyBehavior;
                if (IsBasicWeaponAttack && enemy != null && !enemy.CanReceiveWeaponHit())
                {
                    StageController.GameScreen.WorldSpaceTextManager.SpawnText(enemy.Position, "Miss", WorldSpaceTextType.Dodge);
                    Hide();
                    return;
                }

                var incomingFirePlayer = EnemyElement == WuxingElement.Fire ? target as PlayerBehavior : null;
                bool hasAuthoredBurn = incomingFirePlayer != null &&
                    appliedStatusEffects.Exists(effect => effect.Type == StatusEffectType.Ignite);
                if (!TryDamageTarget(target, directDamage, GetDamageType(), IsCriticalHit, applyElementStatus: !hasAuthoredBurn))
                {
                    Hide();
                    return;
                }

                var hitDirection = transform.forward;
                if (enemy != null && element == WuxingElement.Metal)
                {
                    hitDirection *= MetalKnockbackMultiplier;
                }
                target.ShowHitEffect(hitDirection, true);

                if (target.IsAlive)
                {
                    bool useSealEffect = enemy != null && sealEffect != null;
                    for (int i = 0; i < appliedStatusEffects.Count; i++)
                    {
                        var effect = appliedStatusEffects[i];
                        if (hasAuthoredBurn && effect.Type == StatusEffectType.Ignite &&
                            !incomingFirePlayer.CanReceiveElementStatus(WuxingElement.Fire, 1f))
                            continue;
                        effect.ApplyToTarget(target, directDamage);
                        if (useSealEffect && effect.Type == sealEffect.Type)
                        {
                            useSealEffect = false;
                        }
                    }

                    if (useSealEffect)
                    {
                        sealEffect.ApplyToTarget(target, directDamage);
                    }
                }

                if (!blockTargetsHitSound)
                {
                    GameController.AudioManager.PlayAudio(projectileHitTargetSound);
                }

                if (IsLaunched) TryRicochet(target);
            }
            else
            {
                if (other.CompareTag("Wall") || (!IgnoresObstacles && other.CompareTag("Obstacle")))
                {
                    TryBounce(other);
                }
                else if (!IgnoresObstacles && !(other.CompareTag("Ground") && ignoreGround))
                {
                    GameController.AudioManager.PlayAudio(projectileHitObstacleSound);
                    Hide();
                }
            }
        }

        protected virtual void TrySplitArrow(Vector3 position, IProjectileTarget target)
        {
            for (int i = 0; i < SplitCount; i++)
            {
                var angle = 360f / SplitCount * i;

                var direction = Quaternion.Euler(0, angle, 0) * transform.forward;

                CreateSplitShotProjectile(position, direction, target);
            }
        }

        protected virtual void FixedUpdate()
        {
            if (!IsLaunched || MaxBouncesCount <= 0) return;

            bounceSweepOrigin = previousPhysicsPosition;
            previousPhysicsPosition = transform.position;
        }

        protected virtual void Update()
        {
            if (!IsLaunched) return;

            if (Target != null && Target.gameObject.activeSelf && Magnetism > 0)
            {
                var distanceToTarget = Vector3.Distance(transform.position, Target.position);
                var distanceFactor = Mathf.InverseLerp(magnetismWeakestDistance, magnetismStrongestDistance, distanceToTarget);

                var directionToTarget = (Target.position - transform.position).normalized;
                if (!useYAxisInCalculations) directionToTarget = directionToTarget.NormalizeXZ();

                var forward = Vector3.RotateTowards(transform.forward, directionToTarget, Magnetism * Time.deltaTime * distanceFactor, 0.0f);
                transform.forward = forward;
            }

            transform.position += transform.forward * Time.deltaTime * Speed;

            if (CheckLifetime()) Hide();
        }

        protected override float GetDamageDistanceMultiplier()
        {
            if (DamageWithDistanceMultiplier == null) return 1;

            var duration = Time.time - launchTime;
            var distance = duration * Speed;

            return DamageWithDistanceMultiplier.Evaluate(distance);
        }

        protected override DamageType GetDamageType() =>
            appliedStatusEffects.Count == 0 ? WeaponDamageType : base.GetDamageType();

        protected virtual void CreateSplitShotProjectile(Vector3 position, Vector3 direction, IProjectileTarget targetToIgnore)
        {
            if (splitProjectilePrefab == null) return;

            var projectile = StageController.ProjectilesManager.GetProjectile<SimpleProjectile>(splitProjectilePrefab);
            projectile.transform.position = position;

            projectile.transform.forward = direction;

            projectile.IsPiercingEnabled = IsPiercingEnabled;

            projectile.IgnoresObstacles = IgnoresObstacles;
            projectile.TargetToIgnore = targetToIgnore;
            projectile.WeaponDamageType = WeaponDamageType;

            projectile.LaunchFromEnemy(GetDamage() * SplitDamageMultiplier, EnemyAccuracy, EnemyElement);
        }

        protected virtual bool CheckLifetime()
        {
            return launchTime + Lifetime <= Time.time;
        }

        public override void Clear()
        {
            base.Clear();

            gameObject.SetActive(false);
            ResetOverrides();
        }
    }
}
