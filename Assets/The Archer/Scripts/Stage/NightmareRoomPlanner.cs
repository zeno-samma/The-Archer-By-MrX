using System;
using System.Collections.Generic;
using MrX.Enemy;
using UnityEngine;

namespace MrX
{
    internal static class NightmareRoomPlanner
    {
        private const int BossRoomsPerCycle = 3;
        private const int MinRoomsBetweenBosses = 7;
        private const int MaxRoomsBetweenBosses = 9;
        private const int DuoChancePercent = 25;
        private const EnemyType DuoPrimary = EnemyType.Cactus;
        private const EnemyType DuoSecondary = EnemyType.SkeletonWarrior;

        internal static NightmareRoomPlan Create(StageDatabase stages, StageSave progress, EnemiesDatabase enemies, int seed)
        {
            if (stages?.Stages == null || progress == null || enemies == null || seed <= 0) return null;

            var normal = new List<NightmareRoomReference>();
            var bosses = new List<NightmareRoomReference>();
            var eligible = new List<StageData>();
            foreach (var stage in stages.Stages)
                if (stage != null && stage.UsesDifficulties && !string.IsNullOrEmpty(stage.StageId) &&
                    progress.IsStageUnlocked(stage))
                    eligible.Add(stage);

            eligible.Sort((first, second) => string.CompareOrdinal(first.StageId, second.StageId));
            foreach (var stage in eligible)
                Collect(stage, enemies, normal, bosses);

            if (normal.Count == 0 || bosses.Count == 0) return null;
            return BuildCycle(seed, 0, normal.ToArray(), bosses.ToArray(), Array.Empty<int>(), Array.Empty<int>(), null);
        }

        internal static NightmareRoomPlan Next(NightmareRoomPlan previous)
        {
            if (previous == null || !previous.HasValidShape || previous.Cycle == int.MaxValue) return null;
            var lastEntry = previous.Entries[previous.Entries.Length - 1];
            return BuildCycle(previous.Seed, previous.Cycle + 1, previous.NormalPool, previous.BossPool,
                previous.NormalDeck, previous.BossDeck, previous.BossPool[lastEntry.PoolIndex].PrimaryBoss);
        }

        private static void Collect(StageData stage, EnemiesDatabase enemies, List<NightmareRoomReference> normal,
            List<NightmareRoomReference> bosses)
        {
            for (int roomIndex = 0; roomIndex < stage.RoomsCount; roomIndex++)
            {
                var room = stage.GetRoom(roomIndex);
                if (!NightmareRoomReference.HasEnvironment(room)) continue;
                for (int waveIndex = 0; waveIndex < room.Waves.Length; waveIndex++)
                {
                    var wave = room.Waves[waveIndex];
                    if (!NightmareRoomReference.HasCombat(wave)) continue;

                    bool valid = true;
                    EnemyType? boss = null;
                    foreach (var spawn in wave.EnemySpawns)
                    {
                        var enemy = enemies.GetEnemy(spawn.EnemyType);
                        if (enemy?.Prefab == null || (enemy.IsBoss && boss.HasValue))
                        {
                            valid = false;
                            break;
                        }

                        if (enemy.IsBoss) boss = spawn.EnemyType;
                    }

                    if (!valid) continue;
                    var candidate = new NightmareRoomReference(stage, roomIndex, waveIndex, boss);
                    (boss.HasValue ? bosses : normal).Add(candidate);
                }
            }
        }

