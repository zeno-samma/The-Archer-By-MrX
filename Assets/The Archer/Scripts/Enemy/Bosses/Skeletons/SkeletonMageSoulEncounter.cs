using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.InputSystem;
#endif

namespace MrX.Enemy
{
    public sealed partial class SkeletonEnemyBehavior
    {
        private const float MageSoulArrivalOffset = 1.5f;
        private const float MageSoulTurnSpeed = 650f;
        private const float MageSoulFireRange = 30f;
        private const float MageSoulStaffShotDelay = 0.60f;
        private const float MageSoulRingStartRadius = 2.1f;
        private const float MageSoulRingHalfThickness = 0.32f;
        private const float MageSoulRingDissolveTime = 0.16f;
        private static readonly WuxingElement[] MageSoulLanternElements =
        {
            WuxingElement.Metal, WuxingElement.Wood, WuxingElement.Water, WuxingElement.Fire, WuxingElement.Earth
        };
        private static readonly string[] MageSoulLanternNames = { "Kim", "Mộc", "Thủy", "Hỏa", "Thổ" };

        [SerializeField] private MageSoulArenaLayout mageSoulArenaPrefab;

        private bool mageSoulActive;
        private bool mageSoulPhaseTwo;
        private bool mageSoulInTransit;
        private bool mageSoulColliderWasEnabled;
        private int mageSoulSkillIndex;
        private int mageSoulCurrentLantern = -1;
        private MageSoulArenaLayout mageSoulLayout;
        private MageSoulEffects mageSoulEffects;
        private RoomBehavior mageSoulRoom;
        private Transform mageSoulStaff;
        private Renderer[] mageSoulRenderers;
        private bool[] mageSoulHiddenRenderers;
        private readonly MageSoulLantern[] mageSoulLanterns = new MageSoulLantern[MageSoulArenaLayout.LanternCount];
        private readonly MageSoulLanternEnemy[] mageSoulLanternTargets = new MageSoulLanternEnemy[MageSoulArenaLayout.LanternCount];
        private readonly HashSet<MageSoulFireProjectile> mageSoulProjectiles = new();

        private sealed class MageSoulRingWave
        {
            public MageSoulEffects.Ring View;
            public float PreviousRadius = MageSoulRingStartRadius;
            public bool TouchedWall;
            public bool HitPlayer;
            public bool Finished;
        }

        private bool MageSoulCanCast => mageSoulActive && CanFight();

        private void PrepareMageSoulForSpawn()
        {
            if (mageSoulActive) ResetMageSoul();
            mageSoulActive = role == Role.Mage && Data?.EnemyType == EnemyType.SkeletonMage &&
                mageSoulArenaPrefab != null && StageController.CurrentRoomStage?.CampaignNumber == 10;
        }

        private void UpdateMageSoul()
        {
            if (StageController.IsResultFinalized)
            {
                ResetMageSoul();
                return;
            }

#if UNITY_EDITOR
            if (StageDifficultyTrial.IsActive && SessionState.GetBool("MrX.MageTrialLauncher.CombatEnabled", false) &&
                MageSoulCanCast && !mageSoulPhaseTwo && Time.timeScale > 0f &&
                Keyboard.current?.f2Key.wasPressedThisFrame == true)
                healthbar.Subtract(Mathf.Max(0f, healthbar.HP - healthbar.MaxHP * 0.49f));
#endif
        }

