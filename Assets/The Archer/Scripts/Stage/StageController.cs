using MrX.Abilities;
using MrX.Combat;
using MrX.Drop;
using MrX.Easing;
using MrX.Enemy;
using MrX.Particles;
using MrX.Projectile;
using MrX.StatusEffects;
using MrX.UI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using static MrX.StageSave;

namespace MrX
{
    [DefaultExecutionOrder(-10)]
    public class StageController : MonoBehaviour
    {
        private static StageController instance;

        [SerializeField] protected StageDatabase stageDatabase;
#if UNITY_EDITOR
        public StageDatabase StageDatabase => stageDatabase;
#endif

        [Space]
        [SerializeField] protected GameScreenBehavior gameScreen;
        [FormerlySerializedAs("runRage")]
        [SerializeField] private MrX.Player.HeroSkillController heroSkill;
        [SerializeField] protected GameObject playerPrefab;

        public static bool IsLoaded => instance != null;
        public static bool IsTowerRun { get; private set; }
        private TowerRunProfile tower;
        internal static TowerRunProfile Tower => IsTowerRun && instance != null ? instance.tower : null;
        private int bossTimeLimit = CampaignLimitSeconds;
        internal static void StartTowerFloor(EnemyType type)
        {
            var profile = Tower;
            if (profile == null) return;
            int index = profile.IndexOf(type);
            if (index < 0) return;
            instance.bossTimeLimit = profile[index].Seconds;
            ContinuePlayingSave.BossElapsed = 0;
        }
        public static bool IsResultFinalized { get; private set; }
        private static bool settlingResult;
        internal static bool CanUseHeroSkillInput => instance != null && !instance.roomTransitionPending &&
            !IsResultFinalized && !settlingResult && Room != null && Room.IsLoaded;
        internal static bool CanCastHeroSkill => CanUseHeroSkillInput && Room.AliveEnemiesCount > 0;

        internal static bool CanRecordDailyStageProgress => instance != null && !IsResultFinalized && !settlingResult &&
            ContinuePlayingSave?.HasUnfinishedStageData == true && !ContinuePlayingSave.IsDailyAchievementTrial;

        internal static void MarkDailyAchievementTrial() => ContinuePlayingSave?.MarkDailyAchievementTrial();

        private Vector3 campaignEquipmentScale = Vector3.one;

#if UNITY_EDITOR
        private CampaignPacingSettings campaignPacing;
        private Vector2 trialEnemyScale = Vector2.one;
        private Vector2 trialBossScale = Vector2.one;
        internal static bool HasTrialPacing => instance != null && instance.campaignPacing != null;
        internal static float EnemyRecoveryLimit => instance.campaignPacing.RecoveryLimit;
#endif
        // The campaign clock also runs in player builds, independently of the Editor balance trial.
        public const int CampaignLimitSeconds = 3 * 60;
        internal const int BossRageDelaySeconds = 60;
        private bool campaignTimerEnabled;
        private bool bossRageEnabled;
        private bool timedOut;
        private float? resultSecondsRemaining;
        public static bool HasCampaignTimer => instance != null && instance.campaignTimerEnabled;
        public static bool IsBossCountdownActive => HasCampaignTimer && !IsResultFinalized && !ResultTimedOut &&
            Room != null && Room.ActiveBossCount > 0;
        internal static bool BossRageAvailable => IsBossCountdownActive && instance.bossRageEnabled &&
            ContinuePlayingSave.BossElapsed >= BossRageDelaySeconds;
        public static bool ResultTimedOut => instance != null && instance.timedOut;
        public static float CampaignSecondsRemaining => !HasCampaignTimer || ResultTimedOut ? 0f :
            instance.resultSecondsRemaining ??
            (float)System.Math.Max(0d, instance.bossTimeLimit - ContinuePlayingSave.BossElapsed);

        private void Update()
        {
            if (!IsBossCountdownActive || settlingResult ||
                Player == null || !Player.IsPlaying || Room == null || !Room.IsLoaded ||
                Time.deltaTime <= 0f || pausedAt >= 0 || WuxingEncounter.IsPreviewing ||
                gameScreen.HasAnyOpenedPage() ||
                (gameScreen.StageObjectiveUI != null && gameScreen.StageObjectiveUI.gameObject.activeInHierarchy)) return;

            double previous = ContinuePlayingSave.BossElapsed;
            ContinuePlayingSave.BossElapsed += Time.deltaTime;
            if (bossRageEnabled && previous < BossRageDelaySeconds && ContinuePlayingSave.BossElapsed >= BossRageDelaySeconds)
                Room.CheckBossRage();
            if (ContinuePlayingSave.BossElapsed < bossTimeLimit) return;

            timedOut = true;
            // Tower defeat returns directly to the menu, bypassing the defeat panel's time reset.
            if (!IsTowerRun) Time.timeScale = 0f;
            FinishDefeat();
        }

        internal static Vector2 GetEnemyCombatMultipliers(bool isBoss)
        {
            var scale = instance.campaignEquipmentScale;
            var boss = isBoss ? StageData.GetBossMultipliers(CurrentDifficulty) : Vector2.one;
            var result = new Vector2(
                EnemyDamageMultiplier * boss.x * scale.x,
                EnemyHPMultiplier * boss.y * (isBoss ? scale.z : scale.y));
#if UNITY_EDITOR
            if (HasTrialPacing) result = Vector2.Scale(result, isBoss ? instance.trialBossScale : instance.trialEnemyScale);
#endif
            return result;
        }

        private bool roomTransitionPending;
        private NightmareRoomEncounter[] nightmareEncounters;
        private static double damageDealt;
        private static double statisticsStartedAt;
        private static double pausedAt;
        private static double pausedDuration;

