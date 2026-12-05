using System.Collections;
using MrX.Audio;
using MrX.StatusEffects;
using UnityEngine;
using UnityEngine.AI;

namespace MrX.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class SpriteDuelistEnemyBehavior : EnemyBehavior
    {
        private const float MaxHeightDifference = 1.4f;
        private const float MaxSwingDriftSquared = 0.16f;
        private const float PatrolStoppingDistance = 0.2f;

        [Header("Sword Attack")]
        [SerializeField] private DirectionalSpriteAnimator spriteAnimator;
        [SerializeField] private SkeletonAttackWarning warning;
        [SerializeField] private AudioData attackSound;
        [SerializeField, Min(0.1f)] private float attackRange = 2.8f;
        [SerializeField, Range(1f, 179f)] private float attackHalfAngle = 55f;
        [SerializeField, Min(0.05f)] private float windupDuration = 0.49f;
        [SerializeField, Min(0.05f)] private float recoveryDuration = 0.56f;
        [SerializeField, Min(0f)] private float damageMultiplier = 1.15f;

        [Header("Alternate Sword Attack")]
        [SerializeField, Min(0.1f)] private float alternateAttackRange = 2.65f;
        [SerializeField, Range(1f, 179f)] private float alternateAttackHalfAngle = 68f;
        [SerializeField, Min(0.05f)] private float alternateWindupDuration = 0.35f;
        [SerializeField, Min(0.05f)] private float alternateRecoveryDuration = 0.70f;
        [SerializeField, Min(0f)] private float alternateDamageMultiplier = 1.08f;

        [Header("Patrol and Detection")]
        [SerializeField, Min(0f)] private float idleBeforePatrol = 1.2f;
        [SerializeField, Min(0.1f)] private float patrolHalfDistance = 2.7f;
        [SerializeField, Min(0f)] private float patrolPause = 0.32f;
        [SerializeField, Min(0f)] private float patrolRunAfter = 5f;
        [SerializeField, Min(0.1f)] private float patrolSpeed = 1.45f;
        [SerializeField, Min(0.1f)] private float patrolRunSpeed = 2.75f;
        [SerializeField, Min(0.1f)] private float pursuitSpeed = 4.1f;
        [SerializeField, Min(0.1f)] private float detectionRange = 6f;
        [SerializeField, Min(0.1f)] private float targetMemoryDuration = 2f;

        [Header("Sprite Reactions")]
        [SerializeField, Min(0.05f)] private float hitDuration = 0.36f;
        [SerializeField, Min(0f)] private float hitReactionCooldown = 0.25f;
        [SerializeField, Min(0.05f)] private float defeatDuration = 1.28f;
        [SerializeField, Min(0f)] private float finalPoseHold = 0.12f;

        private readonly WaitForSeconds pursuitInterval = new WaitForSeconds(0.18f);
        private NavMeshAgent agent;
        private Coroutine defeatCoroutine;
        private PlayerBehavior alertTarget;
        private Vector3 patrolOrigin, patrolAxis, lastKnownTargetPosition;
        private int obstacleMask;
        private int patrolSide, nextAttackIndex;
        private bool swinging, swingInterrupted, hasPatrolDestination, running;
        private float actionSpeed = 1f, desiredSpeed;
        private float chaseStoppingDistance;
        private float spawnIdleEnd, patrolQuietSince, nextPatrolMoveTime, targetMemoryEnd, nextHitReactionTime;

        protected override bool NotifyDefeatAfterAnimation => true;

        private readonly struct Strike
        {
            public readonly int Index;
            public readonly float Range, HalfAngle, Windup, Recovery, DamageMultiplier;

            public Strike(int index, float range, float halfAngle, float windup, float recovery, float damageMultiplier)
            {
                Index = index;
                Range = range;
                HalfAngle = halfAngle;
                Windup = windup;
                Recovery = recovery;
                DamageMultiplier = damageMultiplier;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            agent = GetComponent<NavMeshAgent>();
            chaseStoppingDistance = agent.stoppingDistance;
            obstacleMask = LayerMask.GetMask("Obstacle");
        }

        public override void Spawn(Vector3 position, Quaternion rotation, bool useDrop = true)
        {
            warning.Hide();
            Target = alertTarget = null;
            swinging = swingInterrupted = hasPatrolDestination = running = false;
            patrolSide = -1;
            nextAttackIndex = 0;
            patrolOrigin = position;
            patrolAxis = Flat(rotation * Vector3.right).normalized;
            if (patrolAxis == Vector3.zero) patrolAxis = Vector3.right;
            spawnIdleEnd = patrolQuietSince = nextPatrolMoveTime = Time.time + idleBeforePatrol;
            targetMemoryEnd = nextHitReactionTime = float.NegativeInfinity;
            actionSpeed = 1f;
            desiredSpeed = patrolSpeed;
            spriteAnimator.ResetAnimation();
            base.Spawn(position, rotation, useDrop);
            navigationHandler.SetMovementSpeedMultiplier(1f);
            ApplyMovementSpeed();
            StopMoving();
            spriteAnimator.Face(transform.forward);
        }

        protected override IEnumerator BehaviorCoroutine()
        {
            // The room registers the spawned enemy after Spawn returns.
            yield return null;

            while (IsAlive)
            {
                if (spriteAnimator.CurrentState == DirectionalSpriteAnimator.ActionState.Hit)
                {
                    StopMoving();
                    yield return null;
                    continue;
                }

                if (alertTarget == null && Time.time < spawnIdleEnd)
                {
                    yield return pursuitInterval;
                    continue;
                }

                bool targetVisible = ObserveTarget();
                if (alertTarget == null || !alertTarget.IsAlive || Time.time >= targetMemoryEnd)
                {
                    if (alertTarget is not null) ResumePatrol();
                    Patrol();
                    yield return pursuitInterval;
                    continue;
                }

                var strike = nextAttackIndex == 0
                    ? new Strike(0, attackRange, attackHalfAngle, windupDuration, recoveryDuration, damageMultiplier)
                    : new Strike(1, alternateAttackRange, alternateAttackHalfAngle, alternateWindupDuration,
                        alternateRecoveryDuration, alternateDamageMultiplier);
                float triggerRange = strike.Range * 0.9f;
                if (!targetVisible || Flat(lastKnownTargetPosition - Position).sqrMagnitude > triggerRange * triggerRange)
                {
                    agent.stoppingDistance = chaseStoppingDistance;
                    SetMovementMode(pursuitSpeed, true);
                    if (targetVisible || Flat(lastKnownTargetPosition - Position).sqrMagnitude > 0.09f)
                    {
                        if (!TryMoveTo(lastKnownTargetPosition)) StopMoving();
                    }
                    else
                    {
                        StopMoving();
                    }
                    yield return pursuitInterval;
                    continue;
                }

                nextAttackIndex = 1 - nextAttackIndex;
                yield return SwingSword(alertTarget, strike);
            }
        }

        private bool ObserveTarget()
        {
            if (!TryFindTarget() || Target == null || !Target.IsAlive) return false;
            Vector3 targetPosition = Target.Position;
            Vector3 delta = targetPosition - Position;
            if (Flat(delta).sqrMagnitude > detectionRange * detectionRange || Mathf.Abs(delta.y) > MaxHeightDifference ||
                Blocked(Position, targetPosition)) return false;

            Alert(Target);
            return true;
        }

        private void Alert(PlayerBehavior player)
        {
            alertTarget = player;
            lastKnownTargetPosition = player.Position;
            targetMemoryEnd = Time.time + targetMemoryDuration;
            hasPatrolDestination = false;
            spriteAnimator.SetCombatIdle(true);
        }

        private void ResumePatrol()
        {
            alertTarget = null;
            StopMoving();
            patrolQuietSince = Time.time;
            nextPatrolMoveTime = Time.time + patrolPause;
            spriteAnimator.SetCombatIdle(false);
        }

        private void Patrol()
        {
            agent.stoppingDistance = PatrolStoppingDistance;
            bool run = Time.time >= patrolQuietSince + patrolRunAfter;
            SetMovementMode(run ? patrolRunSpeed : patrolSpeed, run);

            if (!agent.isOnNavMesh) return;
            if (hasPatrolDestination)
            {
                if (agent.pathPending) return;
                if (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete &&
                    agent.remainingDistance > PatrolStoppingDistance) return;

                StopMoving();
                hasPatrolDestination = false;
                nextPatrolMoveTime = Time.time + patrolPause;
                return;
            }

            if (Time.time < nextPatrolMoveTime) return;
            patrolSide = -patrolSide;
            var destination = patrolOrigin + patrolAxis * (patrolSide * patrolHalfDistance);
            hasPatrolDestination = TryMoveTo(destination);
            if (!hasPatrolDestination) nextPatrolMoveTime = Time.time + patrolPause;
        }

        private IEnumerator SwingSword(PlayerBehavior target, Strike strike)
        {
            StopMoving();
            swinging = true;
            swingInterrupted = false;
            Vector3 origin = Position;
            Vector3 direction = Flat(target.Position - origin).normalized;
            if (direction == Vector3.zero) direction = transform.forward;
            spriteAnimator.Face(direction);

            float duration = strike.Windup + strike.Recovery;
            spriteAnimator.PlayAttack(duration, strike.Windup / duration, strike.Index);
            warning.ShowSector(origin, direction, strike.Range, strike.HalfAngle, origin.y);

            float elapsed = 0f;
            while (elapsed < strike.Windup && CanCompleteSwing(target, origin))
            {
                warning.SetIntensity(elapsed / strike.Windup);
                yield return null;
                elapsed += Time.deltaTime * actionSpeed;
            }

            warning.Hide();
            if (CanCompleteSwing(target, origin))
            {
                if (attackSound != null) GameController.AudioManager.PlayAudio(attackSound);
                Vector3 targetPosition = target.Position;
                if (IsWithinSwing(origin, direction, targetPosition, strike) && !Blocked(origin, targetPosition))
                    DealDamageToPlayer(target, Damage * strike.DamageMultiplier, DamageType.Physical);

                while (IsAlive && !swingInterrupted && elapsed < duration)
                {
                    yield return null;
                    elapsed += Time.deltaTime * actionSpeed;
                }
            }

            swinging = false;
            if (!swingInterrupted) spriteAnimator.PlayIdle();
        }

        private bool CanCompleteSwing(PlayerBehavior target, Vector3 origin) =>
            IsAlive && !swingInterrupted && target != null && target.IsAlive &&
            (Position - origin).sqrMagnitude <= MaxSwingDriftSquared;

        private static bool IsWithinSwing(Vector3 origin, Vector3 direction, Vector3 targetPosition, Strike strike)
        {
            Vector3 delta = targetPosition - origin;
            if (Mathf.Abs(delta.y) > MaxHeightDifference) return false;
            delta.y = 0f;
            return delta.sqrMagnitude <= strike.Range * strike.Range &&
                (delta.sqrMagnitude < 0.0001f || Vector3.Angle(direction, delta) <= strike.HalfAngle);
        }

        private bool Blocked(Vector3 origin, Vector3 targetPosition) => Physics.Linecast(
            origin + Vector3.up * 0.55f, targetPosition + Vector3.up * 0.55f, obstacleMask, QueryTriggerInteraction.Ignore);

        private bool TryMoveTo(Vector3 destination)
        {
            if (!agent.isOnNavMesh) return false;
            var query = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(destination, out var point, 1.4f, query)) return false;
            navigationHandler.Move(point.position);
            return true;
        }

        private void SetMovementMode(float speed, bool run)
        {
            running = run;
            if (Mathf.Approximately(desiredSpeed, speed)) return;
            desiredSpeed = speed;
            ApplyMovementSpeed();
        }

        private void StopMoving()
        {
            if (agent.isOnNavMesh) navigationHandler.Stop();
            spriteAnimator.SetMovement(Vector3.zero, false);
        }

        protected override void Update()
        {
            base.Update();
            if (IsAlive && !swinging)
                spriteAnimator.SetMovement(agent.isOnNavMesh && !agent.isStopped ? agent.velocity : Vector3.zero, running);
        }

        public override void TakeDamage(float damage, DamageType damageType, bool isCrit = false, bool disableSound = false)
        {
            float before = healthbar.HP;
            base.TakeDamage(damage, damageType, isCrit, disableSound);
            if (!IsAlive || healthbar.HP >= before) return;

            var player = StageController.Player;
            if (player != null && player.IsAlive) Alert(player);
            if (Time.time < nextHitReactionTime || spriteAnimator.CurrentState == DirectionalSpriteAnimator.ActionState.Hit) return;

            nextHitReactionTime = Time.time + hitDuration + hitReactionCooldown;
            if (swinging)
            {
                swingInterrupted = true;
                warning.Hide();
            }
            StopMoving();
            spriteAnimator.PlayHit(hitDuration, interruptAttack: true);
        }

        public override bool ApplyStatusEffect(StatusEffectType type, float multiplier)
        {
            bool applied = base.ApplyStatusEffect(type, multiplier);
            if (applied && type == StatusEffectType.Freeze)
                SetActionSpeed(multiplier);
            return applied;
        }

        public override void RemoveStatusEffect(StatusEffectType type)
        {
            base.RemoveStatusEffect(type);
            if (type == StatusEffectType.Freeze)
                SetActionSpeed(1f);
        }

        private void SetActionSpeed(float speed)
        {
            actionSpeed = Mathf.Max(0f, speed);
            ApplyMovementSpeed();
            spriteAnimator.SetSpeed(actionSpeed);
        }

        private void ApplyMovementSpeed() => navigationHandler.Speed = desiredSpeed * actionSpeed;

        protected override void Defeat()
        {
            warning.Hide();
            swinging = false;
            base.Defeat();
            if (!gameObject.activeInHierarchy) return;
            spriteAnimator.PlayDeath(defeatDuration);
            defeatCoroutine = StartCoroutine(FinishDefeat());
        }

        private IEnumerator FinishDefeat()
        {
            while (spriteAnimator.isActiveAndEnabled && !spriteAnimator.IsDeathAnimationComplete)
                yield return null;
            yield return new WaitForSeconds(finalPoseHold);
            defeatCoroutine = null;
            // The last enemy must finish falling before the room can pause for the result.
            NotifyDefeated();
            OnDefeatEndedEventFired();
        }

        protected override void OnDisable()
        {
            if (behaviorCoroutine != null) StopCoroutine(behaviorCoroutine);
            if (defeatCoroutine != null) StopCoroutine(defeatCoroutine);
            behaviorCoroutine = defeatCoroutine = null;
            ClearOnDefeatCallbacks();
            if (warning != null) warning.Hide();
            swinging = swingInterrupted = hasPatrolDestination = false;
            Target = alertTarget = null;
            base.OnDisable();
        }

        protected override void OnTriggerEnter(Collider other)
        {
            // Contact does no damage. Only the telegraphed swing can hit the player.
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