        private bool StartMageSoulEncounter()
        {
            var prefab = mageSoulArenaPrefab;
            var enemyData = StageController.EnemiesSpawner.EnemiesDatabase.GetEnemy(EnemyType.MageSoulLantern);
            var lanternPrefab = enemyData?.Prefab;
            if (prefab == null || lanternPrefab == null ||
                !lanternPrefab.TryGetComponent<MageSoulLantern>(out var lanternVisual) || lanternVisual.Muzzle == null ||
                !lanternPrefab.TryGetComponent<MageSoulLanternEnemy>(out _) ||
                prefab.FireProjectilePrefab == null || prefab.SkullModel == null)
            {
                Debug.LogError("[Skeleton Mage] Missing arena layout, registered Soul Lantern, or projectile/skull asset reference.", this);
                ResetMageSoul();
                return false;
            }
            for (int i = 0; i < mageSoulLanterns.Length; i++)
            {
                if (prefab.GetLanternAnchor(i) != null) continue;
                Debug.LogError($"[Skeleton Mage] Missing {MageSoulLanternNames[i]} lantern anchor.", this);
                ResetMageSoul();
                return false;
            }

            mageSoulRoom = StageController.Room;
            mageSoulLayout = Instantiate(prefab, mageSoulRoom.transform, false);
            mageSoulEffects = new MageSoulEffects(mageSoulLayout.transform, mageSoulLayout.SkullModel);
            StageController.ProjectilesManager.RegisterProjectile(mageSoulLayout.FireProjectilePrefab);
            mageSoulRenderers = graphicsObject.GetComponentsInChildren<Renderer>(true);
            mageSoulHiddenRenderers = new bool[mageSoulRenderers.Length];
            foreach (var child in graphicsObject.GetComponentsInChildren<Transform>(true))
            {
                if (child.name != "Skeleton_Staff") continue;
                mageSoulStaff = child;
                break;
            }
            for (int i = 0; i < mageSoulLanterns.Length; i++)
            {
                if (PlaceMageSoulLantern(i)) continue;
                Debug.LogError("[Skeleton Mage] Could not get a Soul Lantern from the enemy pool.", this);
                ResetMageSoul();
                return false;
            }
            SummonMageSoulLantern(0);
            SummonMageSoulLantern(1);
            LogMageSoulTrial("Lanterns ready: 2 active / 5 placed");
            return true;
        }

        private bool PlaceMageSoulLantern(int index)
        {
            var anchor = mageSoulLayout.GetLanternAnchor(index);
            var target = StageController.EnemiesSpawner.GetEnemy(EnemyType.MageSoulLantern) as MageSoulLanternEnemy;
            if (target == null) return false;
            target.Place(anchor.position, anchor.rotation, MageSoulLanternElements[index]);
            var lantern = target.GetComponent<MageSoulLantern>();
            lantern.name = $"Đèn hồn {MageSoulLanternName(index)} · {MageSoulLanternNames[index]}";
            mageSoulLanterns[index] = lantern;
            mageSoulLanternTargets[index] = target;
            return true;
        }

        private void SummonMageSoulLantern(int index)
        {
            var lantern = mageSoulLanternTargets[index];
            lantern.Summon(MageSoulLanternElements[index], healthbar.MaxHP * mageSoulLayout.LanternHealthFraction);
            mageSoulRoom.RegisterSummonedTarget(lantern);
        }

        private static char MageSoulLanternName(int index) => index < 0 ? '0' : (char)('A' + index);

        private bool MageSoulLanternIsAlive(int index) =>
            index >= 0 && index < mageSoulLanternTargets.Length && mageSoulLanternTargets[index] != null &&
            mageSoulLanternTargets[index].IsAlive;

        private int GetNextMageSoulLantern(int after)
        {
            for (int step = 1; step <= mageSoulLanternTargets.Length; step++)
            {
                int index = (after + step) % mageSoulLanternTargets.Length;
                if (index != after && MageSoulLanternIsAlive(index)) return index;
            }
            return -1;
        }

        private IEnumerator MageSoulTurn()
        {
            if (!MageSoulCanCast) yield break;
            if (mageSoulLayout == null && !StartMageSoulEncounter()) yield break;
            StopMovement();
            LookAtPlayer = false;

            if (!mageSoulPhaseTwo && healthbar.HP <= healthbar.MaxHP * 0.5f)
            {
                mageSoulPhaseTwo = true;
                mageSoulSkillIndex = 0;
                for (int i = 2; i < mageSoulLanterns.Length; i++)
                {
                    SummonMageSoulLantern(i);
                    mageSoulLanterns[i].SetArrivalFlash(1f);
                }
                int activeLanterns = 3 + (MageSoulLanternIsAlive(0) ? 1 : 0) + (MageSoulLanternIsAlive(1) ? 1 : 0);
                LogMageSoulTrial(activeLanterns == 5 ? "Phase 2: five lanterns active" :
                    $"Phase 2: summoned the remaining three lanterns, {activeLanterns} alive");
                yield return MageSoulTimer(0.45f, progress => SetMageSoulNewLanternFlash(1f - progress));
                SetMageSoulNewLanternFlash(0f);
            }
            if (!MageSoulCanCast) yield break;

            int available = GetNextMageSoulLantern(-1);
            if (available < 0)
            {
                yield return MageSoulRing();
            }
            else if (mageSoulPhaseTwo)
            {
                if (mageSoulSkillIndex++ % 2 == 0)
                {
                    int source = MageSoulLanternIsAlive(mageSoulCurrentLantern) ? mageSoulCurrentLantern : available;
                    int destination = GetNextMageSoulLantern(source);
                    yield return MageSoulFire(source, GetMageSoulSecondFireSource(source, destination));
                    if (MageSoulCanCast)
                    {
                        if (!MageSoulLanternIsAlive(destination)) destination = GetNextMageSoulLantern(mageSoulCurrentLantern);
                        if (destination >= 0) yield return MageSoulSwap(destination);
                    }
                }
                else yield return MageSoulRing();
            }
            else
            {
                switch (mageSoulSkillIndex++ % 3)
                {
                    case 0:
                        int destination = GetNextMageSoulLantern(mageSoulCurrentLantern);
                        if (destination >= 0) yield return MageSoulSwap(destination);
                        break;
                    case 1:
                        yield return MageSoulFire(available, GetNextMageSoulLantern(available));
                        break;
                    default:
                        yield return MageSoulRing();
                        break;
                }
            }
            if (!MageSoulCanCast) yield break;
            animator.CrossFadeInFixedTime(LocomotionState, 0.1f);
            yield return MageSoulTimer(0.45f);
        }

