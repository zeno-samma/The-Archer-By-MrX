using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using MrX.Abilities.UI;
using MrX.Enemy;
using MrX.Player;
using MrX.Save;
using MrX.StageCreator;
using MrX.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    public static class MageTrialLauncher
    {
        public const string CombatEnabledKey = "MrX.MageTrialLauncher.CombatEnabled";
        private const string RequestedKey = "MrX.MageTrialLauncher.Requested";
        private const string SmokeRequestedKey = "MrX.MageTrialLauncher.SmokeRequested";
        private const string ReopenKey = "MrX.MageTrialLauncher.ReopenAfterSmoke";
        private const string MenuPath = "Tools/MrX Studio/Trial/Play Skeleton Mage";
        private const int StageNumber = 10;
        private const int RoomIndex = 0;
        private const int WaveIndex = 32;
        private static readonly StageDifficulty Difficulty = StageDifficulty.Basic;
        private static readonly FieldInfo SelectorSlots = typeof(AbilitySelectorBehavior).GetField(
            "slots", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo MageHealthbar = typeof(EnemyBehavior).GetField(
            "healthbar", BindingFlags.Instance | BindingFlags.NonPublic);

        private static double startupDeadline;
        private static double restartEarliest;
        private static bool startedRun;
        private static bool pickedOpeningAbility;
        private static LanternSmoke smokeTest;

        static MageTrialLauncher()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            if (SessionState.GetBool(ReopenKey, false)) QueueReopen();
        }

        [MenuItem(MenuPath, true)]
        private static bool CanOpen() => StageDifficultyPlaytest.CanStart && !StageDifficultyTrial.IsActive;

        [MenuItem(MenuPath)]
        private static void OpenFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Open);
        public static void Open() => OpenTrial(false);

        public static void OpenForVerification() => OpenTrial(true);

        private static void OpenTrial(bool smoke)
        {
            if (!CanOpen())
            {
                Debug.LogError("[Mage Trial] Open Main Menu in Edit Mode before starting the Skeleton Mage trial.");
                return;
            }

            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            var stage = FindStage(database);
            var waves = stage != null && stage.RoomsCount > RoomIndex ? stage.GetRoom(RoomIndex).Waves : null;
            if (stage == null || !stage.UsesDifficulties || waves == null || waves.Length <= WaveIndex || !waves[WaveIndex].UseWuxingBoss ||
                !waves[WaveIndex].EnemySpawns.Exists(spawn => spawn.EnemyType == EnemyType.SkeletonMage))
            {
                Debug.LogError("[Mage Trial] Main campaign Stage 10 room 1 wave 33 does not contain the configured Mage boss.");
                return;
            }

            SessionState.SetBool(RequestedKey, true);
            SessionState.SetBool(CombatEnabledKey, true);
            SessionState.SetBool(SmokeRequestedKey, smoke);
            try
            {
                StageDifficultyPlaytest.Start(stage, Difficulty, startingRoom: RoomIndex, startingWave: WaveIndex);
                Debug.Log("[Mage Trial] Loading an isolated profile for Stage 10, Basic, wave 33.");
            }
            catch (Exception)
            {
                ClearTrialRequest();
                throw;
            }
        }

        private static StageData FindStage(StageDatabase database) => database == null ? null :
            Array.Find(database.Stages, stage => stage != null && stage.CampaignNumber == StageNumber);

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                StopWatching();
                StopSmoke();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    ClearTrialRequest();
                    if (SessionState.GetBool(ReopenKey, false)) QueueReopen();
                }
                return;
            }

            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(RequestedKey, false))
                return;

            startupDeadline = EditorApplication.timeSinceStartup + 75d;
            startedRun = false;
            pickedOpeningAbility = false;
            if (SessionState.GetBool(SmokeRequestedKey, false)) smokeTest = new LanternSmoke();
            EditorApplication.update += WatchTrial;
        }

        private static void QueueReopen()
        {
            restartEarliest = EditorApplication.timeSinceStartup + 0.5d;
            EditorApplication.update -= ReopenAfterSmoke;
            EditorApplication.update += ReopenAfterSmoke;
        }

        private static void ReopenAfterSmoke()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < restartEarliest) return;

            bool ready = CanOpen() && !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
                string.IsNullOrEmpty(SessionState.GetString(SerializationHelper.VerificationDirectoryKey, ""));
            if (!ready && now < restartEarliest + 15d) return;

            EditorApplication.update -= ReopenAfterSmoke;
            SessionState.EraseBool(ReopenKey);
            if (ready) Open();
            else Debug.LogWarning("[Mage Trial] Automatic restart timed out while waiting for Edit Mode and the isolated profile to close.");
        }

        private static void WatchTrial()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > startupDeadline)
            {
                Fail("The stage or the opening ability selector did not finish loading.");
                return;
            }

            if (EditorApplication.isPaused) EditorApplication.isPaused = false;

            if (!startedRun)
            {
                if (!StageDifficultyTrial.IsActive || !SessionState.GetBool(StageDifficultyTrial.SeededKey, false) ||
                    GameController.MainMenuScreenBehavior == null || GameController.MenuEconomy == null ||
                    GameController.ArmoryManager?.Bag == null) return;

                var stage = FindStage(AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath));
                if (!StageDifficultyPlaytest.TryEquipTrialWeapon() || !GameController.TryStartNewRun(stage, Difficulty))
                {
                    Fail("Could not equip an eligible weapon and start the isolated run.");
                    return;
                }

                startedRun = true;
                return;
            }

            if (!pickedOpeningAbility && TryPickOpeningAbility())
            {
                pickedOpeningAbility = true;
                return;
            }

            var room = StageController.Room;
            var player = StageController.Player;
            if (room == null || !room.IsLoaded || room.CurrentWaveIndex != WaveIndex ||
                StageController.StageData?.CampaignNumber != StageNumber || player == null || !player.IsPlaying ||
                !player.IsAlive || !player.IsMovingAlowed || Time.timeScale < 0.99f) return;

            var skeletons = UnityEngine.Object.FindObjectsByType<SkeletonEnemyBehavior>();
            var mage = Array.Find(skeletons, enemy => enemy.Data?.EnemyType == EnemyType.SkeletonMage && enemy.IsAlive);
            if (!mage || UnityEngine.Object.FindObjectsByType<MageSoulLantern>().Length < 2) return;

            StopWatching();
            if (smokeTest != null)
            {
                SessionState.EraseBool(SmokeRequestedKey);
                smokeTest.Start(mage, player);
                return;
            }

            var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameViewType != null) EditorWindow.GetWindow(gameViewType).Focus();
            EditorApplication.isPaused = true;

            Debug.Log("[Mage Trial] READY: Stage 10 / Basic / Wave 33 / Skeleton Mage. " +
                (EditorApplication.isPaused ? "Press Unity Pause to resume." : "The game is running."));
        }

        private static void StopSmoke()
        {
            smokeTest?.Dispose();
            smokeTest = null;
        }

        private sealed class LanternSmoke : IDisposable
        {
            private const int AllFourRings = 0b1111;

            [Flags]
            private enum Spells { None = 0, Swap = 1, Fire = 2, Ring = 4, All = Swap | Fire | Ring }

            private enum PauseCheck { None, Aim, Projectile }

            private static readonly FieldInfo ResumeButton = typeof(PauseScreenBehavior).GetField(
                "resumeButton", BindingFlags.Instance | BindingFlags.NonPublic);
            private static readonly FieldInfo AttackInterruptedUntil = typeof(PlayerBehavior).GetField(
                "elementHurtUntil", BindingFlags.Instance | BindingFlags.NonPublic);
            private static readonly PropertyInfo PlayerDetector = typeof(PlayerBehavior).GetProperty(
                "EnemiesDetector", BindingFlags.Instance | BindingFlags.NonPublic);
            private static readonly FieldInfo DetectorTargets = typeof(EnemiesDetector).GetField(
                "detectedEnemies", BindingFlags.Instance | BindingFlags.NonPublic);
            private SkeletonEnemyBehavior mage;
            private PlayerBehavior ranger;
            private EnemyBehavior testLantern;
            private HealthbarBehavior testLanternHealthbar;
            private ICollection<EnemyBehavior> detectedEnemies;
            private Spells phaseOne;
            private Spells phaseTwo;
            private string orbDestination;
            private bool swapRecovering;
            private int swapStaffShots;
            private int completedStaffSwaps;
            private bool swapSequenceInvalid;
            private string aimingLanterns;
            private string firingLanterns;
            private bool ringInProgress;
            private bool ringEventsInOrder;
            private int ringsLaunched;
            private int ringsReachedWalls;
            private int fourRingCasts;
            private bool fiveLanternsPlaced;
            private bool fiveLanternsTargetable;
            private int phaseTwoActivations;
            private bool requestedPhaseTwo;
            private bool requestedDefeat;
            private bool cleanedUp;
            private bool phaseChangedDuringRing;
            private bool aimPausePassed;
            private bool projectilePausePassed;
            private bool attackSuppressed;
            private float previousAttackInterruption;
            private bool rangerMoved;
            private Vector3 rangerStartPosition;
            private Quaternion rangerStartRotation;
            private float lanternInitialHP;
            private bool lanternSelected;
            private bool lanternHitByRanger;
            private bool lanternDefeatRequested;
            private bool lanternRemoved;
            private float lockedAt;
            private PauseCheck pauseCheck;
            private PauseScreenBehavior pauseScreen;
            private MageSoulFireProjectile pausedProjectile;
            private Vector3 frozenPosition;
            private float frozenTime;
            private double resumeAfter;
            private double deadline;

            public LanternSmoke() => Application.logMessageReceived += Capture;

            public void Start(SkeletonEnemyBehavior boss, PlayerBehavior player)
            {
                mage = boss;
                ranger = player;
                if (AttackInterruptedUntil?.GetValue(player) is not float interruptedUntil)
                {
                    Finish(false);
                    return;
                }

                previousAttackInterruption = interruptedUntil;
                AttackInterruptedUntil.SetValue(player, float.PositiveInfinity);
                attackSuppressed = true;
                deadline = EditorApplication.timeSinceStartup + 75d;
                player.MakeInvincible(85f, false);
                EditorApplication.update += Tick;
            }

            private void Capture(string message, string stackTrace, LogType type)
            {
                const string prefix = "[Mage Trial] ";
                if (!message.StartsWith(prefix, StringComparison.Ordinal)) return;
                string entry = message.Substring(prefix.Length);
                if (entry == "Lanterns ready: 2 active / 5 placed")
                    fiveLanternsPlaced = UnityEngine.Object.FindObjectsByType<MageSoulLantern>().Length == 5 &&
                        TargetableLanterns().Count() == 2;
                else if (entry == "Phase 2: five lanterns active")
                {
                    phaseTwoActivations++;
                    phaseChangedDuringRing |= ringInProgress;
                    fiveLanternsTargetable = TargetableLanterns().Count() == 5;
                }
                else if (entry == "Cleaned up lantern spells") cleanedUp = true;
                else if (entry.StartsWith("Vòng Tang", StringComparison.Ordinal)) CaptureRing(entry);
                else if (entry.StartsWith("Tráo Hồn:", StringComparison.Ordinal)) CaptureSwap(entry);
                else if (entry.StartsWith("Hỏa Hồn:", StringComparison.Ordinal)) CaptureFire(entry);
            }

            private void CaptureSwap(string entry)
            {
                if (entry == "Tráo Hồn: staff shot")
                {
                    swapSequenceInvalid |= !swapRecovering;
                    swapStaffShots++;
                    return;
                }

                if (entry == "Tráo Hồn: recovery finished")
                {
                    if (swapRecovering && swapStaffShots == 1)
                    {
                        completedStaffSwaps++;
                        Record(Spells.Swap);
                    }
                    else swapSequenceInvalid = true;
                    swapRecovering = false;
                    return;
                }

                var flight = Regex.Match(entry, @"^Tráo Hồn: orb in flight ([0A-E]) -> ([A-E])$");
                if (flight.Success && flight.Groups[1].Value != flight.Groups[2].Value)
                {
                    orbDestination = flight.Groups[2].Value;
                    swapRecovering = false;
                    return;
                }

                var arrival = Regex.Match(entry, @"^Tráo Hồn: arrived ([A-E]); recovery (\d+[.,]\d+) s$");
                if (!arrival.Success || arrival.Groups[1].Value != orbDestination) return;
                orbDestination = null;
                swapStaffShots = 0;
                swapRecovering = float.TryParse(arrival.Groups[2].Value.Replace(',', '.'), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float recovery) && Mathf.Approximately(recovery, 1.5f);
            }

            private void CaptureFire(string entry)
            {
                var fire = Regex.Match(entry, @"^Hỏa Hồn: (aim locked|fired|5 shots each) from ([A-E]) \+ ([A-E])$");
                if (!fire.Success) return;

                char first = fire.Groups[2].Value[0];
                char second = fire.Groups[3].Value[0];
                if (first == second) return;
                string pair = first < second ? $"{first}{second}" : $"{second}{first}";

                if (fire.Groups[1].Value == "aim locked")
                {
                    aimingLanterns = pair;
                    firingLanterns = null;
                    lockedAt = Time.time;
                    if (!aimPausePassed) pauseCheck = PauseCheck.Aim;
                    return;
                }

                if (fire.Groups[1].Value == "fired")
                {
                    if (aimingLanterns != pair) return;
                    firingLanterns = pair;
                    aimingLanterns = null;
                    if (!projectilePausePassed) pauseCheck = PauseCheck.Projectile;
                    Debug.Log($"[Mage Trial] Fire aim held for {Time.time - lockedAt:F2} scaled s");
                    return;
                }

                if (firingLanterns != pair) return;
                firingLanterns = null;
                Record(Spells.Fire);
            }

            private void CaptureRing(string entry)
            {
                if (entry == "Vòng Tang: expanding with open gap")
                {
                    ringEventsInOrder = !ringInProgress;
                    ringInProgress = true;
                    ringsLaunched = 0;
                    ringsReachedWalls = 0;
                    return;
                }

                if (!ringInProgress) return;
                if (entry == "Vòng Tang finished")
                {
                    ringInProgress = false;
                    if (ringEventsInOrder && ringsLaunched == AllFourRings && ringsReachedWalls == AllFourRings)
                    {
                        fourRingCasts++;
                        Record(Spells.Ring);
                    }
                    return;
                }

                var launch = Regex.Match(entry, @"^Vòng Tang: ring ([1-4])/4 launched$");
                if (launch.Success)
                {
                    int ring = 1 << (launch.Groups[1].Value[0] - '1');
                    ringEventsInOrder &= (ringsLaunched & ring) == 0;
                    ringsLaunched |= ring;
                    return;
                }

                var wall = Regex.Match(entry, @"^Vòng Tang: reached walls for ring ([1-4])/4 at .+$");
                if (!wall.Success) return;
                int reached = 1 << (wall.Groups[1].Value[0] - '1');
                ringEventsInOrder &= (ringsLaunched & reached) != 0 && (ringsReachedWalls & reached) == 0;
                ringsReachedWalls |= reached;
            }

            private void Record(Spells spell)
            {
                if (phaseTwoActivations > 0) phaseTwo |= spell;
                else phaseOne |= spell;
            }

            private void Tick()
            {
                if (EditorApplication.timeSinceStartup > deadline || (!requestedDefeat && (!mage || !mage.IsAlive)))
                {
                    Finish(false);
                    return;
                }
                if (pauseCheck != PauseCheck.None && CheckGameplayPause()) return;

                if (!requestedPhaseTwo && ringInProgress && phaseOne == (Spells.Swap | Spells.Fire))
                {
                    if (MageHealthbar?.GetValue(mage) is not HealthbarBehavior bar)
                    {
                        Finish(false);
                        return;
                    }
                    requestedPhaseTwo = true;
                    bar.Subtract(Mathf.Max(0f, bar.HP - bar.MaxHP * 0.49f));
                }

                if (!requestedDefeat && phaseTwo == Spells.All &&
                    (lanternRemoved || VerifyLanternTarget()) &&
                    Array.Exists(UnityEngine.Object.FindObjectsByType<MageSoulFireProjectile>(), shot => shot.IsLaunched))
                {
                    requestedDefeat = true;
                    mage.Kill();
                }

                if (requestedDefeat && cleanedUp && (!mage || !mage.IsAlive))
                    Finish(fiveLanternsPlaced && fiveLanternsTargetable && phaseOne == Spells.All && phaseTwoActivations == 1 &&
                        !phaseChangedDuringRing && !swapSequenceInvalid && aimPausePassed && projectilePausePassed && lanternRemoved &&
                        UnityEngine.Object.FindObjectsByType<MageSoulLantern>().Length == 0 &&
                        !Array.Exists(UnityEngine.Object.FindObjectsByType<MageSoulFireProjectile>(), shot => shot.IsLaunched));
            }

            private static IEnumerable<EnemyBehavior> TargetableLanterns() =>
                UnityEngine.Object.FindObjectsByType<MageSoulLantern>()
                    .Select(visual => visual.GetComponent<EnemyBehavior>())
                    .Where(enemy => enemy && enemy.IsAlive && enemy.IsColliderEnabled);

            private bool VerifyLanternTarget()
            {
                if (!rangerMoved)
                {
                    testLantern = TargetableLanterns().OrderByDescending(enemy =>
                        (enemy.Position - mage.Position).sqrMagnitude).FirstOrDefault();
                    if (!testLantern || MageHealthbar?.GetValue(testLantern) is not HealthbarBehavior healthbar ||
                        PlayerDetector?.GetValue(ranger) is not EnemiesDetector detector ||
                        DetectorTargets?.GetValue(detector) is not ICollection<EnemyBehavior> targets)
                    {
                        Finish(false);
                        return false;
                    }

                    testLanternHealthbar = healthbar;
                    detectedEnemies = targets;
                    lanternInitialHP = healthbar.HP;
                    rangerStartPosition = ranger.Position;
                    rangerStartRotation = ranger.Transform.rotation;
                    rangerMoved = true;
                    Vector3 lanternAtFloor = testLantern.Position;
                    lanternAtFloor.y = rangerStartPosition.y;
                    ranger.Transform.position = Vector3.MoveTowards(lanternAtFloor, rangerStartPosition, 1.15f);
                    Physics.SyncTransforms();
                    return false;
                }

                if (!lanternSelected)
                {
                    var room = StageController.Room;
                    if (!testLantern || !testLantern.IsAlive || room == null || ranger.ClosestEnemy != testLantern ||
                        !detectedEnemies.Contains(testLantern) ||
                        room.GetClosestEnemy(testLantern.Position, IsTestLantern) != testLantern) return false;

                    lanternSelected = true;
                    testLanternHealthbar.OnHPDamaged += OnTestLanternDamaged;
                    RestoreRangerAttack();
                    Debug.Log($"[Mage Trial] Ranger and room selected lantern {testLantern.name} at {lanternInitialHP:F1} HP.");
                    return false;
                }

                if (!lanternHitByRanger) return false;
                if (!lanternDefeatRequested)
                {
                    lanternDefeatRequested = true;
                    if (testLantern && testLantern.IsAlive) testLantern.Kill();
                }

                bool deactivated = !testLantern || (!testLantern.IsAlive && !testLantern.IsColliderEnabled);
                lanternRemoved = deactivated && !IsTestLantern(ranger.ClosestEnemy) &&
                    !detectedEnemies.Contains(testLantern) &&
                    StageController.Room.GetClosestEnemy(ranger.Position, IsTestLantern) == null;
                if (!lanternRemoved) return false;

                RestoreRangerPosition();
                Debug.Log("[Mage Trial] Defeated lantern removed from Ranger and room targeting.");
                return true;
            }

            private bool IsTestLantern(EnemyBehavior enemy) => ReferenceEquals(enemy, testLantern);

            private void OnTestLanternDamaged(float damage)
            {
                testLanternHealthbar.OnHPDamaged -= OnTestLanternDamaged;
                lanternHitByRanger = true;
                Debug.Log($"[Mage Trial] Ranger dealt {damage:F1} damage to the lantern with normal combat.");
            }

            private void RestoreRangerAttack()
            {
                if (!attackSuppressed || !ranger) return;
                AttackInterruptedUntil.SetValue(ranger, previousAttackInterruption);
                attackSuppressed = false;
            }

            private void RestoreRangerPosition()
            {
                if (!rangerMoved || !ranger) return;
                ranger.Transform.SetPositionAndRotation(rangerStartPosition, rangerStartRotation);
                rangerMoved = false;
                Physics.SyncTransforms();
            }

            private bool CheckGameplayPause()
            {
                if (pauseScreen == null)
                {
                    pauseScreen = UnityEngine.Object.FindAnyObjectByType<PauseScreenBehavior>(FindObjectsInactive.Include);
                    if (pauseScreen == null || ResumeButton?.GetValue(pauseScreen) is not Button)
                    {
                        pauseCheck = PauseCheck.None;
                        return false;
                    }
                    if (pauseCheck == PauseCheck.Projectile)
                        pausedProjectile = Array.Find(UnityEngine.Object.FindObjectsByType<MageSoulFireProjectile>(), shot => shot.IsLaunched);
                    resumeAfter = 0d;
                    pauseScreen.Show();
                    return true;
                }

                if (Time.timeScale > 0f) return true;
                double now = EditorApplication.timeSinceStartup;
                if (resumeAfter == 0d)
                {
                    frozenTime = Time.time;
                    frozenPosition = pausedProjectile != null ? pausedProjectile.transform.position : Vector3.zero;
                    resumeAfter = now + 0.75d;
                    return true;
                }
                if (now < resumeAfter) return true;

                bool held = Mathf.Approximately(frozenTime, Time.time);
                if (pauseCheck == PauseCheck.Aim) aimPausePassed = held && aimingLanterns != null;
                else projectilePausePassed = held && pausedProjectile != null && pausedProjectile.IsLaunched &&
                    Vector3.Distance(frozenPosition, pausedProjectile.transform.position) < 0.001f;
                Debug.Log($"[Mage Trial] Gameplay Pause verified: aim={aimPausePassed}, projectile={projectilePausePassed}");
                ((Button)ResumeButton.GetValue(pauseScreen)).onClick.Invoke();
                pauseScreen = null;
                pausedProjectile = null;
                pauseCheck = PauseCheck.None;
                return false;
            }

            private void Finish(bool passed)
            {
                StopSmoke();
                Debug.Log($"[Mage Trial] SMOKE complete: passed={passed}, fiveLanternsPlaced={fiveLanternsPlaced}, " +
                    $"phaseOne={phaseOne}, phaseTwo={phaseTwo}, fiveLanternsTargetable={fiveLanternsTargetable}, phaseTwoActivations={phaseTwoActivations}, " +
                    $"lanternSelected={lanternSelected}, lanternHitByRanger={lanternHitByRanger}, lanternRemoved={lanternRemoved}, " +
                    $"completedStaffSwaps={completedStaffSwaps}, swapSequenceInvalid={swapSequenceInvalid}, " +
                    $"fourRingCasts={fourRingCasts}, aimPause={aimPausePassed}, projectilePause={projectilePausePassed}, cleanedUp={cleanedUp}");
                if (!EditorApplication.isPlaying) return;
                SessionState.SetBool(ReopenKey, true);
                EditorApplication.ExitPlaymode();
            }

            public void Dispose()
            {
                Application.logMessageReceived -= Capture;
                EditorApplication.update -= Tick;
                if (!ReferenceEquals(testLanternHealthbar, null))
                    testLanternHealthbar.OnHPDamaged -= OnTestLanternDamaged;
                RestoreRangerAttack();
                RestoreRangerPosition();
            }
        }

        private static bool TryPickOpeningAbility()
        {
            var selector = UnityEngine.Object.FindAnyObjectByType<AbilitySelectorBehavior>();
            if (selector == null || !selector.IsOpen ||
                SelectorSlots?.GetValue(selector) is not IEnumerable<AbilitySelectorSlotBehavior> slots)
                return false;

            foreach (var slot in slots)
            {
                if (slot?.MainCard?.Selectable is not Button button || !button.isActiveAndEnabled || !button.IsInteractable())
                    continue;

                button.onClick.Invoke();
                return true;
            }

            return false;
        }

        private static void Fail(string reason)
        {
            StopWatching();
            StopSmoke();
            ClearTrialRequest();
            Debug.LogError("[Mage Trial] " + reason);
        }

        private static void ClearTrialRequest()
        {
            SessionState.EraseBool(RequestedKey);
            SessionState.EraseBool(SmokeRequestedKey);
            SessionState.EraseBool(CombatEnabledKey);
        }

        private static void StopWatching()
        {
            EditorApplication.update -= WatchTrial;
            SessionState.EraseBool(RequestedKey);
        }
    }
}
