using MrX.Audio;
using MrX.Easing;
using MrX.Extensions;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace MrX.Enemy
{
    public class WaspEnemyBehavior : EnemyBehavior
    {
        [SerializeField] protected Float idleDuration = 2.5f;
        [SerializeField] protected Float walkDuration = (3, 5);
        [SerializeField] protected Float walkSpeed = (2, 3);
        [SerializeField] protected Float attackSpeed = (7, 9);

        [Space]
        [SerializeField] protected Float maxAttackDistance = (4, 6);
        [SerializeField] protected Float attackDuration = 4f;

        [Space]
        [SerializeField] protected ParticleSystem chargeParticle;
        [SerializeField] protected ParticleSystem chargeIndicatorParticle;

        [Space]
        [SerializeField] protected WaspChargeLineBehavior chargeLine;

        [Space]
        [SerializeField] protected AudioData warningSound;
        [FormerlySerializedAs("chargintSound")]
        [SerializeField] protected AudioData chargingSound;

        protected AudioSource chargeSoundSource;

        protected bool isAttacking = false;
        protected bool isTargetClose = false;

        protected IEasingCoroutine walkCoroutine = null;

        protected WaitUntilTrue waitForChargeToEnd = new WaitUntilTrue();

        protected Transform chacheChargeLineParent;
        protected Vector3 cacheChargeLineLocalPosition;
        protected bool knockBackCache;

        private bool nightmareChargeActive;

        protected override void Awake()
        {
            base.Awake();

            chacheChargeLineParent = chargeLine.transform.parent;
            cacheChargeLineLocalPosition = chargeLine.transform.localPosition;
            knockBackCache = useKnockback;
        }

        protected override IEnumerator BehaviorCoroutine()
        {
            yield return null;
            isAttacking = false;

            while (IsAlive)
            {
                yield return IdleCoroutine();

                if (TryFindTarget() && Vector3.Distance(transform.position, Target.Position) <= maxAttackDistance)
                {
                    yield return AttackCoroutine();
                }
                else
                {
                    navigationHandler.Speed = walkSpeed;
                    if (!IsTargetCloseToAttack())
                    {
                        walkCoroutine = EasingManager.DoRepeatedly(walkDuration, 0.1f, WalkTowardsTarget).SetDelay(0.1f);

                        yield return walkCoroutine;

                        navigationHandler.Stop();

                        if (isTargetClose)
                        {
                            yield return AttackCoroutine();
                        }
                    }
                }
            }
        }

        protected virtual void WalkTowardsTarget()
        {
            if (IsTargetCloseToAttack())
            {
                walkCoroutine.StopIfExists();
                return;
            }

            MoveTowardsTarget();
        }

        protected virtual bool IsTargetCloseToAttack()
        {
            if (Target == null) TryFindTarget();
            if (Target == null)
            {
                isTargetClose = false;
                return false;
            }

            var distance = Vector3.Distance(transform.position, Target.Position);
            isTargetClose = distance <= maxAttackDistance;

            if (isTargetClose)
            {
                isTargetClose = StageController.NavigationManager.IsStraightPathAvailable(transform.position, Target.Position, out var obstaclePosition, out var hitNormal);
            }
            return isTargetClose;
        }

        protected virtual IEnumerator IdleCoroutine()
        {
            LookAtPlayer = true;

            yield return new WaitForSeconds(idleDuration);

            LookAtPlayer = false;
        }


        protected virtual IEnumerator AttackCoroutine()
        {
            if (StageController.IsNightmareAssault)
            {
                yield return NightmareChargeSequence();
                yield break;
            }

            chargeLine.transform.SetParent(null);
            chargeLine.transform.forward = chargeLine.transform.DirectionToXZ(Target.Position);

            var chargeDistance = attackDuration * attackSpeed;
            chargeLine.Show(chargeDistance, 0.2f);

            useKnockback = false;

            LookAtPlayer = false;

            if (chargeIndicatorParticle != null) chargeIndicatorParticle.Play();

            animator.SetTrigger(ATTACK_TRIGGER);

            GameController.AudioManager.PlayAudio(warningSound);

            waitForChargeToEnd.Reset();
            while (waitForChargeToEnd)
            {
                transform.forward = Vector3.Lerp(transform.forward, chargeLine.transform.forward, Time.deltaTime * 5f);
                yield return null;
            }

            chargeLine.Hide();
            chargeLine.transform.SetParent(chacheChargeLineParent);
            chargeLine.transform.localPosition = cacheChargeLineLocalPosition;

            yield return new WaitForSeconds(attackDuration);

            useKnockback = knockBackCache;
            isAttacking = false;

            animator.SetTrigger(ATTACK_ENDED_TRIGGER);
        }

        private IEnumerator NightmareChargeSequence()
        {
            nightmareChargeActive = true;
            LookAtPlayer = false;
            useKnockback = false;
            navigationHandler.Stop();

            for (int charge = 0; charge < 2 && CanNightmareCharge(); charge++)
            {
                Vector3 offset = (Target.Position - transform.position).SetY(0);
                float targetDistance = offset.magnitude;
                if (targetDistance < 0.25f) break;

                Vector3 direction = offset / targetDistance;
                float speed = attackSpeed;
                float duration = attackDuration;
                float distance = Mathf.Min(speed * duration, targetDistance + 1f);
                Vector3 endpoint = transform.position + direction * distance;
                if (!StageController.NavigationManager.IsStraightPathAvailable(transform.position, endpoint, out var edge, out _))
                {
                    distance = Mathf.Max(0f, Vector3.Dot(edge - transform.position, direction) - 0.35f);
                }
                if (distance < 0.8f) break;

                transform.forward = direction;
                chargeLine.transform.SetParent(null);
                chargeLine.transform.forward = direction;
                chargeLine.Show(distance, 0.2f);
                if (chargeIndicatorParticle != null) chargeIndicatorParticle.Play();
                GameController.AudioManager.PlayAudio(warningSound);

                waitForChargeToEnd.Reset();
                animator.SetTrigger(ATTACK_TRIGGER);
                float warningTime = 0.65f;
                while (CanNightmareCharge() && (waitForChargeToEnd.IsActive || warningTime > 0f))
                {
                    warningTime -= Time.deltaTime;
                    yield return null;
                }

                HideChargeLine();
                if (CanNightmareCharge())
                {
                    GraphicsEffectsSettings.PlayEffect(chargeParticle);
                    GameController.AudioManager.PlayAudio(chargingSound);
                    yield return MoveNightmareCharge(direction, distance, speed);
                    if (chargeParticle != null) chargeParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                animator.SetTrigger(ATTACK_ENDED_TRIGGER);
                if (charge == 0 && CanNightmareCharge())
                {
                    // Let the first lunge finish and retarget before drawing the second path.
                    yield return new WaitForSeconds(0.6f);
                }
            }

            FinishNightmareCharge();
        }

        private IEnumerator MoveNightmareCharge(Vector3 direction, float distance, float speed)
        {
            Vector3 start = transform.position;
            float travelled = 0f;
            while (CanNightmareCharge() && travelled < distance)
            {
                yield return null;
                if (!CanNightmareCharge()) yield break;

                travelled = Mathf.Min(distance, travelled + speed * Time.deltaTime);
                Vector3 next = start + direction * travelled;
                if (!StageController.NavigationManager.IsStraightPathAvailable(transform.position, next, out _, out _)) yield break;
                transform.position = next;
            }
        }

        private bool CanNightmareCharge() =>
            IsAlive && Target != null && Target.IsAlive && !StageController.IsResultFinalized;

        private void HideChargeLine()
        {
            chargeLine.Hide();
            chargeLine.transform.SetParent(chacheChargeLineParent);
            chargeLine.transform.localPosition = cacheChargeLineLocalPosition;
        }

        private void FinishNightmareCharge()
        {
            if (!nightmareChargeActive) return;

            nightmareChargeActive = false;
            useKnockback = knockBackCache;
            HideChargeLine();
            if (chargeParticle != null) chargeParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (chargeIndicatorParticle != null) chargeIndicatorParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        protected override void OnDisable()
        {
            FinishNightmareCharge();
            base.OnDisable();
        }

        public override void OnAttackEventFired()
        {
            base.OnAttackEventFired();

            if (StageController.IsNightmareAssault)
            {
                waitForChargeToEnd.Complete();
                return;
            }

            if (isAttacking || !IsAlive) return;

            isAttacking = true;

            LookAtPlayer = false;

            waitForChargeToEnd.Complete();

            StartCoroutine(MovementCoroutine());
        }

        protected virtual IEnumerator MovementCoroutine()
        {
            GraphicsEffectsSettings.PlayEffect(chargeParticle);

            chargeSoundSource = GameController.AudioManager.PlayAudio(chargingSound);

            navigationHandler.Speed = attackSpeed;

            while (isAttacking)
            {
                yield return null;

                transform.position += transform.forward * Time.deltaTime * navigationHandler.Speed;
            }

            if (chargeParticle != null) chargeParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        protected override void Defeat()
        {
            base.Defeat();
            FinishNightmareCharge();

            StopAllCoroutines();

            walkCoroutine.StopIfExists();

            if (chargeLine.transform.parent == null)
            {
                chargeLine.transform.SetParent(chacheChargeLineParent);
                chargeLine.transform.localPosition = cacheChargeLineLocalPosition;
            }
            isAttacking = false;
            chargeLine.gameObject.SetActive(false);
        }

    }
}