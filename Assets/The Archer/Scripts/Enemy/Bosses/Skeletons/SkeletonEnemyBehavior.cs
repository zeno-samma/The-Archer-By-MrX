using System;
using System.Collections;
using MrX.Audio;
using MrX.Projectile;
using UnityEngine;
using UnityEngine.AI;

namespace MrX.Enemy
{
    public sealed class SkeletonEnemyBehavior : EnemyBehavior
    {
        private enum Role { Warrior, Rogue, Mage, Minion }

        private static readonly int SpawnState = Animator.StringToHash("Spawn");
        private static readonly int StrikeState = Animator.StringToHash("Strike");
        private static readonly int SpecialState = Animator.StringToHash("Special");
        private static readonly int RitualState = Animator.StringToHash("Ritual");
        private static readonly int DodgeState = Animator.StringToHash("Dodge");
        private static readonly int LocomotionState = Animator.StringToHash("Locomotion");

        [SerializeField] private Role role;
        [SerializeField] private SkeletonAttackWarning warning;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private GameObject impactParticlePrefab;
        [SerializeField] private AudioData attackSound;
        [SerializeField] private AudioData specialSound;
        [SerializeField, Min(0.1f)] private float spawnDuration = 1.3f;
        [SerializeField, Min(0.1f)] private float defeatDuration = 0.8f;

        private NavMeshAgent agent;
        private float walkSpeed;
        private int obstacleMask;
        private Action pendingImpact;
        private Coroutine chargeMovement;
        private int sequence;
        private bool attackEnded;
        private bool summoned;
        private bool isCharging;

        private bool IsEnraged => healthbar.HP <= healthbar.MaxHP * 0.55f;

        protected override void Awake()
        {
            base.Awake();
            agent = GetComponent<NavMeshAgent>();
            walkSpeed = agent.speed;
            obstacleMask = LayerMask.GetMask("Obstacle");
        }

        protected override void Start()
        {
            base.Start();
            if (projectilePrefab != null)
                StageController.ProjectilesManager.RegisterProjectile(projectilePrefab);
            if (impactParticlePrefab != null)
                StageController.ParticlesManager.RegisterParticle(impactParticlePrefab);
        }

        public override void Spawn(Vector3 position, Quaternion rotation, bool useDrop = true)
        {
            CancelAttack();
            sequence = 0;
            summoned = false;
            animator.speed = 1f;
            animator.Rebind();
            animator.Play(SpawnState, 0, 0f);
            base.Spawn(position, rotation, useDrop);
            agent.speed = walkSpeed;
            StopMovement();
        }

        protected override IEnumerator BehaviorCoroutine()
        {
            yield return new WaitForSeconds(spawnDuration);

            while (IsAlive)
            {
                if (!TryFindTarget() || Target == null || !Target.IsAlive)
                {
                    StopMovement();
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }

                switch (role)
                {
                    case Role.Warrior:
                        yield return WarriorTurn();
                        break;
                    case Role.Rogue:
                        yield return RogueTurn();
                        break;
                    case Role.Mage:
                        yield return MageTurn();
                        break;
                    default:
                        yield return MeleeTurn(2.55f, 43f, 1f);
                        break;
                }
            }
        }

        private IEnumerator WarriorTurn()
        {
            float distance = Flat(Target.Position - Position).magnitude;
            if (distance > 3.6f && distance < 11f && sequence % (IsEnraged ? 2 : 3) == 0)
            {
                StopMovement();
                var direction = Face(Target.Position);
                var origin = Position;
                var end = origin + direction * (IsEnraged ? 8.2f : 6.9f);
                if (agent.isOnNavMesh && agent.Raycast(end, out var wall))
                    end = wall.position - direction * 0.15f;
                if (Vector3.Dot(end - origin, direction) >= 1.8f)
                {
                    const float halfWidth = 0.94f;
                    warning.ShowLane(origin, end, halfWidth);
                    yield return Attack(SpecialState, () => BeginCharge(origin, end, halfWidth), specialSound);
                    sequence++;
                    yield return new WaitForSeconds(IsEnraged ? 0.6f : 0.9f);
                    yield break;
                }
            }

            yield return MeleeTurn(4.1f, IsEnraged ? 58f : 49f, 1.06f);
        }

        private IEnumerator MeleeTurn(float radius, float halfAngle, float damageFactor)
        {
            if (Flat(Target.Position - Position).sqrMagnitude > radius * radius * 0.72f)
            {
                Approach();
                yield return new WaitForSeconds(0.22f);
                yield break;
            }

            StopMovement();
            var origin = Position;
            var direction = Face(Target.Position);
            warning.ShowSector(origin, direction, radius, halfAngle, origin.y);
            yield return Attack(StrikeState, () =>
            {
                var offset = Flat(Target.Position - origin);
                PlayImpact(origin + direction * radius * 0.66f);
                if (offset.sqrMagnitude <= radius * radius &&
                    (offset.sqrMagnitude < 0.01f || Vector3.Angle(direction, offset) <= halfAngle) &&
                    !Blocked(origin, Target.Position))
                    DealDamageToPlayer(Target, Damage * damageFactor, DamageType.Physical, isMelee: true);
            }, attackSound);
            sequence++;
            yield return new WaitForSeconds(role == Role.Minion ? 1f : IsEnraged ? 0.64f : 0.88f);
        }