        public static int ResultProfileXp { get; private set; }
        public static double ResultDamage { get; private set; }
        public static double ResultDps { get; private set; }
        public static int ResultEndlessWaves { get; private set; }
        public static int ResultNightmareBestWave { get; private set; }
        public static int ResultNightmareKills { get; private set; }
        public static bool ResultWasDeveloperStageTest { get; private set; }
        public static bool ResultWasEndless { get; private set; }
        /// <summary>Wave or room reached when the run ended. Null for the tower and the tutorial.</summary>
        public static RunProgress? ResultProgress { get; private set; }
        public static bool ResultUnlockedNightmare { get; private set; }

        private static void ResetResultStatistics()
        {
            statisticsStartedAt = Time.timeAsDouble;
            pausedAt = -1;
            pausedDuration = damageDealt = ResultDamage = ResultDps = 0;
            ResultProfileXp = 0;
            ResultEndlessWaves = ResultNightmareBestWave = ResultNightmareKills = 0;
            ResultWasDeveloperStageTest = false;
            ResultWasEndless = ResultUnlockedNightmare = false;
            ResultProgress = null;
        }

        internal static void RecordDamageDealt(float amount)
        {
            if (instance != null && !IsResultFinalized && !settlingResult && amount > 0f)
                damageDealt += amount;
        }

        internal static void PauseResultStatistics() => pausedAt = Time.timeAsDouble;

        internal static void ResumeResultStatistics()
        {
            if (pausedAt < 0) return;
            pausedDuration += Time.timeAsDouble - pausedAt;
            pausedAt = -1;
        }
        private static bool hasDeployedPet;

        public static GameScreenBehavior GameScreen => instance.gameScreen;

        public static StageData StageData { get; private set; }
        private PcPveCombat pcCombat;
        private PcEnemyCombatStats enemyCombatStats;
        internal static PcPveCombat PcCombat => instance != null ? instance.pcCombat : null;
        internal static PcEnemyCombatStats EnemyCombatStats => instance != null ? instance.enemyCombatStats : null;
        public static StageDifficulty CurrentDifficulty { get; private set; }
        public static bool IsEndlessRun => ContinuePlayingSave?.IsEndlessRun == true;
        public static int CurrentNightmareCycle => ContinuePlayingSave?.EndlessCycle ?? 0;
        public static int EndlessWaveOffset => ContinuePlayingSave?.EndlessWaveOffset ?? 0;
        public static int CurrentEndlessWave => IsEndlessRun && Room != null && Room.IsLoaded
            ? GetEndlessWaveNumber(Room.CurrentWave) : 0;

        private static int GetEndlessWaveNumber(WaveData wave) =>
            EndlessWaveOffset + RoomsShuffler.GetShuffledWaveIndex(wave) + 1;

        /// <summary>
        /// Progress to the next boss. One-room stages are counted in waves, other stages and Nightmare in rooms.
        /// The tower and the tutorial have their own display.
        /// </summary>
        public static bool TryGetRunProgress(out RunProgress progress)
        {
            progress = default;
            if (Room == null || !Room.IsLoaded || StageData == null || IsTowerRun || IsTutorial ||
                (IsEndlessRun && !HasMixedNightmareRoom)) return false;

            bool countsRooms = HasMixedNightmareRoom || StageData.RoomsCount > 1;
            int total = countsRooms ? ActiveRoomCount : RoomsShuffler.GetWaveCount();
            int index = countsRooms ? CurrentRoomIndex : Room.CurrentWaveIndex;
            if (total <= 1 || index < 0 || index >= total) return false;

            int bossStep = 0, sectionStart = 1;
            for (int i = 0; i < total && bossStep == 0; i++)
            {
                if (!HasBoss(countsRooms, i)) continue;
                if (i < index) sectionStart = i + 2;
                else bossStep = i + 1;
            }

            progress = new RunProgress(index + 1, total, bossStep, sectionStart, countsRooms);
            return true;
        }

        private static bool HasBoss(bool isRoom, int index)
        {
            if (!isRoom) return HasBoss(RoomsShuffler.GetWaveData(0, index));
            foreach (var wave in RoomsShuffler.GetRoomData(index).Waves)
                if (HasBoss(wave)) return true;
            return false;
        }

        private static bool HasBoss(WaveData wave)
        {
            foreach (var spawn in wave.EnemySpawns)
                if (EnemiesSpawner.EnemiesDatabase.GetEnemy(spawn.EnemyType).IsBoss) return true;
            return false;
        }

        public static IProjectilesManager ProjectilesManager { get; protected set; }
        public static PlayerBehavior Player { get; protected set; }
        public static EnemiesSpawner EnemiesSpawner { get; protected set; }
        public static RoomBehavior Room { get; protected set; }
        public static NavigationManager NavigationManager { get; protected set; }
        public static AbilitiesManager AbilitiesManager { get; protected set; }
        public static ParticlesManager ParticlesManager { get; protected set; }
        public static DropManager DropManager { get; protected set; }
        public static RoomBuilder RoomBuilder { get; protected set; }
        public static ExperienceManager ExperienceManager { get; protected set; }
        public static CameraManager CameraManager { get; protected set; }
        public static EnemyStatusEffectsManager EnemyStatusEffectsManager { get; protected set; }

        public static int CurrentRoomIndex
        {
            get => ContinuePlayingSave.ActiveRoomId;
            set => ContinuePlayingSave.ActiveRoomId = value;
        }

        protected TestingData TestingData { get; set; }

        protected static StageSave StageSave { get; set; }
        protected static ContinuePlayingSave ContinuePlayingSave { get; set; }