        private static NightmareRoomPlan BuildCycle(int seed, int cycle, NightmareRoomReference[] normalPool,
            NightmareRoomReference[] bossPool, int[] normalRemaining, int[] bossRemaining, EnemyType? lastBoss)
        {
            var random = new System.Random(unchecked(seed ^ (cycle * 16777619)));
            var normalDeck = new List<int>(normalRemaining);
            var bossDeck = new List<int>(bossRemaining);
            var entries = new List<NightmareRoomEntry>(BossRoomsPerCycle * MaxRoomsBetweenBosses);
            var seenStages = new HashSet<string>(StringComparer.Ordinal);
            int duoArenaIndex = Array.Exists(bossPool, room => room.PrimaryBoss == DuoSecondary)
                ? Array.FindIndex(bossPool, room => room.PrimaryBoss == DuoPrimary) : -1;

            for (int bossRoom = 0; bossRoom < BossRoomsPerCycle; bossRoom++)
            {
                int roomsUntilBoss = random.Next(MinRoomsBetweenBosses, MaxRoomsBetweenBosses + 1);
                int previousNormal = -1;
                seenStages.Clear();
                for (int room = 1; room < roomsUntilBoss; room++)
                {
                    RefillDeck(normalDeck, normalPool.Length, random);
                    int position = normalDeck.FindLastIndex(index => !seenStages.Contains(normalPool[index].StageId));
                    if (position < 0 && previousNormal >= 0)
                        position = normalDeck.FindLastIndex(index => normalPool[index].StageId != normalPool[previousNormal].StageId);
                    if (position < 0 && normalDeck[^1] == previousNormal)
                        position = normalDeck.FindLastIndex(index => index != previousNormal);
                    previousNormal = Draw(normalDeck, position);
                    seenStages.Add(normalPool[previousNormal].StageId);
                    entries.Add(new NightmareRoomEntry(previousNormal, false));
                }

                // The curated duo is its own encounter, so its odds do not depend on the solo boss deck.
                if (duoArenaIndex >= 0 && (cycle > 0 || bossRoom > 0) && random.Next(100) < DuoChancePercent)
                {
                    bossDeck.Remove(duoArenaIndex);
                    entries.Add(new NightmareRoomEntry(duoArenaIndex, true, DuoSecondary));
                    lastBoss = DuoPrimary;
                    continue;
                }

                RefillDeck(bossDeck, bossPool.Length, random);
                int bossPosition = bossDeck.FindLastIndex(index => bossPool[index].PrimaryBoss != lastBoss);
                int sourceIndex = Draw(bossDeck, bossPosition);
                entries.Add(new NightmareRoomEntry(sourceIndex, true));
                lastBoss = bossPool[sourceIndex].PrimaryBoss;
            }

            return new NightmareRoomPlan(seed, cycle, normalPool, bossPool, normalDeck.ToArray(), bossDeck.ToArray(), entries.ToArray());
        }

        private static void RefillDeck(List<int> deck, int size, System.Random random)
        {
            if (deck.Count > 0) return;
            for (int index = 0; index < size; index++)
                deck.Add(index);

            for (int index = deck.Count - 1; index > 0; index--)
            {
                int other = random.Next(index + 1);
                (deck[index], deck[other]) = (deck[other], deck[index]);
            }
        }

        private static int Draw(List<int> deck, int position = -1)
        {
            if (position < 0) position = deck.Count - 1;
            int drawn = deck[position];
            deck.RemoveAt(position);
            return drawn;
        }

        internal static bool ValidateCadence(NightmareRoomEntry[] entries, int cycle)
        {
            int previousBoss = -1;
            int bosses = 0;
            for (int index = 0; index < entries.Length; index++)
            {
                var entry = entries[index];
                if (entry.SecondaryBoss.HasValue &&
                    (!entry.IsBoss || entry.SecondaryBoss != DuoSecondary || (cycle == 0 && bosses == 0))) return false;
                if (!entry.IsBoss) continue;
                int interval = index - previousBoss;
                if (interval < MinRoomsBetweenBosses || interval > MaxRoomsBetweenBosses) return false;
                previousBoss = index;
                bosses++;
            }
            return bosses == BossRoomsPerCycle && previousBoss == entries.Length - 1;
        }

        internal static bool ValidateDuo(NightmareRoomReference source, NightmareRoomReference[] bossPool) =>
            source.PrimaryBoss == DuoPrimary && Array.Exists(bossPool, room => room.PrimaryBoss == DuoSecondary);
    }

