using System;
using System.IO;
using UnityEngine;

namespace MrX
{
    /// <summary>
    /// Link trong Unity Console: click de mo File Explorer va chon file CSV.
    /// Khong chay trong Android/iOS build.
    /// </summary>
    [UnityEditor.InitializeOnLoad]
    internal static class RunTelemetryEditorLinks
    {
        [UnityEditor.MenuItem("Tools/Run Telemetry/Reset CSV Data")]
        private static void ResetCsvDataFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(ResetCsvData);
        private static void ResetCsvData()
        {
            bool confirm = UnityEditor.EditorUtility.DisplayDialog(
                "Reset Run Telemetry",
                "Xóa toàn bộ dữ liệu thống kê Room và Wave?\n\n" +
                "Header của cả hai file sẽ được giữ lại.\n" +
                "Thao tác này không thể hoàn tác.",
                "Reset",
                "Cancel"
            );

            if (!confirm) return;

            const string roomHeader =
                "RunId;Room;Type;TimeSec;HPStart;HPEnd;" +
                "MaxHP;DamageTaken;HPAdded;DamageEvents;Result";

            const string waveHeader =
                "RunId;Room;Wave;Type;EnemyCount;EnemyComposition;" +
                "TimeSec;HPStart;HPEnd;MaxHP;DamageTaken;" +
                "HPAdded;DamageEvents;Result";

            try
            {
                File.WriteAllText(
                    RunTelemetry.CsvPath,
                    roomHeader + "\n"
                );

                File.WriteAllText(
                    RunTelemetry.WaveCsvPath,
                    waveHeader + "\n"
                );

                Debug.Log(
                    "[RunTelemetry] Reset thành công!\n" +
                    $"Room: {RunTelemetry.CsvPath}\n" +
                    $"Wave: {RunTelemetry.WaveCsvPath}"
                );
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"[RunTelemetry] Reset thất bại: {e.Message}"
                );
            }
        }

        [UnityEditor.MenuItem(
            "Tools/Run Telemetry/Reset CSV Data", true)]
        private static bool ValidateResetCsvData()
        {
            return !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;
        }
        private const string LinkId = "runtelemetry-open-csv";

#if UNITY_6000_0_OR_NEWER
        internal static string OpenCsvHyperlink =>
            "<color=#4FA9FF><link=\"href='" + LinkId + "'\">[Mo file CSV]</link></color>";
#else
        internal static string OpenCsvHyperlink =>
            "<a href=\"" + LinkId + "\">[Mo file CSV]</a>";
#endif

        static RunTelemetryEditorLinks()
        {
            UnityEditor.EditorGUI.hyperLinkClicked += OnHyperlinkClicked;
        }

        private static void OnHyperlinkClicked(UnityEditor.EditorWindow window,
            UnityEditor.HyperLinkClickedEventArgs args)
        {
            if (args.hyperLinkData == null) return;
            if (!args.hyperLinkData.TryGetValue("href", out var href)) return;
            if (href != LinkId) return;

            RevealCsv();
        }

        [UnityEditor.MenuItem("Tools/Run Telemetry/Open CSV")]
        private static void RevealCsvFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(RevealCsv);
        private static void RevealCsv()
        {
            var path = RunTelemetry.CsvPath;
            if (!File.Exists(path))
            {
                Debug.LogWarning("[RunTelemetry] Chua tim thay CSV: " + path);
                return;
            }

            UnityEditor.EditorUtility.RevealInFinder(path);
        }
    }
}