        private void BeginCharge(Vector3 origin, Vector3 end, float halfWidth)
        {
            PlayImpact(origin);
            var lane = Flat(end - origin);
            float length = lane.magnitude;
            var direction = lane / length;
            var toTarget = Flat(Target.Position - origin);
            float forward = Vector3.Dot(toTarget, direction);
            if (forward >= 0f && forward <= length &&
                (toTarget - direction * forward).sqrMagnitude <= halfWidth * halfWidth &&
                !Blocked(origin, Target.Position))
                DealDamageToPlayer(Target, Damage * 1.23f, DamageType.Physical, isMelee: true);

            if (IsAlive) chargeMovement = StartCoroutine(ChargeMovement(end));
        }

        private IEnumerator ChargeMovement(Vector3 end)
        {
            isCharging = true;
            float elapsed = 0f;
            while (IsAlive && agent.isOnNavMesh && elapsed < 0.55f && Flat(end - Position).sqrMagnitude > 0.025f)
            {
                elapsed += Time.deltaTime * animator.speed;
                var step = Vector3.MoveTowards(Position, end, 23f * Time.deltaTime * animator.speed);
                agent.Move(Flat(step - Position));
                yield return null;
            }
            isCharging = false;
            chargeMovement = null;
        }

        private IEnumerator RogueTurn()
        {
            float range = Flat(Target.Position - Position).magnitude;
            if (range > 13f)
            {
                Approach();
                yield return new WaitForSeconds(0.28f);
                yield break;
            }

            if ((range < 5.4f || sequence % 2 == 1) && TrySidestep(2.7f))
                yield return new WaitForSeconds(0.42f);

            StopMovement();
            var direction = Face(Target.Position);
            yield return ProjectileFan(StrikeState, direction, 13f, 10f, 0.76f, attackSound);
            if (IsEnraged && Target.IsAlive && sequence % 2 == 0)
            {
                yield return new WaitForSeconds(0.24f);
                direction = Face(Target.Position);
                yield return ProjectileFan(SpecialState, direction, 13f, 17f, 0.67f, specialSound);
            }

            sequence++;
            yield return new WaitForSeconds(IsEnraged ? 1.02f : 1.24f);
        }

        private IEnumerator MageTurn()
        {
            if (IsEnraged && !summoned)
            {
                summoned = true;
                StopMovement();
                var landing = SummonPoint();
                if (landing.HasValue)
                {
                    warning.ShowCircle(landing.Value, 1.15f);
                    yield return Attack(RitualState, () =>
                        StageController.Room.SpawnAdditionalEnemy(EnemyType.SkeletonMinion, landing.Value, transform.rotation), specialSound);
                    yield return new WaitForSeconds(0.64f);
                    yield break;
                }
            }

            if (Flat(Target.Position - Position).sqrMagnitude < 16f && TrySidestep(2.5f))
                yield return new WaitForSeconds(0.43f);

            StopMovement();
            var direction = Face(Target.Position);
            if (sequence % 2 == 0)
            {
                const float radius = 1.64f;
                var side = Vector3.Cross(Vector3.up, direction) * 3.35f;
                var center = Target.Position;
                var marks = IsEnraged ? new[] { center, center + side, center - side } : new[] { center, center + side };
                foreach (var mark in marks)
                    warning.ShowCircle(mark, radius);
                yield return Attack(StrikeState, () =>
                {
                    foreach (var mark in marks)
                        PlayImpact(mark);
                    foreach (var mark in marks)
                    {
                        if (Flat(Target.Position - mark).sqrMagnitude > radius * radius) continue;
                        DealDamageToPlayer(Target, Damage * 1.18f, DamageType.Burning);
                        break;
                    }
                }, attackSound);
            }
            else
            {
                yield return ProjectileFan(SpecialState, direction, 15f, IsEnraged ? 25f : 19f, 0.85f, specialSound);
            }

            sequence++;
            yield return new WaitForSeconds(IsEnraged ? 0.72f : 1.12f);
        }

