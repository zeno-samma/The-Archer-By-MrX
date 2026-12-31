using System;
using System.IO;
using System.Reflection;
using MrX.Save;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class PersistenceRegressionVerification
    {
        private const string ExpectedKey = "MrX.Verification.ExpectedGold";
        private const int FixtureGoldHash = 733;
        private const int FixtureUnreadCellHash = 1489;

        [MenuItem("Tools/MrX Studio/Save/Run File Protection Checks")]
        private static void RunProtectedFileChecksFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(RunProtectedFileChecks);
        public static void RunProtectedFileChecks() => Debug.Log(VerifyProtectedFiles());

        public static string VerifyProtectedFiles()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play before running isolated file protection checks.");

            const string fileName = "protected-save-fixture";
            var folder = Path.GetFullPath(Path.Combine("Temp", "Verification", "SaveProtection-" + Guid.NewGuid().ToString("N")));
            var oldPath = SerializationHelper.GetPersistentFilePath(fileName);
            var oldDirectory = oldPath == SerializationHelper.persistentDataPath + fileName
                ? null
                : Path.GetDirectoryName(oldPath);
            var primary = Path.Combine(folder, fileName);
            var backup = primary + ".bak";
            var staging = primary + ".tmp";
            var backupStaging = backup + ".tmp";
            int checks = 0;

            void Check(bool success, string message)
            {
                if (!success) throw new InvalidOperationException(message);
                checks++;
            }

            SaveDatabase Read() => SerializationHelper.JsonDeserializeFromPath<SaveDatabase>(primary, useLogs: false);

            Directory.CreateDirectory(folder);
            try
            {
                SerializationHelper.SetVerificationDirectory(folder);
                Check(Read() == null, "A fresh directory has no committed save.");

                File.WriteAllText(staging, JsonUtility.ToJson(CreateFixture(999)));
                File.WriteAllText(backupStaging, JsonUtility.ToJson(CreateFixture(888)));
                Check(Read() == null, "An interrupted first write cannot promote a staging file.");

                // Write the existing format directly to simulate installation over a legacy JSON save.
                var originalJson = JsonUtility.ToJson(CreateFixture(120));
                File.WriteAllText(primary, originalJson);
                var legacy = Read();
                Check(legacy?.versionId == "legacy-fixture" && GetFixtureGold(legacy) == 120,
                    "Legacy JSON must load with its original version ID and values.");

                legacy.GetSave<CurrencySave>(FixtureGoldHash).Deposit(80);
                legacy.Flush();
                SerializationHelper.JsonSerializeToPath(legacy, primary);
                var committedJson = File.ReadAllText(primary);
                Check(GetFixtureGold(Read()) == 200 && File.ReadAllText(backup) == originalJson,
                    "A new save must commit the latest data and retain the previous snapshot.");
                SerializationHelper.JsonSerializeToPath(legacy, primary);
                Check(File.ReadAllText(backup) == originalJson,
                    "Saving the same snapshot again must retain the previous distinct save.");
                var latest = Read();
                latest.Init();
                Check(latest.GetSave<CurrencySave>(FixtureUnreadCellHash).Amount == 37,
                    "A save cell that was never reconstructed must survive an upgrade save.");

                File.WriteAllText(staging, JsonUtility.ToJson(CreateFixture(999)));
                File.WriteAllText(backupStaging, JsonUtility.ToJson(CreateFixture(888)));
                Check(GetFixtureGold(Read()) == 200 && File.ReadAllText(primary) == committedJson,
                    "A valid primary save must win over both staging files and the backup.");
                File.Delete(staging);
                File.Delete(backupStaging);

                Check(WriteFailsWithBlockedPath(staging, primary) &&
                    File.ReadAllText(primary) == committedJson && File.ReadAllText(backup) == originalJson,
                    "A failed staging write must preserve both committed files.");
                Check(WriteFailsWithBlockedPath(backupStaging, primary) &&
                    File.ReadAllText(primary) == committedJson && File.ReadAllText(backup) == originalJson,
                    "A failed backup update must preserve both committed files.");

                File.WriteAllText(primary, "{\"saveCells\":[");
                var recovered = Read();
                Check(GetFixtureGold(recovered) == 120 && File.ReadAllText(backup) == originalJson,
                    "A truncated primary must fall back to the last valid backup.");
                recovered.GetSave<CurrencySave>(FixtureGoldHash).Deposit(15);
                recovered.Flush();
                SerializationHelper.JsonSerializeToPath(recovered, primary);
                Check(GetFixtureGold(Read()) == 135 && File.ReadAllText(backup) == originalJson,
                    "The first save after recovery must not rotate corrupt data into the backup.");

                File.WriteAllText(primary, "{}");
                Check(GetFixtureGold(Read()) == 120,
                    "A JSON object without save cells is not a valid save database.");

                File.WriteAllText(primary, "{\"saveCells\":[{\"hash\":733,\"json\":\"{\\\"amount\\\":\"}]}");
                Check(GetFixtureGold(Read()) == 120,
                    "A save with a damaged serialized cell must fall back to the backup.");

                File.Delete(primary);
                File.WriteAllText(staging, JsonUtility.ToJson(CreateFixture(999)));
                Check(GetFixtureGold(Read()) == 120,
                    "A missing primary must use the committed backup, not a staging file.");

                SerializationHelper.JsonSerializeToPath(CreateFixture(150), primary);
                SerializationHelper.JsonSerializeToPath(CreateFixture(190), primary);
                Check(GetFixtureGold(Read()) == 190 &&
                    GetFixtureGold(JsonUtility.FromJson<SaveDatabase>(File.ReadAllText(backup))) == 150,
                    "Subsequent successful saves must resume the normal backup rotation.");

                File.WriteAllText(staging, JsonUtility.ToJson(CreateFixture(222)));
                File.WriteAllText(backupStaging, JsonUtility.ToJson(CreateFixture(111)));
                typeof(SerializationHelper).GetMethod("ResetPersistentSave", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { fileName });
                Check(GetFixtureGold(Read()) == 0 &&
                    GetFixtureGold(JsonUtility.FromJson<SaveDatabase>(File.ReadAllText(backup))) == 0 &&
                    !File.Exists(staging) && !File.Exists(backupStaging),
                    "Reset clears both committed snapshots and supersedes previously staged data.");
                File.WriteAllText(primary, "{}");
                Check(GetFixtureGold(Read()) == 0, "Recovery after a reset cannot restore the previous profile.");
                SerializationHelper.JsonSerializeToPath(CreateFixture(25), primary);
                Check(GetFixtureGold(Read()) == 25, "A reset profile accepts new game progress.");

                File.WriteAllText(staging, JsonUtility.ToJson(CreateFixture(222)));
                File.WriteAllText(backupStaging, JsonUtility.ToJson(CreateFixture(111)));
                SerializationHelper.DeletePersistent(fileName);
                Check(!File.Exists(primary) && !File.Exists(backup) && !File.Exists(staging) &&
                    !File.Exists(backupStaging) && Read() == null,
                    "An explicit deletion must remove recovery files so an old save cannot return.");

                VerifyRecovery(folder, Check);
                VerifyPlayerReset(folder, Check);
                VerifyGraphicsDefault(Check);

                return $"Save file protection passed {checks} isolated checks.";
            }
            finally
            {
                SerializationHelper.SetVerificationDirectory(oldDirectory);
                foreach (var path in Directory.GetFiles(folder)) File.Delete(path);
                Directory.Delete(folder);
            }
        }

        private static void VerifyRecovery(string folder, Action<bool, string> check)
        {
            var path = Path.Combine(folder, SaveManager.SAVE_FILE_NAME_EDITOR);
            const string brokenPrimary = "{\"saveCells\":[";
            const string brokenBackup = "{}";
            File.WriteAllText(path, brokenPrimary);
            File.WriteAllText(path + ".bak", brokenBackup);
            var root = new GameObject("Isolated save protection fixture");
            root.SetActive(false);
            try
            {
                var manager = root.AddComponent<SaveManager>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                void Invoke(string method) => typeof(SaveManager).GetMethod(method, flags).Invoke(manager, null);
                bool Blocked() => (bool)typeof(SaveManager).GetProperty("NeedsRecovery", flags).GetValue(manager);
                int loaded = 0;
                manager.OnSaveLoaded += () => loaded++;
                Invoke("Load");
                check(!manager.IsSaveLoaded && Blocked() && loaded == 0,
                    "A failed read must not initialize any cached wallet.");
                manager.Save();
                Invoke("ForceSave");
                Invoke("RetrySave");
                check(File.ReadAllText(path) == brokenPrimary && File.ReadAllText(path + ".bak") == brokenBackup,
                    "Saving, shutdown and retry must not overwrite unreadable files.");
                File.Delete(path);
                File.Delete(path + ".bak");
                Invoke("RetrySave");
                check(Blocked() && loaded == 0, "A missing storage volume on retry is not a fresh install.");

                var backup = JsonUtility.ToJson(CreateFixture(125));
                File.WriteAllText(path + ".bak", backup);
                File.WriteAllText(path, JsonUtility.ToJson(CreateFixture(215)));
                using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    Invoke("RetrySave");
                    check(Blocked() && loaded == 0, "A locked primary may contain a newer wallet than its backup.");
                }
                File.WriteAllText(path, brokenPrimary);
                Invoke("RetrySave");
                var wallet = manager.GetSave<CurrencySave>(FixtureGoldHash);
                check(!Blocked() && loaded == 1 && wallet.Amount == 125, "Recover from a valid backup exactly once.");
                wallet.Deposit(10);
                Invoke("ForceSave");
                check(!Blocked() && File.ReadAllText(path + ".bak") == backup,
                    "Replacing the broken primary must keep its good backup.");

                manager.BeginGameplayBatch();
                wallet.Deposit(13);
                var committed = File.ReadAllText(path);
                Directory.CreateDirectory(path + ".tmp");
                try
                {
                    Invoke("ForceSave");
                    Invoke("RetrySave");
                    check(Blocked() && File.ReadAllText(path) == committed && File.ReadAllText(path + ".bak") == backup,
                        "A blocked write and failed retry must keep both committed files.");
                }
                finally { Directory.Delete(path + ".tmp"); }
                Invoke("RetrySave");
                Invoke("RetrySave");
                check(!Blocked() && loaded == 1 && wallet.Amount == 148 &&
                    ReferenceEquals(wallet, manager.GetSave<CurrencySave>(FixtureGoldHash)) &&
                    GetFixtureGold(SerializationHelper.JsonDeserializeFromPath<SaveDatabase>(path)) == 148,
                    "Retry the write without replaying the grant or replacing a cached wallet.");
                check(File.ReadAllText(path + ".bak") == committed && manager.IsGameplayWriteDeferred,
                    "Retry must leave normal deferred writes and backup rotation intact.");
                check(!(bool)typeof(SaveManager).GetMethod("TryResetPlayerProgress", flags).Invoke(manager, null),
                    "A player reset cannot interrupt a pending game transaction.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Serializable]
        private sealed class GraphicsFixture : ISave
        {
            public bool useLowEffects;
            public void Flush() { }
        }

        // Keeps one profile in memory and reloads it from JSON, like closing and opening the game.
        private sealed class MemorySaves : ISaveManager
        {
            private SaveDatabase database;

            public MemorySaves(SaveDatabase profile)
            {
                database = profile;
                database.Init();
            }

            public T GetSave<T>(int hash) where T : ISave, new() => database.GetSave<T>(hash);
            public T GetSave<T>(string uniqueName) where T : ISave, new() => database.GetSave<T>(uniqueName);
            public void Save(bool multithreading = false) => database.Flush();

            public void Relaunch()
            {
                database.Flush();
                Load(JsonUtility.ToJson(database));
            }

            public void Reset() => Load(database.CreatePreferencesSnapshot());

            private void Load(string json)
            {
                database = JsonUtility.FromJson<SaveDatabase>(json);
                database.Init();
                GraphicsEffectsSettings.Initialize(this);
            }
        }

        private static void VerifyGraphicsDefault(Action<bool, string> check)
        {
            try
            {
                var player = new MemorySaves(new SaveDatabase());
                GraphicsEffectsSettings.Initialize(player);
                check(GraphicsEffectsSettings.ReduceEffects, "A new profile must start with reduced effects.");
                KeepsFullEffects(player);

                foreach (bool reduced in new[] { false, true })
                {
                    var old = new MemorySaves(new SaveDatabase());
                    old.GetSave<GraphicsFixture>("Graphics Effects").useLowEffects = reduced;
                    old.Relaunch();
                    check(GraphicsEffectsSettings.ReduceEffects, "An older profile must move to reduced effects.");
                    KeepsFullEffects(old);
                }
            }
            finally { GraphicsEffectsSettings.Initialize(null); }

            void KeepsFullEffects(MemorySaves saves)
            {
                GraphicsEffectsSettings.SetReduceEffects(false);
                saves.Relaunch();
                saves.Relaunch();
                check(GraphicsEffectsSettings.IsHigh, "Full effects chosen by the player must stay on after a restart.");
                saves.Reset();
                check(GraphicsEffectsSettings.IsHigh, "A reset must keep the player's choice of full effects.");
            }
        }

        private static void VerifyPlayerReset(string folder, Action<bool, string> check)
        {
            string path = Path.Combine(folder, SaveManager.SAVE_FILE_NAME_EDITOR);
            if (SerializationHelper.GetPersistentFilePath(SaveManager.SAVE_FILE_NAME_EDITOR) != path)
                throw new InvalidOperationException("Player reset verification requires isolated save files.");

            var profile = CreateFixture(415);
            profile.GetSave<ContinuePlayingSave>("Continue Playing").Enable();
            profile.GetSave<Localization.LanguageSave>("Language Settings").code = "vi";
            profile.GetSave<Vibration.VibrationSave>("Vibration").IsVibrationEnabled = false;
            profile.GetSave<InputSave>("Input").ActiveInput = MrX.Input.InputType.Gamepad;
            profile.GetSave<GraphicsFixture>("Graphics Effects").useLowEffects = true;
            profile.Flush();
            SerializationHelper.JsonSerializeToPath(profile, path);

            var root = new GameObject("Isolated player reset fixture");
            root.SetActive(false);
            try
            {
                var manager = root.AddComponent<SaveManager>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(SaveManager).GetField("saveType", flags).SetValue(manager, MrX.Save.SaveType.SaveFile);
                bool Reset() => (bool)typeof(SaveManager).GetMethod("TryResetPlayerProgress", flags).Invoke(manager, null);
                typeof(SaveManager).GetMethod("Load", flags).Invoke(manager, null);
                manager.GetSave<Audio.AudioSave>("Audio").MusicVolume = 0.25f;
                check(manager.GetSave<ContinuePlayingSave>("Continue Playing").HasUnfinishedStageData &&
                    manager.GetSave<CurrencySave>(FixtureGoldHash).Amount == 415, "Load the isolated player before resetting.");
                check(Reset() && !Reset(), "Player reset must commit only once.");
                typeof(SaveManager).GetMethod("ForceSave", flags).Invoke(manager, null);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }

            check(File.ReadAllText(path) == File.ReadAllText(path + ".bak"),
                "Both profiles must contain the reset result, even after a final save.");
            var fresh = SerializationHelper.JsonDeserializeFromPath<SaveDatabase>(path);
            fresh.Init();
            check(fresh.GetSave<CurrencySave>(FixtureGoldHash).Amount == 0 &&
                fresh.GetSave<CurrencySave>(FixtureUnreadCellHash).Amount == 0 &&
                !fresh.GetSave<ContinuePlayingSave>("Continue Playing").HasUnfinishedStageData,
                "A reset clears wallets, unread progress and the run checkpoint.");
            check(fresh.GetSave<Audio.AudioSave>("Audio").MusicVolume == 0.25f &&
                fresh.GetSave<Localization.LanguageSave>("Language Settings").code == "vi" &&
                !fresh.GetSave<Vibration.VibrationSave>("Vibration").IsVibrationEnabled &&
                fresh.GetSave<InputSave>("Input").ActiveInput == MrX.Input.InputType.Gamepad &&
                fresh.GetSave<GraphicsFixture>("Graphics Effects").useLowEffects,
                "A reset preserves current and unread device preferences.");
        }

        private static SaveDatabase CreateFixture(int gold)
        {
            var database = new SaveDatabase { versionId = "legacy-fixture" };
            database.Init();
            database.GetSave<CurrencySave>(FixtureGoldHash).Deposit(gold);
            database.GetSave<CurrencySave>(FixtureUnreadCellHash).Deposit(37);
            database.Flush();
            return database;
        }

        private static int GetFixtureGold(SaveDatabase database)
        {
            if (database == null) return -1;
            database.Init();
            return database.GetSave<CurrencySave>(FixtureGoldHash).Amount;
        }

        private static bool WriteFailsWithBlockedPath(string blockedPath, string primary)
        {
            Directory.CreateDirectory(blockedPath);
            try
            {
                SerializationHelper.JsonSerializeToPath(CreateFixture(777), primary);
                return false;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return true;
            }
            finally
            {
                Directory.Delete(blockedPath);
            }
        }

        public static string Begin()
        {
            RequireIsolation();
            var manager = (SaveManager)GameController.SaveManager;
            var busy = (bool)typeof(SaveManager).GetField("isSaving", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            if (busy) return "WAIT: previous save still in progress; call Begin again after a frame.";
            var gold = GameController.CurrenciesManager.GetCurrency("gold", false);
            gold.Deposit(11); manager.Save(false);
            gold.Deposit(13); manager.Save(false);
            if (ReadGold() != gold.Amount) throw new Exception("Sequential synchronous saves lost the second update.");
            manager.Save(true);
            gold.Deposit(17); manager.Save(false);
            SessionState.SetInt(ExpectedKey, gold.Amount);
            return "Two synchronous saves persisted. Started background save with a queued newer balance.";
        }
        public static string Finish()
        {
            RequireIsolation();
            var manager = (SaveManager)GameController.SaveManager;
            if ((bool)typeof(SaveManager).GetField("isSaving", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager))
                return "WAIT: background save still completing.";
            int expected = SessionState.GetInt(ExpectedKey, -1);
            if (ReadGold() != expected) throw new Exception("Coalesced background save dropped the latest update.");
            return "Persistence passed: sequential synchronous writes and queued writes during a background save retain the latest balance.";
        }
        public static string BeginExitCheck()
        {
            RequireIsolation();
            var manager = (SaveManager)GameController.SaveManager;
            var gold = GameController.CurrenciesManager.GetCurrency("gold", false);
            gold.Deposit(19); manager.Save(true); gold.Deposit(23); manager.Save(false);
            SessionState.SetInt(ExpectedKey, gold.Amount);
            return "Started older background write and newer queued balance; stop Play immediately, then VerifyStoppedSave.";
        }
        public static string VerifyStoppedSave()
        {
            if (EditorApplication.isPlaying) throw new Exception("Stop Play first.");
            int expected = SessionState.GetInt(ExpectedKey, -1);
            if (expected < 0 || ReadGold() != expected) throw new Exception("Final save was overwritten by an older worker snapshot.");
            return "Exit persistence passed: final balance survived stopping Play during an in-flight background save.";
        }
        private static void RequireIsolation()
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(SessionState.GetString(SerializationHelper.VerificationDirectoryKey, "")))
                throw new Exception("An isolated verification profile is required. Never run this against the player profile.");
        }
        private static int ReadGold()
        {
            string folder = SessionState.GetString(SerializationHelper.VerificationDirectoryKey, "");
            if (string.IsNullOrEmpty(folder)) throw new Exception("Missing isolated save directory.");
            var database = JsonUtility.FromJson<SaveDatabase>(File.ReadAllText(Path.Combine(folder, SaveManager.SAVE_FILE_NAME_EDITOR)));
            database.Init(); return database.GetSave<CurrencySave>("gold".GetHashCode()).Amount;
        }
    }
}
