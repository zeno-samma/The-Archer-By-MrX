using System;
using System.IO;
#if !UNITY_6000_6_OR_NEWER
using System.Runtime.Serialization.Formatters.Binary;
#endif
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MrX.Save
{
    public static class SerializationHelper
    {
        public static readonly string persistentDataPath = Application.persistentDataPath + "/";

        private const string BackupSuffix = ".bak";
        private const string TemporarySuffix = ".tmp";
        private static readonly object fileLock = new object();
        private static readonly UTF8Encoding utf8 = new UTF8Encoding(false, true);

        private enum SnapshotState { Missing, Invalid, Unavailable, Valid }

#if UNITY_EDITOR
        public const string VerificationDirectoryKey = "MrX.Verification.SaveDirectory";
        private static string verificationDirectory;
        [UnityEditor.InitializeOnLoadMethod]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitVerificationDirectory()
        { verificationDirectory = UnityEditor.SessionState.GetString(VerificationDirectoryKey, ""); }
        public static void SetVerificationDirectory(string directory) => verificationDirectory = directory;
#endif

        public static string GetPersistentFilePath(string fileName)
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(verificationDirectory)) return Path.Combine(verificationDirectory, fileName);
#endif
            return persistentDataPath + fileName;
        }

#if !UNITY_6000_6_OR_NEWER
        public static T DeserializePersistent<T>(string fileName, bool isJson = false, string secureKey = "", bool useLogs = true) where T : class
        {
            if (isJson)
            {
                return JsonDeserializeFromPath<T>(GetPersistentFilePath(fileName), secureKey, useLogs);
            }
            else
            {
                return BinaryDeserializeFromPath<T>(GetPersistentFilePath(fileName), useLogs);
            }
        }
#else
        public static T DeserializePersistent<T>(string fileName, string secureKey = "", bool useLogs = true) where T : class
        {
            return JsonDeserializeFromPath<T>(GetPersistentFilePath(fileName), secureKey, useLogs);
        }
#endif

#if !UNITY_6000_6_OR_NEWER
        public static T BinaryDeserializeFromPath<T>(string absolutePath, bool useLogs = true) where T : class
        {
            if (File.Exists(absolutePath))
            {
                var formatter = new BinaryFormatter();
                var file = File.Open(absolutePath, FileMode.Open);

                try
                {
                    return (T)formatter.Deserialize(file);
                }
                catch (Exception ex)
                {
                    if (useLogs)
                        Debug.LogError(ex.Message);
                    return null;
                }
                finally
                {
                    file.Close();
                }
            }
            else
            {
                if (useLogs)
                    Debug.LogWarning($"File '{absolutePath}' does not exist.");

                return null;
            }
        }
#endif

        public static T JsonDeserializeFromPath<T>(string absolutePath, string encriptionKey = "", bool useLogs = true) where T : class
        {
            return ReadJsonSave<T>(absolutePath, out _, encriptionKey, useLogs);
        }

        internal static T ReadJsonSave<T>(string path, out bool writesBlocked, string encryptionKey = "", bool useLogs = true) where T : class
        {
            lock (fileLock)
            {
                var primary = ReadSnapshot<T>(path, encryptionKey, out _, out var data);
                writesBlocked = false;
                if (primary == SnapshotState.Valid) return data;

                // Staging files are never committed snapshots, even when their contents are readable.
                var backup = ReadSnapshot<T>(path + BackupSuffix, encryptionKey, out _, out data);
                writesBlocked = primary == SnapshotState.Unavailable ||
                    (backup != SnapshotState.Valid && (primary != SnapshotState.Missing || backup != SnapshotState.Missing));

                if (useLogs && backup == SnapshotState.Valid)
                {
                    Debug.LogWarning("Loaded the previous valid save from backup.");
                }
                else if (useLogs && writesBlocked)
                {
                    Debug.LogError("The main save and its backup could not be loaded.");
                }

                return backup == SnapshotState.Valid ? data : null;
            }
        }

        private static SnapshotState ReadSnapshot<T>(string path, string encryptionKey, out string contents, out T data)
        {
            contents = null;
            data = default;
            try
            {
                contents = File.ReadAllText(path, utf8);
            }
            catch (FileNotFoundException) { return SnapshotState.Missing; }
            catch (DirectoryNotFoundException) { return SnapshotState.Missing; }
            catch (DecoderFallbackException) { return SnapshotState.Invalid; }
            catch (IOException) { return SnapshotState.Unavailable; }
            catch (UnauthorizedAccessException) { return SnapshotState.Unavailable; }

            return TryParseSnapshot(contents, encryptionKey, out data) ? SnapshotState.Valid : SnapshotState.Invalid;
        }

        private static bool TryParseSnapshot<T>(string contents, string encryptionKey, out T data)
        {
            data = default;
            if (string.IsNullOrWhiteSpace(contents)) return false;

            try
            {
                var json = (string.IsNullOrEmpty(encryptionKey) ? contents : Decrypt(contents, encryptionKey)).Trim();
                if (json.Length < 2 || json[0] != '{' || json[json.Length - 1] != '}') return false;

                data = JsonUtility.FromJson<T>(json);
                return data is not null && (data is not SaveDatabase database || database.HasValidSnapshot());
            }
            catch (ArgumentException) { return false; }
            catch (FormatException) { return false; }
            catch (CryptographicException) { return false; }
        }