    [Serializable]
    internal sealed class NightmareRoomPlan
    {
        private const int CurrentVersion = 1;

        [SerializeField] private int version;
        [SerializeField] private int seed;
        [SerializeField] private int cycle;
        [SerializeField] private NightmareRoomReference[] normalPool;
        [SerializeField] private NightmareRoomReference[] bossPool;
        [SerializeField] private int[] normalDeck;
        [SerializeField] private int[] bossDeck;
        [SerializeField] private NightmareRoomEntry[] entries;

        internal int Seed => seed;
        internal int Cycle => cycle;
        internal int Count => entries?.Length ?? 0;
        internal NightmareRoomReference[] NormalPool => normalPool;
        internal NightmareRoomReference[] BossPool => bossPool;
        internal int[] NormalDeck => normalDeck;
        internal int[] BossDeck => bossDeck;
        internal NightmareRoomEntry[] Entries => entries;

        internal NightmareRoomPlan(int seed, int cycle, NightmareRoomReference[] normalPool, NightmareRoomReference[] bossPool,
            int[] normalDeck, int[] bossDeck, NightmareRoomEntry[] entries)
        {
            version = CurrentVersion;
            this.seed = seed;
            this.cycle = cycle;
            this.normalPool = normalPool;
            this.bossPool = bossPool;
            this.normalDeck = normalDeck;
            this.bossDeck = bossDeck;
            this.entries = entries;
        }

        internal bool HasValidShape
        {
            get
            {
                if (version != CurrentVersion || seed <= 0 || cycle < 0 || (normalPool?.Length ?? 0) == 0 ||
                    (bossPool?.Length ?? 0) == 0 || entries == null ||
                    !ValidateDeck(normalDeck, normalPool.Length) || !ValidateDeck(bossDeck, bossPool.Length) ||
                    !NightmareRoomPlanner.ValidateCadence(entries, cycle)) return false;

                foreach (var room in normalPool)
                    if (room == null || room.PrimaryBoss.HasValue) return false;
                foreach (var room in bossPool)
                    if (room == null || !room.PrimaryBoss.HasValue) return false;
                foreach (var entry in entries)
                {
                    var pool = entry.IsBoss ? bossPool : normalPool;
                    if (entry.PoolIndex < 0 || entry.PoolIndex >= pool.Length ||
                        (entry.SecondaryBoss.HasValue && !NightmareRoomPlanner.ValidateDuo(pool[entry.PoolIndex], bossPool)))
                        return false;
                }
                return true;
            }
        }

        internal bool TryResolve(StageDatabase stages, out NightmareRoomEncounter[] encounters)
        {
            encounters = null;
            if (stages?.Stages == null || !HasValidShape) return false;

            var activeStages = new Dictionary<string, StageData>(StringComparer.Ordinal);
            foreach (var stage in stages.Stages)
            {
                if (stage == null || string.IsNullOrEmpty(stage.StageId)) continue;
                if (!activeStages.TryAdd(stage.StageId, stage)) return false;
            }

            // Validate the frozen pools so changing a referenced layout cannot change a later cycle after reloading.
            if (!TryResolvePool(normalPool, activeStages, out var normalRooms) ||
                !TryResolvePool(bossPool, activeStages, out var bossRooms)) return false;

            encounters = new NightmareRoomEncounter[entries.Length];
            for (int index = 0; index < encounters.Length; index++)
            {
                var entry = entries[index];
                var source = (entry.IsBoss ? bossRooms : normalRooms)[entry.PoolIndex];
                encounters[index] = new NightmareRoomEncounter(source.Stage, source.Reference, source.Room, source.Wave,
                    entry.SecondaryBoss);
            }
            return true;
        }