        private void SetMageSoulNewLanternFlash(float strength)
        {
            for (int i = 2; i < mageSoulLanterns.Length; i++)
                if (mageSoulLanterns[i] != null)
                    mageSoulLanterns[i].SetArrivalFlash(strength);
        }

        private IEnumerator MageSoulSwap(int destination)
        {
            if (!MageSoulLanternIsAlive(destination)) yield break;
            var anchor = mageSoulLayout.GetLanternAnchor(destination);
            var lantern = mageSoulLanterns[destination];
            var arrival = anchor.position + anchor.forward * MageSoulArrivalOffset;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!agent.isOnNavMesh || !NavMesh.SamplePosition(arrival, out var landing, 0.65f, filter))
            {
                Debug.LogWarning($"[Skeleton Mage] The arrival point for lantern {MageSoulLanternName(destination)} is outside the boss NavMesh.", this);
                yield break;
            }

            yield return MageSoulFace(anchor.position);
            if (!MageSoulCanCast || !MageSoulLanternIsAlive(destination)) yield break;
            animator.CrossFadeInFixedTime(RitualState, 0.08f);
            if (specialSound != null) GameController.AudioManager.PlayAudio(specialSound);
            lantern.SetArrivalFlash(0.95f);
            yield return MageSoulTimer(0.24f, keepCasting: () => MageSoulLanternIsAlive(destination));
            if (!MageSoulCanCast || !MageSoulLanternIsAlive(destination))
            {
                if (lantern != null) lantern.SetArrivalFlash(0f);
                yield break;
            }

            var origin = mageSoulStaff != null ? mageSoulStaff.position + Vector3.up * 0.4f
                : Position + Vector3.up * 1.25f;
            var target = lantern.Muzzle.position + Vector3.up * 0.16f;
            var orb = mageSoulEffects.CreateTravelOrb(origin);
            ShowMageInTransit(true);
            float duration = Mathf.Max(0.22f, Vector3.Distance(origin, target) / mageSoulLayout.SoulTravelSpeed);
            LogMageSoulTrial($"Tráo Hồn: orb in flight {MageSoulLanternName(mageSoulCurrentLantern)} -> {MageSoulLanternName(destination)}");
            yield return MageSoulTimer(duration, t =>
            {
                orb.position = Vector3.Lerp(origin, target, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.52f);
                lantern.SetArrivalFlash(0.32f + 0.46f * t);
            }, () => MageSoulLanternIsAlive(destination));
            if (orb != null) Destroy(orb.gameObject);

            bool warped = MageSoulCanCast && MageSoulLanternIsAlive(destination) &&
                agent.isOnNavMesh && agent.Warp(landing.position);
            ShowMageInTransit(false);
            if (lantern != null) lantern.SetArrivalFlash(0f);
            if (!warped) yield break;