        public static float EnemyDamageMultiplier { get; protected set; }
        public static float EnemyHPMultiplier { get; protected set; }

        public static int StageIndex { get; protected set; }
        private static int ActiveRoomCount => instance?.nightmareEncounters?.Length ?? StageData.RoomsCount;
        public static bool IsLastRoom => CurrentRoomIndex == ActiveRoomCount - 1;
        private static bool HasMixedNightmareRoom => instance?.nightmareEncounters != null &&
            CurrentRoomIndex >= 0 && CurrentRoomIndex < instance.nightmareEncounters.Length;
        internal static int? NightmareRoomCompletion => HasMixedNightmareRoom
            ? EndlessWaveOffset + CurrentRoomIndex + 1 : null;
        internal static bool IsNightmareAssault => CurrentDifficulty == StageDifficulty.Nightmare &&
            HasMixedNightmareRoom && ContinuePlayingSave.IsNightmareAssault;
        internal static int NightmareFormationSeed => ContinuePlayingSave.NightmareRooms.Seed;
        internal static StageData CurrentRoomStage => HasMixedNightmareRoom
            ? instance.nightmareEncounters[CurrentRoomIndex].SourceStage : StageData;
        private static StageData NightmareRewardStage => CurrentDifficulty == StageDifficulty.Nightmare
            ? instance.stageDatabase.GetStageData(StageIndex) : null;
        internal static MrX.Rewards.BossStoneReward NightmareBossStoneReward => NightmareRewardStage?.NightmareBossStoneReward ?? default;
        internal static bool IsCampaignNightmare => NightmareRewardStage?.CampaignNumber > 0;
        internal static EnemyType? NightmareSecondaryBoss => CurrentDifficulty == StageDifficulty.Nightmare && HasMixedNightmareRoom
            ? instance.nightmareEncounters[CurrentRoomIndex].SecondaryBoss : null;

        internal static bool TryGetNightmareRoomOrigin(out int stageIndex, out int roomIndex, out int waveIndex)
        {
            stageIndex = roomIndex = waveIndex = -1;
            if (!HasMixedNightmareRoom) return false;
            var encounter = instance.nightmareEncounters[CurrentRoomIndex];
            stageIndex = System.Array.IndexOf(instance.stageDatabase.Stages, encounter.SourceStage);
            roomIndex = encounter.SourceRoomIndex;
            waveIndex = encounter.SourceWaveIndex;
            return stageIndex >= 0;
        }

        public static RoomsShuffler RoomsShuffler { get; protected set; }

        public static UnityAction onDefeat;

