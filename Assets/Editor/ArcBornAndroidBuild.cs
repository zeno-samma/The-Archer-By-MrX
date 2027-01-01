using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;

namespace MrX.EditorTools
{
    // Applies only to the two ArcBorn profiles. Their GUIDs survive asset renames.
    internal sealed class ArcBornAndroidBuild : IPreprocessBuildWithReport
    {
        private const string Development = "cfefa6417317a3747813a1c656f46a54";
        private const string GooglePlay = "a03869a07624b384aa5489975c86bb32";
        private const string Package = "com.mrx.arcborn";
        private const string Alias = "arcborn-upload";
        private const string PreviousApk = "Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/outputs/apk/debug/launcher-debug.apk";

        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            var info = report.summary;
            if (info.platform != BuildTarget.Android) return;

            var id = info.buildProfileGuid.ToString();
            if (info.buildProfileGuid == default)
            {
                var active = BuildProfile.GetActiveBuildProfile();
                if (!active) return;
                id = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(active));
            }
            if (id != Development && id != GooglePlay) return;

            bool dev = id == Development;
            string suffix = dev ? ".apk" : ".aab";
            string package = dev ? Package + ".dev" : Package;
            bool debug = (info.options & BuildOptions.Development) != 0;
            if (debug != dev || EditorUserBuildSettings.buildAppBundle == dev ||
                EditorUserBuildSettings.exportAsGoogleAndroidProject ||
                !info.outputPath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != package ||
                PlayerSettings.Android.useCustomKeystore == dev)
            {
                throw new BuildFailedException(dev
                    ? "ArcBorn Dev cần APK, Development Build, mã gói com.mrx.arcborn.dev và khóa debug."
                    : "ArcBorn Google Play cần AAB, tắt Development Build, mã gói com.mrx.arcborn và khóa tải lên.");
            }
            if (dev)
            {
                DeletePreviousApk();
                return;
            }

            if ((info.options & (BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler |
                                 BuildOptions.EnableDeepProfilingSupport)) != 0)
                throw new BuildFailedException("Tắt Script Debugging, Autoconnect Profiler và Deep Profiling cho bản Google Play.");

            PrepareUploadKey();
        }

        // Gradle writes into the APK of the last build and never shrinks it, so old data would stay inside as empty space.
        private static void DeletePreviousApk()
        {
            try
            {
                if (File.Exists(PreviousApk)) File.Delete(PreviousApk);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // The new APK still works, it is only larger than it needs to be.
                UnityEngine.Debug.LogWarning("ArcBorn · Không xóa được APK tạm của lần build trước nên APK mới có thể nặng hơn thực tế. " + error.Message);
            }
        }

        private static void PrepareUploadKey()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ArcBornSigning");
            string store = Path.Combine(folder, "ArcBorn-upload.keystore");
            string credential = Path.Combine(folder, "ArcBorn-upload.dpapi");
            if (PlayerSettings.Android.keyaliasName != Alias || !File.Exists(store) ||
                !string.Equals(Path.GetFullPath(PlayerSettings.Android.keystoreName), store, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Kiểm tra kho khóa ArcBorn và alias arcborn-upload trong Publishing Settings của hồ sơ Google Play.");

            // Respect passwords entered in Unity on a different workstation.
            if (!File.Exists(credential))
            {
                if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                    throw new BuildFailedException("Thiếu thông tin ký cục bộ. Nhập mật khẩu kho và khóa trong Publishing Settings.");
                return;
            }

            try
            {
                string password = ReadLocalPassword(credential);
                if (string.IsNullOrEmpty(password)) throw new InvalidDataException();
                // EditorApplication.update resumes after the build, including a cancelled or failed build.
                EditorApplication.update -= ClearAfterBuild;
                EditorApplication.update += ClearAfterBuild;
                PlayerSettings.Android.keystorePass = password;
                PlayerSettings.Android.keyaliasPass = password;
            }
            catch (Exception)
            {
                throw new BuildFailedException("Không thể dùng thông tin ký ArcBorn. Kiểm tra đúng tài khoản Windows và kho khóa đã lưu.");
            }
        }

        private static void ClearAfterBuild()
        {
            if (BuildPipeline.isBuildingPlayer) return;
            EditorApplication.update -= ClearAfterBuild;
            PlayerSettings.Android.keystorePass = string.Empty;
            PlayerSettings.Android.keyaliasPass = string.Empty;
        }

        private static string ReadLocalPassword(string path)
        {
            // Windows PowerShell ConvertFrom-SecureString stores a CurrentUser DPAPI blob as hex.
            // System.Security is available in the Windows Editor but not referenced by the project's runtime profile.
            string hex = File.ReadAllText(path).Trim();
            if (hex.Length == 0 || hex.Length % 2 != 0) throw new InvalidDataException();
            var encrypted = new byte[hex.Length / 2];
            for (int i = 0; i < encrypted.Length; i++)
                encrypted[i] = Convert.ToByte(hex.Substring(2 * i, 2), 16);

            var api = Type.GetType("System.Security.Cryptography.ProtectedData, System.Security", true);
            var method = api.GetMethod("Unprotect");
            var scope = Enum.Parse(method.GetParameters()[2].ParameterType, "CurrentUser");
            var bytes = (byte[])method.Invoke(null, new object[] { encrypted, null, scope });
            try { return Encoding.Unicode.GetString(bytes); }
            finally { Array.Clear(bytes, 0, bytes.Length); }
        }
    }
}

