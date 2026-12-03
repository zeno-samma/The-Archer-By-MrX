using System.Collections;
using MrX.Enemy;
using UnityEngine;
using UnityEngine.AI;

namespace MrX
{
    internal sealed class NightmarePressure
    {
        private const float FloorTolerance = 0.55f;
        private const float EscapeBuffer = 0.45f;
        private const string WarningResource = "Nightmare Attack Warning";

        private readonly RoomBehavior room;
        private SkeletonAttackWarning warning;
        private Coroutine pendingStrikes;

        public NightmarePressure(RoomBehavior room)
        {
            this.room = room;
        }

        public void StartWave(int absoluteWave, bool bossRoom)
        {
            Stop();
            if (StageController.CurrentDifficulty != StageDifficulty.Nightmare) return;

            if (warning == null)
            {
                var prefab = Resources.Load<GameObject>(WarningResource);
                if (prefab == null || !prefab.TryGetComponent<SkeletonAttackWarning>(out var warningPrefab))
                {
                    Debug.LogError($"Nightmare attack warning prefab is missing at Resources/{WarningResource}.", room);
                    return;
                }

                warning = Object.Instantiate(warningPrefab, room.transform);
            }

            pendingStrikes = room.StartCoroutine(StrikeDuringWave(absoluteWave, bossRoom));
        }

        public void Stop()
        {
            if (pendingStrikes != null) room.StopCoroutine(pendingStrikes);
            pendingStrikes = null;
            if (warning != null) warning.Hide();
        }

        private IEnumerator StrikeDuringWave(int wave, bool bossRoom)
        {
            float progression = Mathf.Clamp01((wave - 1f) / 24f);
            float recharge = bossRoom ? Mathf.Lerp(7.8f, 6.1f, progression) : Mathf.Lerp(4.8f, 3.2f, progression);
            float damage = bossRoom ? Mathf.Lerp(0.075f, 0.105f, progression) : Mathf.Lerp(0.11f, 0.16f, progression);
            var cooldown = new WaitForSeconds(recharge);
            var impact = new WaitForSeconds(0.16f);

            yield return new WaitForSeconds(bossRoom ? 7.25f : 4.5f);
            int pulse = 0;
            while (IsWaveActive())
            {
                PlayerBehavior player = StageController.Player;
                if (CanTarget(player) && IsCombatUnpaused() &&
                    NavMesh.SamplePosition(player.Position, out var floorHit, FloorTolerance, NavMesh.AllAreas))
                {
                    bool lane = (wave + pulse) % 2 == 0;
                    Vector3 direction = Quaternion.Euler(0f, ((wave / 2 + pulse / 2) % 4) * 45f, 0f) * Vector3.forward;
                    pulse++;
                    float halfWidth = lane ? Mathf.Lerp(0.82f, 1.08f, progression) : Mathf.Lerp(1.65f, 2.02f, progression);
                    if (bossRoom) halfWidth *= 0.88f;
                    float halfLength = lane ? 3.2f : halfWidth;

                    Vector3 center = floorHit.position;
                    float escapeDistance = GetEscapeDistance(center, direction, lane, halfWidth, halfLength);
                    if (escapeDistance > 0f && escapeDistance / player.Hero.Speed <= 1.6f)
                    {
                        float leadTime = Mathf.Max(bossRoom ? 1.25f : 1.05f, escapeDistance / player.Hero.Speed + 0.45f);
                        if (lane)
                            warning.ShowLane(center - direction * halfLength, center + direction * halfLength, halfWidth, center.y);
                        else
                            warning.ShowCircle(center, halfWidth, center.y);

                        float time = 0f;
                        while (time < leadTime && CanTarget(player))
                        {
                            yield return null;
                            if (!IsCombatUnpaused()) continue;
                            time += Time.deltaTime;
                            warning.SetIntensity(0.55f * Mathf.Clamp01(time / leadTime));
                        }

                        if (time >= leadTime && CanTarget(player) && IsCombatUnpaused())
                        {
                            warning.SetIntensity(0.9f);
                            if (IsInStrike(player.Position, center, direction, lane, halfWidth, halfLength))
                                player.TakeDamage(player.MaxHP * damage, DamageType.Shock);
                            yield return impact;
                        }

                        warning.Hide();
                    }
                }

                yield return cooldown;
            }

            pendingStrikes = null;
        }

        private bool IsWaveActive() => StageController.Room == room && !StageController.IsResultFinalized;

        private bool CanTarget(PlayerBehavior player) =>
            IsWaveActive() && room.AliveEnemiesCount > 0 && player != null && player.isActiveAndEnabled &&
            player.IsPlaying && player.IsAlive && player.IsMovingAlowed && player.Hero.Speed > 0f;

        private static bool IsCombatUnpaused() =>
            Time.timeScale > 0f && !StageController.GameScreen.HasAnyOpenedPage();

        private static float GetEscapeDistance(Vector3 center, Vector3 direction, bool lane, float halfWidth, float halfLength)
        {
            float shortest = float.PositiveInfinity;
            Vector3 across = Vector3.Cross(Vector3.up, direction);
            for (int i = 0; i < 8; i++)
            {
                Vector3 ray = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                float distance = halfWidth;
                if (lane)
                {
                    float along = halfLength / Mathf.Max(0.001f, Mathf.Abs(Vector3.Dot(ray, direction)));
                    float aside = halfWidth / Mathf.Max(0.001f, Mathf.Abs(Vector3.Dot(ray, across)));
                    distance = Mathf.Min(along, aside);
                }

                distance += EscapeBuffer;
                if (distance >= shortest || NavMesh.Raycast(center, center + ray * distance, out _, NavMesh.AllAreas))
                    continue;
                shortest = distance;
            }

            return float.IsPositiveInfinity(shortest) ? 0f : shortest;
        }

        private static bool IsInStrike(Vector3 position, Vector3 center, Vector3 direction, bool lane, float halfWidth, float halfLength)
        {
            Vector3 offset = position - center;
            if (Mathf.Abs(offset.y) > FloorTolerance) return false;
            offset.y = 0f;
            if (!lane) return offset.sqrMagnitude <= halfWidth * halfWidth;

            Vector3 across = Vector3.Cross(Vector3.up, direction);
            return Mathf.Abs(Vector3.Dot(offset, direction)) <= halfLength &&
                Mathf.Abs(Vector3.Dot(offset, across)) <= halfWidth;
        }
    }
}