        protected static List<UnityAction> doAfterRoomLoaded = new List<UnityAction>();
        public static void DoAfterRoomLoaded(UnityAction action)
        {
            if (Room == null || !Room.IsLoaded)
            {
                doAfterRoomLoaded.Add(action);
            }
            else
            {
                action?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            IsResultFinalized = settlingResult = false;
            hasDeployedPet = false;

            StageData = null;
            CurrentDifficulty = StageDifficulty.Basic;
            ProjectilesManager = null;
            Player = null;
            EnemiesSpawner = null;
            Room = null;
            NavigationManager = null;
            AbilitiesManager = null;
            ParticlesManager = null;
            DropManager = null;
            RoomBuilder = null;
            ExperienceManager = null;
            CameraManager = null;
            EnemyStatusEffectsManager = null;

            StageSave = null;
            ContinuePlayingSave = null;
            IsTowerRun = false;

            EnemyDamageMultiplier = 1f;
            EnemyHPMultiplier = 1f;

            StageIndex = 0;

            RoomsShuffler = null;

            onDefeat = null;

            doAfterRoomLoaded = new List<UnityAction>();
        }

        protected virtual void Awake()
        {
            instance = this;
            IsResultFinalized = settlingResult = false;
            hasDeployedPet = false;

            StageSave = GameController.SaveManager.GetSave<StageSave>("Stage");
            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            TestingData = StageSave.GetTestingData();

            IsTowerRun = !WheelTrackTrial.InRun && GameController.IsEnteringTower(stageDatabase.TowerStage);
            if (WheelTrackTrial.InRun)
            {
                TestingData = null;
                StageIndex = 0;
                StageData = wheelTrackClone = WheelTrackLayout.Create(stageDatabase.GetStageData(0));
            }
            else if (IsTowerRun)
            {
                TestingData = null;
                StageIndex = StageSave.SelectedStageId;
                StageData = stageDatabase.TowerStage;
                tower = TowerRunProfile.Capture(StageData);
            }
            else if (TestingData != null)
            {
                StageIndex = TestingData.StageId;
                StageData = stageDatabase.GetStageData(StageIndex);

                if (!StageData.UsesDifficulties && !StageSave.IsStageUnlocked(StageData))
                {
                    StageSave.UnlockStage(StageData);
                }

                StageSave.SetSelectedStageId(StageIndex);
                StageSave.IncrementStageAttempts(StageData);
            }
            else if (ContinuePlayingSave.HasUnfinishedStageData)
            {
                // The Continue button validates this checkpoint before switching scenes.
                if (!stageDatabase.TryGetResumeLayout(ContinuePlayingSave, out int savedIndex, out var layout))
                    throw new System.InvalidOperationException("Cannot load a saved run without its validated stage layout.");
                StageIndex = savedIndex;
                StageData = layout;
            }
            else
            {
                StageIndex = StageSave.SelectedStageId;
                if (!string.IsNullOrEmpty(ContinuePlayingSave.StageContentId))
                {
                    int savedIndex = System.Array.FindIndex(stageDatabase.Stages, s => s != null && s.StageId == ContinuePlayingSave.StageContentId);
                    if (savedIndex >= 0) StageIndex = savedIndex;
                }
                StageData = stageDatabase.GetStageData(StageIndex);
            }

            (GameController.SaveManager as Save.SaveManager)?.BeginGameplayBatch(finalCheckpointOnly: WheelTrackTrial.InRun);
            MrX.Progression.PlayerProgression.BeginRun(ContinuePlayingSave.HasUnfinishedStageData);
            ResetResultStatistics();

            // The active layout may be a snapshot. Progression still uses the registered stage.
            var registeredStage = IsTowerRun ? StageData : stageDatabase.GetStageData(StageIndex);
            // Gameplay consumers (including DropManager) still read the selected index.
            if (!IsTowerRun && !IsTutorial) StageSave.SetSelectedStageId(StageIndex);
            CurrentDifficulty = !IsTowerRun && !IsTutorial && TestingData == null && (ContinuePlayingSave.HasUnfinishedStageData ||
                StageSave.CanPlayDifficulty(registeredStage, ContinuePlayingSave.Difficulty))
                ? ContinuePlayingSave.Difficulty
                : StageDifficulty.Basic;
            ContinuePlayingSave.RememberRun(registeredStage, CurrentDifficulty, StageData.LayoutRevision);
            campaignTimerEnabled = !IsTowerRun && !IsTutorial && registeredStage.CampaignNumber > 0 &&
                CurrentDifficulty != StageDifficulty.Nightmare && !IsEndlessRun;
#if UNITY_EDITOR
            campaignPacing = IsTutorial ? null : CampaignPacingSettings.ForRun(registeredStage, CurrentDifficulty, IsTowerRun);
            if (StageDifficultyTrial.IsActive) campaignTimerEnabled = campaignPacing != null;
#endif
            // All campaign bosses share the clock. Only the final campaign stage gains timed rage.
            if (IsTowerRun) campaignTimerEnabled = true;
            bossRageEnabled = !IsTowerRun && campaignTimerEnabled && registeredStage.CampaignNumber == 10 &&
                CurrentDifficulty is StageDifficulty.Basic or StageDifficulty.Intermediate or StageDifficulty.Hard;
            ContinuePlayingSave.IsTowerRun = IsTowerRun;
            bool isTestRun = IsTutorial || TestingData != null || StageDifficultyTrial.IsActive || ContinuePlayingSave.IsDeveloperStageTest;
            if (isTestRun) MarkDailyAchievementTrial();
            WuxingEncounter.BeginRun(ContinuePlayingSave, GameController.CharacterBaseStats);
            if (StageData.PcCombatProfile != null)
                pcCombat = StageData.PcCombatProfile.CreateCombat();
            else if (GameController.EnemyStatCurves != null)
            {
                // Older campaign checkpoints can use a room snapshot without campaign stat settings.
                var statStage = StageData.CampaignNumber == 0 && registeredStage.CampaignNumber > 0
                    ? registeredStage : StageData;
                int enemyLevel = statStage.ScaleEnemiesToPlayerLevel
                    ? ContinuePlayingSave.GetOrCaptureEnemyScalingLevel(Progression.PlayerProgression.Current.Level)
                    : statStage.EnemyPcLevel;
                enemyCombatStats = new PcEnemyCombatStats(GameController.EnemyStatCurves, statStage, CurrentDifficulty, enemyLevel);
                if (StageData.CampaignNumber > 0 && StageData.ScaleEnemiesToPlayerLevel && !IsTowerRun)
                {
                    bool resumed = ContinuePlayingSave.HasUnfinishedStageData;
                    float expectedPower = StageData.GetExpectedAttackPower(CurrentDifficulty);
                    if (!resumed || expectedPower > 0f)
                    {
                        var startingStats = ArmoryStatsSnapshot.Current().Total;
                        if (!isTestRun && !resumed)
                            GameController.SaveManager.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey)
                                .RecordPeak(GameController.ArmoryManager.EquippedHero.Id, TowerRunProfile.Measure(startingStats));
                        var equipmentScale = PcEnemyCombatStats.CalculateCampaignEquipmentScale(
                            StageData.CampaignNumber, startingStats, expectedPower);
                        // Runs saved before the stage had its own expected power hold a larger scale.
                        if (resumed) equipmentScale = Vector3.Min(ContinuePlayingSave.CampaignEquipmentScale, equipmentScale);
                        ContinuePlayingSave.RememberCampaignEquipmentScale(equipmentScale);
                    }
                    campaignEquipmentScale = ContinuePlayingSave.CampaignEquipmentScale;
                }
            }
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            RunTelemetry.BeginBalanceRun(ContinuePlayingSave.RunToken, registeredStage, CurrentDifficulty,
                ContinuePlayingSave.HasUnfinishedStageData, isTestRun);
#endif

            RoomsShuffler = ContinuePlayingSave.NightmareRooms != null || CanStartMixedNightmare
                ? null : new RoomsShuffler(StageData);

            Instantiate(playerPrefab);
        }

        private StageData wheelTrackClone;
        internal static bool IsTutorial => instance != null && instance.wheelTrackClone != null;

        private static void FinishWheelTrackTrial(bool won)
        {
            IsResultFinalized = true;
            instance.heroSkill?.End();
            GameScreen.PrepareForResult();
            if (won) WheelTrackTrial.Win();
            else WheelTrackTrial.Lose();
        }
        private void OnDestroy()
        {
            if (wheelTrackClone) Destroy(wheelTrackClone);
            if (instance == this)
            {
                WuxingEncounter.EndRun();
                IsTowerRun = false;
            }
        }