            StopMovement();
            mageSoulCurrentLantern = destination;
            float recovery = mageSoulLayout.SwapRecovery;
            LogMageSoulTrial($"Tráo Hồn: arrived {MageSoulLanternName(destination)}; recovery {recovery:F2} s");
            lantern.SetArrivalFlash(1f);
            if (recovery > 0f) animator.Play(StrikeState, 0, 0.32f);
            float shotTime = Mathf.Min(MageSoulStaffShotDelay, recovery * 0.6f);
            bool fired = false;
            yield return MageSoulTimer(recovery, t =>
            {
                if (MageSoulLanternIsAlive(destination)) lantern.SetArrivalFlash(Mathf.Clamp01(1f - t * 4f));
                TurnMageSoulTowards(Target.Position);
                if (fired || t * recovery < shotTime) return;
                fired = true;
                FireMageSoulStaffShot();
            });
            if (lantern != null) lantern.SetArrivalFlash(0f);
            if (!MageSoulCanCast) yield break;
            animator.CrossFadeInFixedTime(LocomotionState, 0.08f);
            LogMageSoulTrial("Tráo Hồn: recovery finished");
        }

        private void FireMageSoulStaffShot()
        {
            var muzzle = Position + Vector3.up * 1.1f + transform.forward * 0.45f;
            if (mageSoulStaff != null && mageSoulStaff.TryGetComponent<Renderer>(out var staffRenderer))
            {
                var bounds = staffRenderer.localBounds;
                var tip = new Vector3(bounds.center.x, bounds.max.y - 0.1f, bounds.center.z);
                muzzle = mageSoulStaff.TransformPoint(tip);
            }

            var body = Target.GetComponent<CapsuleCollider>();
            var aimPoint = body != null ? body.bounds.center : Target.Position + Vector3.up * 0.65f;
            var offset = aimPoint - muzzle;
            var direction = offset.sqrMagnitude > 0.01f ? offset.normalized : transform.forward;
            mageSoulProjectiles.RemoveWhere(shot => shot == null || !shot.IsLaunched || shot.Owner != this);
            LaunchMageSoulFire(muzzle, direction, Element);
            if (attackSound != null) GameController.AudioManager.PlayAudio(attackSound);
            LogMageSoulTrial("Tráo Hồn: staff shot");
        }

        private void ShowMageInTransit(bool hide)
        {
            if (hide == mageSoulInTransit) return;
            if (hide)
            {
                mageSoulColliderWasEnabled = enemyCollider.enabled;
                enemyCollider.enabled = false;
                for (int i = 0; i < mageSoulRenderers.Length; i++)
                {
                    var renderer = mageSoulRenderers[i];
                    mageSoulHiddenRenderers[i] = renderer.forceRenderingOff;
                    renderer.forceRenderingOff = true;
                }
            }
            else
            {
                enemyCollider.enabled = mageSoulColliderWasEnabled;
                for (int i = 0; i < mageSoulRenderers.Length; i++)
                    if (mageSoulRenderers[i] != null)
                        mageSoulRenderers[i].forceRenderingOff = mageSoulHiddenRenderers[i];
            }
            mageSoulInTransit = hide;
        }