#if !UNITY_6000_6_OR_NEWER
        public static void SerializePersistent<T>(T objectToSerialize, string fileName, bool isJson = false, string secureKey = "")
        {
            if (isJson)
            {
                JsonSerializeToPath(objectToSerialize, GetPersistentFilePath(fileName), secureKey);
            }
            else
            {
                BinarySerializeToPath(objectToSerialize, GetPersistentFilePath(fileName));
            }
        }
#else
        public static void SerializePersistent<T>(T objectToSerialize, string fileName, string secureKey = "")
        {
            JsonSerializeToPath(objectToSerialize, GetPersistentFilePath(fileName), secureKey);
        }
#endif


#if !UNITY_6000_6_OR_NEWER
        public static void BinarySerializeToPath<T>(T objectToSerialize, string absolutePath)
        {
            var formatter = new BinaryFormatter();
            using (FileStream file = File.Open(absolutePath, FileMode.Create))
            {
                formatter.Serialize(file, objectToSerialize);
            }
        }
#endif

        public static void JsonSerializeToPath<T>(T objectToSerialize, string absolutePath, string secureKey = "")
        {
            var jsonObject = JsonUtility.ToJson(objectToSerialize);

            if (!string.IsNullOrEmpty(secureKey))
                jsonObject = Encrypt(jsonObject, secureKey);

            WriteJsonSnapshot<T>(absolutePath, jsonObject, secureKey);
        }

        internal static void WriteJsonSnapshot<T>(string path, string snapshot, string encryptionKey = "")
        {
            if (!TryParseSnapshot<T>(snapshot, encryptionKey, out _))
                throw new InvalidDataException("Refusing to write an invalid JSON save.");

            lock (fileLock)
            {
                var previous = ReadSnapshot<T>(path, encryptionKey, out var previousSnapshot, out _);
                if (previous == SnapshotState.Unavailable)
                    throw new IOException("The existing save could not be read before updating it.");

                if (previous == SnapshotState.Valid && string.Equals(previousSnapshot, snapshot, StringComparison.Ordinal))
                    return;

                var temporary = path + TemporarySuffix;
                WriteTemporary(temporary, snapshot);

                // Keep the old primary until both the staged save and its recovery copy are durable.
                if (previous == SnapshotState.Valid)
                {
                    var backup = path + BackupSuffix;
                    var temporaryBackup = backup + TemporarySuffix;
                    WriteTemporary(temporaryBackup, previousSnapshot);
                    Publish(temporaryBackup, backup);
                }

                Publish(temporary, path);
            }
        }

        private static void WriteTemporary(string path, string contents)
        {
            var bytes = utf8.GetBytes(contents);
            using (var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(flushToDisk: true);
            }
        }

        private static void Publish(string temporary, string destination)
        {
            // Both paths are in the same directory. Passing null makes Android's
            // IL2CPP backend replace the destination with a single rename.
            if (!File.Exists(destination))
            {
                File.Move(temporary, destination);
                return;
            }

#if UNITY_EDITOR_WIN
            // A short-lived Windows reader can block the rename during an Editor checkpoint.
            // Keep both files intact and surface the error if the lock persists.
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    File.Replace(temporary, destination, null);
                    return;
                }
                catch (IOException) when (attempt < 3 && File.Exists(temporary) && File.Exists(destination))
                {
                    System.Threading.Thread.Sleep(8 << attempt);
                }
            }
