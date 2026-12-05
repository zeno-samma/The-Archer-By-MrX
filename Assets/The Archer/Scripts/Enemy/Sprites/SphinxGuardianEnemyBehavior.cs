using System.Collections;
using MrX.Audio;
using MrX.StatusEffects;
using UnityEngine;
using UnityEngine.AI;

namespace MrX.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class SphinxGuardianEnemyBehavior : EnemyBehavior
    {
        private const float MaxVerticalReach = 1.75f;
        private const float MaxAttackDriftSquared = 0.16f;

        [Header("Sphinx Visuals")]
        [SerializeField] private DirectionalSpriteAnimator spriteAnimator;
        [SerializeField] private SkeletonAttackWarning warning;
        [SerializeField] private GameObject impactParticlePrefab;
        [SerializeField] private AudioData clawSound;
        [SerializeField] private AudioData roarSound;

        [Header("Claw Sweep")]
        [SerializeField, Min(.1f)] private float clawRange = 4.3f;
        [SerializeField, Range(1f, 179f)] private float clawHalfAngle = 62f;
        [SerializeField, Min(.05f)] private float clawWindup = .55f;
        [SerializeField, Min(.05f)] private float clawRecovery = .55f;
        [SerializeField, Min(0f)] private float clawDamageMultiplier = 1f;

        [Header("Ground Shockwave")]
        [SerializeField, Min(.1f)] private float pulseRadius = 6f;
        [SerializeField, Min(.05f)] private float pulseWindup = .80f;
        [SerializeField, Min(.05f)] private float pulseRecovery = .50f;
        [SerializeField, Min(0f)] private float pulseDamageMultiplier = 1.3f;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float spawnDelay = 1f;
        [SerializeField, Min(0f)] private float pauseBetweenAttacks = .5f;
        [SerializeField, Min(.05f)] private float hitDuration = .34f;
        [SerializeField, Min(0f)] private float hitReactionCooldown = .35f;
        [SerializeField, Min(.05f)] private float defeatDuration = 1.4f;
        [SerializeField, Min(0f)] private float finalPoseHold = .2f;

        private readonly WaitForSeconds pursuitInterval = new WaitForSeconds(.17f);
        private NavMeshAgent agent;
        private Coroutine deathRoutine;
        private int obstacleMask;
        private float actionSpeed = 1f;
        private float nextHurtTime;
        private bool useShockwave;
        private bool attacking;

        protected override bool NotifyDefeatAfterAnimation => true;

        protected override void Awake()
        {
            base.Awake();
            agent = GetComponent<NavMeshAgent>();
            obstacleMask = LayerMask.GetMask("Obstacle");
        }

        protected override void Start()
        {
            base.Start();
            if (impactParticlePrefab != null) StageController.ParticlesManager.RegisterParticle(impactParticlePrefab);
        }

        public override void Spawn(Vector3 position, Quaternion rotation, bool useDrop = true)
        {
            warning.Hide();
            Target = null;
            actionSpeed = 1f;
            nextHurtTime = float.NegativeInfinity;
            useShockwave = false;
            attacking = false;
            spriteAnimator.ResetAnimation();
            base.Spawn(position, rotation, useDrop);
            navigationHandler.SetMovementSpeedMultiplier(1f);
            StopMoving();
            spriteAnimator.Face(transform.forward);
        }

        protected override IEnumerator BehaviorCoroutine()
        {
            yield return null;
            if (spawnDelay > 0f) yield return new WaitForSeconds(spawnDelay);

            while (IsAlive)
            {
                if (!TryFindTarget() || Target == null || !Target.IsPlaying || !Target.IsAlive)
                {
                    StopMoving();
                    yield return pursuitInterval;
                    continue;
                }

                if (spriteAnimator.CurrentState == DirectionalSpriteAnimator.ActionState.Hit)
                {
                    yield return null;
                    continue;
                }

                spriteAnimator.SetCombatIdle(true);
                float triggerRange = (useShockwave ? pulseRadius : clawRange) * .8f;
                Vector3 delta = Target.Position - Position;
                if (Flatten(delta).sqrMagnitude > triggerRange * triggerRange ||
                    Mathf.Abs(delta.y) > MaxVerticalReach || Blocked(Position, Target.Position))
                {
                    Approach(Target.Position);
                    yield return pursuitInterval;
                    continue;
                }

                yield return ExecuteAttack(Target, useShockwave);
                useShockwave = !useShockwave;
                if (pauseBetweenAttacks > 0f) yield return new WaitForSeconds(pauseBetweenAttacks);
            }
        }

        private IEnumerator ExecuteAttack(PlayerBehavior player, bool shockwave)
        {
            StopMoving();
            attacking = true;

            Vector3 origin = Position;
            Vector3 forward = Flatten(player.Position - origin).normalized;
            if (forward == Vector3.zero) forward = transform.forward;
            spriteAnimator.Face(forward);

            float radius = shockwave ? pulseRadius : clawRange;
            float windup = shockwave ? pulseWindup : clawWindup;
            float duration = windup + (shockwave ? pulseRecovery : clawRecovery);
            spriteAnimator.PlayAttack(duration, windup / duration, shockwave ? 1 : 0);

            if (shockwave) warning.ShowCircle(origin, radius, origin.y);
            else warning.ShowSector(origin, forward, radius, clawHalfAngle, origin.y);

            float elapsed = 0f;
            while (elapsed < windup && CanFinishAttack(player, origin))
            {
                warning.SetIntensity(elapsed / windup);
                yield return null;
                elapsed += Time.deltaTime * actionSpeed;
            }

            warning.Hide();
            if (CanFinishAttack(player, origin))
            {
                var sound = shockwave ? roarSound : clawSound;
                if (sound != null) GameController.AudioManager.PlayAudio(sound);
                PlayImpact(shockwave ? origin + forward * .8f : origin + forward * radius * .62f);

                Vector3 offset = player.Position - origin;
                Vector3 horizontal = Flatten(offset);
                bool withinArc = shockwave || horizontal.sqrMagnitude < .001f || Vector3.Angle(forward, horizontal) <= clawHalfAngle;
                if (withinArc && horizontal.sqrMagnitude <= radius * radius && Mathf.Abs(offset.y) <= MaxVerticalReach &&
                    !Blocked(origin, player.Position))
                    DealDamageToPlayer(player, Damage * (shockwave ? pulseDamageMultiplier : clawDamageMultiplier),
                        DamageType.Physical);

                while (IsAlive && elapsed < duration)
                {
                    yield return null;
                    elapsed += Time.deltaTime * actionSpeed;
                }
            }

            attacking = false;
            spriteAnimator.PlayIdle();
        }

        private bool CanFinishAttack(PlayerBehavior player, Vector3 origin) =>
            IsAlive && player != null && player.IsPlaying && player.IsAlive && (Position - origin).sqrMagnitude <= MaxAttackDriftSquared;

        private void PlayImpact(Vector3 position)
        {
            if (impactParticlePrefab == null) return;
            var particles = StageController.ParticlesManager.GetParticle(impactParticlePrefab);
            particles.transform.position = position;
            particles.Play();
        }

        private bool Blocked(Vector3 from, Vector3 to) => Physics.Linecast(
            from + Vector3.up * .65f, to + Vector3.up * .65f, obstacleMask, QueryTriggerInteraction.Ignore);

        private void Approach(Vector3 target)
        {
            if (!agent.isOnNavMesh) return;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (NavMesh.SamplePosition(target, out var point, 1.6f, filter))
                navigationHandler.Move(point.position);
            else
                StopMoving();
        }

        private void StopMoving()
        {
            if (agent.isOnNavMesh) navigationHandler.Stop();
            spriteAnimator.SetMovement(Vector3.zero);
        }

        protected override void Update()
        {
            base.Update();
            if (IsAlive && !attacking)
                spriteAnimator.SetMovement(agent.isOnNavMesh && !agent.isStopped ? agent.velocity : Vector3.zero);
        }

        public override void TakeDamage(float damage, DamageType damageType, bool isCrit = false, bool disableSound = false)
        {
            float healthBefore = healthbar.HP;
            base.TakeDamage(damage, damageType, isCrit, disableSound);
            if (!IsAlive || attacking || healthbar.HP >= healthBefore || Time.time < nextHurtTime ||
                spriteAnimator.CurrentState == DirectionalSpriteAnimator.ActionState.Hit) return;

            nextHurtTime = Time.time + hitDuration + hitReactionCooldown;
            StopMoving();
            spriteAnimator.PlayHit(hitDuration);
        }

        public override bool ApplyStatusEffect(StatusEffectType type, float multiplier)
        {
            bool applied = base.ApplyStatusEffect(type, multiplier);
            if (applied && type == StatusEffectType.Freeze) SetActionSpeed(multiplier);
            return applied;
        }

        public override void RemoveStatusEffect(StatusEffectType type)
        {
            base.RemoveStatusEffect(type);
            if (type == StatusEffectType.Freeze) SetActionSpeed(1f);
        }

        private void SetActionSpeed(float speed)
        {
            actionSpeed = Mathf.Max(0f, speed);
            spriteAnimator.SetSpeed(actionSpeed);
        }

        protected override void Defeat()
        {
            warning.Hide();
            attacking = false;
            base.Defeat();
            if (!gameObject.activeInHierarchy) return;
            spriteAnimator.PlayDeath(defeatDuration);
            deathRoutine = StartCoroutine(FinishDefeat());
        }

        private IEnumerator FinishDefeat()
        {
            while (spriteAnimator.isActiveAndEnabled && !spriteAnimator.IsDeathAnimationComplete)
                yield return null;
            if (finalPoseHold > 0f) yield return new WaitForSeconds(finalPoseHold);
            deathRoutine = null;
            NotifyDefeated();
            OnDefeatEndedEventFired();
        }

        protected override void OnDisable()
        {
            if (behaviorCoroutine != null) StopCoroutine(behaviorCoroutine);
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            behaviorCoroutine = deathRoutine = null;
            ClearOnDefeatCallbacks();
            if (warning != null) warning.Hide();
            attacking = false;
            Target = null;
            base.OnDisable();
        }

        protected override void OnTriggerEnter(Collider other)
        {
            // Only the two warned attacks can deal contact damage.
        }

        private static Vector3 Flatten(Vector3 vector) => new Vector3(vector.x, 0f, vector.z);
    }
}
