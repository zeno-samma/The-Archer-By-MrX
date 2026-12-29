using MrX.Audio;
using MrX.Enemy;
using MrX.Extensions;
using MrX.Projectile;
using MrX.StatusEffects;
using System.Collections;
using UnityEngine;

namespace MrX.Weapon
{
    public class WeaponBehavior : AbstractWeaponBehavior
    {
        protected static readonly int CAN_ATTACK_BOOL = Animator.StringToHash("Can Attack");
        protected static readonly int ATTACK_SPEED_MULTIPLIER_FLOAT = Animator.StringToHash("Attack Speed Multiplier");

        [SerializeField] protected Transform projectileSpawn;
        [SerializeField] protected GameObject projectilePrefab;
        [SerializeField] protected AudioData shootingSound;
        [Space]
        [SerializeField] protected float frontArrowSpacing = 0.3f;

        [Space]
        [Tooltip("Plays shooting animation when attached to the hero. Make sure that the shootinh animation is synchronized with the shooting animation of the hero")]
        [SerializeField] protected bool animateInHands = true;
        [Tooltip("Plays shooting animation when detached from the hero (Flying Weapon ability)")]
        [SerializeField] protected bool animateDetached = true;

        [Space]
        [SerializeField] protected Vector3 detachedPosition;
        [SerializeField] protected Vector3 detachedRotation;
        [SerializeField] protected Vector3 detachedScale;

        public override Vector3 DetachedPosition => detachedPosition;
        public override Vector3 DetachedRotation => detachedRotation;
        public override Vector3 DetachedScale => detachedScale;

        [SerializeField] protected Animator animator;
        [SerializeField] protected ParticleSystem shootParticle;

        protected float animationLength;
        protected Coroutine detachedShootingCoroutine;
        private StatusEffect sealEffect;
        
        public override void Init(WeaponData weaponData)
        {
            base.Init(weaponData);

            if (StageController.IsLoaded)
            {
                StageController.Player.Stats.AttackSpeedStat.onStatChanged += OnAttackSpeedChanged;
                StageController.Player.onStartedMoving += OnPlayerStartedMoving;
                StageController.Player.onStoppedMoving += OnPlayerStoppedMoving;
                StageController.Player.onClosestEnemyChanged += OnClosestEnemyChanged;
            }
        }

        protected virtual void Start()
        {
            if (StageController.IsLoaded)
            {
                StageController.ProjectilesManager.RegisterProjectile(projectilePrefab);
                if (projectilePrefab.TryGetComponent<SimpleProjectile>(out var projectile)) projectile.RegisterHitEffect();
            }
        }

        protected virtual void OnPlayerStartedMoving()
        {
            if (!IsDetached && animator != null)
            {
                animator.SetBool(CAN_ATTACK_BOOL, false);
            }
        }

        protected virtual void OnPlayerStoppedMoving()
        {
            if (animator == null || StageController.Player.ClosestEnemy == null) return;

            if (IsDetached)
            {
                animator.SetBool(CAN_ATTACK_BOOL, animateDetached);
            } else
            {
                animator.SetBool(CAN_ATTACK_BOOL, animateInHands);
            }
        }

        protected virtual void OnClosestEnemyChanged(EnemyBehavior closestEnemy)
        {
            if (animator == null) return;

            if (StageController.Player.MovedThisFrame && !IsDetached)
            {
                animator.SetBool(CAN_ATTACK_BOOL, false);
            }
            else
            {
                if (closestEnemy == null)
                {
                    animator.SetBool(CAN_ATTACK_BOOL, false);
                } else
                {
                    if (IsDetached)
                    {
                        animator.SetBool(CAN_ATTACK_BOOL, animateDetached);
                    }
                    else
                    {
                        animator.SetBool(CAN_ATTACK_BOOL, animateInHands);
                    }
                }
            }
        }

        public override void OnAttachedToHero()
        {
            IsDetached = false;

            if (!animateDetached)
            {
                if (detachedShootingCoroutine != null) StopCoroutine(detachedShootingCoroutine);
            }
        }

        public override void OnDetachedFromHero()
        {
            IsDetached = true;

            if (!animateDetached)
            {
                detachedShootingCoroutine = StartCoroutine(DetachedShootingCoroutine());
            }
        }

