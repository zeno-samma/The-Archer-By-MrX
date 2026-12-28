using MrX.Audio;
using MrX.Easing;
using MrX.Extensions;
using System.Collections;
using UnityEngine;

namespace MrX.Enemy
{
    public class PlantEnemyBehavior : EnemyBehavior
    {
        [SerializeField] protected Float projectileDamageMultiplier = (0.9f, 1.1f);
        [SerializeField] protected GameObject projectilePrefab;
        [SerializeField] protected Transform projectileSpawnPosition;

        [Space]
        [SerializeField] protected Int attacksSequenceCount = (2, 3);
        [SerializeField] protected Float idleBeforeAttack = (1.5f, 2f);
        [SerializeField] protected Float idleAfterAttack = (1, 1.5f);
        [SerializeField] protected Float ungergroundIdleDuration = (0.5f, 1f);

        [Space]
        [SerializeField] protected GameObject digInParticlePrefab;
        [SerializeField] protected GameObject digOutParticlePrefab;
        [SerializeField] protected ParticleSystem spawnParticle;
        [SerializeField] protected ParticleSystem fireParticle;

        [Header("Sounds")]
        [SerializeField] protected AudioData digInSound;
        [SerializeField] protected AudioData digOutSound;
        [SerializeField] protected AudioData shootingSound;

        protected float ProjectileDamage => Damage * projectileDamageMultiplier;

        protected WaitUntilTrue waitForHidingToStop = new WaitUntilTrue();

        private const float NightmarePlantSpread = 24f;
        private const float NightmarePlantSpreadMinDistance = 2.75f;

        private Vector3 nightmareShotDirection;
        private bool nightmareShotLocked;

        protected override void Start()
        {
            base.Start();

            StageController.ProjectilesManager.RegisterProjectile(projectilePrefab);

            if(digInParticlePrefab != null)
            {
                StageController.ParticlesManager.RegisterParticle(digInParticlePrefab);
            }

            if(digOutParticlePrefab != null)
            {
                StageController.ParticlesManager.RegisterParticle(digOutParticlePrefab);
            }
        }

        private bool practiceSeedSent;
        private bool IsDodgeLesson => StageController.IsTutorial && StageController.Room && StageController.Room.CurrentWaveIndex == 1;

        public override void TakeDamage(float damage, DamageType damageType, bool isCrit = false, bool disableSound = false)
        {
            if (IsDodgeLesson && !practiceSeedSent) return;
            base.TakeDamage(damage, damageType, isCrit, disableSound);
        }
        protected override IEnumerator BehaviorCoroutine()
        {
            GraphicsEffectsSettings.PlayEffect(spawnParticle);

            waitForSpawnToEnd.Reset();
            yield return waitForSpawnToEnd;

            while (IsAlive)
            {
                yield return LocateTarget(0.3f);

                LookAtPlayer = true;
                yield return new WaitForSeconds(idleBeforeAttack);

                int attacksCount = attacksSequenceCount; // Random.Range(attacksSequenceCount.Min, attacksSequenceCount.Max + 1);
                for (int i = 0; i < attacksCount; i++)
                {
                    yield return AttackCoroutine();
                }

                yield return new WaitForSeconds(idleAfterAttack);

                yield return DigInCoroutine();

                yield return DigOutCoroutine();
            }
            yield return null;
        }

        protected virtual IEnumerator DigOutCoroutine()
        {
            yield return new WaitForSeconds(ungergroundIdleDuration);

            var position = GetRandomPositionInRadius(10, 1, true);

            transform.position = position;

            animator.SetTrigger(SHOW_TRIGGER);

            healthbar.Show();

            enemyCollider.enabled = true;

            if(digOutParticlePrefab != null)
            {
                StageController.ParticlesManager.PlayParticle(digOutParticlePrefab, transform.position);
            }

            GameController.AudioManager.PlayAudio(digOutSound);
        }

        protected virtual IEnumerator DigInCoroutine()
        {
            LookAtPlayer = false;

            animator.SetTrigger(HIDE_TRIGGER);

            if (digInParticlePrefab != null)
            {
                StageController.ParticlesManager.PlayParticle(digInParticlePrefab, transform.position);
            }

            GameController.AudioManager.PlayAudio(digInSound);

            waitForHidingToStop.Reset();
            yield return waitForHidingToStop;

            enemyCollider.enabled = false;
            healthbar.Hide();
        }

