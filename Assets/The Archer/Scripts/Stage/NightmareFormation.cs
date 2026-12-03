using System;
using System.Collections.Generic;
using MrX.Enemy;
using UnityEngine;
using UnityEngine.AI;

namespace MrX
{
    internal enum NightmareFormationPattern
    {
        Flanking,
        Crossfire,
        Pursuit,
        Pincer
    }

    internal readonly struct NightmareReinforcement
    {
        internal EnemyType Type { get; }
        internal Vector3 Position { get; }
        internal Quaternion Rotation { get; }
        internal float Delay { get; }

        internal NightmareReinforcement(EnemyType type, Vector3 position, Quaternion rotation, float delay)
        {
            Type = type;
            Position = position;
            Rotation = rotation;
            Delay = delay;
        }
    }

    internal static class NightmareFormation
    {
        private const int PatternCount = 4;
        private const float EntryClearance = 4.5f;
        private const float SpawnClearance = 1.65f;
        private const float BossClearance = 2.4f;

        private static readonly EnemyType[] Pursuers =
        {
            EnemyType.Wasp, EnemyType.Bat, EnemyType.SkeletonMinion, EnemyType.Jelly
        };

        private static readonly EnemyType[] Shooters =
        {
            EnemyType.Plant, EnemyType.Candle, EnemyType.Eye, EnemyType.Pumpkin
        };

        private static readonly EnemyType[] Blockers =
        {
            EnemyType.Slime, EnemyType.Bomb, EnemyType.Spike, EnemyType.SkeletonMinion
        };

        private static readonly Vector2[] LaneAdjustments =
        {
            new(1f, 0f), new(0.85f, 1.5f), new(0.85f, -1.6f), new(0.65f, 2.5f),
            new(0.65f, -2f), new(0.9f, -3.5f), new(0.95f, 3.5f), new(1.2f, 0f)
        };

        // The first four positions place both lead groups; the rest add support as the run advances.
        // Coordinates are metres to the right and ahead of the authored enemy centre.
        private static readonly FormationPosition[][] Patterns =
        {
            // A close attack on one flank, then ranged pressure from the opposite side.
            new FormationPosition[]
            {
                new( 4.4f, -2.8f, 1, Pursuers), new( 4.8f,  0.4f, 1, Pursuers),
                new(-4.5f,  1.3f, 2, Shooters), new(-3.7f, -2.8f, 2, Pursuers),
                new( 3.3f,  3.8f, 1, Shooters), new(-4.9f,  4.2f, 2, Blockers),
                new( 1.8f, -1.3f, 1, Blockers), new(-1.9f,  3.5f, 2, Shooters)
            },
            // Diagonal firing positions followed by enemies that push the hero out of cover.
            new FormationPosition[]
            {
                new( 4.6f,  3.5f, 1, Shooters), new(-4.4f, -1.8f, 1, Shooters),
                new(-1.8f,  1.8f, 2, Blockers), new( 3.6f, -3.1f, 2, Pursuers),
                new(-3.8f,  4.0f, 1, Shooters), new( 4.9f,  0.5f, 2, Shooters),
                new( 1.4f,  4.2f, 1, Blockers), new(-4.3f,  0.7f, 2, Pursuers)
            },
            // A fast group near the entry drives the hero towards later ranged positions.
            new FormationPosition[]
            {
                new(-2.1f, -4.3f, 1, Pursuers), new( 2.4f, -3.4f, 1, Pursuers),
                new( 3.5f,  3.6f, 2, Shooters), new(-4.8f,  2.8f, 2, Blockers),
                new(-4.8f, -0.2f, 1, Pursuers), new( 4.9f,  0.7f, 2, Pursuers),
                new( 1.1f, -0.5f, 1, Blockers), new(-1.0f,  4.4f, 2, Shooters)
            },
            // The front splits first, then the two shoulders close in behind it.
            new FormationPosition[]
            {
                new( 2.5f,  1.6f, 1, Blockers), new(-2.5f,  2.4f, 1, Blockers),
                new( 4.5f, -2.7f, 2, Pursuers), new(-4.5f, -2.9f, 2, Pursuers),
                new( 4.8f,  3.6f, 1, Shooters), new(-4.8f,  0.9f, 2, Shooters),
                new(-1.1f,  4.7f, 1, Shooters), new( 4.7f,  0.3f, 2, Blockers)
            }
        };