        protected virtual IEnumerator DetachedShootingCoroutine()
        {
            while (true)
            {
                var target = StageController.Player.ClosestEnemy;
                if(target != null)
                {
                    var targetTransform = target.transform;
                    var direction = transform.DirectionToXZ(targetTransform.position);
                    Shoot(target.transform, direction);
                }
                
                yield return new WaitForSeconds(1f / StageController.Player.Stats.AttackSpeedStat);
            }
        }

        public override void SetAnimationLength(float animationLength)
        {
            this.animationLength = animationLength;
        }

        protected virtual void OnAttackSpeedChanged(MultiplicativeStat attackSpeedStat)
        {
            if(animator != null) animator.SetFloat(ATTACK_SPEED_MULTIPLIER_FLOAT, attackSpeedStat / animationLength);
        }

        public override void OnShootEventFired()
        {
            if (IsDetached)
            {
                var target = StageController.Player.ClosestEnemy;
                var targetTransform = target == null ? null : target.transform;
                var direction = targetTransform == null ? transform.forward : transform.DirectionToXZ(targetTransform.position);
                Shoot(target?.transform, direction);
            }
        }

        public override void Shoot(Transform target, Vector3 direction)
        {
            var stats = StageController.Player.Stats;
            float attackDamage = StageController.PcCombat != null ? stats.AttackDamageStat.Value : stats.RollWeaponAttack();
            attackDamage *= StageController.Player.TakeDashShotMultiplier();
            Shoot(target, projectileSpawn.position, direction.NormalizeXZ(), stats.FrontArrowsCountStat, frontArrowSpacing, RowDamage(stats.FrontArrowDamageStat));

            if (stats.RearArrowsCountStat > 0)
            {
                Shoot(target, projectileSpawn.position, -direction.NormalizeXZ(), stats.RearArrowsCountStat, frontArrowSpacing, RowDamage(stats.RearArrowDamageStat));
            }

            if (stats.DiagonalArrowsCountStat > 0)
            {
                float diagonalDamage = RowDamage(stats.DiagonalArrowDamageStat);
                Shoot(target, projectileSpawn.position, Quaternion.Euler(0, -45, 0) * direction.NormalizeXZ(), stats.DiagonalArrowsCountStat, frontArrowSpacing, diagonalDamage);
                Shoot(target, projectileSpawn.position, Quaternion.Euler(0, 45, 0) * direction.NormalizeXZ(), stats.DiagonalArrowsCountStat, frontArrowSpacing, diagonalDamage);
            }

            if(shootingSound != null) GameController.AudioManager.PlayAudio(shootingSound);

            float RowDamage(MultiplicativeStat row) => row.GetValueWithBase(row.InitialValue, stats.AttackDamageStat, attackDamage);
        }