        private IEnumerator ProjectileFan(int state, Vector3 direction, float length, float spread, float damageFactor, AudioData sound)
        {
            // The crossbow clip fires to the rig's right.
            if (role == Role.Rogue)
                transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, -90f, 0f);
            var origin = Position + direction * 0.58f + Vector3.up * 0.74f;
            var directions = new[] { Quaternion.Euler(0, -spread, 0) * direction, direction, Quaternion.Euler(0, spread, 0) * direction };
            foreach (var lane in directions)
            {
                float reach = Physics.Raycast(origin, lane, out var wall, length, obstacleMask, QueryTriggerInteraction.Ignore)
                    ? wall.distance : length;
                warning.ShowLane(Flat(origin), Flat(origin + lane * reach), 0.27f);
            }

            yield return Attack(state, () =>
            {
                float damage = Damage * damageFactor;
                foreach (var lane in directions)
                {
                    var projectile = (SimpleProjectile)StageController.ProjectilesManager.GetProjectile(projectilePrefab);
                    projectile.ResetOverrides();
                    projectile.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(lane));
                    projectile.Lifetime = length / projectile.Speed;
                    projectile.LaunchFromEnemy(ScaleDamageAgainstPlayer(damage), Accuracy);
                }
            }, sound);
        }

        private IEnumerator Attack(int state, Action impact, AudioData sound)
        {
            attackEnded = false;
            pendingImpact = impact;
            animator.Play(state, 0, 0f);
            if (sound != null) GameController.AudioManager.PlayAudio(sound);

            float elapsed = 0f;
            while (!attackEnded && Target != null && Target.IsAlive && elapsed < 3.4f)
            {
                elapsed += Time.deltaTime * animator.speed;
                yield return null;
            }

            CancelAttack();
            animator.CrossFadeInFixedTime(LocomotionState, 0.075f);
        }

        public override void OnAttackEventFired()
        {
            var impact = pendingImpact;
            pendingImpact = null;
            warning.Hide();
            if (IsAlive && Target != null && Target.IsAlive)
                impact?.Invoke();
        }

        public override void OnAttackEndedEventFired() => attackEnded = true;

        protected override void Defeat()
        {
            CancelAttack();
            animator.speed = 1f;
            base.Defeat();
            StartCoroutine(DefeatFallback());
        }

        private IEnumerator DefeatFallback()
        {
            yield return new WaitForSeconds(defeatDuration + 0.25f);
            if (!IsAlive)
                OnDefeatEndedEventFired();
        }

        protected override void OnDisable()
        {
            CancelAttack();
            base.OnDisable();
        }

        protected override void OnTriggerEnter(Collider other)
        {
            if (!isCharging && pendingImpact == null && IsAlive)
                base.OnTriggerEnter(other);
        }

        private void CancelAttack()
        {
            pendingImpact = null;
            if (warning != null) warning.Hide();
            if (chargeMovement != null) StopCoroutine(chargeMovement);
            chargeMovement = null;
            isCharging = false;
        }

        private void PlayImpact(Vector3 position)
        {
            if (impactParticlePrefab == null) return;
            var particle = StageController.ParticlesManager.GetParticle(impactParticlePrefab);
            particle.transform.position = Flat(position) + Vector3.up * 0.08f;
            particle.Play();
        }

        private void StopMovement()
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
        }

        private void Approach()
        {
            if (!agent.isOnNavMesh) return;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(Target.Position, out var point, 1.8f, filter)) return;
            agent.isStopped = false;
            agent.SetDestination(point.position);
        }

        private bool TrySidestep(float range)
        {
            if (!agent.isOnNavMesh) return false;
            var away = Flat(Position - Target.Position).normalized;
            var side = Vector3.Cross(Vector3.up, away) * (sequence % 2 == 0 ? 1 : -1);
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                var destination = Position + (side * (sideIndex == 0 ? 1 : -1) + away * 0.45f).normalized * range;
                if (agent.Raycast(destination, out _)) continue;
                agent.isStopped = false;
                agent.SetDestination(destination);
                animator.CrossFadeInFixedTime(DodgeState, 0.05f);
                return true;
            }
            return false;
        }

        private Vector3? SummonPoint()
        {
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            for (int i = 0; i < 6; i++)
            {
                var candidate = Position + Quaternion.Euler(0, i * 60f, 0) * Vector3.forward * 2.7f;
                if (NavMesh.SamplePosition(candidate, out var hit, 0.65f, filter) &&
                    Flat(hit.position - Target.Position).sqrMagnitude > 6.25f &&
                    !StageController.Room.IsCloseToOtherEnemyDestination(this, hit.position, 1.15f))
                    return hit.position;
            }
            return null;
        }

        private Vector3 Face(Vector3 point)
        {
            var direction = Flat(point - Position);
            if (direction.sqrMagnitude < 0.01f)
                return transform.forward;
            direction.Normalize();
            transform.rotation = Quaternion.LookRotation(direction);
            return direction;
        }

        private bool Blocked(Vector3 from, Vector3 to)
        {
            return Physics.Linecast(Flat(from) + Vector3.up * 0.65f, Flat(to) + Vector3.up * 0.65f,
                obstacleMask, QueryTriggerInteraction.Ignore);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