        private bool CanStartMixedNightmare => stageDatabase.MixNightmareRooms && IsEndlessRun &&
            !ContinuePlayingSave.HasUnfinishedStageData && TestingData == null && !HasPinnedTrialWave();

        private bool HasPinnedTrialWave()
        {
#if UNITY_EDITOR
            return StageDifficultyTrial.TryGetStartingWave(StageData, CurrentDifficulty, out _, out _);
#else
            return false;
#endif
        }

        private bool TryInstallNightmareRooms(NightmareRoomPlan plan)
        {
            if (plan == null || !plan.TryResolve(stageDatabase, out var encounters)) return false;
            nightmareEncounters = encounters;
            RoomsShuffler = new RoomsShuffler(ContinuePlayingSave, encounters);
            ContinuePlayingSave.NightmareRooms = plan;
            return true;
        }

        private void InitNightmareRooms(EnemiesDatabase enemies)
        {
            var savedPlan = ContinuePlayingSave.NightmareRooms;
            if (savedPlan != null)
            {
                if (!TryInstallNightmareRooms(savedPlan))
                    throw new System.InvalidOperationException("Cannot load the saved Nightmare room order.");
                return;
            }

            var plan = NightmareRoomPlanner.Create(stageDatabase, StageSave, enemies, Random.Range(1, int.MaxValue));
            if (TryInstallNightmareRooms(plan))
                ContinuePlayingSave.IsNightmareAssault = stageDatabase.NightmareAssault;
            else
            {
                Debug.LogWarning($"Nightmare mix unavailable for {StageData.StageName}: no valid mixed room plan. Using the stage layout.");
                RoomsShuffler = new RoomsShuffler(StageData);
            }
        }

        protected virtual void InitStageFromTestingData()
        {
            var testingRoomData = StageData.GetRoom(TestingData.RoomId);
            CurrentRoomIndex = RoomsShuffler.GetRoomIndex(testingRoomData);

            var roomData = RoomsShuffler.GetActiveRoomData();
            var waveIndex = TestingData.WaveId;

            Room.Init(roomData, waveIndex, StageData.ShowAbilitySelector, false, false);
        }

        protected virtual void InitStageFromUnfinishedSession()
        {
            CurrentRoomIndex = ContinuePlayingSave.ActiveRoomId;

            var roomData = RoomsShuffler.GetActiveRoomData();
            var waveIndex = ContinuePlayingSave.ActiveWaveId;
            var wave = RoomsShuffler.GetActiveWaveData();
            int endlessWave = IsEndlessRun ? GetEndlessWaveNumber(wave) : 0;
            ContinuePlayingSave.MigrateEvilChestCheckpoint(wave.ReplacesEvilChestEncounter, endlessWave);

            Room.Init(roomData, waveIndex, false, true, ContinuePlayingSave.HasUnfinishedStageData && ContinuePlayingSave.KilledAllEnemies);
        }

        protected virtual void InitStageFromStart()
        {
#if UNITY_EDITOR
            if (StageDifficultyTrial.TryGetStartingWave(StageData, CurrentDifficulty, out int roomIndex, out int trialWaveIndex))
            {
                CurrentRoomIndex = RoomsShuffler.GetRoomIndex(StageData.GetRoom(roomIndex));
                Room.Init(RoomsShuffler.GetActiveRoomData(), trialWaveIndex, StageData.ShowAbilitySelector, false, false);
                return;
            }
#endif
            CurrentRoomIndex = 0;

            var roomData = RoomsShuffler.GetActiveRoomData();
            var waveIndex = -1;

            Room.Init(roomData, waveIndex, StageData.ShowAbilitySelector, false, false);
        }

        protected virtual void Start()
        {
            GameController.UpgradesManager.OnStageLoaded();

            RoomBuilder = new RoomBuilder(Room);
            if (nightmareEncounters != null) RoomBuilder.InitRooms(RoomsShuffler.RoomOrder);
            else RoomBuilder.Init(StageData);

            if (TestingData != null && TestingData.IsActive)
            {
                InitStageFromTestingData();// Khởi tạo phòng chơi từ dữ liệu thử nghiệm
            }
            else if (ContinuePlayingSave.HasUnfinishedStageData)
            {
                InitStageFromUnfinishedSession();// Khởi tạo phòng chơi từ phiên chơi chưa hoàn thành
            }
            else
            {
                InitStageFromStart();// Quyết định khởi tạo phòng chơi từ đầu
            }

            if (Room.CurrentWave.WaveMusic != null)
            {
                GameController.AudioManager.PlayMusic(Room.CurrentWave.WaveMusic, true);
            }
            else if (Room.RoomData.RoomMusic != null)
            {
                GameController.AudioManager.PlayMusic(Room.RoomData.RoomMusic, true);
            }
            else if (CurrentRoomStage.StageMusic != null)
            {
                GameController.AudioManager.PlayMusic(CurrentRoomStage.StageMusic, true);
            }
            else
            {
                GameController.AudioManager.PlayMainMusic();
            }

            if (doAfterRoomLoaded != null)
            {
                foreach (var action in doAfterRoomLoaded)
                {
                    action?.Invoke();
                }

                doAfterRoomLoaded.Clear();
            }

            CameraManager.Init(Room.RoomData);
            if (IsTowerRun)
            {
                var entry = GameController.SaveManager.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey);
                if (tower == null || !entry.TryEnter(System.DateTime.UtcNow))
                {
                    FinalizeRunRewards("Loss");
                    // Finish the loading transition before the return request.
                    StartCoroutine(ReturnFromRejectedTowerEntry());
                    return;
                }
                entry.RecordPeak(tower.HeroId, tower.Power);
                if (GameController.SaveManager is Save.SaveManager saves) saves.SaveGameplayCheckpoint();
                else GameController.SaveManager.Save(false);
            }
            EasingManager.DoNextFrame(() =>
            {
                if (IsResultFinalized || settlingResult) return;

                Player.StartPlaying(Room.RoomData.PlayerSpawnPoint);
                if (pcCombat == null)
                    heroSkill?.Begin(Player, GameController.ArmoryManager.EquippedHero, ContinuePlayingSave);
                CameraManager.TeleportCamera(Player.transform);

                // An interrupted tutorial starts over. Never resume these waves as stage 1-1.
                if (!IsTutorial)
                {
                    ContinuePlayingSave.Enable();
                    hasDeployedPet = Pets.PetSystem.AttachToRun();
                }
            });

