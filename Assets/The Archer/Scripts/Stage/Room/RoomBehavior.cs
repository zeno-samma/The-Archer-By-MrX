using MrX.Easing;
using MrX.Enemy;
using MrX.Extensions;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace MrX
{
    public class RoomBehavior : MonoBehaviour
    {
        private static readonly Vector3[] NightmarePartnerOffsets =
        {
            new Vector3(2.35f, 0, 4.2f), new Vector3(-2.35f, 0, 4.2f),
            new Vector3(2.35f, 0, 5.5f), new Vector3(-2.35f, 0, 5.5f),
            new Vector3(0, 0, 5.5f)
        };

        protected List<RoomExitBehavior> exits = new List<RoomExitBehavior>();
        protected List<EnemyBehavior> aliveEnemies = new List<EnemyBehavior>();
        // The summoner owns the wave rewards and completion. Its summons also participate in combat targeting.
        private readonly HashSet<EnemyBehavior> summonedTargets = new HashSet<EnemyBehavior>();
        protected List<ChestBehavior> chests = new List<ChestBehavior>();
        private int dailyEnemiesDefeatedThisLoad;
        private int dailyBossesDefeatedThisLoad;

        public UnityAction onEnemyDefeated;
        public UnityAction onAllEnemiesDefeated;

        public event UnityAction onWaveStarted;
        public event UnityAction onWaveEnded;

        public event UnityAction onRoomStarted;
        public event UnityAction onRoomEnded;
        public event UnityAction<EnemyData> onBossfightStarted;

        public RoomData RoomData { get; protected set; }
        public WaveData CurrentWave => StageController.RoomsShuffler.GetActiveWaveData();
        public int CurrentWaveIndex { get => ContinuePlayingSave.ActiveWaveId; protected set => ContinuePlayingSave.ActiveWaveId = value; }

        public int AliveEnemiesCount => aliveEnemies.Count;
        internal int ActiveBossCount { get; private set; }

        private void TrackSpawnedEnemy(EnemyBehavior enemy)
        {
            aliveEnemies.Add(enemy);
            // The boss intro and spawn warning precede actual combat.
            if (!enemy.Data.IsBoss || !StageController.HasCampaignTimer) return;
            ActiveBossCount++;
            if (StageController.IsTowerRun) StageController.StartTowerFloor(enemy.Data.EnemyType);
            else enemy.BeginTimedBossFight(ContinuePlayingSave);
        }

        internal void CheckBossRage()
        {
            foreach (var enemy in aliveEnemies)
                if (enemy.Data.IsBoss) enemy.CheckBossRage();
        }

        internal EnemyData NightmarePartner { get; private set; }
        private Vector3 nightmarePartnerPosition;
        private Quaternion nightmarePartnerRotation;
        private EnemyBehavior deferredBossDrop;
        private NightmarePressure nightmarePressure;
        private const float ReinforcementWarningDuration = 1.25f;
        public bool IsLoaded { get; protected set; } = false;
        public bool WaitForLevelUpToEnd { get; protected set; } = false;

        public event UnityAction OnExitSpawned;
        protected WaitUntilTrue waitForAbilitySelectorClosed = new WaitUntilTrue();

        protected ContinuePlayingSave ContinuePlayingSave { get; set; }

        public float RoomId = 0f; // ID cho phiên đếm thời gian

        protected virtual void Awake()
        {
            StageController.RegisterRoom(this);

            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
        }

        private void OnDisable()
        {
            nightmarePressure?.Stop();
            foreach (var target in summonedTargets)
            {
                if (target != null) target.UnsubscribeOnDefeat(OnSummonedTargetDefeated);
            }
            summonedTargets.Clear();
        }

        #region Init

        public virtual void Init(RoomData roomData, int waveIndex, bool waitForAbilitySelector, bool loadShuffle, bool loadWithoutEnemies)
        {
            RoomData = roomData;
            waveEnemyCount = 0;

            SpawnRoomPrefabs();
            InitExits();

            if (waveIndex == -1)
            {
                CurrentWaveIndex = 0;
            }
            else
            {
                if (loadShuffle)
                {
                    CurrentWaveIndex = waveIndex;
                }
                else
                {
                    // We shuffeled waves, need to find the correct one
                    var startingWave = RoomData.Waves[waveIndex];

                    CurrentWaveIndex = StageController.RoomsShuffler.GetRealWaveIndex(RoomData, startingWave);
                }
            }

            StartCoroutine(LoadWaveCoroutine(waitForAbilitySelector, loadWithoutEnemies));

            IsLoaded = true;

            onRoomStarted?.Invoke();//nghĩa là khi bắt đầu phòng, sẽ gọi sự kiện onRoomStarted, có thể dùng để thực hiện các hành động khi phòng bắt đầu, ví dụ như hiển thị thông báo, phát nhạc nền, hoặc các hiệu ứng khác.
            RoomId++;
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            RunTelemetry.BeginRoom(StageController.NightmareRoomCompletion ?? (StageController.CurrentRoomIndex + 1),
                CurrentWave.Icon != null ? CurrentWave.Icon.name : "Unknown");
#endif
        }

        protected virtual void OnAbilitySelectorClosed()
        {
            StageController.GameScreen.AbiltiesSelector.onClosed -= OnAbilitySelectorClosed;
            waitForAbilitySelectorClosed.Complete();
        }

        protected virtual IEnumerator LoadWaveCoroutine(bool waitForAbilitySelector, bool skipEnemies = false)
        {
            if (waitForAbilitySelector)
            {
                StageController.GameScreen.AbiltiesSelector.onClosed += OnAbilitySelectorClosed;
                waitForAbilitySelectorClosed.Reset();
                yield return waitForAbilitySelectorClosed;
            }

            yield return new WaitForSeconds(RoomData.FirstWaveStartDelay);
            if (StageController.IsTutorial)
            {
                yield return WheelTrackTrial.WaitForMarker();
                if (StageController.IsResultFinalized) yield break;
            }

            // Mixed rooms can change the walkable geometry at every transition.
            if (StageController.IsNightmareAssault && !skipEnemies)
            {
                while (StageController.NavigationManager.IsRecalculating && !StageController.IsResultFinalized)
                    yield return null;
                if (StageController.IsResultFinalized) yield break;
            }

            LoadWave(skipEnemies);
        }

        protected virtual void SpawnRoomPrefabs()
        {
            for (int i = 0; i < RoomData.Prefabs.Length; i++)
            {
                var prefabData = RoomData.Prefabs[i];

                var prop = StageController.RoomBuilder.GetPooledObject(prefabData.Prefab);
                prefabData.TransformData.ApplyTo(prop.transform);
            }
        }

        protected virtual void InitExits()
        {
            exits.Clear();
            transform.GetComponentsInChildren(exits);

            for (int i = 0; i < exits.Count; i++)
            {
                exits[i].Init(false);
            }
        }

        #endregion

        private int pendingEnemySpawns;
        private int waveEnemyCount;

        /// <summary>False between two waves, until the enemies of the new wave are placed.</summary>
        internal bool IsWaveSpawned => waveEnemyCount > 0;

        /// <summary>Defeated part of the current wave, from 0 to 1. Summoned enemies can lower it.</summary>
        internal float WaveCleared => waveEnemyCount > 0
            ? Mathf.Clamp01(1f - (aliveEnemies.Count + pendingEnemySpawns) / (float)waveEnemyCount) : 0f;

        /// <summary>Defeated part of the whole room, from 0 to 1.</summary>
        internal float RoomCleared => (CurrentWaveIndex + WaveCleared) / RoomData.Waves.Length;

        public void LoadWave(bool skipEnemies = false)
        {
            nightmarePressure?.Stop();
            NightmarePartner = null;
            deferredBossDrop = null;
            WuxingEncounter.EndEncounter();
            var secondaryBoss = StageController.NightmareSecondaryBoss;
            if (!skipEnemies && (CurrentWave.UseWuxingBoss || secondaryBoss.HasValue))
            {
                for (int i = 0; i < CurrentWave.EnemySpawns.Count; i++)
                {
                    var spawn = CurrentWave.EnemySpawns[i];
                    var enemy = StageController.EnemiesSpawner.EnemiesDatabase.GetEnemy(spawn.EnemyType);
                    if (enemy == null || !enemy.IsBoss) continue;

                    if (secondaryBoss.HasValue) PrepareNightmarePartner(spawn, secondaryBoss.Value);
                    bool showPreview = StageController.CurrentDifficulty == StageDifficulty.Hard;
                    if (NightmarePartner != null || CurrentWave.UseWuxingBoss)
                        WuxingEncounter.BeginEncounter(spawn.EnemyType, i, showPreview, NightmarePartner?.EnemyType);
                    if (WuxingEncounter.IsPreviewing)
                    {
                        StartCoroutine(WaitForWuxingPreview());
                        return;
                    }
                    break;
                }
            }

            SpawnWave(skipEnemies);
        }

        private void PrepareNightmarePartner(EnemySpawnData primaryBoss, EnemyType type)
        {
            var partner = StageController.EnemiesSpawner.EnemiesDatabase.GetEnemy(type);
            if (partner == null || !partner.IsBoss || primaryBoss.EnemyType == type || partner.Prefab == null ||
                !partner.Prefab.TryGetComponent<NavMeshAgent>(out var agent)) return;

            var primaryTransform = primaryBoss.TransformData;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            foreach (var offset in NightmarePartnerOffsets)
            {
                var proposed = primaryTransform.Position + primaryTransform.Rotation * offset;
                if (!NavMesh.SamplePosition(proposed, out var hit, 0.75f, filter)) continue;
                if ((RoomData.PlayerSpawnPoint - hit.position).sqrMagnitude < 9f) continue;
                if (CurrentWave.EnemySpawns.Exists(spawn => (spawn.TransformData.Position - hit.position).sqrMagnitude < 2.25f)) continue;

                NightmarePartner = partner;
                nightmarePartnerPosition = hit.position;
                nightmarePartnerRotation = primaryTransform.Rotation;
                return;
            }
            Debug.LogWarning($"[Nightmare] No valid spawn position for {type} in the duo room; using its primary boss.");
        }

        private IEnumerator WaitForWuxingPreview()
        {
            yield return new WaitUntil(() => !StageController.GameScreen.HasAnyOpenedPage());
            if (StageController.IsResultFinalized) yield break;

            StageController.GameScreen.ShowWuxingPreview();
            yield return new WaitUntil(() => !WuxingEncounter.IsPreviewing || StageController.IsResultFinalized);
            if (!StageController.IsResultFinalized) SpawnWave(false);
        }

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        // Counting enemies for the CSV must never affect the actual spawn list.
        private void RecordWaveTelemetry(bool skipEnemies, int enemyCount, EnemiesDatabase enemiesDatabase,
            List<NightmareReinforcement> reinforcements, NightmareFormationPattern pattern)
        {
            var wave = CurrentWave;
            var enemyCounts = new Dictionary<string, int>();
            var bossTypes = new List<string>();

            void CountEnemy(string type)
            {
                enemyCounts[type] = enemyCounts.TryGetValue(type, out int count) ? count + 1 : 1;
            }

            foreach (var spawn in wave.EnemySpawns)
            {
                string type = spawn.EnemyType.ToString();
                CountEnemy(type);
                if (!skipEnemies && enemiesDatabase.GetEnemy(spawn.EnemyType)?.IsBoss == true)
                    bossTypes.Add(type);
            }

            if (NightmarePartner != null)
            {
                string type = NightmarePartner.EnemyType.ToString();
                CountEnemy(type);
                bossTypes.Add(type);
            }

            string waveType = wave.Icon != null ? wave.Icon.name : "Unknown";
            if (reinforcements != null)
            {
                waveType += $"|NightmareAssault:{pattern}";
                foreach (var reinforcement in reinforcements)
                    CountEnemy(reinforcement.Type.ToString());
            }
            if (StageController.TryGetNightmareRoomOrigin(out _, out int sourceRoom, out int sourceWave))
                waveType += $"|Source:{StageController.CurrentRoomStage.StageName}/{sourceRoom + 1}/{sourceWave + 1}";

            var composition = new List<string>(enemyCounts.Count);
            foreach (var enemy in enemyCounts)
                composition.Add($"{enemy.Key}:{enemy.Value}");

            RunTelemetry.BeginWave(CurrentWaveIndex + 1, waveType, string.Join("|", composition),
                enemyCount, string.Join("|", bossTypes));
        }
#endif

        private void SpawnWave(bool skipEnemies)
        {
            ContinuePlayingSave.CaptureWaveStartMaxHP(StageController.Player.MaxHP);
            dailyEnemiesDefeatedThisLoad = 0;
            dailyBossesDefeatedThisLoad = 0;
            var enemiesDatabase = StageController.EnemiesSpawner.EnemiesDatabase;
            List<NightmareReinforcement> reinforcements = null;
            int absoluteWave = StageController.NightmareRoomCompletion.GetValueOrDefault();
            NightmareFormationPattern pattern = default;
            if (StageController.IsNightmareAssault && !skipEnemies && CurrentWave.EnemySpawns.Count > 0)
            {
                reinforcements = NightmareFormation.Build(RoomData, CurrentWave, enemiesDatabase,
                    StageController.NightmareFormationSeed, absoluteWave, out pattern,
                    NightmarePartner != null ? nightmarePartnerPosition : (Vector3?)null);
            }

            StageController.RecalculateEnemyMultipliers();
            int enemyCount = CurrentWave.EnemySpawns.Count + (NightmarePartner != null ? 1 : 0) + (reinforcements?.Count ?? 0);
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            if (RunTelemetry.Enabled)
                RecordWaveTelemetry(skipEnemies, enemyCount, enemiesDatabase, reinforcements, pattern);
#endif
            pendingEnemySpawns = skipEnemies ? 0 : enemyCount;
            waveEnemyCount = enemyCount;
            WaitForLevelUpToEnd = false;

            if (skipEnemies) StageController.DropManager.RestorePendingBossChests();

            if (!skipEnemies)
            {
                float waveXp = CurrentWave.WaveDropExperience;
                if (CurrentWave.EnemySpawns.Count > 0)
                    waveXp = StageController.ExperienceManager.GetCombatDropXP(waveXp);
                WaitForLevelUpToEnd = StageController.ExperienceManager.WillLevelUp(waveXp);

                EnemyData bossData = null;
                for (int i = 0; i < CurrentWave.EnemySpawns.Count; i++)
                {
                    var spawnData = CurrentWave.EnemySpawns[i];
                    var enemyType = spawnData.EnemyType;
                    var enemyData = enemiesDatabase.GetEnemy(enemyType);

                    EnemySpawnPointBehavior spawn;
                    if (enemyData.IsBoss)
                    {
                        spawn = StageController.EnemiesSpawner.GetBossSpawn();
                        bossData = enemyData;
                    }
                    else
                    {
                        spawn = StageController.EnemiesSpawner.GetSpawn();
                    }

                    spawn.Init(spawnData);

                    spawn.onEnemySpawned += OnEnemySpawned;
                }

                if (NightmarePartner != null)
                {
                    var spawn = StageController.EnemiesSpawner.GetBossSpawn();
                    spawn.InitNightmarePartner(NightmarePartner.EnemyType, nightmarePartnerPosition, nightmarePartnerRotation);
                    spawn.onEnemySpawned += OnEnemySpawned;
                }

                if (bossData != null)
                {
                    onBossfightStarted?.Invoke(bossData);
                }

                if (reinforcements != null)
                {
                    foreach (var reinforcement in reinforcements)
                        StartCoroutine(SpawnNightmareReinforcement(reinforcement));

                    nightmarePressure ??= new NightmarePressure(this);
                    nightmarePressure.StartWave(absoluteWave, bossData != null);
                }
            }

            if (CurrentWave.EnemySpawns.Count == 0 || skipEnemies)
            {
                ContinuePlayingSave.KilledAllEnemies = true;
                if (!HasUnresolvedChests())
                {
                    StartCoroutine(EndWave());
                }
                else
                {
                    onWaveStarted?.Invoke();
                    SpawnChests();
                }
            }
            else
            {
                ContinuePlayingSave.KilledAllEnemies = false;

                onWaveStarted?.Invoke();
            }

            if (CurrentWave.WaveMusic != null)
            {
                GameController.AudioManager.PlayMusic(CurrentWave.WaveMusic, true);
            }
            else if (RoomData.RoomMusic != null)
            {
                GameController.AudioManager.PlayMusic(RoomData.RoomMusic, true);
            }
            else if (StageController.CurrentRoomStage.StageMusic != null)
            {
                GameController.AudioManager.PlayMusic(StageController.CurrentRoomStage.StageMusic, true);
            }
            else
            {
                GameController.AudioManager.PlayMainMusic();
            }
        }

        private IEnumerator SpawnNightmareReinforcement(NightmareReinforcement reinforcement)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, reinforcement.Delay - ReinforcementWarningDuration));
            if (StageController.IsResultFinalized) yield break;

            var spawn = StageController.EnemiesSpawner.GetSpawn();
            spawn.onEnemySpawned += OnEnemySpawned;
            spawn.InitNightmareReinforcement(reinforcement.Type, reinforcement.Position, reinforcement.Rotation,
                ReinforcementWarningDuration);
        }

        protected virtual IEnumerator EndWave()
        {
            nightmarePressure?.Stop();
            WuxingEncounter.EndEncounter();
            int endlessWave = StageController.CurrentEndlessWave;
            bool applyWaveRewards = !ContinuePlayingSave.IsWaveRewardPaid(endlessWave);
            if (applyWaveRewards)
            {
                float recovery = StageController.Player.Stats.GetWaveRecovery(StageController.Player.MaxHP, StageController.StageData.WaveRecoveryFactor);
                if (CurrentWave.EnemySpawns.Count > 0 && recovery > 0)
                    StageController.Player.AddHP(recovery);

                onWaveEnded?.Invoke();
            }
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            RunTelemetry.EndWave();
#endif

            if (CurrentWave.WaveMusic != null)
            {
                if (RoomData.RoomMusic != null)
                {
                    GameController.AudioManager.PlayMusic(RoomData.RoomMusic, true);
                }
                else if (StageController.CurrentRoomStage.StageMusic != null)
                {
                    GameController.AudioManager.PlayMusic(StageController.CurrentRoomStage.StageMusic, true);
                }
                else
                {
                    GameController.AudioManager.PlayMainMusic();
                }
            }

            if (applyWaveRewards)
            {
                GrantWaveRewards();
                if (endlessWave > 0) ContinuePlayingSave.MarkEndlessWavePaid(endlessWave);
                else ContinuePlayingSave.MarkWaveRewardsPaid();
            }

            var xpLevel = StageController.ExperienceManager.XPLevel;
            if (!StageController.DropManager.AllWaveDropPickedUp())
            {
                StageController.DropManager.PickUpAllEndWaveDrop();
                yield return new WaitUntil(() => StageController.DropManager.AllWaveDropPickedUp());
            }

            if (StageController.Room.WaitForLevelUpToEnd && StageController.ExperienceManager.XPLevel == xpLevel)
            {
                var xpDifference = StageController.ExperienceManager.TargetXP - StageController.ExperienceManager.XP;
                if (xpDifference > 0)
                {
                    StageController.ExperienceManager.AddXP(xpDifference);
                }
            }

            if (StageController.DropManager.HasAliveIndicators)
            {
                yield return new WaitUntil(() => !StageController.DropManager.HasAliveIndicators);
            }

            float startWaitingTime = Time.time;
            float nextWaveDelay = CurrentWave.CustomWaveEndDelay < 0 ? RoomData.DelayBetweenWaves : CurrentWave.CustomWaveEndDelay;

            if (WaitForLevelUpToEnd)
            {
                StageController.GameScreen.AbiltiesSelector.onClosed += OnAbilitiesSelectorClosed;
                yield return new WaitUntil(() => !WaitForLevelUpToEnd);
            }

            if (StageController.IsTutorial && CurrentWaveIndex == 0)
            {
                yield return WheelTrackTrial.PickAbility();
                if (StageController.IsResultFinalized) yield break;
            }
            if (StageController.IsTowerRun && CurrentWaveIndex + 1 < RoomData.Waves.Length)
            {
                var view = StageController.GameScreen.GetComponentInChildren<UI.MayaTowerView>(true);
                if (view) yield return view.ShowProgress(StageController.StageData, CurrentWaveIndex + 1);
                if (StageController.IsResultFinalized) yield break;
            }
            if (endlessWave > 0) ContinuePlayingSave.RecordEndlessWaveCleared(endlessWave);
            if (CurrentWaveIndex >= RoomData.Waves.Length - 1)
            {
                StartCoroutine(ShowExitsOrLoadNextRoom());
            }
            else
            {
                WaveData nextWave = null;
                bool hasContent = false;

                if (CurrentWaveIndex != RoomData.Waves.Length - 1)
                {
                    StageController.GameScreen.WavePanel.Animate();
                }

                waveEnemyCount = 0;
                do
                {
                    CurrentWaveIndex++;

                    nextWave = StageController.RoomsShuffler.GetActiveWaveData();

                    hasContent = nextWave.EnemySpawns.Count + nextWave.ChestSpawns.Count > 0;
                } while (!hasContent && CurrentWaveIndex != RoomData.Waves.Length - 1);

                if (nextWave != null)
                {
                    float delay = Mathf.Max(0f, nextWaveDelay - (Time.time - startWaitingTime));

                    EasingManager.DoAfter(delay, () =>
                    {
                        LoadWave();
                    });
                }
                else
                {
                    StartCoroutine(ShowExitsOrLoadNextRoom());
                }
            }
        }

        private void GrantWaveRewards()
        {
            foreach (var reward in CurrentWave.Rewards)
            {
                int amount = reward.Amount;
                if (amount == 0) continue;
                var currency = GameController.CurrenciesManager.GetCurrency(reward.CurrencyId, true);
                if (currency == null)
                {
                    Debug.LogWarning($"Trying to deposit {amount} to a {reward.CurrencyId} currency that is not in the Currencies Database");
                    continue;
                }

                if (reward.CurrencyId == "gold" && amount > 0)
                {
                    amount = ContinuePlayingSave.AddWaveGoldRuneBonus(amount, StageController.Player.Stats.RuneGoldBonus);
                    amount = (int)Math.Min(amount, (long)int.MaxValue - currency.Amount);
                }
                currency.Deposit(amount);
            }

            if (CurrentWave.EnemySpawns.Count == 0)
                StageController.ExperienceManager.AddXP(CurrentWave.WaveDropExperience);
        }

        protected virtual void OnAbilitiesSelectorClosed()
        {
            // One wave can give several level-ups. Leave the room only after the last choice.
            if (StageController.ExperienceManager.WillLevelUp(0f) ||
                StageController.GameScreen.AbiltiesSelector.HasPendingLevelUp) return;

            StageController.GameScreen.AbiltiesSelector.onClosed -= OnAbilitiesSelectorClosed;
            WaitForLevelUpToEnd = false;
        }

        protected virtual IEnumerator ShowExitsOrLoadNextRoom()
        {
            if (!StageController.IsLastRoom || StageController.IsEndlessRun) StageController.GameScreen.WavePanel.Animate();

            var time = Time.time;
            if (!StageController.DropManager.AllRoomDropPickedUp())
            {
                StageController.DropManager.PickUpAllEndRoomDrop();

                yield return new WaitUntil(() => StageController.DropManager.AllRoomDropPickedUp());
            }

            if (StageController.DropManager.HasAliveIndicators)
            {
                yield return new WaitUntil(() => !StageController.DropManager.HasAliveIndicators);
            }

            var wait = RoomData.DelayBeforeExitSpawn - (Time.time - time);

            if (wait <= 0)
            {
                EndRoom();
            }
            else
            {
                EasingManager.DoAfter(wait, EndRoom);
            }
        }

        protected virtual void EndRoom()
        {
            var completion = StageController.NightmareRoomCompletion ??
                (StageController.CurrentNightmareCycle * StageController.StageData.RoomsCount + StageController.CurrentRoomIndex + 1);
            if (!StageController.IsTutorial && ContinuePlayingSave.AchievementRoomWatermark < completion)
            {
                ContinuePlayingSave.AchievementRoomWatermark = completion;
                GameController.AchievementsManager?.Record(Achievements.AchievementMetric.RoomsCompleted,
                    countForDay: StageController.CanRecordDailyStageProgress);
            }
            onRoomEnded?.Invoke();
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            RunTelemetry.EndRoom();
#endif
            if (exits.Count == 0 || StageController.IsLastRoom)
            {
                StageController.OnExitReached(null);
            }
            else
            {
                for (int i = 0; i < exits.Count; i++)
                {
                    exits[i].Show();
                }

                OnExitSpawned?.Invoke();
            }
        }

        protected virtual void SpawnChestOrEndWave()
        {
            if (HasUnresolvedChests())
            {
                var delay = CurrentWave.CustomWaveEndDelay < 0 ? RoomData.DelayBetweenWaves : CurrentWave.CustomWaveEndDelay;
                EasingManager.DoAfter(delay, SpawnChests);
            }
            else
            {
                StartCoroutine(EndWave());
            }
        }

        protected virtual void OnChestHidden(ChestBehavior chest)
        {
            chest.onHidden -= OnChestHidden;
            chest.OnResolved -= OnChestResolved;

            chests.Remove(chest);

            if (chests.Count == 0)
            {
                StartCoroutine(EndWave());
            }
        }

        protected virtual void SpawnChests()
        {
            var spawns = CurrentWave.ChestSpawns;
            for (int index = 0; index < spawns.Count; index++)
            {
                if (ContinuePlayingSave.IsChestResolved(index)) continue;
                var chestData = spawns[index];
                var chest = StageController.EnemiesSpawner.GetChest(chestData.ChestType);
                chest.Spawn(chestData);
                chest.WaveChestIndex = index;
                chest.onHidden += OnChestHidden;
                chest.OnResolved += OnChestResolved;

                chests.Add(chest);
            }
        }

        private bool HasUnresolvedChests()
        {
            // A paid wave had already finished all chest decisions, including in older saves.
            if (ContinuePlayingSave.IsWaveRewardPaid(StageController.CurrentEndlessWave)) return false;
            for (int index = 0; index < CurrentWave.ChestSpawns.Count; index++)
            {
                if (!ContinuePlayingSave.IsChestResolved(index)) return true;
            }
            return false;
        }

        private void OnChestResolved(ChestBehavior chest) =>
            ContinuePlayingSave.MarkChestResolved(chest.WaveChestIndex);

        #region Enemy

        protected virtual void ProcessDefeatedEnemy(EnemyBehavior enemy)
        {
            enemy.UnsubscribeOnDefeat(OnEnemyDefeated);
            // A training kill advances the wave but grants no drops or quest credit.
            if (StageController.IsTutorial)
            {
                aliveEnemies.Remove(enemy);
                return;
            }

            if (aliveEnemies.Remove(enemy))
            {
                if (enemy.Data != null && enemy.Data.IsBoss)
                {
                    if (ActiveBossCount > 0) ActiveBossCount--;
                    if (!enemy.IsAlive && !StageController.IsResultFinalized && StageController.IsCampaignNightmare)
                        enemy.CollectNightmareBossStone();
                }
                if (StageController.Tower is TowerRunProfile tower && !StageController.IsResultFinalized &&
                    enemy.Data != null && enemy.Data.IsBoss && !enemy.IsAlive)
                {
                    int floor = tower.IndexOf(enemy.Data.EnemyType);
                    if (floor >= 0)
                    {
                        GameController.ArmoryManager.BossChests.GrantTowerFloor(
                            ContinuePlayingSave.RunToken, floor, tower);
                        // Persist the equipment, stones and receipt together, even if the following floor is lost.
                        if (GameController.SaveManager is Save.SaveManager saves) saves.SaveGameplayCheckpoint();
                        else GameController.SaveManager.Save(false);
                    }
                }
                ContinuePlayingSave.RecordNightmareEnemyDefeat();
                GameController.DailyQuestsManager?.Record(Quests.DailyQuestType.DefeatEnemies);
                GameController.AchievementsManager?.Record(Achievements.AchievementMetric.EnemiesDefeated, countForDay: false);
                RecordDailyEnemyDefeat(enemy);
                if (enemy.Data != null && enemy.Data.IsBoss)
                    GameController.AchievementsManager?.Record(Achievements.AchievementMetric.BossesDefeated, countForDay: false);
            }

            // Only ordinary drops and XP wait for the partner and reinforcements.
            if ((NightmarePartner != null || StageController.IsNightmareAssault) &&
                enemy.Data != null && enemy.Data.IsBoss && enemy.UseDrop)
            {
                deferredBossDrop = enemy;
                return;
            }

            var experiencePerWave = CurrentWave.WaveDropExperience;
            var experiencePerEnemy = experiencePerWave / CurrentWave.EnemySpawns.Count;
            enemy.Drop(experiencePerEnemy);
        }

        private void RecordDailyEnemyDefeat(EnemyBehavior enemy)
        {
            var achievements = GameController.AchievementsManager;
            if (enemy.Data == null || achievements == null || !StageController.CanRecordDailyStageProgress ||
                dailyEnemiesDefeatedThisLoad == int.MaxValue) return;

            // An interrupted wave respawns. Keep its credited prefix with the resume checkpoint.
            if (ContinuePlayingSave.TryAdvanceDailyEnemyDefeats(++dailyEnemiesDefeatedThisLoad))
            {
                achievements.RecordDaily(Achievements.DailyAchievementType.EnemiesKilled);
                achievements.RecordTierProgress(Achievements.AchievementMetric.EnemiesDefeated);
            }
            if (enemy.Data.IsBoss && ContinuePlayingSave.TryAdvanceDailyBossDefeats(++dailyBossesDefeatedThisLoad))
                achievements.RecordTierProgress(Achievements.AchievementMetric.BossesDefeated);
        }

        protected virtual void OnEnemyDefeated(IDefeatable defeatable)
        {
            if (defeatable is EnemyBehavior enemy)
            {
                ProcessDefeatedEnemy(enemy);
            }

            onEnemyDefeated?.Invoke();

            if (aliveEnemies.Count == 0 && pendingEnemySpawns == 0)
            {
                nightmarePressure?.Stop();
                if (deferredBossDrop != null)
                {
                    deferredBossDrop.Drop(CurrentWave.WaveDropExperience / CurrentWave.EnemySpawns.Count);
                    deferredBossDrop = null;
                }

                onAllEnemiesDefeated?.Invoke();

                ContinuePlayingSave.KilledAllEnemies = true;

                SpawnChestOrEndWave();
            }
        }

        public virtual EnemyBehavior SpawnAdditionalEnemy(EnemyType enemyType, Vector3 position, Quaternion rotation)
        {
            var enemy = StageController.EnemiesSpawner.GetEnemy(enemyType);

            enemy.Spawn(position, rotation, false);
            enemy.SubscribeOnDefeat(OnEnemyDefeated);

            TrackSpawnedEnemy(enemy);

            return enemy;
        }

        protected virtual void OnEnemySpawned(EnemySpawnPointBehavior spawn, EnemyBehavior enemy)
        {
            spawn.onEnemySpawned -= OnEnemySpawned;
            spawn.Hide();
            enemy.SubscribeOnDefeat(OnEnemyDefeated);

            TrackSpawnedEnemy(enemy);
            pendingEnemySpawns--;
        }

        internal void RegisterSummonedTarget(EnemyBehavior target)
        {
            if (!isActiveAndEnabled || target == null || aliveEnemies.Contains(target) || !summonedTargets.Add(target)) return;
            target.SubscribeOnDefeat(OnSummonedTargetDefeated);
        }

        internal void UnregisterSummonedTarget(EnemyBehavior target)
        {
            if (target is null || !summonedTargets.Remove(target)) return;
            if (target != null) target.UnsubscribeOnDefeat(OnSummonedTargetDefeated);
        }

        private void OnSummonedTargetDefeated(IDefeatable defeatable)
        {
            if (defeatable is EnemyBehavior target) UnregisterSummonedTarget(target);
        }

        private static bool IsTargetableSummon(EnemyBehavior target) =>
            target != null && target.isActiveAndEnabled && target.IsAlive && target.IsColliderEnabled;

        public virtual EnemyBehavior GetClosestEnemy(Vector3 position, Func<EnemyBehavior, bool> validateFunc = null)
        {
            EnemyBehavior closestEnemy = null;
            float closestDistance = float.MaxValue;

            foreach (var enemy in aliveEnemies)
            {
                var distance = (enemy.Position - position).sqrMagnitude;

                if (distance < closestDistance && (validateFunc == null || validateFunc(enemy)))
                {
                    closestEnemy = enemy;
                    closestDistance = distance;
                }
            }

            foreach (var target in summonedTargets)
            {
                if (!IsTargetableSummon(target)) continue;
                var distance = (target.Position - position).sqrMagnitude;
                if (distance < closestDistance && (validateFunc == null || validateFunc(target)))
                {
                    closestEnemy = target;
                    closestDistance = distance;
                }
            }
            return closestEnemy;
        }

        public virtual EnemyBehavior GetRandomEnemy()
        {
            int candidateCount = aliveEnemies.Count;
            EnemyBehavior summonedTarget = null;
            foreach (var target in summonedTargets)
            {
                if (!IsTargetableSummon(target)) continue;
                candidateCount++;
                if (UnityEngine.Random.Range(0, candidateCount) == 0) summonedTarget = target;
            }
            if (summonedTarget != null) return summonedTarget;
            if (aliveEnemies.Count == 0) return null;

            var enemy = aliveEnemies.Random();
            return enemy;
        }

        public virtual bool IsCloseToOtherEnemyDestination(EnemyBehavior enemy, Vector3 position, float minDistance = 0.5f)
        {
            var minDistanceSqr = minDistance * minDistance;
            foreach (var otherEnemy in aliveEnemies)
            {
                if (otherEnemy == enemy) continue;
                var distance = (otherEnemy.Destination - position).sqrMagnitude;
                if (distance < minDistanceSqr)
                {
                    return true;
                }
            }
            foreach (var target in summonedTargets)
            {
                if (target == enemy || !IsTargetableSummon(target)) continue;
                if ((target.Destination - position).sqrMagnitude < minDistanceSqr) return true;
            }
            return false;
        }

        #endregion
    }
}
