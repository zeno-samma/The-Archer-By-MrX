using System;
using System.Collections;
using MrX.Audio;
using MrX.Projectile;
using UnityEngine;
using UnityEngine.AI;

namespace MrX.Enemy
{
    public sealed partial class SkeletonEnemyBehavior : EnemyBehavior
    {
        private enum Role { Warrior, Rogue, Mage, Minion }

        private static readonly int SpawnState = Animator.StringToHash("Spawn");
        private static readonly int StrikeState = Animator.StringToHash("Strike");
        private static readonly int MeleeState = Animator.StringToHash("Melee");
        private static readonly int SpecialState = Animator.StringToHash("Special");
        private static readonly int RitualState = Animator.StringToHash("Ritual");
        private static readonly int DodgeState = Animator.StringToHash("Dodge");
        private static readonly int LocomotionState = Animator.StringToHash("Locomotion");

        private const float MinionChargeMinRange = 3.3f;
        private const float MinionChargeMaxRange = 10f;
        private const float MinionChargeWarningTime = 0.82f;
        private const float MinionChargeSpeed = 16f;
        private const float MinionChargeContactRadius = 1.05f;
        private const float CaptainDashStrikeFrame = 0.58f;
        private const float CaptainStrikeTriggerRange = 1.95f;
        private const float CaptainStrikeReach = 2.38f;
        private const int RogueVolleyCount = 10;
        private const int RogueShotsPerVolley = 5;
        private const float RogueMeleeReach = 2.85f;
        private const float RogueRangedReach = 18f;

        [SerializeField] private Role role;
        [SerializeField] private SkeletonAttackWarning warning;
        [SerializeField] private WaspChargeLineBehavior minionChargeLinePrefab;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private GameObject impactParticlePrefab;
        [SerializeField] private AudioData attackSound;
        [SerializeField] private AudioData specialSound;
        [SerializeField, Min(0.1f)] private float spawnDuration = 1.3f;
        [SerializeField, Min(0.1f)] private float defeatDuration = 0.8f;

        [Header("Captain Charge / Lướt áp sát")]
        [SerializeField, Min(2f)] private float captainChargeRange = 18f;
        [SerializeField, Min(0.3f)] private float captainChargeWarningTime = 0.65f;
        [SerializeField, Min(1f)] private float captainChargeSpeed = 17f;
        [SerializeField, Min(1f)] private float captainChargeCooldown = 5.5f;

        [Header("Rogue Attacks / Tấn công của Rogue")]
        [SerializeField, Range(1f, 35f)] private float rogueCrowHalfSpread = 18f;
        [SerializeField, Min(0f)] private float rogueCrowDamageMultiplier = 0.4f;
        [SerializeField, Min(RogueRangedReach)] private float rogueCrowFlightRange = 32f;
        [SerializeField, Min(1f)] private float rogueLungeSpeed = 24f;
        [SerializeField, Min(1f)] private float rogueRetreatSpeed = 10f;
        [SerializeField, Min(1f)] private float rogueRetreatDistance = 5.5f;

        private NavMeshAgent agent;
        private float walkSpeed;
        private int obstacleMask;
        private Action pendingImpact;
        private Coroutine chargeMovement;
        private int sequence;
        private bool attackEnded;
        private bool summoned;
        private bool isCharging;
        private WaspChargeLineBehavior chargeLine;
        private float nextChargeTime;
        private float nextCaptainPathTime;
        private bool? chargeAgentRotation;
        private bool isSweepingCharge;

        private bool IsEnraged => healthbar.HP <= healthbar.MaxHP * 0.55f;