        private int GetMageSoulSecondFireSource(int source, int swapDestination)
        {
            int best = -1;
            float bestDistance = -1f;
            var origin = mageSoulLanterns[source].transform.position;
            for (int i = 0; i < mageSoulLanterns.Length; i++)
            {
                if (i == source || i == swapDestination || !MageSoulLanternIsAlive(i)) continue;
                float distance = Flat(mageSoulLanterns[i].transform.position - origin).sqrMagnitude;
                if (distance <= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            return best >= 0 || !MageSoulLanternIsAlive(swapDestination) ? best : swapDestination;
        }

        private IEnumerator MageSoulFire(int source, int secondSource)
        {
            var first = mageSoulLanterns[source];
            var second = secondSource >= 0 ? mageSoulLanterns[secondSource] : null;
            bool AnyLanternAlive() => MageSoulLanternIsAlive(source) || MageSoulLanternIsAlive(secondSource);
            yield return MageSoulFace(Target.Position);
            if (!MageSoulCanCast || !AnyLanternAlive()) yield break;
            animator.CrossFadeInFixedTime(SpecialState, 0.08f);
            if (attackSound != null) GameController.AudioManager.PlayAudio(attackSound);

            yield return MageSoulTimer(mageSoulLayout.FireChargeTime, t =>
            {
                Vector3 target = Target.Position;
                float power = Mathf.Lerp(0.12f, 0.86f, t);
                if (MageSoulLanternIsAlive(source))
                {
                    AimMageSoulLantern(first, target, power);
                    mageSoulEffects.SetFireCharge(first.Muzzle, t);
                }
                if (MageSoulLanternIsAlive(secondSource))
                {
                    AimMageSoulLantern(second, target, power);
                    mageSoulEffects.SetFireCharge(second.Muzzle, t);
                }
            }, AnyLanternAlive);
            if (!MageSoulCanCast || !AnyLanternAlive())
            {
                if (first != null) first.SetCharge(0f);
                if (second != null) second.SetCharge(0f);
                mageSoulEffects?.HideFireCharge();
                yield break;
            }

            var lockedTarget = Target.Position;
            bool firstLocked = MageSoulLanternIsAlive(source);
            bool secondLocked = MageSoulLanternIsAlive(secondSource);
            var firstHeading = firstLocked ? AimMageSoulLantern(first, lockedTarget, 1f) : Vector3.zero;
            var secondHeading = secondLocked ? AimMageSoulLantern(second, lockedTarget, 1f) : Vector3.zero;
            float lockTime = mageSoulLayout.FireAimLockTime;
            LogMageSoulTrial($"Hỏa Hồn: aim locked from {MageSoulFireSources(firstLocked ? source : -1, secondLocked ? secondSource : -1)}");
            yield return MageSoulTimer(lockTime, _ =>
            {
                if (firstLocked && MageSoulLanternIsAlive(source)) mageSoulEffects.SetFireCharge(first.Muzzle, 1f);
                if (secondLocked && MageSoulLanternIsAlive(secondSource)) mageSoulEffects.SetFireCharge(second.Muzzle, 1f);
            }, AnyLanternAlive, preserveWarning: true);
            if (first != null) first.SetCharge(0f);
            if (second != null) second.SetCharge(0f);
            mageSoulEffects?.HideFireCharge();
            if (!MageSoulCanCast) yield break;

            mageSoulProjectiles.RemoveWhere(shot => shot == null || !shot.IsLaunched || shot.Owner != this);
            int burstCount = mageSoulLayout.FireBurstCount;
            float halfSpread = mageSoulLayout.FireSpreadAngle * 0.5f;
            int firstShots = 0;
            int secondShots = 0;
            for (int i = 0; i < burstCount; i++)
            {
                if (!MageSoulCanCast || !AnyLanternAlive()) break;
                float angle = burstCount == 1 ? 0f : Mathf.Lerp(-halfSpread, halfSpread, (float)i / (burstCount - 1));
                var spread = Quaternion.AngleAxis(angle, Vector3.up);
                if (firstLocked && MageSoulLanternIsAlive(source))
                {
                    LaunchMageSoulFire(first.Muzzle.position, spread * firstHeading, MageSoulLanternElements[source]);
                    firstShots++;
                }
                if (secondLocked && MageSoulLanternIsAlive(secondSource))
                {
                    LaunchMageSoulFire(second.Muzzle.position, spread * secondHeading, MageSoulLanternElements[secondSource]);
                    secondShots++;
                }
                if (i == 0)
                    LogMageSoulTrial($"Hỏa Hồn: fired from {MageSoulFireSources(firstShots > 0 ? source : -1, secondShots > 0 ? secondSource : -1)}");
                if (i < burstCount - 1) yield return MageSoulTimer(mageSoulLayout.FireShotInterval, keepCasting: AnyLanternAlive);
            }
            if (firstShots == burstCount && secondShots == burstCount)
                LogMageSoulTrial($"Hỏa Hồn: {burstCount} shots each from {MageSoulFireSources(source, secondSource)}");
        }

        private static string MageSoulFireSources(int first, int second) =>
            first < 0 ? MageSoulLanternName(second).ToString() :
            second < 0 ? MageSoulLanternName(first).ToString() :
            $"{MageSoulLanternName(first)} + {MageSoulLanternName(second)}";

        private Vector3 AimMageSoulLantern(MageSoulLantern lantern, Vector3 target, float charge)
        {
            var heading = MageSoulDirection(lantern.Muzzle.position, target);
            lantern.Aim(heading);
            lantern.SetCharge(charge);
            return heading;
        }

        private void LaunchMageSoulFire(Vector3 muzzle, Vector3 direction, WuxingElement element)
        {
            var projectile = StageController.ProjectilesManager.GetProjectile<MageSoulFireProjectile>(mageSoulLayout.FireProjectilePrefab);
            projectile.ResetOverrides();
            projectile.Owner = this;
            projectile.Speed = mageSoulLayout.FireProjectileSpeed * BossMoveSpeed;
            projectile.Lifetime = MageSoulFireRange / projectile.Speed;
            projectile.transform.SetPositionAndRotation(muzzle + direction * 0.15f, Quaternion.LookRotation(direction));
            mageSoulProjectiles.Add(projectile);
            projectile.LaunchFromEnemy(ScaleDamageAgainstPlayer(Damage * mageSoulLayout.FireDamageMultiplier), Accuracy, element);
        }

        private IEnumerator MageSoulRing()
        {
            yield return MageSoulFace(Target.Position);
            if (!MageSoulCanCast) yield break;
            animator.CrossFadeInFixedTime(StrikeState, 0.08f);
            if (specialSound != null) GameController.AudioManager.PlayAudio(specialSound);
            yield return MageSoulTimer(0.42f);
            if (!MageSoulCanCast) yield break;

            var center = Position;
            var arenaCenter = mageSoulLayout.transform.position;
            var halfExtents = mageSoulLayout.ArenaHalfExtents;
            var relativeCenter = new Vector2(arenaCenter.x - center.x, arenaCenter.z - center.z);
            var arena = new Rect(relativeCenter - halfExtents, halfExtents * 2f);
            var farCorner = new Vector2(halfExtents.x + Mathf.Abs(relativeCenter.x),
                halfExtents.y + Mathf.Abs(relativeCenter.y));
            float maxRadius = Mathf.Min(mageSoulLayout.RingMaxRadius, farCorner.magnitude + MageSoulRingHalfThickness);
            float expansion = mageSoulLayout.RingExpansionSpeed;
            float rotation = mageSoulLayout.RingRotationSpeed;
            float gapHalf = mageSoulLayout.RingGapAngle * 0.5f;
            float interval = mageSoulLayout.RingInterval;
            float expandTime = (maxRadius - MageSoulRingStartRadius) / expansion;
            float waveDuration = expandTime + MageSoulRingDissolveTime;
            var waves = new MageSoulRingWave[mageSoulLayout.RingCount];
            for (int i = 0; i < waves.Length; i++) waves[i] = new MageSoulRingWave();

            var capsule = Target.GetComponent<CapsuleCollider>();
            float heroRadius = capsule != null ? Mathf.Max(capsule.bounds.extents.x, capsule.bounds.extents.z) : 0.42f;
            float reach = MageSoulRingHalfThickness + heroRadius;
            Vector3 previousOffset = Flat(Target.Position - center);
            float startGap = MageSoulAngle(previousOffset);
            float previousGap = startGap;
            float totalDuration = waveDuration + (waves.Length - 1) * interval;
            LogMageSoulTrial("Vòng Tang: expanding with open gap");

            yield return MageSoulTimer(totalDuration, t =>
            {
                float elapsed = totalDuration * t;
                // Rotate the shared opening with the cast clock so adjacent waves have the same gap.
                float gap = startGap + rotation * elapsed;
                var offset = Flat(Target.Position - center);
                for (int i = 0; i < waves.Length && MageSoulCanCast; i++)
                {
                    var wave = waves[i];
                    float age = elapsed - i * interval;
                    if (age < 0f || wave.Finished) continue;
                    if (wave.View == null)
                    {
                        wave.View = mageSoulEffects.CreateRing(center, arena);
                        LogMageSoulTrial($"Vòng Tang: ring {i + 1}/{waves.Length} launched");
                    }

                    float radius = Mathf.Min(maxRadius, MageSoulRingStartRadius + age * expansion);
                    wave.View.Draw(radius, gap, gapHalf);
                    if (!wave.TouchedWall && wave.View.ReachedWall)
                    {
                        wave.TouchedWall = true;
                        LogMageSoulTrial($"Vòng Tang: reached walls for ring {i + 1}/{waves.Length} at {radius:F2} m");
                    }

                    if (age < expandTime && !wave.HitPlayer &&
                        MageSoulRingIntersectsPlayer(previousOffset, offset, wave.PreviousRadius, radius, previousGap, gap, gapHalf, reach))
                    {
                        wave.HitPlayer = true;
                        DealDamageToPlayer(Target, Damage * 0.78f, DamageType.Physical);
                    }
                    wave.PreviousRadius = radius;
                    if (age >= waveDuration)
                    {
                        wave.View.Dispose();
                        wave.View = null;
                        wave.Finished = true;
                    }
                    else if (age > expandTime)
                    {
                        wave.View.Dissolve((age - expandTime) / MageSoulRingDissolveTime);
                    }
                }
                previousOffset = offset;
                previousGap = gap;
            });
            foreach (var wave in waves) wave.View?.Dispose();
            if (!MageSoulCanCast) yield break;
            LogMageSoulTrial("Vòng Tang finished");
            animator.CrossFadeInFixedTime(LocomotionState, 0.1f);
            yield return MageSoulTimer(mageSoulLayout.RingRecovery);
        }

        private static bool MageSoulRingIntersectsPlayer(Vector3 previousOffset, Vector3 offset, float previousRadius,
            float radius, float previousGap, float gap, float gapHalf, float reach)
        {
            float before = previousOffset.magnitude - previousRadius;
            float after = offset.magnitude - radius;
            if (Mathf.Min(before, after) > reach || Mathf.Max(before, after) < -reach) return false;

            float contact = Mathf.Approximately(before, after) ? 1f : Mathf.Clamp01(before / (before - after));
            var contactOffset = Vector3.Lerp(previousOffset, offset, contact);
            float contactGap = Mathf.LerpAngle(previousGap, gap, contact);
            float gapInset = Mathf.Asin(Mathf.Clamp01(reach / Mathf.Lerp(previousRadius, radius, contact))) * Mathf.Rad2Deg;
            float angle = Mathf.Abs(Mathf.DeltaAngle(contactGap, MageSoulAngle(contactOffset)));
            return angle > gapHalf - gapInset;
        }

        private static float MageSoulAngle(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        private Vector3 MageSoulDirection(Vector3 origin, Vector3 target)
        {
            var direction = Flat(target - origin);
            return direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;
        }

        private void TurnMageSoulTowards(Vector3 target)
        {
            var rotation = Quaternion.LookRotation(MageSoulDirection(Position, target));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, MageSoulTurnSpeed * BossMoveSpeed * Time.deltaTime);
        }

        private IEnumerator MageSoulFace(Vector3 target)
        {
            while (MageSoulCanCast && Vector3.Angle(transform.forward, MageSoulDirection(Position, target)) > 2f)
            {
                TurnMageSoulTowards(target);
                yield return null;
            }
        }

        private IEnumerator MageSoulTimer(float duration, Action<float> update = null, Func<bool> keepCasting = null,
            bool preserveWarning = false)
        {
            float elapsed = 0f;
            while (MageSoulCanCast && elapsed < duration && (keepCasting == null || keepCasting()))
            {
                yield return null;
                if (!MageSoulCanCast || Time.deltaTime <= 0f || (keepCasting != null && !keepCasting())) continue;
                // Use a single clock for ring visuals and collision. Keep the locked aim window readable.
                elapsed += Time.deltaTime * (preserveWarning ? 1f : BossTempo);
                update?.Invoke(Mathf.Clamp01(elapsed / duration));
            }
        }

        private void ResetMageSoul()
        {
            mageSoulActive = false;
            ShowMageInTransit(false);
            foreach (var projectile in mageSoulProjectiles)
                if (projectile != null && projectile.IsLaunched && projectile.Owner == this)
                    projectile.Clear();
            mageSoulProjectiles.Clear();
            mageSoulEffects?.Dispose();
            mageSoulEffects = null;
            foreach (var lantern in mageSoulLanternTargets)
            {
                if (lantern == null) continue;
                if (mageSoulRoom != null) mageSoulRoom.UnregisterSummonedTarget(lantern);
                lantern.Dismiss();
            }
            if (mageSoulLayout != null)
            {
                mageSoulLayout.gameObject.SetActive(false);
                Destroy(mageSoulLayout.gameObject);
                LogMageSoulTrial("Cleaned up lantern spells");
            }
            mageSoulLayout = null;
            mageSoulRoom = null;
            mageSoulStaff = null;
            mageSoulRenderers = null;
            mageSoulHiddenRenderers = null;
            Array.Clear(mageSoulLanterns, 0, mageSoulLanterns.Length);
            Array.Clear(mageSoulLanternTargets, 0, mageSoulLanternTargets.Length);
            mageSoulPhaseTwo = false;
            mageSoulSkillIndex = 0;
            mageSoulCurrentLantern = -1;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void LogMageSoulTrial(string message)
        {
#if UNITY_EDITOR
            if (StageDifficultyTrial.IsActive) Debug.Log("[Mage Trial] " + message);
#endif
        }
    }
}
