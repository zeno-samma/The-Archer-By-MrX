using System;
using System.Collections;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace MrX.Save
{
    // Read the profile before GameController or any wallet/armory can cache a save cell.
    [DefaultExecutionOrder(-200)]
    public class SaveManager : MonoBehaviour, ISaveManager
    {
        public static readonly string SAVE_FILE_NAME_EDITOR = "game_save_editor";
        public static readonly string SAVE_FILE_NAME = "game_save";
        private const string MobileProfileResetBuildKey = "MrX.MobileProfileReset.Build";

        [SerializeField] SaveType saveType = SaveType.SaveFile;

        [Space]
        [SerializeField] bool clearSave;

        [Space]
        [SerializeField] bool autoSaveEnabled;
        [SerializeField] float autoSaveDelay;

#if !UNITY_6000_6_OR_NEWER
        [Space]
        [SerializeField] protected bool useJsonSerialization = true;
#endif

        private SaveDatabase SaveDatabase { get; set; }

        public bool IsSaveLoaded { get; private set; }

        public event UnityAction OnSaveLoaded;

        private bool savePending;
        private bool fileWritesBlocked;
        private bool writeFailed;
        private bool shuttingDown;
        private SaveRecoveryDialog recovery;
        private readonly System.Collections.Generic.List<GameObject> suspendedRoots = new();
        internal bool NeedsRecovery => fileWritesBlocked || writeFailed;
        private bool resettingLocalProfile;
        public bool IsGameplayWriteDeferred { get; private set; }
        private bool finalCheckpointOnly;
        public void BeginGameplayBatch(bool finalCheckpointOnly = false)
        {
            IsGameplayWriteDeferred = true;
            this.finalCheckpointOnly = finalCheckpointOnly;
        }

        public void CommitGameplayBatch()
        {
            IsGameplayWriteDeferred = false;
            if (!finalCheckpointOnly) { Save(false); return; }
            finalCheckpointOnly = false;
            ForceSave();
        }
        private Thread activeSaveThread;

        protected bool isSaving = false;

        private void Awake()
        {
            if (!GameController.RegisterSaveManager(this))
            {
                Destroy(gameObject);

                return;
            }

            ApplyStartupMobileProfileReset();
            if (clearSave)
            {
                InitClear();
            }
            else
            {
                Load();
            }

            if (fileWritesBlocked)
            {
                // The standalone EventSystem stays available for Retry. Nothing may cache
                // a temporary profile or create a fresh wallet while the files are locked.
                foreach (var menu in FindObjectsByType<UI.MainMenuScreenBehavior>(FindObjectsInactive.Exclude))
                    suspendedRoots.Add(menu.gameObject);
                suspendedRoots.Insert(0, transform.root.gameObject);
                ShowRecovery();
                foreach (var root in suspendedRoots) root.SetActive(false);
                return;
            }
            if (autoSaveEnabled) StartCoroutine(AutoSaveCoroutine());
        }

        /// <summary>
        /// Returns an instance from the save database, or creates a new one
        /// </summary>
        /// <typeparam name="T">Should implement ISave interface</typeparam>
        /// <param name="uniqueName">The unique identifier of the object you want to retrieve</param>
        /// <returns></returns>
        public T GetSave<T>(int hash) where T : ISave, new()
        {
            if (!IsSaveLoaded)
            {
                Debug.LogError("Save file has not been loaded yet");
                return default;
            }

            return SaveDatabase.GetSave<T>(hash);
        }

        /// <summary>
        /// Returns an instance from the save database, or creates a new one
        /// </summary>
        /// <typeparam name="T">Should implement ISave interface</typeparam>
        /// <param name="uniqueName">The unique identifier of the object you want to retrieve</param>
        /// <returns></returns>
        public T GetSave<T>(string uniqueName) where T : ISave, new()
        {
            return GetSave<T>(uniqueName.GetHashCode());
        }

        private void InitClear()
        {
            SaveDatabase = new SaveDatabase();
            SaveDatabase.Init();
            WheelTrackTrialReward.InitializeNewProfile(SaveDatabase);

            LogSave("New save is created");

            IsSaveLoaded = true;
        }

        private void Load()
        {
            if (IsSaveLoaded)
                return;

            if (saveType == SaveType.SaveFile)
            {
                var database = LoadSave(out bool firstUse);
                if (fileWritesBlocked) return;
                SaveDatabase = database;
                SaveDatabase.Init();
                if (firstUse) WheelTrackTrialReward.InitializeNewProfile(SaveDatabase);
                LogSave("Save file is loaded");
            }
            else
            {
                var json = PlayerPrefs.GetString("save");
                SaveDatabase = JsonUtility.FromJson<SaveDatabase>(json);
                if (SaveDatabase == null) SaveDatabase = new SaveDatabase();

                SaveDatabase.Init();
                if (!PlayerPrefs.HasKey("save")) WheelTrackTrialReward.InitializeNewProfile(SaveDatabase);

                LogSave("Loaded SaveDatabase from PlayerPrefs");
            }

            IsSaveLoaded = true;

            OnSaveLoaded?.Invoke();
        }

        private SaveDatabase LoadSave(out bool firstUse)
        {
            firstUse = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            string jsonObject = load(SAVE_FILE_NAME);
            firstUse = string.IsNullOrEmpty(jsonObject);
            if(!string.IsNullOrEmpty(jsonObject))
            {
                try
                {
                    SaveDatabase deserializedObject = JsonUtility.FromJson<SaveDatabase>(jsonObject);

                    return deserializedObject;
                }
                catch (System.Exception ex)
                {
                    Debug.LogError(ex.Message);
                }
            }

            return new SaveDatabase();
#else
            SaveDatabase saveDatabase = null;

            var saveFileName = Application.isEditor ? SAVE_FILE_NAME_EDITOR : SAVE_FILE_NAME;
#if !UNITY_6000_6_OR_NEWER
            if (useJsonSerialization)
            {
                saveDatabase = SerializationHelper.DeserializePersistent<SaveDatabase>(saveFileName, true, useLogs: false);
                if (saveDatabase == null)
                {
                    saveDatabase = SerializationHelper.DeserializePersistent<SaveDatabase>(saveFileName, false, useLogs: false);
                    if (saveDatabase != null)
                    {
                        LogSave("Save file is migrated to JSON format");
                    }
                    else
                    {
                        saveDatabase = new SaveDatabase();
                    }
                }

                return saveDatabase;
            } else
            {
                saveDatabase = SerializationHelper.DeserializePersistent<SaveDatabase>(saveFileName, false, useLogs: false);
                if(saveDatabase == null)
                {
                    saveDatabase = SerializationHelper.DeserializePersistent<SaveDatabase>(saveFileName, true, useLogs: false);
                    if(saveDatabase == null)
                    {
                        saveDatabase = new SaveDatabase();
                    }
                }

                return saveDatabase;
            }
#else
            var path = SerializationHelper.GetPersistentFilePath(saveFileName);
            bool retry = fileWritesBlocked;
            saveDatabase = SerializationHelper.ReadJsonSave<SaveDatabase>(path, out bool blocked, useLogs: false);
            // Both files absent is a new installation only on the initial read.
            fileWritesBlocked = blocked || (retry && saveDatabase == null);
            if (fileWritesBlocked)
            {
                Debug.LogWarning("Cannot safely load the profile. Waiting for a retry without changing the save files.");
                return null;
            }
            firstUse = saveDatabase == null;
            return saveDatabase ?? new SaveDatabase();
#endif
#endif
        }

        private IEnumerator SaveCoroutine(bool multithreading = false)
        {
            isSaving = true;
            do
            {
                savePending = false;
                Exception writeError = null;
                if (multithreading)
                {
                    var completed = false;
                    var saveFileName = Application.isEditor ? SAVE_FILE_NAME_EDITOR : SAVE_FILE_NAME;
#if UNITY_6000_6_OR_NEWER
                    // Capture the state and destination before starting the worker.
                    var snapshot = JsonUtility.ToJson(SaveDatabase);
                    var snapshotPath = SerializationHelper.GetPersistentFilePath(saveFileName);
#endif

                    var worker = new Thread(() =>
                    {
                        try
                        {
#if !UNITY_6000_6_OR_NEWER
                            SerializationHelper.SerializePersistent(SaveDatabase, saveFileName, useJsonSerialization);
#else
                            SerializationHelper.WriteJsonSnapshot<SaveDatabase>(snapshotPath, snapshot);
#endif
                        }
                        catch (Exception e)
                        {
                            writeError = e;
                        }
                        finally
                        {
                            Volatile.Write(ref completed, true);
                        }
                    });

                    activeSaveThread = worker;
                    worker.Start();
                    yield return new WaitUntil(() => Volatile.Read(ref completed));
                    // A synchronous checkpoint/reset may already have superseded this result.
                    if (activeSaveThread != worker) yield break;
                    activeSaveThread = null;
                }
                else
                {
                    writeError = WriteSaveFile();
                }

                ReportSaveResult(writeError);
            } while (savePending && !writeFailed);
            isSaving = false;
        }

        private Exception WriteSaveFile()
        {
            var saveFileName = Application.isEditor ? SAVE_FILE_NAME_EDITOR : SAVE_FILE_NAME;
            try
            {
#if !UNITY_6000_6_OR_NEWER
                SerializationHelper.SerializePersistent(SaveDatabase, saveFileName, useJsonSerialization);
#else
                SerializationHelper.SerializePersistent(SaveDatabase, saveFileName);
#endif
                return null;
            }
            catch (Exception error)
            {
                return error;
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("UNITY_INCLUDE_INSTRUMENTATION")]
        private static void LogSave(string message)
        {
            if (Debug.isDebugBuild) Debug.Log(message);
        }

        private void ReportSaveResult(Exception error)
        {
            writeFailed = error != null;
            if (!writeFailed)
            {
                LogSave("Save file is updated");
                if (recovery != null) CloseRecovery();
                return;
            }

            Debug.LogWarning($"Progress could not be saved ({error.GetType().Name}). Waiting for retry.");
            ShowRecovery();
        }

        private void ShowRecovery()
        {
            if (!Application.isPlaying || shuttingDown || recovery != null) return;
            recovery = Instantiate(Resources.Load<SaveRecoveryDialog>("Save Recovery"));
            recovery.Show(this, fileWritesBlocked);
        }

        private void CloseRecovery()
        {
            var dialog = recovery;
            recovery = null;
            if (dialog != null) dialog.Close();
        }

        internal void RetrySave()
        {
            if (shuttingDown || resettingLocalProfile) return;
            if (fileWritesBlocked)
            {
                Load();
                if (!IsSaveLoaded) return;
                CloseRecovery();
                foreach (var root in suspendedRoots)
                    if (root != null) root.SetActive(true);
                suspendedRoots.Clear();
                if (autoSaveEnabled && Application.isPlaying) StartCoroutine(AutoSaveCoroutine());
            }
            else if (writeFailed)
            {
                // Retry only persistence, never the transaction that changed the wallet.
                ForceSave();
            }
        }

        internal void SaveGameplayCheckpoint() => ForceSave();

        private void ForceSave()
        {
            // A short tutorial always restarts from its menu snapshot. Neither Android
            // pause/quit nor an encounter checkpoint may leak a partial run into 1-1.
            if (finalCheckpointOnly || SaveDatabase == null || fileWritesBlocked || resettingLocalProfile) return;
            // A previous worker must finish before the final snapshot, otherwise
            // its older data could overwrite the last synchronous save on exit.
            if (activeSaveThread != null && activeSaveThread.IsAlive) activeSaveThread.Join();
            activeSaveThread = null;
            savePending = false;
            isSaving = false;
            SaveDatabase.Flush();

            if (saveType == SaveType.PlayerPrefs)
            {
                PlayerPrefs.SetString("save", JsonUtility.ToJson(SaveDatabase));
                PlayerPrefs.Save();

                LogSave("Save Database is sent to PlayerPrefs");
            }
            else
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                WebGLSave(SaveDatabase, SAVE_FILE_NAME);
                LogSave("Save file is updated");
#else
                ReportSaveResult(WriteSaveFile());
#endif
            }
        }

        /// <summary>
        /// Saves the current state of the game to the file system
        /// </summary>
        /// <param name="multithreading"> if true, saves the file in another thread. Do not use multitherading in OnDestroy</param>
        public void Save(bool multithreading = false)
        {
            if (SaveDatabase == null || fileWritesBlocked || resettingLocalProfile) return;
            if (IsGameplayWriteDeferred || writeFailed) return;
            SaveDatabase.Flush();

            if (saveType == SaveType.PlayerPrefs)
            {
                PlayerPrefs.SetString("save", JsonUtility.ToJson(SaveDatabase));
                PlayerPrefs.Save();

                LogSave("Save Database is sent to PlayerPrefs");
            }
            else
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                WebGLSave(SaveDatabase, SAVE_FILE_NAME);
                LogSave("Save file is updated");
#else
                savePending = true;
                if (!isSaving) StartCoroutine(SaveCoroutine(multithreading));
#endif
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void WebGLSave(SaveDatabase saveDatabase, string fileName)
        {
            string jsonObject = JsonUtility.ToJson(saveDatabase);

            save(fileName, jsonObject);
        }
#endif

        private IEnumerator AutoSaveCoroutine()
        {
            var wait = new WaitForSecondsRealtime(autoSaveDelay);

            while (true)
            {
                yield return wait;

                Save(true);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor tools: copies the live progress without writing the profile. Not available during a run.
        /// </summary>
        public bool TryCaptureEditorSnapshot(out string snapshot)
        {
            snapshot = null;
            if (!IsSaveLoaded || SaveDatabase == null || NeedsRecovery || resettingLocalProfile || IsGameplayWriteDeferred) return false;

            SaveDatabase.Flush();
            snapshot = JsonUtility.ToJson(SaveDatabase);
            return true;
        }

        /// <summary>
        /// Editor tools: replaces the profile and its backup outside Play Mode.
        /// </summary>
        public static void ReplaceEditorProfile(string snapshot)
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode before replacing the profile.");

            SerializationHelper.ReplacePersistentProfile(SAVE_FILE_NAME_EDITOR, snapshot);
        }
#endif

        public static void DeleteSaveFile()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            deleteItem(SAVE_FILE_NAME);
#else
            SerializationHelper.DeletePersistent(SAVE_FILE_NAME);
            SerializationHelper.DeletePersistent(SAVE_FILE_NAME_EDITOR);
#endif

            PlayerPrefs.DeleteAll();

            LogSave("Save file is deleted!");
        }

        internal bool CanResetLocalProfile => IsSaveLoaded && !NeedsRecovery && !resettingLocalProfile && !IsGameplayWriteDeferred &&
            Application.platform != RuntimePlatform.WebGLPlayer;

        private static void ApplyStartupMobileProfileReset()
        {
            if (!Application.isMobilePlatform) return;

            var settings = GameController.FindDeveloperToolsSettings();
            string buildId = Application.buildGUID;
            if (settings == null || !settings.ShouldResetMobileProfile(Application.platform, buildId,
                PlayerPrefs.GetString(MobileProfileResetBuildKey))) return;

            try
            {
                ResetLocalProfileData(SAVE_FILE_NAME, buildId);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
        }

        private static void ResetLocalProfileData(string fileName, string mobileBuildId = null)
        {
            SerializationHelper.ResetPersistentSave(fileName);
            PlayerPrefs.DeleteAll();
            if (mobileBuildId != null)
                PlayerPrefs.SetString(MobileProfileResetBuildKey, mobileBuildId);
            PlayerPrefs.Save();
        }

        internal bool TryResetLocalProfile() => TryResetProfile(keepPreferences: false);

        internal bool TryResetPlayerProgress() => TryResetProfile(keepPreferences: true);

        private bool TryResetProfile(bool keepPreferences)
        {
            if (!CanResetLocalProfile || (keepPreferences && shuttingDown)) return false;
            resettingLocalProfile = true;
            try
            {
                // A worker with an earlier snapshot must finish before clearing its destination.
                if (activeSaveThread != null && activeSaveThread.IsAlive) activeSaveThread.Join();
                activeSaveThread = null;
                isSaving = false;
                string fileName = Application.isEditor ? SAVE_FILE_NAME_EDITOR : SAVE_FILE_NAME;
                if (keepPreferences)
                {
                    string snapshot = SaveDatabase.CreatePreferencesSnapshot();
                    if (saveType == SaveType.PlayerPrefs)
                    {
                        PlayerPrefs.SetString("save", snapshot);
                        PlayerPrefs.Save();
                    }
                    else
                    {
                        SerializationHelper.ReplacePersistentProfile(fileName, snapshot);
                    }
                }
                else
                {
                    ResetLocalProfileData(fileName);
                }
                // Cached managers still own old cells. Block saves until the app exits.
                savePending = false;
                return true;
            }
            catch (Exception error)
            {
                resettingLocalProfile = false;
                Debug.LogException(error);
                return false;
            }
        }

        private void OnApplicationQuit() => shuttingDown = true;

        private void OnDestroy()
        {
            shuttingDown = true;
            ForceSave();
        }

        private void OnDisable()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ForceSave();
#endif
        }

        /// <summary>
        /// Android and IOS Phones minimize applications instead of destroying them 
        /// </summary>
        /// <param name="focus"></param>
        private void OnApplicationFocus(bool focus)
        {
#if !UNITY_EDITOR
            if (!focus) ForceSave();
            else if (writeFailed) RetrySave();
#endif
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private void OnApplicationPause(bool paused)
        {
            if (paused && saveType == SaveType.SaveFile) ForceSave();
            else if (!paused && writeFailed) RetrySave();
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern string load(string keyName);

        [DllImport("__Internal")]
        private static extern void save(string keyName, string data);

        [DllImport("__Internal")]
        private static extern void deleteItem(string keyName);
#endif

#if UNITY_EDITOR
        public static SaveDatabase GetSaveDatabaseEditor()
        {
            SaveDatabase saveDatabase = null;

            var saveFileName = SaveManager.SAVE_FILE_NAME_EDITOR;
#if !UNITY_6000_6_OR_NEWER
            
                saveDatabase = SerializationHelper.DeserializePersistent<SaveDatabase>(saveFileName, true, useLogs: false);
                if (saveDatabase == null)
                {
                    saveDatabase = SerializationHelper.DeserializePersistent<SaveDatabase>(saveFileName, false, useLogs: false);
                    if (saveDatabase == null)
                    {
                        saveDatabase = new SaveDatabase();
                    }
                }

                return saveDatabase;

#else
            var path = SerializationHelper.GetPersistentFilePath(saveFileName);
            saveDatabase = SerializationHelper.ReadJsonSave<SaveDatabase>(path, out bool writesBlocked);
            if (writesBlocked)
                throw new System.IO.IOException("The original editor save was preserved because it could not be loaded for editing.");
            return saveDatabase ?? new SaveDatabase();
#endif
        }

        public static void SaveSaveDatabaseEditor(SaveDatabase saveDatabase)
        {
            var saveFileName = SaveManager.SAVE_FILE_NAME_EDITOR;

#if !UNITY_6000_6_OR_NEWER
            SerializationHelper.SerializePersistent(saveDatabase, saveFileName, true);
#else
            SerializationHelper.SerializePersistent(saveDatabase, saveFileName);
#endif
        }

#endif
        }

    public enum SaveType
    {
        SaveFile,
        PlayerPrefs,
    }
}