        private static bool TryResolvePool(NightmareRoomReference[] references, Dictionary<string, StageData> stages,
            out (StageData Stage, NightmareRoomReference Reference, RoomData Room, WaveData Wave)[] resolved)
        {
            resolved = new (StageData, NightmareRoomReference, RoomData, WaveData)[references.Length];
            for (int index = 0; index < references.Length; index++)
            {
                var reference = references[index];
                if (!reference.TryResolve(stages, out var stage, out var room, out var wave)) return false;
                resolved[index] = (stage, reference, room, wave);
            }
            return true;
        }

        private static bool ValidateDeck(int[] deck, int size)
        {
            if (deck == null || deck.Length > size) return false;
            var indices = new HashSet<int>();
            foreach (int index in deck)
                if (index < 0 || index >= size || !indices.Add(index)) return false;
            return true;
        }
    }

    [Serializable]
    internal sealed class NightmareRoomReference
    {
        [SerializeField] private string stageId;
        [SerializeField] private int layoutRevision;
        [SerializeField] private int roomIndex;
        [SerializeField] private int waveIndex;
        [SerializeField] private int signature;
        [SerializeField] private bool hasBoss;
        [SerializeField] private EnemyType primaryBoss;

        internal string StageId => stageId;
        internal int RoomIndex => roomIndex;
        internal int WaveIndex => waveIndex;
        internal EnemyType? PrimaryBoss => hasBoss ? primaryBoss : (EnemyType?)null;

        internal NightmareRoomReference(StageData stage, int roomIndex, int waveIndex, EnemyType? boss)
        {
            stageId = stage.StageId;
            layoutRevision = stage.LayoutRevision;
            this.roomIndex = roomIndex;
            this.waveIndex = waveIndex;
            hasBoss = boss.HasValue;
            primaryBoss = boss.GetValueOrDefault();
            var room = stage.GetRoom(roomIndex);
            signature = GetSignature(room, room.Waves[waveIndex]);
        }

        internal bool TryResolve(Dictionary<string, StageData> stages, out StageData stage, out RoomData room, out WaveData wave)
        {
            stage = null;
            room = null;
            wave = null;
            if (string.IsNullOrEmpty(stageId) || !stages.TryGetValue(stageId, out stage) ||
                !stage.TryGetRunLayout(layoutRevision, out var layout) || roomIndex < 0 || roomIndex >= layout.RoomsCount)
                return false;
            room = layout.GetRoom(roomIndex);
            if (!HasEnvironment(room) || waveIndex < 0 || waveIndex >= room.Waves.Length) return false;
            wave = room.Waves[waveIndex];
            return HasCombat(wave) && GetSignature(room, wave) == signature &&
                (!hasBoss || wave.EnemySpawns.Exists(spawn => spawn.EnemyType == primaryBoss));
        }

        internal static bool HasEnvironment(RoomData room)
        {
            if (room?.Waves == null || room.Prefabs == null || room.Prefabs.Length == 0) return false;
            foreach (var prefab in room.Prefabs)
                if (prefab?.Prefab == null || prefab.TransformData == null) return false;
            return true;
        }

        internal static bool HasCombat(WaveData wave)
        {
            if (wave?.EnemySpawns == null || wave.EnemySpawns.Count == 0 || wave.ChestSpawns?.Count != 0 ||
                wave.Rewards == null) return false;
            foreach (var spawn in wave.EnemySpawns)
                if (spawn?.TransformData == null) return false;
            return true;
        }

        private static int GetSignature(RoomData room, WaveData wave)
        {
            // Hash stable authored values, never Unity's per-process object IDs.
            int hash = unchecked((int)2166136261);
            Add(ref hash, room.Prefabs.Length);
            foreach (var prefab in room.Prefabs)
            {
                Add(ref hash, prefab.Prefab.name);
                Add(ref hash, prefab.TransformData);
            }
            Add(ref hash, room.PlayerSpawnPoint);
            Add(ref hash, (int)room.CameraMovementType);
            Add(ref hash, room.CameraConfinementPolygon?.Length ?? -1);
            if (room.CameraConfinementPolygon != null)
                foreach (var point in room.CameraConfinementPolygon)
                {
                    Add(ref hash, point.x);
                    Add(ref hash, point.y);
                }
            Add(ref hash, wave.EnemySpawns.Count);
            foreach (var spawn in wave.EnemySpawns)
            {
                Add(ref hash, (int)spawn.EnemyType);
                Add(ref hash, spawn.TransformData);
            }
            return hash;
        }