#else
            File.Replace(temporary, destination, null);
#endif
        }

        internal static void ResetPersistentSave(string fileName)
        {
            var blank = new SaveDatabase();
            blank.Init();
            ReplacePersistentProfile(fileName, JsonUtility.ToJson(blank));
        }

        internal static void ReplacePersistentProfile(string fileName, string snapshot)
        {
            if (!TryParseSnapshot<SaveDatabase>(snapshot, string.Empty, out _))
                throw new InvalidDataException("Refusing to reset with an invalid profile.");

            string path = GetPersistentFilePath(fileName);
            string backup = path + BackupSuffix;
            string temporary = path + TemporarySuffix;
            string temporaryBackup = backup + TemporarySuffix;
            lock (fileLock)
            {
                var previousBackup = ReadSnapshot<SaveDatabase>(backup, string.Empty, out string previousSnapshot, out _);
                if (previousBackup == SnapshotState.Unavailable)
                    throw new IOException("The save backup could not be accessed before resetting it.");

                WriteTemporary(temporary, snapshot);
                WriteTemporary(temporaryBackup, snapshot);
                // Replace the recovery copy first so a successful reset cannot reload old progress.
                Publish(temporaryBackup, backup);
                try
                {
                    Publish(temporary, path);
                }
                catch
                {
                    if (previousBackup == SnapshotState.Valid)
                    {
                        WriteTemporary(temporaryBackup, previousSnapshot);
                        Publish(temporaryBackup, backup);
                    }
                    else if (previousBackup == SnapshotState.Missing)
                        File.Delete(backup);
                    throw;
                }
            }
        }

        public static void DeletePersistent(string fileName)
        {
            var path = GetPersistentFilePath(fileName);
            lock (fileLock)
            {
                var backup = path + BackupSuffix;
                foreach (var file in new[] { backup + TemporarySuffix, path + TemporarySuffix, backup, path })
                    if (File.Exists(file)) File.Delete(file);
            }
        }

        public static string Encrypt(string clearText, string EncryptionKey)
        {
            var clearBytes = Encoding.Unicode.GetBytes(clearText);
            using (var encryptor = Aes.Create())
            {
                var pdb = new Rfc2898DeriveBytes(EncryptionKey, new byte[] { 0x49, 0x76, 0x61, 0x6e, 0x20, 0x4d, 0x65, 0x64, 0x76, 0x65, 0x64, 0x65, 0x76 });
                encryptor.Key = pdb.GetBytes(32);
                encryptor.IV = pdb.GetBytes(16);
                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, encryptor.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(clearBytes, 0, clearBytes.Length);
                        cs.Close();
                    }
                    clearText = Convert.ToBase64String(ms.ToArray());
                }
            }
            return clearText;
        }

        public static string Decrypt(string cipherText, string EncryptionKey)
        {
            cipherText = cipherText.Replace(" ", "+");
            var cipherBytes = Convert.FromBase64String(cipherText);
            using (var encryptor = Aes.Create())
            {
                var pdb = new Rfc2898DeriveBytes(EncryptionKey, new byte[] { 0x49, 0x76, 0x61, 0x6e, 0x20, 0x4d, 0x65, 0x64, 0x76, 0x65, 0x64, 0x65, 0x76 });
                encryptor.Key = pdb.GetBytes(32);
                encryptor.IV = pdb.GetBytes(16);
                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, encryptor.CreateDecryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(cipherBytes, 0, cipherBytes.Length);
                        cs.Close();
                    }
                    cipherText = Encoding.Unicode.GetString(ms.ToArray());
                }
            }
            return cipherText;
        }

        public static bool IsFileLocked(string fileName)
        {
            string absolutePath = GetPersistentFilePath(fileName);

            if (!File.Exists(absolutePath)) return false;

            try
            {
                var file = new FileInfo(absolutePath);
                using (FileStream stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    stream.Close();
                }
            }
            catch (IOException)
            {
                return true;
            }

            return false;
        }

        public static bool IsFileExists(string fileName)
        {
            string absolutePath = GetPersistentFilePath(fileName);
            return File.Exists(absolutePath);
        }
    }
}