        protected virtual void Shoot(Transform target, Vector3 spawnPosition, Vector3 direction, int arrowsCount, float spacing, float damage)
        {
            var player = StageController.Player;
            var sealElement = WuxingEncounter.CombatElement;
            var hitEffect = GetSealEffect(sealElement);

            var left = Quaternion.Euler(0, -90, 0) * direction.NormalizeXZ();
            var step = -left * spacing;

            if (arrowsCount > 1)
            {
                spawnPosition += left * spacing * (arrowsCount - 1) / 2f;
            }

            for (int i = 0; i < arrowsCount; i++)
            {
                var position = spawnPosition + step * i;

                var projectile = StageController.ProjectilesManager.GetProjectile<SimpleProjectile>(projectilePrefab);
                projectile.transform.position = position;

                float spreadAngle = player.Stats.ArrowSpreadStat.Value * player.Stats.AccuracySpreadFactor;

                var forward = Quaternion.Euler(0, Random.Range(-1f, 1f) * spreadAngle, 0) * direction;
                if (forward == Vector3.zero) forward = Vector3.forward;

                projectile.transform.forward = forward;

                projectile.SetBounceData(player.Stats.ArrowBounceCountStat, player.Stats.ArrowBounceDamageStat);
                projectile.SetRicochetData(player.Stats.ArrowRicochetCountStat, player.Stats.ArrowRicochetDamageStat);
                projectile.IsPiercingEnabled = player.IsPiercingArrowEnabled;

                projectile.DamageWithDistanceMultiplier = player.DistanceDamageMultiplierCurve;
                projectile.IgnoresObstacles = player.ProjectilesIgnoreObstacles;
                // A small correction toward the target gives Accuracy an effect even with zero spread.
                projectile.Magnetism = player.Stats.MagnetismStat.Value + Mathf.Clamp(player.Stats.Accuracy * .01f, 0f, .3f);

                projectile.transform.localScale = Vector3.one * player.Stats.ArrowSizeStat;

                projectile.SplitCount = player.Stats.SplitArrowCountStat;
                projectile.SplitDamageMultiplier = player.Stats.SpliArrowDamageMultiplierStat;

                if (appliedEffects.Count > 0)
                {
                    projectile.ApplyStatusEffects(appliedEffects);

                    var biggestMultiplier = 0f;
                    for (int j = 0; j < appliedEffects.Count; j++)
                    {
                        var multiplier = player.Stats.GetArrowSpeedMultiplier(appliedEffects[j].Type);
                        if (multiplier > biggestMultiplier)
                        {
                            biggestMultiplier = multiplier;
                        }
                    }

                    projectile.Speed *= biggestMultiplier;
                }

                if (player.Stats.ArrowRangeStat.IsModified() && projectile.Speed > 0f)
                {
                    projectile.Lifetime = player.Stats.ArrowRangeStat / projectile.Speed;
                }

                float projectileDamage = damage;
                projectile.IsCriticalHit = Random.value * 100 < player.Stats.CriticalChance;
                if (projectile.IsCriticalHit)
                {
                    projectileDamage *= player.Stats.CritDamageMultiplierStat;
                }

                projectile.SetWeaponSeal(sealElement, hitEffect);
                projectile.IsBasicWeaponAttack = true;
                projectile.WeaponDamageType = player.Stats.UsesMagicAttack ? DamageType.Magic : DamageType.Physical;
                projectile.Launch(projectileDamage);

                projectile.Target = target;

                GraphicsEffectsSettings.PlayEffect(shootParticle);
            }
        }

        private StatusEffect GetSealEffect(WuxingElement element)
        {
            switch (element)
            {
                case WuxingElement.Wood:
                    if (sealEffect is PoisonStatusEffect poisonEffect) return poisonEffect;
                    var poison = gameObject.AddComponent<PoisonStatusEffect>();
                    poison.TargetDamageReductionMultiplier = 1f;
                    return SetSealEffect(poison, 1.6f, 0.5f, 0.08f);
                case WuxingElement.Water:
                    if (sealEffect is FreezeStatusEffect freezeEffect) return freezeEffect;
                    var freeze = gameObject.AddComponent<FreezeStatusEffect>();
                    freeze.TargetSpeedMultiplier = 0.75f;
                    return SetSealEffect(freeze, 0.85f, 0f, 0f);
                case WuxingElement.Fire:
                    if (sealEffect is IgniteStatusEffect igniteEffect) return igniteEffect;
                    return SetSealEffect(gameObject.AddComponent<IgniteStatusEffect>(), 0.85f, 0.35f, 0.14f);
                case WuxingElement.Earth:
                    if (sealEffect is ShockStatusEffect shockEffect) return shockEffect;
                    return SetSealEffect(gameObject.AddComponent<ShockStatusEffect>(), 0.5f, 0.27f, 0.2f);
                default:
                    return null;
            }
        }

        private StatusEffect SetSealEffect(StatusEffect effect, float duration, float damageInterval, float damagePerTickMultiplier)
        {
            effect.Duration = duration;
            effect.DamageInterval = damageInterval;
            effect.EffectDamageMultiplier = damagePerTickMultiplier;
            sealEffect = effect;
            return effect;
        }

        protected virtual void OnDestroy()
        {
            if (StageController.IsLoaded)
            {
                StageController.Player.Stats.AttackSpeedStat.onStatChanged -= OnAttackSpeedChanged;
                StageController.Player.onStartedMoving -= OnPlayerStartedMoving;
                StageController.Player.onStoppedMoving -= OnPlayerStoppedMoving;
                StageController.Player.onClosestEnemyChanged -= OnClosestEnemyChanged;
            }
        }
    }
}