            StageSave.ClearTestingData();

            var shouldShowAbilitySelector = StageData.ShowAbilitySelector && !ContinuePlayingSave.HasUnfinishedStageData;

            if (StageData.ShowStageObjective)
            {
                gameScreen.StageObjectiveUI.Show(StageData, StageIndex, () =>
                {
                    if (shouldShowAbilitySelector)
                    {
                        gameScreen.AbiltiesSelector.Open();
                    }
                    else
                    {
                        gameScreen.ShowSideUI();
                    }
                });
            }
            else
            {
                EasingManager.DoNextFrame(() =>
                {
                    if (shouldShowAbilitySelector)
                    {
                        gameScreen.AbiltiesSelector.Open();
                    }
                    else
                    {
                        gameScreen.ShowSideUI();
                    }
                });
            }

            gameScreen.FadeOut();
        }

        #region Registers

        public static void RegisterEnemyStatusEffectsManager(EnemyStatusEffectsManager manager)
        {
            EnemyStatusEffectsManager = manager;
        }

        public static void RegisterDropManager(DropManager dropManager)
        {
            DropManager = dropManager;
        }

        public static void RegisterCameraManager(CameraManager cameraManager)
        {
            CameraManager = cameraManager;
        }

        public static void RegisterProjectilesManager(IProjectilesManager manager)
        {
            ProjectilesManager = manager;
        }

        public static void RegisterParticlesManager(ParticlesManager manager)
        {
            ParticlesManager = manager;
        }

        public static void RegisterExperienceManager(ExperienceManager experienceManager)
        {
            ExperienceManager = experienceManager;
            ExperienceManager.Init();
        }

        public static void RegisterPlayerBehavior(PlayerBehavior player)
        {
            Player = player;
        }

        public static void RegisterEnemiesSpawner(EnemiesSpawner spawner)
        {
            EnemiesSpawner = spawner;
            if (RoomsShuffler == null) instance.InitNightmareRooms(spawner.EnemiesDatabase);
            EnemiesSpawner.Init(StageData);
        }

        public static void RegisterRoom(RoomBehavior room)
        {
            Room = room;
        }

        public static void RegisterNavigationManager(NavigationManager navigationManager)
        {
            NavigationManager = navigationManager;
        }

        public static void RegisterAbilitiesManager(AbilitiesManager abilitiesManager)
        {
            AbilitiesManager = abilitiesManager;
            AbilitiesManager.Init();
        }

        #endregion

        public static void OnExitReached(RoomExitBehavior roomExitBehavior)//người chơi đã đi đến cổng thoát
        {
            if (instance == null || IsResultFinalized || settlingResult || instance.roomTransitionPending || CurrentRoomIndex >= ActiveRoomCount) return;
            if (IsTutorial)
            {
                if (Room && Room.CurrentWaveIndex == Room.RoomData.Waves.Length - 1 &&
                    ContinuePlayingSave.KilledAllEnemies && Room.AliveEnemiesCount == 0 && !WheelTrackTrial.Picking)
                    FinishWheelTrackTrial(true);
                return;
            }
            if (IsEndlessRun && IsLastRoom)
            {
                instance.roomTransitionPending = true;
                GameScreen.FadeInOut(LoadNextEndlessCycle, null);
                return;
            }

            // Advancing the room clears its wave checkpoint, including the boss clock.
            if (HasCampaignTimer && IsLastRoom) instance.resultSecondsRemaining = CampaignSecondsRemaining;
            CurrentRoomIndex++;

            if (CurrentRoomIndex >= ActiveRoomCount)
            {
                var registeredStage = instance.stageDatabase.GetStageData(StageIndex);
                if (!IsTowerRun && !ContinuePlayingSave.IsDeveloperStageTest)
                {
                    if (!registeredStage.UsesDifficulties)
                    {
                        if (ContinuePlayingSave.IsAlphaProgressRun) StageSave.UnlockStage(registeredStage);
                        StageSave.CompleteStage(registeredStage);
                    }
                    else if (instance.TestingData == null)
                    {
                        bool nightmareWasUnlocked = StageSave.CanPlayCampaignDifficulty(registeredStage, StageDifficulty.Nightmare);
                        StageSave.CompleteRunDifficulty(registeredStage, CurrentDifficulty, ContinuePlayingSave);
                        ResultUnlockedNightmare = !nightmareWasUnlocked &&
                            StageSave.CanPlayCampaignDifficulty(registeredStage, StageDifficulty.Nightmare);
                    }
                    if (instance.TestingData == null && !StageDifficultyTrial.IsActive)
                        StageSave.RecordStarClear(registeredStage, CurrentDifficulty, Player.HP, Player.MaxHP);

                    GameController.AchievementsManager?.RecordStageClear(registeredStage.StageId, CanRecordDailyStageProgress);
                    GameController.DailyQuestsManager?.Record(Quests.DailyQuestType.ClearStages);
                }

                FinalizeRunRewards("Win", completedNaturally: true);
                var tower = IsTowerRun ? GameScreen.GetComponentInChildren<MayaTowerView>(true) : null;
                if (tower) instance.StartCoroutine(tower.Victory(StageData));
                else GameScreen.StageCompleteScreen.Show();
                // Debug.Log("Người chơi đã hoàn thành tất cả các phòng trong giai đoạn");
                // 3. Hoặc đọc lại biến lưu trữ ở bất kỳ đâu/bất kỳ lúc nào về sau
                // float recordedTime = ConsoleTimer.Instance.GetElapsedTime("Wave_1");
                // ConsoleTimer.Instance.LogAllResults();//Phát event hoàn thành tất cả các phòng
                // ConsoleTimer.Instance.ReportSessionResult("FinishAllRoom");
            }
            else
            {
                // Debug.Log("Thoát khỏi phòng: " + CurrentRoomIndex);
                ContinuePlayingSave.ActiveWaveId = 0;
                ContinuePlayingSave.KilledAllEnemies = false;
                instance.roomTransitionPending = true;
                GameScreen.FadeInOut(LoadNextRoom, null);
                // 2. Dừng khi kết thúc phiên và lấy giá trị ra ngay
                // float finalTime = ConsoleTimer.Instance.StopTimer("Wave_1");
                // Debug.Log("Thời gian hoàn thành Wave 1: " + finalTime.ToString("F2") + "s");
            }
        }

