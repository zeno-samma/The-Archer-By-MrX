using MrX.Currency;
using MrX.Development;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrX
{
    using MrX.Audio;
    using MrX.Easing;
    using MrX.Input;
    using MrX.UI;
    using MrX.Upgrades;
    using Save;
    using Vibration;

    [DefaultExecutionOrder(-100)]
    public class GameController : MonoBehaviour
    {
        private static GameController instance;
        public static bool IsInitialized => instance != null;

        public static ISaveManager SaveManager { get; protected set; }
        public static ICurrenciesManager CurrenciesManager { get; protected set; }
        public static MenuEconomyService MenuEconomy { get; private set; }
        private static bool changingScene;
        private static StageData pendingTower;
        public static IVibrationManager VibrationManager { get; protected set; }
        public static IAudioManager AudioManager { get; protected set; }
        public static IInputManager InputManager { get; protected set; }
        public static IUpgradesManager UpgradesManager { get; protected set; }
        public static ArmoryManager ArmoryManager { get; protected set; }
        public static Quests.DailyQuestsManager DailyQuestsManager { get; private set; }
        public static Achievements.AchievementsManager AchievementsManager { get; private set; }

        public static MainMenuScreenBehavior MainMenuScreenBehavior { get; protected set; }
        internal static string NightmareStageToSelect { get; set; }

        [SerializeField] protected SceneSettings sceneSettings;
        private DeveloperToolsSettings developerTools;
        internal static DeveloperToolsSettings DeveloperSettings => instance != null ? instance.developerTools : null;
        internal static bool IsTowerEnabled => DeveloperSettings?.ShowHeavenlyTower == true;

        internal static bool? GetOptionalMenuPageAvailability(MainMenuPageType pageType) => pageType switch
        {
            MainMenuPageType.Shop => DeveloperSettings?.ShowShop == true,
            MainMenuPageType.Forge => DeveloperSettings?.ShowForge == true,
            _ => null
        };

        public static SceneSettings SceneSettings => instance.sceneSettings;
        internal static Combat.PcCharacterBaseStats CharacterBaseStats => instance != null ? instance.sceneSettings?.CharacterBaseStats : null;
        internal static Combat.PcEnemyStatsData EnemyStatCurves => instance != null ? instance.sceneSettings?.EnemyStatCurves : null;

        // Indicates that the main menu is just loaded, and not exited from the game scene
        public static bool FirstTimeLoaded { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        protected static void ResetStatics()
        {
            instance = null;

            FirstTimeLoaded = true;

            SaveManager = null;
            CurrenciesManager = null;
            MenuEconomy = null;
            changingScene = false;
            pendingTower = null;
            VibrationManager = null;
            AudioManager = null;
            InputManager = null;
            UpgradesManager = null;
            ArmoryManager = null;
            DailyQuestsManager = null;
            AchievementsManager = null;

            MainMenuScreenBehavior = null;
            NightmareStageToSelect = null;
        }

        protected virtual void Awake()
        {
            if (instance != null)
            {
                Destroy(gameObject);

                FirstTimeLoaded = false;

                return;
            }

            instance = this;

            FirstTimeLoaded = true;
            developerTools = FindDeveloperToolsSettings();

            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 120; // Giới hạn ổn định ở 120 FPS
            QualitySettings.vSyncCount = 0;   // Tắt VSync để tránh kẹt khung hình
        }

        #region Registering Managers
        public static bool RegisterSaveManager(ISaveManager saveManager)
        {
            if (SaveManager != null) return false;
            SaveManager = saveManager;

            return true;
        }

        public static bool RegisterArmoryManager(ArmoryManager armoryManager)
        {
            if (ArmoryManager != null) return false;
            ArmoryManager = armoryManager;
            return true;
        }

        public static bool RegisterCurrenciesManager(ICurrenciesManager currenciesManager)
        {
            if (CurrenciesManager != null) return false;
            CurrenciesManager = currenciesManager;
            return true;
        }

        public static bool RegisterVibrationManager(IVibrationManager vibrationManager)
        {
            if (VibrationManager != null) return false;
            VibrationManager = vibrationManager;
            return true;
        }

        public static bool RegisterAudioManager(IAudioManager audioManager)
        {
            if (AudioManager != null) return false;
            AudioManager = audioManager;
            return true;
        }

        public static bool RegisterInputManager(IInputManager inputManager)
        {
            if (InputManager != null) return false;
            InputManager = inputManager;
            return true;
        }

        public static bool RegisterUpgradesManager(IUpgradesManager upgradesManager)
        {
            if (UpgradesManager != null) return false;
            UpgradesManager = upgradesManager;
            return true;
        }

        public static bool RegisterMainMenuScreenBehavior(MainMenuScreenBehavior mainMenuScreenBehavior)
        {
            MainMenuScreenBehavior = mainMenuScreenBehavior;
            return true;
        }

        #endregion

        // The Android canvas owns the settings reference and is also present in the PC menu scene.
        internal static DeveloperToolsSettings FindDeveloperToolsSettings()
        {
            foreach (var panel in FindObjectsByType<DeveloperToolsPanel>(FindObjectsInactive.Include))
                if (panel.Settings != null) return panel.Settings;

            return null;
        }

        private void Start()
        {
            StartCoroutine(TrustedClock.Synchronize());
            GraphicsEffectsSettings.Initialize(SaveManager);
            AutoSkillSettings.Initialize(SaveManager);
            var stageProgress = SaveManager.GetSave<StageSave>("Stage");
            stageProgress.Init();
            stageProgress.SetDeveloperToolsSettings(developerTools);
            WheelTrackTrial.BeginIfNeeded();
            Skills.SkillTree.RefundOverspentPoints();

            var dailyQuestsDatabase = Resources.Load<Quests.DailyQuestsDatabase>(Quests.DailyQuestsDatabase.ResourcePath);
            if (dailyQuestsDatabase != null)
            {
                DailyQuestsManager = gameObject.AddComponent<Quests.DailyQuestsManager>();
                DailyQuestsManager.Initialize(dailyQuestsDatabase);
            }

            EasingManager.DoNextFrame(() =>
            {
                ApplyConfiguredStarterProfile();
                ChechForTesting();
            });
            var achievementsDatabase = Resources.Load<Achievements.AchievementsDatabase>(Achievements.AchievementsDatabase.ResourcePath);
            if (achievementsDatabase != null)
            {
                AchievementsManager = gameObject.AddComponent<Achievements.AchievementsManager>();
                AchievementsManager.Initialize(achievementsDatabase);
                EasingManager.DoNextFrame(() => AchievementsManager.RestoreKnownProgress(
                    SaveManager.GetSave<StageSave>("Stage"), SaveManager.GetSave<ArmorySave>("Armory"),
                    SaveManager.GetSave<UpgradesSave>("Upgrades Save")));
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            InputManager.InputAsset.UI.Click.performed += MusicStartWebGL;
#else
            EasingManager.DoNextFrame(AudioManager.PlayMainMusic);
#endif
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) TrustedClock.Resume();
        }

        internal static void ApplyConfiguredStarterProfile() =>
            StarterProfile.Apply(DeveloperSettings, ArmoryManager, CurrenciesManager, SaveManager);

#if UNITY_WEBGL && !UNITY_EDITOR
        protected virtual void MusicStartWebGL(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            InputManager.InputAsset.UI.Click.performed -= MusicStartWebGL;

            AudioManager.PlayMainMusic();
        }
#endif

        protected virtual void ChechForTesting()
        {
            var stageSave = SaveManager.GetSave<StageSave>("Stage");

            var testingData = stageSave.GetTestingData();

            if (testingData != null && ArmoryManager?.HasEquippedWeapon == true)
            {
                var save = SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
                save.Disable();

                LoadPrepaidStage();
            }
        }

        public static void InitializeMenuEconomy(ICurrenciesManager wallets)
        {
            MenuEconomy = new MenuEconomyService(Resources.Load<MenuEconomySettings>(MenuEconomySettings.ResourcePath), wallets, SaveManager);
        }

        public static bool TryStartNewRun(StageData stage) => TryStartNewRun(stage, StageDifficulty.Basic);

        public static TowerEntryStatus GetTowerEntryStatus(StageData stage)
        {
            if (!IsTowerEnabled || SaveManager == null || !StageDatabase.IsValidTowerLayout(stage))
                return TowerEntryStatus.Unavailable;
            if (SaveManager.GetSave<ContinuePlayingSave>("Continue Playing").HasUnfinishedStageData)
                return TowerEntryStatus.UnfinishedRun;
            if (!TrustedClock.IsConfirmed) return TowerEntryStatus.TimeUnconfirmed;
            var entry = SaveManager.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey);
            if (entry.AlignWith(TrustedClock.UtcNow)) SaveManager.Save(false);
            if (!entry.CanEnter(TrustedClock.UtcNow)) return TowerEntryStatus.DailyLimitReached;
            return ArmoryManager?.HasEquippedWeapon == true ? TowerEntryStatus.Available : TowerEntryStatus.NoWeapon;
        }

        public static bool TryStartTower(StageData stage)
        {
            if (GetTowerEntryStatus(stage) != TowerEntryStatus.Available ||
                !CanChangeScene(SceneSettings.GameScene.SceneName)) return false;

            // Check all three loot pools before spending a daily entry.
            if (!stage.TowerBalance || stage.GetRoom(0).Waves.Length != 3 ||
                !stage.TowerBalance.ValidForLevel(Progression.PlayerProgression.Current.Level, ArmoryManager))
            {
                Debug.LogError("Thiên Tầng Tháp thiếu cấu hình hoặc trang bị hợp lệ cho cấp tài khoản.");
                return false;
            }

            changingScene = true;
            pendingTower = stage;
            SaveManager.GetSave<ContinuePlayingSave>("Continue Playing").Disable();
            CurrenciesManager.ApplyGameplayAmounts();
            instance.StartCoroutine(ChangeScene(SceneSettings.MainMenuScene.SceneName, SceneSettings.GameScene.SceneName));
            return true;
        }

        internal static bool IsEnteringTower(StageData stage) => stage != null && pendingTower == stage;
        internal static bool IsChangingScene => changingScene;

        public static bool TryStartNewRun(StageData stage, StageDifficulty difficulty)
        {
            if (instance == null || stage == null || MenuEconomy == null || ArmoryManager?.HasEquippedWeapon != true ||
                !CanChangeScene(SceneSettings.GameScene.SceneName)) return false;
            var stages = SaveManager.GetSave<StageSave>("Stage");
            if (!stages.CanPlayDifficulty(stage, difficulty)) return false;
            // Set the transition guard before wallet events can reenter the start path.
            changingScene = true;
            if (!MenuEconomy.TrySpendForNewRun(stage.EnergyCost)) { changingScene = false; return false; }
            var run = SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            if (run.HasUnfinishedStageData)
                DiscardUnfinishedRun(run);
            else
            {
                run.Disable();
                CurrenciesManager.ApplyGameplayAmounts();
            }
            run.RememberRun(stage, difficulty);
            run.GetOrCaptureEnemyScalingLevel(Progression.PlayerProgression.Current.Level);
            var stageDatabase = (MainMenuScreenBehavior?.CurrentPage as MainMenuStagesPageBehavior)?.StageDatabase;
            run.IsAlphaProgressRun = stages.RecordsAlphaProgress && !StageDifficultyTrial.IsActive;
            run.IsDeveloperStageTest = stages.IsDeveloperStageRun(stage, difficulty, stageDatabase);
            if (!run.IsDeveloperStageTest) stages.IncrementStageAttempts(stage);
            instance.StartCoroutine(ChangeScene(SceneSettings.MainMenuScene.SceneName, SceneSettings.GameScene.SceneName));
            SaveManager.Save(false);
            return true;
        }

        internal static void ResumeRun(StageDatabase database)
        {
            if (instance == null || database == null || !CanChangeScene(SceneSettings.GameScene.SceneName)) return;
            var run = SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            if (!run.HasUnfinishedStageData) return;
            if (run.HP <= 0f || float.IsNaN(run.HP) || float.IsInfinity(run.HP) ||
                !database.TryGetResumeLayout(run, out _, out _))
            {
                Debug.LogWarning("Run checkpoint is unavailable. Settling the collected rewards in the menu.");
                DiscardUnfinishedRun(run);
                return;
            }

            LoadPrepaidStage();
        }

        internal static void DiscardUnfinishedRun(ContinuePlayingSave run)
        {
            if (!run.HasUnfinishedStageData) return;
            var saves = SaveManager as Save.SaveManager;
            saves?.BeginGameplayBatch();

            ArmoryManager.BossChests.CommitRun(run.RunToken);
            if (run.PickedUpItems != null)
            {
                foreach (var drop in run.PickedUpItems)
                {
                    string itemId = drop?.ItemId;
                    if (string.IsNullOrEmpty(itemId)) continue;
                    var item = ArmoryManager.GetItemData(itemId);
                    if (item == null) continue;
                    ArmoryManager.AddEquipmentLootToBag(item, drop.EquipmentRollSeed);
                }
            }

            run.SavePickedUpItems(System.Array.Empty<StageSave.ItemDropSaveData>());
            run.Disable();
            CurrenciesManager.ApplyGameplayAmounts();
            DailyQuestsManager?.FlushPending();
            AchievementsManager?.FlushPending();
            ArmoryManager.Crafting?.FlushPending();
            int awardedXp = Progression.PlayerProgression.SettleRun();
            if (saves != null) saves.CommitGameplayBatch();
            else SaveManager.Save(false);
            Progression.PlayerProgression.NotifyRunSettled(awardedXp);
        }

        internal static void LoadWheelTrackTrial()
        {
            if (!WheelTrackTrial.InRun || instance == null || changingScene ||
                ArmoryManager?.HasEquippedWeapon != true) return;
            var run = SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            if (run.HasUnfinishedStageData) return;
            run.Disable();
            LoadPrepaidStage();
        }

        // Resuming, testing and the prologue do not spend campaign energy.
        private static void LoadPrepaidStage()
        {
            if (instance == null || ArmoryManager?.HasEquippedWeapon != true ||
                !CanChangeScene(SceneSettings.GameScene.SceneName)) return;
            changingScene = true;
            instance.StartCoroutine(ChangeScene(SceneSettings.MainMenuScene.SceneName, SceneSettings.GameScene.SceneName));

            SaveManager.Save(false);
        }

        public static void LoadMainMenu()
        {
            if (instance == null || !CanChangeScene(SceneSettings.MainMenuScene.SceneName)) return;
            changingScene = true;

            bool settled = StageController.IsLoaded && StageController.IsResultFinalized;
            if (!settled) CurrenciesManager.ApplyGameplayAmounts();

            instance.StartCoroutine(ChangeScene(SceneSettings.GameScene.SceneName, SceneSettings.MainMenuScene.SceneName));

            if (!settled) SaveManager.Save(false);
        }

        private static bool CanChangeScene(string destination)
        {
            if (changingScene || SceneManager.GetActiveScene().name == destination) return false;

            string loadingScene = SceneSettings.LoadingScene.SceneName;
            if (Application.CanStreamedLevelBeLoaded(loadingScene) && Application.CanStreamedLevelBeLoaded(destination))
                return true;

            Debug.LogError($"Cannot change scene to '{destination}'. Check the scene list for '{loadingScene}' and '{destination}'.");
            return false;
        }

        private static IEnumerator ChangeScene(string outgoing, string destination)
        {
            LoadingScreenProgress progressView = null;
            try
            {
                string loadingSceneName = SceneSettings.LoadingScene.SceneName;
                var loadingScene = SceneManager.GetSceneByName(loadingSceneName);
                if (!loadingScene.isLoaded)
                {
                    yield return SceneManager.LoadSceneAsync(loadingSceneName, LoadSceneMode.Additive);
                    loadingScene = SceneManager.GetSceneByName(loadingSceneName);
                }

                foreach (var root in loadingScene.GetRootGameObjects())
                {
                    if (root.TryGetComponent(out progressView)) break;
                }

                if (progressView != null)
                {
                    // Keep the overlay through single-scene activation so 100% means the destination is loaded.
                    DontDestroyOnLoad(progressView.gameObject);
                    yield return null;
                }

                // Keep the outgoing EventSystem until the player can save successfully.
                while (SaveManager is Save.SaveManager saves && saves.NeedsRecovery) yield return null;
                var outgoingScene = SceneManager.GetSceneByName(outgoing);
                if (outgoingScene.isLoaded) yield return SceneManager.UnloadSceneAsync(outgoingScene);

                var load = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Single);
                while (!load.isDone)
                {
                    if (progressView != null)
                        progressView.SetProgress(Mathf.Clamp01(load.progress / 0.9f) * 0.99f);
                    yield return null;
                }

                if (progressView != null)
                {
                    progressView.SetProgress(1f);
                    yield return null;
                }

                if (destination == SceneSettings.MainMenuScene.SceneName)
                {
                    ApplyConfiguredStarterProfile();
                    AudioManager.PlayMainMusic();
                }
            }
            finally
            {
                pendingTower = null;
                if (progressView != null) Destroy(progressView.gameObject);
                changingScene = false;
            }
        }
    }
}
