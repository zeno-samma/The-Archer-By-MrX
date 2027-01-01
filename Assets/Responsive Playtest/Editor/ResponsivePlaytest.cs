using System;
using System.IO;
using MrX.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using MrX.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    public static class ResponsivePlaytest
    {
        private const string SessionKey = "MrX.ResponsivePlaytest.Active";
        private const string MenuPath = "Assets/The Archer/Scenes/Main Menu.unity";

        static ResponsivePlaytest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/MrX Studio/Responsive Playtest/Play with isolated save")]
        private static void StartTrialFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(StartTrial);
        public static void StartTrial()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != MenuPath)
                throw new InvalidOperationException("Open Main Menu before starting the responsive playtest.");

            VerificationSession.Begin();
            try
            {
                var file = SaveManager.SAVE_FILE_NAME_EDITOR;
                var original = Path.Combine(Application.persistentDataPath, file);
                var copy = SerializationHelper.GetPersistentFilePath(file);
                if (File.Exists(original)) File.Copy(original, copy);
                SessionState.SetBool(SessionKey, true);
                EditorApplication.isPlaying = true;
            }
            catch
            {
                SessionState.EraseBool(SessionKey);
                VerificationSession.End();
                throw;
            }
        }

        [MenuItem("Tools/MrX Studio/Responsive Playtest/Play with isolated save", true)]
        private static bool CanStartTrial() =>
            !EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path == MenuPath;

        // Exercise the scene instance, including its prefab overrides, without saving it.
        public static int VerifyMenuCoverage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
            var scene = EditorSceneManager.OpenPreviewScene(MenuPath);
            try
            {
                var root = Array.Find(scene.GetRootGameObjects(), obj => obj.name == "MainMenu_Android");
                if (!root || !root.TryGetComponent<ResponsiveFrame>(out var layout))
                    throw new InvalidOperationException("Android menu layout missing.");
                var canvas = (RectTransform)root.transform;
                root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                canvas.localScale = Vector3.one;
                var frame = (RectTransform)root.GetComponentInChildren<MainMenuStagesPageBehavior>(true).transform.parent;
                string[] paths =
                {
                    "Stages Page/Journey Encounter/Stage Map", "Stages Page/Journey Encounter/Fighters",
                    "Upgrades Page/Dimed", "Achievements Page/Backgroud", "Character_List/Background",
                    "Pet Page/Maya vista", "Daily Quests Page/Maya vista", "Forge Page/Popup Backdrop", "Shop Page/Popup Backdrop",
                    "Popup_Container/Combat Power Popup/Panel/Dimed"
                };
                var corners = new Vector3[4];
                const float tolerance = .05f;
                int checks = 0;

                void Measure(int width, int height, Rect safe)
                {
                    canvas.sizeDelta = new Vector2(width, height);
                    layout.ApplyPreviewLayout(new Vector2Int(width, height), safe);
                    frame.GetWorldCorners(corners);
                    Vector2 Point(int index) => (Vector2)canvas.InverseTransformPoint(corners[index]) - canvas.rect.min;
                    if (Mathf.Abs(Point(0).y - safe.yMin) > tolerance || Mathf.Abs(Point(2).y - safe.yMax) > tolerance ||
                        Point(0).x < safe.xMin - tolerance || Point(2).x > safe.xMax + tolerance)
                        throw new InvalidOperationException($"Controls outside safe area {safe}");
                    foreach (var path in paths)
                    {
                        var image = frame.Find(path) as RectTransform;
                        if (!image) throw new InvalidOperationException($"Missing backdrop {path}");
                        image.GetWorldCorners(corners);
                        var min = Point(0);
                        var max = Point(2);
                        if (min.x > tolerance || min.y > tolerance || max.x < width - tolerance || max.y < height - tolerance)
                            throw new InvalidOperationException($"{path} leaves a gap at {width}x{height}, safe area {safe}, bounds {min} to {max}");
                        checks++;
                    }
                }

                Measure(720, 1604, new Rect(0, 0, 720, 1539)); // Reported 65 px top inset.
                Measure(720, 1604, new Rect(0, 84, 720, 1455));
                Measure(1080, 2160, new Rect(0, 0, 1080, 2160));
                Measure(1080, 2400, new Rect(0, 96, 1080, 2214));
                Measure(1080, 1920, new Rect(0, 80, 1080, 1840));
                Measure(1200, 1800, new Rect(17, 48, 1155, 1680));
                Measure(1323, 1764, new Rect(0, 0, 1323, 1764)); // 3:4 tablet, wider than the control frame.
                return checks;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(SessionKey, false)) return;
            SessionState.EraseBool(SessionKey);
            Debug.Log(VerificationSession.End());
        }
    }
}
