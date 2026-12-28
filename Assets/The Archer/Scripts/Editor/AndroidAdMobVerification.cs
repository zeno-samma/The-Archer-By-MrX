using System;
using System.Text.RegularExpressions;
using MrX.Rewards;
using MrX.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MrX.EditorTools
{
    // Sample bundles remain available for Play internal testing, including non-development builds.
    public sealed class AndroidAdMobVerification : IPreprocessBuildWithReport
    {
        private const string SampleApp = "ca-app-pub-3940256099942544~3347511713";
        private const string SampleUnit = "ca-app-pub-3940256099942544/5224354917";
        private const string SamplePrefix = "ca-app-pub-3940256099942544";
        public int callbackOrder => -2;

        [MenuItem("Tools/MrX Studio/Release/Check Android ads")]
        private static void CheckMenuFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(CheckMenu);
        private static void CheckMenu() => Debug.Log(Verify());

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            bool development = (report.summary.options & BuildOptions.Development) != 0;
            var result = Verify(development);
            if (result.StartsWith("TEST", StringComparison.Ordinal)) Debug.LogWarning(result);
            else Debug.Log(result);
        }

        public static string Verify(bool development = false)
        {
            var settings = AssetDatabase.LoadMainAssetAtPath("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");
            var result = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/The Archer/Prefabs/UI/Game/Stage Complete.prefab");
            var wheel = AssetDatabase.LoadAssetAtPath<LuckyRewardTable>("Assets/The Archer/Scriptables/Lucky Rewards/Lucky Wheel.asset");
            if (!settings || !result || !result.TryGetComponent<StageGoldRewardAd>(out var victory) || !wheel || wheel.wheelEvent == null)
                throw new BuildFailedException("ArcBorn Android ad configuration is missing.");
            string app = new SerializedObject(settings).FindProperty("adMobAndroidAppId").stringValue.Trim();
            string stage = new SerializedObject(victory).FindProperty("androidRewardedAdUnitId").stringValue.Trim();
            string spin = wheel.wheelEvent.androidRewardedAdUnitId?.Trim();
            return CheckIds(app, stage, spin, development);
        }

        internal static string CheckIds(string app, string stage, string wheel, bool development)
        {
            if (!Regex.IsMatch(app ?? "", @"^ca-app-pub-[0-9]{16}~[0-9]{10}$"))
                throw new BuildFailedException("Check the Android App ID under Google Mobile Ads > Settings.");
            if (development)
                return "TEST · Development build uses Google sample rewarded units.";
            if (app == SampleApp && stage == SampleUnit && wheel == SampleUnit)
                return "TEST · Both placements use Google sample IDs. Use for testing only.";

            string publisher = app.Split('~')[0];
            if (publisher == SamplePrefix || !ValidUnit(stage, publisher) || !ValidUnit(wheel, publisher))
                throw new BuildFailedException("Set all three Android IDs to Google samples or use two rewarded units from the configured publisher.");
            if (stage == wheel)
                throw new BuildFailedException("Use separate Android rewarded units for victory and the Lucky Wheel.");
            return "AdMob ID format and publisher OK. Verify app ownership, placement types and published messages in AdMob.";
        }

        private static bool ValidUnit(string unit, string publisher) => !string.IsNullOrEmpty(unit)
            && unit.StartsWith(publisher + "/", StringComparison.Ordinal)
            && Regex.IsMatch(unit, @"^ca-app-pub-[0-9]{16}/[0-9]{10}$");
    }
}
