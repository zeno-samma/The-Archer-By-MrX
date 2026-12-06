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
    [DefaultExecutionOrder(-100)]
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
        private bool resettingLocalProfile;
        public bool IsGameplayWriteDeferred { get; private set; }
        public void BeginGameplayBatch() { IsGameplayWriteDeferred = true; }
        public void CommitGameplayBatch() { IsGameplayWriteDeferred = false; Save(false); }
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

            if (autoSaveEnabled)
            {
                StartCoroutine(AutoSaveCoroutine());
            }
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

            Debug.Log("New save is created");

            IsSaveLoaded = true;
        }

        private void Load()
        {
            if (IsSaveLoaded)
                return;

            if (saveType == SaveType.SaveFile)
            {
                // Try to read and deserialize file or create new one
                SaveDatabase = LoadSave();

                SaveDatabase.Init();

                if (fileWritesBlocked)
                    Debug.LogWarning("Save files were preserved. Saving is disabled for this session.");
                else
                    Debug.Log("Save file is loaded");
            }
            else
            {
                var json = PlayerPrefs.GetString("save");
                SaveDatabase = JsonUtility.FromJson<SaveDatabase>(json);
                if (SaveDatabase == null) SaveDatabase = new SaveDatabase();

                SaveDatabase.Init();

                Debug.Log("Loaded SaveDatabase from PlayerPrefs");
            }

            IsSaveLoaded = true;

            OnSaveLoaded?.Invoke();
        }

        private SaveDatabase LoadSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string jsonObject = load(SAVE_FILE_NAME);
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
                        Debug.Log("Save file is migrated to JSON format");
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
            saveDatabase = SerializationHelper.ReadJsonSave<SaveDatabase>(path, out fileWritesBlocked);

            if (saveDatabase == null)
            {
                saveDatabase = new SaveDatabase();
            }
            return saveDatabase;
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

                    activeSaveThread = new Thread(() =>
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

                    activeSaveThread.Start();
                    yield return new WaitUntil(() => Volatile.Read(ref completed));
                    activeSaveThread = null;
                }
                else
                {
                    writeError = WriteSaveFile();
                }

                ReportSaveResult(writeError);
            } while (savePending);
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

        private static void ReportSaveResult(Exception error)
        {
            if (error == null) Debug.Log("Save file is updated");
            else Debug.LogException(error);
        }

        internal void SaveGameplayCheckpoint() => ForceSave();

        private void ForceSave()
        {
            if (SaveDatabase == null || fileWritesBlocked || resettingLocalProfile) return;
            // A previous worker must finish before the final snapshot, otherwise
            // its older data could overwrite the last synchronous save on exit.
            if (activeSaveThread != null && activeSaveThread.IsAlive) activeSaveThread.Join();
            activeSaveThread = null;
            SaveDatabase.Flush();

            if (saveType == SaveType.PlayerPrefs)
            {
                PlayerPrefs.SetString("save", JsonUtility.ToJson(SaveDatabase));
                PlayerPrefs.Save();

                Debug.Log("Save Database is sent to PlayerPrefs");
            }
            else
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                WebGLSave(SaveDatabase, SAVE_FILE_NAME);
                Debug.Log("Save file is updated");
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
            if (IsGameplayWriteDeferred) return;
            SaveDatabase.Flush();

            if (saveType == SaveType.PlayerPrefs)
            {
                PlayerPrefs.SetString("save", JsonUtility.ToJson(SaveDatabase));
                PlayerPrefs.Save();

                Debug.Log("Save Database is sent to PlayerPrefs");
            }
            else
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                WebGLSave(SaveDatabase, SAVE_FILE_NAME);
                Debug.Log("Save file is updated");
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

        public static void DeleteSaveFile()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            deleteItem(SAVE_FILE_NAME);
#else
            SerializationHelper.DeletePersistent(SAVE_FILE_NAME);
            SerializationHelper.DeletePersistent(SAVE_FILE_NAME_EDITOR);
#endif

            PlayerPrefs.DeleteAll();

            Debug.Log("Save file is deleted!");
        }

        internal bool CanResetLocalProfile => IsSaveLoaded && !resettingLocalProfile && !IsGameplayWriteDeferred &&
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

        internal bool TryResetLocalProfile()
        {
            if (!CanResetLocalProfile) return false;
            resettingLocalProfile = true;
            try
            {
                // A worker with an earlier snapshot must finish before clearing its destination.
                if (activeSaveThread != null && activeSaveThread.IsAlive) activeSaveThread.Join();
                activeSaveThread = null;
                ResetLocalProfileData(Application.isEditor ? SAVE_FILE_NAME_EDITOR : SAVE_FILE_NAME);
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

        private void OnDestroy()
        {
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
            if(!focus) ForceSave();
#endif
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private void OnApplicationPause(bool paused)
        {
            if (paused && saveType == SaveType.SaveFile) ForceSave();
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