        internal static List<NightmareReinforcement> Build(
            RoomData room, WaveData wave, EnemiesDatabase database, int seed, int absoluteWave,
            out NightmareFormationPattern pattern, Vector3? secondaryBossPosition = null)
        {
            var random = new System.Random(unchecked(seed * 397 ^ absoluteWave * 16777619));
            int index = Mathf.Max(0, absoluteWave - 1);
            int pairIndex = index / 2;
            // Swap order inside each pair so successive rooms differ and all four patterns still appear.
            var pairRandom = new System.Random(unchecked(seed * 31 ^ pairIndex * 16777619));
            int orderInPair = (index + pairRandom.Next(2)) % 2;
            uint patternOffset = (uint)(pairIndex % 2 * 2 + orderInPair);
            pattern = (NightmareFormationPattern)(((uint)seed % PatternCount + patternOffset) % PatternCount);
            var reinforcements = new List<NightmareReinforcement>(8);
            if (room == null || database == null || wave?.EnemySpawns == null || wave.EnemySpawns.Count == 0)
                return reinforcements;

            var authoredPositions = new List<Vector3>(wave.EnemySpawns.Count);
            var encounterCentre = Vector3.zero;
            bool bossWave = false;
            foreach (var spawn in wave.EnemySpawns)
            {
                if (spawn?.TransformData == null) continue;

                var position = spawn.TransformData.Position;
                authoredPositions.Add(position);
                encounterCentre += position;
                bossWave |= database.GetEnemy(spawn.EnemyType)?.IsBoss == true;
            }
            if (authoredPositions.Count == 0) return reinforcements;

            encounterCentre /= authoredPositions.Count;
            Vector3 entry = room.PlayerSpawnPoint;
            Vector3 forward = encounterCentre - entry;
            forward.y = 0f;
            float depth = forward.magnitude;
            forward = depth > 1f ? forward / depth : Vector3.forward;
            Vector3 lateral = Vector3.Cross(Vector3.up, forward) * (random.Next(2) == 0 ? 1f : -1f);
            Vector3 centre = entry + forward * Mathf.Clamp(depth, 6.5f, 14f);
            centre.y = encounterCentre.y;

            var path = new NavMeshPath();
            var formation = Patterns[(int)pattern];
            int size = bossWave ? 4 : Mathf.Clamp(6 + absoluteWave / 12 - authoredPositions.Count / 8, 4, 8);
            float pulseOne = 3.1f + (float)random.NextDouble() * 0.35f;
            float pulseTwo = 6.2f + (float)random.NextDouble() * 0.55f;
            int pulseOneCount = 0;
            int pulseTwoCount = 0;

            foreach (var slot in formation)
            {
                bool firstPulse = slot.Pulse == 1;
                int pulseCount = firstPulse ? pulseOneCount : pulseTwoCount;
                int pulseCapacity = firstPulse ? (size + 1) / 2 : size / 2;
                if (pulseCount >= pulseCapacity) continue;

                int firstType = random.Next(slot.Types.Length);
                for (int offset = 0; offset < slot.Types.Length; offset++)
                {
                    EnemyType type = slot.Types[(firstType + offset) % slot.Types.Length];
                    var enemy = database.GetEnemy(type);
                    if (enemy == null || enemy.IsBoss || enemy.Prefab == null ||
                        !enemy.Prefab.TryGetComponent<NavMeshAgent>(out var agent)) continue;

                    var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                    if (!NavMesh.SamplePosition(entry + forward * 1.25f, out var entryHit, 1.75f, filter) &&
                        !NavMesh.SamplePosition(entry + forward * 3.5f, out entryHit, 1.75f, filter))
                        continue;

                    if (!TryPlace(slot, centre, lateral, forward, entry, entryHit.position, filter, path,
                        authoredPositions, reinforcements, secondaryBossPosition, out Vector3 position)) continue;

                    float delay = (firstPulse ? pulseOne : pulseTwo) + 0.12f * pulseCount;
                    Vector3 towardEntry = entry - position;
                    towardEntry.y = 0f;
                    reinforcements.Add(new NightmareReinforcement(
                        type, position, Quaternion.LookRotation(towardEntry), delay));
                    if (firstPulse) pulseOneCount++;
                    else pulseTwoCount++;
                    break;
                }
            }

            return reinforcements;
        }

        private static bool TryPlace(
            FormationPosition slot, Vector3 centre, Vector3 lateral, Vector3 forward, Vector3 entry, Vector3 navEntry,
            NavMeshQueryFilter filter, NavMeshPath path, List<Vector3> authoredPositions,
            List<NightmareReinforcement> reinforcements, Vector3? secondaryBossPosition, out Vector3 position)
        {
            // Try the assigned lane first. Shift along the same flank to avoid obstacles.
            foreach (var adjustment in LaneAdjustments)
            {
                Vector3 candidate = centre + lateral * (slot.Lateral * adjustment.x) + forward * (slot.Forward + adjustment.y);
                if (!NavMesh.SamplePosition(candidate, out var hit, 0.85f, filter) ||
                    FlatDistanceSquared(hit.position, entry) < EntryClearance * EntryClearance) continue;

                if (secondaryBossPosition.HasValue &&
                    FlatDistanceSquared(hit.position, secondaryBossPosition.Value) < BossClearance * BossClearance) continue;

                if (authoredPositions.Exists(other => FlatDistanceSquared(hit.position, other) < SpawnClearance * SpawnClearance) ||
                    reinforcements.Exists(other => FlatDistanceSquared(hit.position, other.Position) < SpawnClearance * SpawnClearance)) continue;

                if (!NavMesh.CalculatePath(navEntry, hit.position, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                    continue;

                position = hit.position;
                return true;
            }

            position = default;
            return false;
        }

        private static float FlatDistanceSquared(Vector3 first, Vector3 second)
        {
            Vector3 difference = first - second;
            difference.y = 0f;
            return difference.sqrMagnitude;
        }

        private readonly struct FormationPosition
        {
            internal float Lateral { get; }
            internal float Forward { get; }
            internal int Pulse { get; }
            internal EnemyType[] Types { get; }

            internal FormationPosition(float lateral, float forward, int pulse, EnemyType[] types)
            {
                Lateral = lateral;
                Forward = forward;
                Pulse = pulse;
                Types = types;
            }
        }
    }
}