        private static void LoadNextEndlessCycle()
        {
            if (instance == null || IsResultFinalized || settlingResult) return;

            int completedWaves = RoomsShuffler.GetWaveCount();
            if (ContinuePlayingSave.NightmareRooms != null)
            {
                var next = NightmareRoomPlanner.Next(ContinuePlayingSave.NightmareRooms);
                if (!instance.TryInstallNightmareRooms(next))
                {
                    Debug.LogError("Nightmare could not load the next room order.");
                    ForceFail();
                    return;
                }
                RoomBuilder.InitRooms(RoomsShuffler.RoomOrder);
            }
            ContinuePlayingSave.AdvanceEndlessCycle(completedWaves);
            LoadNextRoom();
        }

        protected static void LoadNextRoom()
        {
            if (instance == null || IsResultFinalized || settlingResult) return;

            // ==========================
            // Debug.Log("Phòng tiếp theo: " + CurrentRoomIndex + " Loại phòng: " + Room.CurrentWave.Icon.name + " Bắt đầu đếm thời gian: ");
            // 1. Bắt đầu phiên đếm
            // ConsoleTimer.Instance.StartTimer("Wave_1");
            RoomBuilder.ClearRoom();
            DropManager.HideAllDrop();
            // We've already incremented CurrentRoomIndex in OnExitReached method
            var nextRoomData = RoomsShuffler.GetActiveRoomData();
            Room.Init(nextRoomData, -1, false, false, false);

            CameraManager.Init(Room.RoomData);
            Player.StartPlaying(Room.RoomData.PlayerSpawnPoint);
            CameraManager.TeleportCamera(Player.transform);
            NavigationManager.Recalculate();

            if (Room.CurrentWave.WaveMusic != null)
            {
                GameController.AudioManager.PlayMusic(Room.CurrentWave.WaveMusic, true);
            }
            else if (Room.RoomData.RoomMusic != null)
            {
                GameController.AudioManager.PlayMusic(Room.RoomData.RoomMusic, true);
            }
            else if (CurrentRoomStage.StageMusic != null)
            {
                GameController.AudioManager.PlayMusic(CurrentRoomStage.StageMusic, true);
            }
            else
            {
                GameController.AudioManager.PlayMainMusic();
            }

            instance.roomTransitionPending = false;
        }

        public static void OnHeroDied()// người chơi đã chết
        {
            if (IsResultFinalized || settlingResult) return;
            if (IsTutorial)
            {
                FinishWheelTrackTrial(false);
                return;
            }
            if (IsTowerRun || !Player.TryToRevive()) FinishDefeat();
        }

        private static void FinishDefeat()
        {
            if (hasDeployedPet)
            {
                hasDeployedPet = false;
                Pets.PetSystem.RecordRunDefeat();
            }
            onDefeat?.Invoke();
            FinalizeRunRewards("Loss", completedNaturally: true);
            if (IsTowerRun) ReturnToMainMenu();
            else instance.gameScreen.StageFailedScreen.Show();
        }

        public static void ForceFail()
        {
            if (IsResultFinalized || settlingResult) return;
            if (IsTutorial)
            {
                FinishWheelTrackTrial(false);
                return;
            }
            onDefeat?.Invoke();

            FinalizeRunRewards("Loss");
            if (IsTowerRun) ReturnToMainMenu();
            else instance.gameScreen.StageFailedScreen.Show();
        }

        private System.Collections.IEnumerator ReturnFromRejectedTowerEntry()
        {
            yield return new WaitUntil(() => !GameController.IsChangingScene);
            ReturnToMainMenu();
        }

        public static void FinalizeRunRewards() => FinalizeRunRewards("Result");

