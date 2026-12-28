using System;
using System.Linq;
using MrX.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MrX.SpritePreview.Editor
{
    [InitializeOnLoad]
    public static class SphinxMovementTrialAuthoring
    {
        private const string Folder = "Assets/The Archer/Sprite Walk Preview/Sphinx Movement";
        public const string ScenePath = Folder + "/Sphinx Movement Trial.unity";
        public const string PrefabPath = Folder + "/Sphinx Movement Tester.prefab";
        private const string OriginalPlaySceneKey = "MrX.SphinxMovement.OriginalPlayScene";
        private const string RouteActiveKey = "MrX.SphinxMovement.RouteActive";
        private const string MenuPath = "Tools/MrX Studio/Enemies/Play Sphinx 2D Movement Trial";
        private const string ShadowPath =
            "Assets/The Archer/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprite/Demo/Demo_Character/Character_Shadow01.png";
        private const float FrameDuration = .18f;

        static SphinxMovementTrialAuthoring()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem(MenuPath)]
        private static void PlayFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Play);
        public static void Play()
        {
            if (!CanPlay() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureAssets();
            RememberStartScene();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem(MenuPath, true)]
        private static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static void EnsureAssets()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = BuildPrefab();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                if (!AssetDatabase.CopyAsset(SpriteWalkPreviewAuthoring.ScenePath, ScenePath))
                    throw new InvalidOperationException("Could not copy the existing walk preview court.");
            }

            if (!AssetDatabase.GetDependencies(ScenePath, false).Contains(PrefabPath))
                ConfigureScene(prefab);
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode && SceneManager.GetActiveScene().path == ScenePath)
            {
                RememberStartScene();
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            }
            else if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(RouteActiveKey, false))
            {
                string previous = SessionState.GetString(OriginalPlaySceneKey, "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.EraseBool(RouteActiveKey);
                SessionState.EraseString(OriginalPlaySceneKey);
            }
        }

        private static void RememberStartScene()
        {
            if (SessionState.GetBool(RouteActiveKey, false)) return;
            SessionState.SetString(OriginalPlaySceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(RouteActiveKey, true);
        }

        private static GameObject BuildPrefab()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Sphinx Movement Tester");
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                var visual = new GameObject("Directional Sprite", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(visual, scene);
                visual.transform.SetParent(root.transform, false);
                visual.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
                var renderer = visual.GetComponent<SpriteRenderer>();
                renderer.spriteSortPoint = SpriteSortPoint.Pivot;
                renderer.sortingOrder = 1;

                var animator = root.AddComponent<DirectionalSpriteAnimator>();
                var spriteData = new SerializedObject(animator);
                spriteData.FindProperty("spriteRenderer").objectReferenceValue = renderer;
                BindClip(spriteData.FindProperty("walk"), "Walk", 4);
                renderer.sprite = BindClip(spriteData.FindProperty("idle"), "Idle", 1);
                spriteData.ApplyModifiedPropertiesWithoutUndo();
                AddShadow(root.transform, scene);

                var controller = root.AddComponent<CharacterController>();
                controller.height = 1.9f;
                controller.radius = .63f;
                controller.center = new Vector3(0, .96f, 0);

                var controls = new SerializedObject(root.AddComponent<SpriteWalkPlaytest>());
                controls.FindProperty("directionalAnimator").objectReferenceValue = animator;
                controls.FindProperty("moveSpeed").floatValue = 1.95f;
                controls.ApplyModifiedPropertiesWithoutUndo();

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                return prefab != null ? prefab : throw new InvalidOperationException("Could not save the Sphinx tester prefab.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static Sprite BindClip(SerializedProperty clip, string atlas, int frameCount)
        {
            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath($"{SphinxGuardianAuthoring.PaintedAtlasFolder}/{atlas}.png")
                .OfType<Sprite>().ToDictionary(sprite => sprite.name, StringComparer.Ordinal);
            var directions = clip.FindPropertyRelative("directions");
            directions.arraySize = 8;
            clip.FindPropertyRelative("frameSeconds").floatValue = FrameDuration;
            for (int i = 0; i < directions.arraySize; i++)
            {
                var direction = (DirectionalSpriteAnimator.Direction)i;
                var frames = directions.GetArrayElementAtIndex(i).FindPropertyRelative("frames");
                frames.arraySize = frameCount;
                for (int frame = 0; frame < frameCount; frame++)
                {
                    string name = $"{direction}_{frame + 1:00}";
                    if (!sprites.TryGetValue(name, out var sprite))
                        throw new InvalidOperationException($"Missing Sphinx sprite '{name}' in {atlas}.png.");
                    frames.GetArrayElementAtIndex(frame).objectReferenceValue = sprite;
                }
            }
            return sprites["S_01"];
        }

        private static void AddShadow(Transform parent, Scene scene)
        {
            var obj = new GameObject("Ground Shadow", typeof(SpriteRenderer));
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = Vector3.up * .015f;
            obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            if (renderer.sprite == null) throw new InvalidOperationException("Missing ground shadow sprite.");
            var size = renderer.sprite.bounds.size;
            obj.transform.localScale = new Vector3(1.85f / size.x, .95f / size.y, 1f);
            renderer.color = new Color(.08f, .12f, .15f, .58f);
        }

        private static void ConfigureScene(GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var oldActor = roots.Select(root => root.GetComponent<SpriteWalkPlaytest>()).Single(control => control != null);
                var camera = roots.Select(root => root.GetComponent<Camera>()).Single(component => component != null);
                var ui = roots.Single(root => root.name == "Playtest Controls").transform;
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var controls = actor.GetComponent<SpriteWalkPlaytest>();
                var controlData = new SerializedObject(controls);
                controlData.FindProperty("movementCamera").objectReferenceValue = camera;
                controlData.ApplyModifiedPropertiesWithoutUndo();

                var heading = ui.Find("Instructions").GetComponentsInChildren<TMP_Text>(true)
                    .Single(label => label.text.IndexOf("8 hướng", StringComparison.Ordinal) >= 0);
                heading.text = "Nhân Sư 2D · Đi bộ 8 hướng";
                heading.fontSize = 35;

                var directionControls = ui.Find("Direction Controls");
                for (int i = 0; i < 8; i++)
                {
                    var button = directionControls.Find($"Direction {i + 1}").GetComponent<Button>();
                    while (button.onClick.GetPersistentEventCount() > 0)
                        UnityEventTools.RemovePersistentListener(button.onClick, 0);
                    UnityEventTools.AddIntPersistentListener(button.onClick, controls.PreviewDirection, i);
                }

                camera.orthographicSize = 7.7f;
                foreach (Transform boundary in roots.Single(root => root.name == "Preview Court").transform)
                {
                    if (boundary.name != "Walk Boundary" || Mathf.Abs(boundary.localPosition.x) < 2f) continue;
                    var position = boundary.localPosition;
                    position.x = Mathf.Sign(position.x) * 2.68f;
                    boundary.localPosition = position;
                }

                Object.DestroyImmediate(oldActor.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save the Sphinx Movement Trial scene.");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