        protected override void Awake()
        {
            base.Awake();
            agent = GetComponent<NavMeshAgent>();
            walkSpeed = agent.speed;
            obstacleMask = LayerMask.GetMask("Obstacle");
            if (minionChargeLinePrefab != null)
                chargeLine = Instantiate(minionChargeLinePrefab, transform, false);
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
            PrepareMageSoulForSpawn();
            CancelAttack();
            sequence = 0;
            summoned = false;
            nextChargeTime = 0f;
            nextCaptainPathTime = 0f;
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

            while (IsAlive && !StageController.IsResultFinalized)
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
                        if (mageSoulActive)
                        {
                            yield return MageSoulTurn();
                            break;
                        }
                        yield return MageTurn();
                        break;
                    default:
                        if (Data.EnemyType == EnemyType.SkeletonMinionCaptain)
                            yield return CaptainTurn();
                        else
                            yield return MinionTurn();
                        break;
                }
            }
        }

        private IEnumerator MinionTurn()
        {
            if (TryGetChargePath(MinionChargeMinRange, MinionChargeMaxRange, 9.6f, out var direction, out float length))
            {
                yield return ChargeAtTarget(direction, length, MinionChargeWarningTime, MinionChargeSpeed, false);
                nextChargeTime = Time.time + 2.2f;
                yield break;
            }

            yield return MeleeTurn(1.85f, 43f, 0.62f);
        }

        private bool TryGetChargePath(float minRange, float maxRange, float maxDistance, out Vector3 direction, out float length)
        {
            var offset = Flat(Target.Position - Position);
            float distance = offset.magnitude;
            direction = Vector3.zero;
            length = 0f;
            if (chargeLine == null || !agent.isOnNavMesh || Time.time < nextChargeTime ||
                distance < minRange || distance > maxRange)
                return false;

            var origin = Position;
            direction = offset / distance;
            var end = origin + direction * Mathf.Min(distance + 0.55f, maxDistance);
            if (agent.Raycast(end, out var wall)) end = wall.position - direction * 0.15f;
            length = Vector3.Dot(end - origin, direction);
            return length >= 1.8f;
        }

        private IEnumerator ChargeAtTarget(Vector3 direction, float length, float warningTime, float chargeSpeed, bool captain)
        {
            var origin = Position;
            StopMovement();
            chargeAgentRotation = agent.updateRotation;
            agent.updateRotation = false;
            transform.rotation = Quaternion.LookRotation(direction);
            isCharging = true;
            chargeLine.transform.SetPositionAndRotation(origin + Vector3.up * 0.05f, transform.rotation);
            if (captain) chargeLine.ShowFixed(length, 0.26f, MinionChargeContactRadius * 2f);
            else chargeLine.Show(length, 0.26f);

            float warnedFor = 0f;
            while (CanFight() && warnedFor < warningTime)
            {
                warnedFor += Time.deltaTime * LookAtPlayerMultiplier;
                yield return null;
            }

            // Use the endpoint of the actual warning if the room's navigation clipped it further.
            length = Mathf.Clamp(Vector3.Dot(chargeLine.EndPosition - origin, direction), 0f, length);
            if (!captain) chargeLine.Hide();
            if (CanFight() && length >= 1.8f)
            {
                if (specialSound != null) GameController.AudioManager.PlayAudio(specialSound);
                isSweepingCharge = true;
                yield return SweepCharge(origin + direction * length, chargeSpeed, captain);
                isSweepingCharge = false;
            }
            chargeLine.Hide();
            RestoreChargeRotation();
            if (CanFight()) yield return new WaitForSeconds(captain ? 0.65f : 0.48f);
            isCharging = false;
        }

        private IEnumerator SweepCharge(Vector3 end, float speed, bool captain)
        {
            float radiusSquared = MinionChargeContactRadius * MinionChargeContactRadius;
            bool contacted = false;
            while (CanFight() && agent.isOnNavMesh)
            {
                var before = Position;
                var toEnd = Flat(end - before);
                if (toEnd.sqrMagnitude <= 0.025f) yield break;

                float step = Time.deltaTime * speed * LookAtPlayerMultiplier;
                if (step <= 0f)
                {
                    yield return null;
                    continue;
                }

                var targetBefore = Target.Position;
                agent.Move(Vector3.ClampMagnitude(toEnd, step));
                yield return null;
                if (!CanFight()) yield break;

                var moved = Flat(Position - before);
                if (Vector3.Dot(moved, toEnd) <= 0f) yield break;
                if (contacted) continue;

                // Sweep relative positions so fast movement on either side cannot skip contact.
                var relativeStart = Flat(before - targetBefore);
                var relativeMotion = moved - Flat(Target.Position - targetBefore);
                float extent = relativeMotion.sqrMagnitude;
                float time = extent > 0f ? Mathf.Clamp01(-Vector3.Dot(relativeStart, relativeMotion) / extent) : 0f;
                if ((relativeStart + relativeMotion * time).sqrMagnitude > radiusSquared) continue;

                var contactPosition = before + moved * time;
                var targetContactPosition = Vector3.Lerp(targetBefore, Target.Position, time);
                if (Blocked(contactPosition, targetContactPosition)) continue;

                if (captain)
                {
                    isSweepingCharge = false;
                    chargeLine.Hide();
                    RestoreChargeRotation();
                    yield return CaptainDashStrike();
                    yield break;
                }

                contacted = true;
                DealDamageToPlayer(Target, Damage * 0.82f, DamageType.Physical, isMelee: true);
            }
        }

        private IEnumerator CaptainTurn()
        {
            if (LookAtPlayerMultiplier <= 0f || !CanFight())
            {
                StopMovement();
                yield return null;
                yield break;
            }

            if (TryGetChargePath(2.6f, captainChargeRange, captainChargeRange, out var direction, out float length))
            {
                yield return ChargeAtTarget(direction, length, captainChargeWarningTime, captainChargeSpeed, true);
                nextChargeTime = Time.time + captainChargeCooldown;
                yield break;
            }

            if (IsCaptainStrikeInRange(CaptainStrikeTriggerRange))
            {
                yield return MeleeTurn(CaptainStrikeReach, 55f, 0.94f);
                yield break;
            }

            ChaseWithCaptain();
            yield return null;
        }

        private IEnumerator CaptainDashStrike()
        {
            StopMovement();
            Face(Target.Position);
            attackEnded = false;
            animator.Play(StrikeState, 0, CaptainDashStrikeFrame);
            if (attackSound != null) GameController.AudioManager.PlayAudio(attackSound);
            DealDamageToPlayer(Target, Damage * 0.94f, DamageType.Physical, isMelee: true);

            float elapsed = 0f;
            while (CanFight() && !attackEnded && elapsed < 0.43f)
            {
                elapsed += Time.deltaTime * animator.speed;
                yield return null;
            }

            if (CanFight()) animator.CrossFadeInFixedTime(LocomotionState, 0.075f);
        }

        private void ChaseWithCaptain()
        {
            if (Time.time < nextCaptainPathTime || !agent.isOnNavMesh) return;
            nextCaptainPathTime = Time.time + 0.08f;
            agent.speed = walkSpeed * LookAtPlayerMultiplier;
            Approach();
        }

        private bool IsCaptainStrikeInRange(float range) =>
            Flat(Target.Position - Position).sqrMagnitude <= range * range && !Blocked(Position, Target.Position);

        private bool CanFight() => IsAlive && Target != null && Target.IsAlive && !StageController.IsResultFinalized;

        protected override void Update()
        {
            base.Update();
            if (mageSoulActive) UpdateMageSoul();
            if (isSweepingCharge && IsAlive)
                animator.SetFloat(MOVEMENT_BLEND_FLOAT, 1f);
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

            yield return MeleeStrike(StrikeState, radius, halfAngle, damageFactor);
            sequence++;
            yield return new WaitForSeconds(role == Role.Minion ? 1f : IsEnraged ? 0.64f : 0.88f);
        }

        private IEnumerator MeleeStrike(int state, float radius, float halfAngle, float damageFactor, bool showWarning = true)
        {
            StopMovement();
            var origin = Position;
            var direction = Face(Target.Position);
            if (showWarning) warning.ShowSector(origin, direction, radius, halfAngle, origin.y);
            yield return Attack(state, () =>
            {
                var offset = Flat(Target.Position - origin);
                PlayImpact(origin + direction * radius * 0.66f);
                if (offset.sqrMagnitude <= radius * radius &&
                    (offset.sqrMagnitude < 0.01f || Vector3.Angle(direction, offset) <= halfAngle) &&
                    !Blocked(origin, Target.Position))
                    DealDamageToPlayer(Target, Damage * damageFactor, DamageType.Physical, isMelee: true);
            }, attackSound);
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
            if (!CanFight()) yield break;
            if (Flat(Target.Position - Position).sqrMagnitude > RogueRangedReach * RogueRangedReach)
            {
                Approach();
                yield return new WaitForSeconds(0.28f);
                yield break;
            }

            StopMovement();
            for (int i = 0; i < RogueVolleyCount && CanFight(); i++)
                yield return RogueCrowVolley();

            if (!CanFight()) yield break;
            yield return RogueChangeAngle();
            if (!CanFight()) yield break;

            var direction = Face(Target.Position);
            float lungeDistance = Flat(Target.Position - Position).magnitude - 1.45f;
            var end = LimitRogueMove(direction, lungeDistance);
            if (Flat(end - Position).sqrMagnitude > 0.25f)
            {
                warning.ShowLane(Position, end, 0.85f, Position.y);
                yield return new WaitForSeconds(0.34f);
                warning.Hide();
                if (CanFight()) yield return MoveRogueStraight(end, rogueLungeSpeed);
            }

            if (!CanFight()) yield break;
            yield return MeleeStrike(MeleeState, RogueMeleeReach, 56f, 1.08f, showWarning: false);
            yield return new WaitForSeconds(0.28f);
            if (!CanFight()) yield break;

            end = LimitRogueMove(-Face(Target.Position), rogueRetreatDistance);
            yield return MoveRogueStraight(end, rogueRetreatSpeed);
            if (CanFight()) yield return RogueChangeAngle();
        }

        private IEnumerator RogueCrowVolley()
        {
            var direction = Face(Target.Position);
            // The ranged animation fires from the rig's right side.
            transform.rotation *= Quaternion.Euler(0f, -90f, 0f);
            var origin = Position + direction * 0.58f + Vector3.up * 0.74f;
            float angleStep = 2f * rogueCrowHalfSpread / (RogueShotsPerVolley - 1);

            yield return Attack(StrikeState, () =>
            {
                float damage = Damage * rogueCrowDamageMultiplier;
                for (int i = 0; i < RogueShotsPerVolley; i++)
                {
                    var lane = Quaternion.Euler(0f, -rogueCrowHalfSpread + i * angleStep, 0f) * direction;
                    FireProjectile(origin, lane, rogueCrowFlightRange, damage);
                }
            }, attackSound);
        }

        private IEnumerator RogueChangeAngle()
        {
            sequence++;
            if (TrySidestep(3.4f)) yield return new WaitForSeconds(0.6f);
            StopMovement();
            yield return new WaitForSeconds(0.35f);
        }

        private Vector3 LimitRogueMove(Vector3 direction, float distance)
        {
            var origin = Position;
            if (!agent.isOnNavMesh || distance <= 0f) return origin;

            var end = origin + direction * distance;
            if (!agent.Raycast(end, out var edge)) return end;

            float allowed = Mathf.Max(0f, Vector3.Dot(edge.position - origin, direction) - 0.2f);
            return origin + direction * Mathf.Min(allowed, distance);
        }

        private IEnumerator MoveRogueStraight(Vector3 end, float speed)
        {
            StopMovement();
            chargeAgentRotation = agent.updateRotation;
            agent.updateRotation = false;
            isCharging = true;
            isSweepingCharge = true;
            while (CanFight() && agent.isOnNavMesh)
            {
                var before = Position;
                var remaining = Flat(end - before);
                if (remaining.sqrMagnitude <= 0.025f) break;

                float step = Time.deltaTime * speed * LookAtPlayerMultiplier;
                if (step > 0f) agent.Move(Vector3.ClampMagnitude(remaining, step));
                yield return null;
                if (step > 0f && Vector3.Dot(Flat(Position - before), remaining) <= 0f) break;
            }
            isSweepingCharge = false;
            isCharging = false;
            RestoreChargeRotation();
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
                    FireProjectile(origin, lane, length, damage);
            }, sound);
        }

        private void FireProjectile(Vector3 origin, Vector3 heading, float length, float damage)
        {
            var projectile = StageController.ProjectilesManager.GetProjectile<SimpleProjectile>(projectilePrefab);
            projectile.ResetOverrides();
            projectile.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(heading));
            projectile.Lifetime = length / projectile.Speed;
            projectile.LaunchFromEnemy(ScaleDamageAgainstPlayer(damage), Accuracy, Element);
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
            if (warning != null) warning.Hide();
            if (IsAlive && Target != null && Target.IsAlive)
                impact?.Invoke();
        }

        public override void OnAttackEndedEventFired() => attackEnded = true;

        protected override void Defeat()
        {
            if (mageSoulActive) ResetMageSoul();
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
            if (mageSoulActive) ResetMageSoul();
            CancelAttack();
            base.OnDisable();
        }

        protected override void OnTriggerEnter(Collider other)
        {
            if (mageSoulActive) return;
            if (!isCharging && pendingImpact == null && IsAlive)
                base.OnTriggerEnter(other);
        }

        private void CancelAttack()
        {
            pendingImpact = null;
            if (warning != null) warning.Hide();
            if (chargeLine != null) chargeLine.Hide();
            RestoreChargeRotation();
            isSweepingCharge = false;
            if (chargeMovement != null) StopCoroutine(chargeMovement);
            chargeMovement = null;
            isCharging = false;
        }

        private void RestoreChargeRotation()
        {
            if (chargeAgentRotation.HasValue) agent.updateRotation = chargeAgentRotation.Value;
            chargeAgentRotation = null;
        }

        private void PlayImpact(Vector3 position)
        {
            if (impactParticlePrefab == null) return;
            StageController.ParticlesManager.PlayParticle(impactParticlePrefab, Flat(position) + Vector3.up * 0.08f);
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