        private static void FinalizeRunRewards(string outcome, bool completedNaturally = false)
        {
            if (IsResultFinalized || settlingResult) return;
            bool recordBasicRun = !IsTowerRun && completedNaturally && CurrentDifficulty == StageDifficulty.Basic && CanRecordDailyStageProgress;
            settlingResult = true;
            double endTime = pausedAt < 0 ? Time.timeAsDouble : pausedAt;
            double elapsed = endTime - statisticsStartedAt - pausedDuration;
            ResultDamage = damageDealt;
            ResultDps = elapsed > 0 ? damageDealt / elapsed : 0;
            try
            {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
                var wallets = RunTelemetry.Enabled ? GameController.CurrenciesManager : null;
                int goldBefore = wallets?.GetCurrency("gold", false)?.Amount ?? 0;
                int gemsBefore = wallets?.GetCurrency("gem", false)?.Amount ?? 0;
#endif
                ResultNightmareKills = ContinuePlayingSave.NightmareKills;
                ResultWasEndless = IsEndlessRun;
                ResultProgress = TryGetRunProgress(out var reached) ? reached : (RunProgress?)null;
                if (ResultWasEndless)
                {
                    var registeredStage = instance.stageDatabase.GetStageData(StageIndex);
                    ResultEndlessWaves = ContinuePlayingSave.EndlessWavesCleared;
                    ResultWasDeveloperStageTest = ContinuePlayingSave.IsDeveloperStageTest;
                    bool isolatedTrial = instance.TestingData != null || StageDifficultyTrial.IsActive ||
                        (!ResultWasDeveloperStageTest && ContinuePlayingSave.IsDailyAchievementTrial);
                    if (!isolatedTrial)
                        StageSave.RecordNightmareResult(registeredStage, ResultEndlessWaves, ResultNightmareKills, ResultWasDeveloperStageTest);
                    ResultNightmareBestWave = StageSave.GetNightmareBestWave(registeredStage, ResultWasDeveloperStageTest);
                }
                DropManager.GrantPickedUpItems();
                GameController.CurrenciesManager.ApplyGameplayAmounts();
                if (outcome == "Win" && !IsTowerRun && !ResultWasEndless && instance.TestingData == null &&
                    !StageDifficultyTrial.IsActive && !ContinuePlayingSave.IsDeveloperStageTest)
                {
                    var campaign = instance.stageDatabase.GetStageData(StageIndex).CampaignNumber;
                    DropManager.GrantClearReward(instance.stageDatabase.GetClearReward(CurrentDifficulty, campaign));
                }
                if (HasCampaignTimer) instance.resultSecondsRemaining = CampaignSecondsRemaining;
                ContinuePlayingSave.Disable();
                if (recordBasicRun)
                    GameController.AchievementsManager?.RecordDaily(Achievements.DailyAchievementType.BasicRunsPlayed);
                WuxingEncounter.EndRun();
                GameController.DailyQuestsManager?.FlushPending();
                GameController.AchievementsManager?.FlushPending();
                GameController.ArmoryManager.Crafting?.FlushPending();
                IsResultFinalized = true;
                instance.heroSkill?.End();
                GameScreen.PrepareForResult();
                ResultProfileXp = MrX.Progression.PlayerProgression.SettleRun();
                var saves = GameController.SaveManager as Save.SaveManager;
                if (saves != null)
                    saves.CommitGameplayBatch();
                else
                    GameController.SaveManager.Save(false);
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
                if (wallets != null)
                    RunTelemetry.EndBalanceRun(outcome, elapsed,
                        (wallets.GetCurrency("gold", false)?.Amount ?? 0) - goldBefore,
                        (wallets.GetCurrency("gem", false)?.Amount ?? 0) - gemsBefore,
                        ResultProfileXp);
#endif
                MrX.Progression.PlayerProgression.NotifyRunSettled(ResultProfileXp);
            }
            finally { settlingResult = false; }
        }

        public static void RecalculateEnemyMultipliers()//tính toán lại các hệ số nhân sát thương và máu của kẻ thù
        {
            int roomIndex = CurrentRoomIndex;
            int waveIndex = Room.CurrentWaveIndex;
            if (HasMixedNightmareRoom)
            {
                // Keep the selected stage's difficulty curve across the new sequence of single-wave rooms.
                float progress = roomIndex / (float)Mathf.Max(1, ActiveRoomCount - 1);
                roomIndex = Mathf.RoundToInt(progress * (StageData.RoomsCount - 1));
                if (StageData.RoomsCount == 1)
                    waveIndex = Mathf.RoundToInt(progress * (StageData.GetRoom(0).Waves.Length - 1));
            }
            var multipliers = StageData.GetEnemyMultipliers(CurrentDifficulty, roomIndex, waveIndex, CurrentNightmareCycle);
#if UNITY_EDITOR
            if (HasTrialPacing)
                instance.campaignPacing.GetFactors(StageData.CampaignNumber, CurrentDifficulty,
                    RoomsShuffler.GetShuffledWaveIndex(Room.CurrentWave), RoomsShuffler.GetWaveCount(),
                    out instance.trialEnemyScale, out instance.trialBossScale);
#endif
            if (IsNightmareAssault)
            {
                int roomsCleared = NightmareRoomCompletion.Value - 1;
                multipliers.x *= Mathf.Min(1.50f, 1.25f + roomsCleared * 0.009f);
                multipliers.y *= Mathf.Min(1.65f, 1.30f + roomsCleared * 0.012f);
            }
            EnemyDamageMultiplier = multipliers.x;
            EnemyHPMultiplier = multipliers.y;
        }

        public static void ReturnToMainMenu()//quay lại menu chính
        {
            // Debug.Log("[RETURN] 1 - START");

            if (IsResultFinalized && ResultWasEndless && instance != null)
                GameController.NightmareStageToSelect = instance.stageDatabase.GetStageData(StageIndex).StageId;
            if (instance != null) instance.heroSkill?.End();
            GameController.UpgradesManager.OnStageUnloaded();
            // Debug.Log("[RETURN] 2 - Unloaded DONE");    
            onDefeat = null;
            // Debug.Log("[RETURN] 3 - Before LoadMainMenu");
            GameController.LoadMainMenu();
            // Debug.Log("[RETURN] 4 - LoadMainMenu DONE");
        }
    }
}