        private static void Add(ref int hash, TransformData transform)
        {
            Add(ref hash, transform.Position);
            Add(ref hash, transform.Rotation.x);
            Add(ref hash, transform.Rotation.y);
            Add(ref hash, transform.Rotation.z);
            Add(ref hash, transform.Rotation.w);
            Add(ref hash, transform.LocalScale);
        }

        private static void Add(ref int hash, Vector3 vector)
        {
            Add(ref hash, vector.x);
            Add(ref hash, vector.y);
            Add(ref hash, vector.z);
        }

        private static void Add(ref int hash, string value)
        {
            Add(ref hash, value.Length);
            foreach (char character in value)
                Add(ref hash, (int)character);
        }

        private static void Add(ref int hash, float value) => Add(ref hash, BitConverter.SingleToInt32Bits(value));
        private static void Add(ref int hash, int value) => hash = unchecked((hash ^ value) * 16777619);
    }

    [Serializable]
    internal struct NightmareRoomEntry
    {
        [SerializeField] private int poolIndex;
        [SerializeField] private bool isBoss;
        [SerializeField] private bool hasSecondaryBoss;
        [SerializeField] private EnemyType secondaryBoss;

        internal int PoolIndex => poolIndex;
        internal bool IsBoss => isBoss;
        internal EnemyType? SecondaryBoss => hasSecondaryBoss ? secondaryBoss : (EnemyType?)null;

        internal NightmareRoomEntry(int poolIndex, bool isBoss, EnemyType? secondaryBoss = null)
        {
            this.poolIndex = poolIndex;
            this.isBoss = isBoss;
            hasSecondaryBoss = secondaryBoss.HasValue;
            this.secondaryBoss = secondaryBoss.GetValueOrDefault();
        }
    }

    internal sealed class NightmareRoomEncounter
    {
        internal RoomData Room { get; }
        internal StageData SourceStage { get; }
        internal int SourceRoomIndex { get; }
        internal int SourceWaveIndex { get; }
        internal EnemyType? PrimaryBoss { get; }
        internal EnemyType? SecondaryBoss { get; }

        internal NightmareRoomEncounter(StageData stage, NightmareRoomReference reference, RoomData sourceRoom,
            WaveData sourceWave, EnemyType? secondaryBoss)
        {
            Room = new EncounterRoom(sourceRoom, sourceWave);
            SourceStage = stage;
            SourceRoomIndex = reference.RoomIndex;
            SourceWaveIndex = reference.WaveIndex;
            PrimaryBoss = reference.PrimaryBoss;
            SecondaryBoss = secondaryBoss;
        }

        private sealed class EncounterRoom : RoomData
        {
            internal EncounterRoom(RoomData source, WaveData wave)
            {
                prefabs = (PrefabData[])source.Prefabs.Clone();
                waves = new[] { wave.CopyForNightmare() };
                playerSpawnPoint = source.PlayerSpawnPoint;
                roomMusic = source.RoomMusic;
                firstWaveStartDelay = source.FirstWaveStartDelay;
                delayBetweenWaves = source.DelayBetweenWaves;
                delayBeforeExitSpawn = source.DelayBeforeExitSpawn;
                cameraMovementType = source.CameraMovementType;
                cameraConfinementPolygon = source.CameraConfinementPolygon != null
                    ? (Vector2[])source.CameraConfinementPolygon.Clone() : null;
            }
        }
    }
}