        protected virtual IEnumerator AttackCoroutine()
        {
            if (StageController.IsNightmareAssault)
            {
                if (!IsAlive || Target == null || !Target.IsAlive || StageController.IsResultFinalized) yield break;

                Vector3 direction = (Target.Position - projectileSpawnPosition.position).SetY(0);
                nightmareShotDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
                LookAtPlayer = false;
                transform.forward = nightmareShotDirection;
                yield return new WaitForSeconds(0.28f);
                if (!IsAlive || Target == null || !Target.IsAlive || StageController.IsResultFinalized) yield break;
                nightmareShotLocked = true;
            }

            animator.SetTrigger(ATTACK_TRIGGER);
            waitForAttackToEnd.Reset();

            yield return waitForAttackToEnd;
            nightmareShotLocked = false;
        }

        public override void OnAttackEventFired()
        {
            if (!StageController.IsNightmareAssault)
            {
                var projectile = StageController.ProjectilesManager.GetProjectile(projectilePrefab);
                projectile.transform.position = projectileSpawnPosition.position;
                projectile.transform.localScale = Vector3.zero;
                projectile.transform.DoLocalScale(Vector3.one, 0.05f);
                projectile.Target = Target.transform;
                projectile.transform.rotation = Quaternion.LookRotation((Target.transform.position - projectileSpawnPosition.position).SetY(0).normalized);
                if (IsDodgeLesson && !practiceSeedSent)
                {
                    practiceSeedSent = true;
                    projectile.Target = null;
                    projectile.LaunchFromEnemy(0f, 0);
                    if (projectile is MrX.Projectile.SimpleProjectile seed) seed.Speed = 4f;
                    PlayShootingEffects();
                    return;
                }
                projectile.LaunchFromEnemy(ScaleDamageAgainstPlayer(ProjectileDamage), Accuracy, Element);
                PlayShootingEffects();
                return;
            }

            if (!IsAlive || Target == null || !Target.IsAlive || StageController.IsResultFinalized) return;

            Vector3 offset = (Target.transform.position - projectileSpawnPosition.position).SetY(0);
            Vector3 direction = offset.sqrMagnitude > 0.001f ? offset.normalized : transform.forward;
            float damage = ProjectileDamage;
            if (nightmareShotLocked)
            {
                LaunchProjectile(nightmareShotDirection, damage, null);
                // The two outer seeds punish early dodges. At close range they would overlap the center hit.
                if (offset.sqrMagnitude >= NightmarePlantSpreadMinDistance * NightmarePlantSpreadMinDistance)
                {
                    LaunchProjectile(Quaternion.AngleAxis(-NightmarePlantSpread, Vector3.up) * nightmareShotDirection, damage * 0.65f, null);
                    LaunchProjectile(Quaternion.AngleAxis(NightmarePlantSpread, Vector3.up) * nightmareShotDirection, damage * 0.65f, null);
                }
            }
            else
            {
                LaunchProjectile(direction, damage, Target.transform);
            }

            PlayShootingEffects();
        }

        private void PlayShootingEffects()
        {
            GraphicsEffectsSettings.PlayEffect(fireParticle);

            GameController.AudioManager.PlayAudio(shootingSound);
        }

        private void LaunchProjectile(Vector3 direction, float damage, Transform target)
        {
            var projectile = StageController.ProjectilesManager.GetProjectile(projectilePrefab);
            projectile.transform.position = projectileSpawnPosition.position;
            projectile.transform.localScale = Vector3.zero;
            projectile.transform.DoLocalScale(Vector3.one, 0.05f);
            projectile.Target = target;
            projectile.transform.rotation = Quaternion.LookRotation(direction);
            projectile.LaunchFromEnemy(ScaleDamageAgainstPlayer(damage), Accuracy, Element);
        }

        protected override void OnDisable()
        {
            practiceSeedSent = false;
            nightmareShotLocked = false;
            base.OnDisable();
        }

        public override void OnAttackEndedEventFired()
        {
            base.OnAttackEndedEventFired();
            waitForAttackToEnd.Complete();
        }

        public override void OnHideEndedEventFired()
        {
            waitForHidingToStop.Complete();
        }

        public override void OnSpawnEndedEventFired()
        {
            base.OnSpawnEndedEventFired();

            waitForSpawnToEnd.Complete();
        }
    }
}
