using MrX.Audio;
using MrX.Easing;
using System.Collections;
using UnityEngine;

namespace MrX.Enemy
{
    public class PumpkinEnemyBehavior : EnemyBehavior
    {
        [Header("Idle and Walk Settings")]
        [SerializeField] protected Float idleDuration = (1, 1.5f);
        [SerializeField] protected Float delayBetweenWalkAndAttack = (0.2f, 0.5f);
        [SerializeField] protected Float maxWalkDistance = (4, 5);
        [SerializeField] protected Int walkSequenceCount = (1, 2);
        [SerializeField] protected Float delayBetweenWalks = (0.8f, 1.5f);

        [Header("Attack Settings")]
        [SerializeField] protected Float projectileDamageMultiplier = (0.9f, 1.1f);
        [SerializeField] protected Int projectilesCount = (4, 6);
        [SerializeField] protected Int attacksCount = (1, 3);
        [SerializeField] protected GameObject projectilePrefab;
        [SerializeField] protected Transform projectileSpawnPosition;
        [SerializeField] protected AudioData shootingSound;

        protected int projectilesCounter;
        protected int maxProjectilesCount;

        private const float NightmareSweepHalfAngle = 32f;
        private Vector3 nightmareSweepDirection;
        private bool nightmareSweepLocked;
        private bool nightmareReverseSweep;

        protected float ProjectileDamage => Damage * projectileDamageMultiplier;

        protected override void Start()
        {
            base.Start();

            StageController.ProjectilesManager.RegisterProjectile(projectilePrefab);
        }

        protected override IEnumerator BehaviorCoroutine()
        {
            while (IsAlive)
            {
                yield return LocateTarget(0.3f);

                yield return IdleCorountie(idleDuration, false);

                yield return MovementCoroutine();

                yield return IdleCorountie(delayBetweenWalkAndAttack, true);

                yield return AttackCoroutine();
            }
        }

        protected virtual IEnumerator MovementCoroutine()
        {
            LookAtPlayer = false;
            var count = walkSequenceCount;
            for (int i = 0; i < count; i++)
            {
                if (TryMoveStraightInRadius(maxWalkDistance, 1, 20))
                {
                    yield return navigationHandler.WaitUntilReachedDestination();
                }
                else
                {
                    yield return IdleCorountie(idleDuration, false);
                }

                LookAtPlayer = true;
                yield return new WaitForSeconds(delayBetweenWalks);
                LookAtPlayer = false;
            }

        }

        protected virtual IEnumerator IdleCorountie(float duration, bool lookAtPlayer)
        {
            LookAtPlayer = false;

            if (lookAtPlayer)
            {
                yield return new WaitForSeconds(duration * 0.8f);

                LookAtPlayer = true;
                yield return new WaitForSeconds(duration * 0.2f);
            }
            else
            {
                yield return new WaitForSeconds(duration);
            }
        }

        protected virtual IEnumerator AttackCoroutine()
        {
            var count = attacksCount; // Random.Range is not used here to avoid unnecessary complexity in the code, as Int already handles randomization

            bool nightmare = StageController.IsNightmareAssault;
            LookAtPlayer = true;
            for (int i = 0; i < count; i++)
            {
                if (nightmare)
                {
                    if (!IsAlive || Target == null || !Target.IsAlive || StageController.IsResultFinalized) yield break;

                    Vector3 direction = Vector3.ProjectOnPlane(Target.Position - projectileSpawnPosition.position, Vector3.up);
                    nightmareSweepDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
                    nightmareReverseSweep = (i % 2) != 0;
                    LookAtPlayer = false;
                    transform.forward = nightmareSweepDirection;
                    yield return new WaitForSeconds(0.35f);
                    if (!IsAlive || Target == null || !Target.IsAlive || StageController.IsResultFinalized) yield break;
                    nightmareSweepLocked = true;
                }

                animator.SetTrigger(ATTACK_TRIGGER);

                waitForAttackToEnd.Reset();

                projectilesCounter = 0;
                maxProjectilesCount = projectilesCount; // Random.Range is not used here to avoid unnecessary complexity in the code, as Int already handles randomization

                yield return waitForAttackToEnd;

                nightmareSweepLocked = false;
                animator.SetTrigger(ATTACK_ENDED_TRIGGER);
            }
        }

        public override void OnAttackEventFired()
        {
            if (!IsAlive || Target == null || !Target.IsAlive || StageController.IsResultFinalized) return;

            LookAtPlayer = false;

            var projectile = StageController.ProjectilesManager.GetProjectile(projectilePrefab);

            projectile.transform.position = projectileSpawnPosition.position;
            projectile.transform.localScale = Vector3.zero;
            projectile.transform.DoLocalScale(Vector3.one, 0.05f);
            projectile.Target = nightmareSweepLocked ? null : Target.transform;

            Vector3 direction = projectileSpawnPosition.forward;
            if (nightmareSweepLocked)
            {
                float progress = maxProjectilesCount > 1 ? (float)projectilesCounter / (maxProjectilesCount - 1) : 0.5f;
                if (nightmareReverseSweep) progress = 1f - progress;

                float angle = Mathf.Lerp(-NightmareSweepHalfAngle, NightmareSweepHalfAngle, progress);
                direction = Quaternion.AngleAxis(angle, Vector3.up) * nightmareSweepDirection;
            }

            projectile.transform.forward = direction;

            projectile.LaunchFromEnemy(ScaleDamageAgainstPlayer(ProjectileDamage), Accuracy, Element);

            GameController.AudioManager.PlayAudio(shootingSound);
        }

        protected override void OnDisable()
        {
            nightmareSweepLocked = false;
            base.OnDisable();
        }

        public override void OnAttackEndedEventFired()
        {
            projectilesCounter++;
            if(projectilesCounter >= maxProjectilesCount)
            {
                waitForAttackToEnd.Complete();
            }
        }
    }
}
