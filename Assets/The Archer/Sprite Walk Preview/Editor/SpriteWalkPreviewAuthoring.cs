using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrX.SpritePreview.Editor
{
    public static class SpriteWalkPreviewAuthoring
    {
        private const string Folder = "Assets/The Archer/Sprite Walk Preview";
        private const string Sources = "Assets/The Archer/Sprites/Sprites Sheet/enemy192/Walk";
        private const string Art = "Assets/The Archer/Sprites/UI";
        private const string PrefabPath = Folder + "/Eight Direction Walker.prefab";
        private const string AnimationFolder = Folder + "/Animation";
        private const string ControllerPath = AnimationFolder + "/Eight Direction Walk.controller";
        public const string ScenePath = Folder + "/Eight Direction Walk Playtest.unity";
        private const float FrameSeconds = .06f;
        private const int FrameCount = 16;
        private static readonly int[] SourceDirections = { 5, 6, 7, 8, 1, 2, 3, 4 };
        private static readonly Color Ink = new Color32(230, 242, 240, 255);
        private static readonly Color Muted = new Color32(167, 199, 199, 255);
        private static readonly Color Amber = new Color32(240, 192, 126, 255);
        private static readonly Color Panel = new Color32(14, 30, 38, 248);

        [MenuItem("Tools/MrX Studio/Sprite Walk Preview/Build Assets")]
        private static void BuildFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Build);
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode to build preview assets.");
            if (!AssetDatabase.IsValidFolder(AnimationFolder)) AssetDatabase.CreateFolder(Folder, "Animation");

            PrepareSprites();
            var controller = BuildAnimation();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? BuildPrefab(controller);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) BuildScene(prefab);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/MrX Studio/Sprite Walk Preview/Open Playtest")]
        private static void OpenPlaytestFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(OpenPlaytest);
        public static void OpenPlaytest()
        {
            if (EditorApplication.isPlaying) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        private static string FramePath(int direction, int frame) => $"{Sources}/huong_{direction:00}/frame_{frame:0000}.png";

        private static void PrepareSprites()
        {
            var pivot = new Vector2(.5f, .33125f);
            var settings = new TextureImporterSettings();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (int direction in SourceDirections)
                    for (int frame = 1; frame <= FrameCount; frame++)
                    {
                        string path = FramePath(direction, frame);
                        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                            throw new FileNotFoundException("Missing walk frame.", path);
                        importer.ReadTextureSettings(settings);
                        if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single &&
                            settings.spriteAlignment == (int)SpriteAlignment.Custom && settings.spritePivot == pivot &&
                            Mathf.Approximately(importer.spritePixelsPerUnit, 62f)) continue;

                        importer.textureType = TextureImporterType.Sprite;
                        importer.spriteImportMode = SpriteImportMode.Single;
                        importer.npotScale = TextureImporterNPOTScale.None;
                        importer.spritePixelsPerUnit = 62f;
                        importer.mipmapEnabled = false;
                        importer.alphaIsTransparency = true;
                        importer.textureCompression = TextureImporterCompression.CompressedHQ;
                        importer.wrapMode = TextureWrapMode.Clamp;
                        importer.ReadTextureSettings(settings);
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = pivot;
                        settings.spriteGenerateFallbackPhysicsShape = false;
                        importer.SetTextureSettings(settings);
                        importer.SaveAndReimport();
                    }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        private static AnimatorController BuildAnimation()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) ??
                AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var machine = controller.layers[0].stateMachine;
            for (int direction = 0; direction < SourceDirections.Length; direction++)
            {
                string name = "Walk " + (SpriteWalkAnimator.Direction)direction;
                string path = $"{AnimationFolder}/{name}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null)
                {
                    clip = new AnimationClip { name = name };
                    AssetDatabase.CreateAsset(clip, path);
                }

                clip.frameRate = 1f / FrameSeconds;
                var keys = new ObjectReferenceKeyframe[FrameCount];
                for (int frame = 0; frame < keys.Length; frame++)
                {
                    string source = FramePath(SourceDirections[direction], frame + 1);
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(source);
                    if (sprite == null) throw new InvalidOperationException($"Sprite did not import: {source}");
                    keys[frame] = new ObjectReferenceKeyframe { time = frame * FrameSeconds, value = sprite };
                }

                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("Visual", typeof(SpriteRenderer), "m_Sprite"), keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                var state = Array.Find(machine.states, entry => entry.state.name == name).state ?? machine.AddState(name);
                state.motion = clip;
                if (direction == (int)SpriteWalkAnimator.Direction.S) machine.defaultState = state;
                EditorUtility.SetDirty(clip);
            }
            return controller;
        }

        private static GameObject BuildPrefab(AnimatorController controller)
        {
            var root = new GameObject("Eight Direction Walker");
            try
            {
                root.AddComponent<Animator>().runtimeAnimatorController = controller;
                root.AddComponent<SpriteWalkAnimator>();
                var visual = new GameObject("Visual", typeof(SpriteRenderer));
                visual.transform.SetParent(root.transform, false);
                visual.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
                var renderer = visual.GetComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath(1, 1));
                renderer.spriteSortPoint = SpriteSortPoint.Pivot;
                renderer.sortingOrder = 1;

                var shadow = new GameObject("Ground Shadow", typeof(SpriteRenderer));
                shadow.transform.SetParent(root.transform, false);
                shadow.transform.localPosition = Vector3.up * .015f;
                shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var shadowRenderer = shadow.GetComponent<SpriteRenderer>();
                shadowRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/The Archer/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprite/Demo/Demo_Character/Character_Shadow01.png");
                if (shadowRenderer.sprite == null) throw new InvalidOperationException("Missing ground shadow sprite.");
                var size = shadowRenderer.sprite.bounds.size;
                shadow.transform.localScale = new Vector3(1.03f / size.x, .48f / size.y, 1f);
                shadowRenderer.color = new Color(.12f, .16f, .18f, .65f);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void BuildScene(GameObject prefab)
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var camera = new GameObject("Preview Camera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.orthographic = true;
                camera.orthographicSize = 7.25f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(13, 25, 34, 255);
                camera.transform.rotation = Quaternion.Euler(32f, 0f, 0f);
                camera.transform.position = new Vector3(0, .65f, .25f) - camera.transform.forward * 13f;

                var sunlight = new GameObject("Warm Directional Light", typeof(Light)).GetComponent<Light>();
                sunlight.type = LightType.Directional;
                sunlight.color = new Color32(255, 227, 193, 255);
                sunlight.intensity = 1.35f;
                sunlight.transform.rotation = Quaternion.Euler(50f, -28f, 0f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color32(97, 130, 147, 255);

                BuildCourt();
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var controller = actor.AddComponent<CharacterController>();
                controller.height = 1.45f;
                controller.radius = .24f;
                controller.center = new Vector3(0, .74f, 0);
                var sprite = actor.GetComponent<SpriteWalkAnimator>();
                var prefabSettings = new SerializedObject(sprite);
                prefabSettings.FindProperty("previewOnStart").boolValue = false;
                prefabSettings.ApplyModifiedPropertiesWithoutUndo();
                var controls = actor.AddComponent<SpriteWalkPlaytest>();
                var binding = new SerializedObject(controls);
                binding.FindProperty("animator").objectReferenceValue = sprite;
                binding.FindProperty("movementCamera").objectReferenceValue = camera;
                binding.ApplyModifiedPropertiesWithoutUndo();
                BuildHud(controls);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save walk preview scene.");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void BuildCourt()
        {
            var court = new GameObject("Preview Court").transform;
            var foundation = Material("Foundation", new Color32(36, 66, 78, 255));
            var tileA = Material("Slate Tile", new Color32(59, 85, 94, 255));
            var tileB = Material("Blue Stone Tile", new Color32(50, 76, 87, 255));
            var trim = Material("Brass Inlay", new Color32(157, 113, 68, 255));
            Block(court, "Base", new Vector3(0, -.20f, 0), new Vector3(6.45f, .25f, 8.45f), foundation);
            for (int x = 0; x < 6; x++)
                for (int z = 0; z < 8; z++)
                    Block(court, "Floor Tile", new Vector3(x - 2.5f, -.055f, z - 3.5f), new Vector3(.982f, .10f, .982f),
                        (x + z) % 2 == 0 ? tileA : tileB);

            foreach (int sign in new[] { -1, 1 })
            {
                Block(court, "Side Trim", new Vector3(sign * 3.05f, .03f, 0), new Vector3(.10f, .07f, 8.2f), trim);
                Block(court, "End Trim", new Vector3(0, .03f, sign * 4.05f), new Vector3(6.2f, .07f, .10f), trim);
                Boundary(court, new Vector3(sign * 3.06f, 1f, 0), new Vector3(.18f, 2, 8.3f));
                Boundary(court, new Vector3(0, 1f, sign * 4.06f), new Vector3(6.3f, 2, .18f));
                Block(court, "Pillar Base", new Vector3(sign * 2.15f, .18f, 2.60f), new Vector3(.85f, .40f, .85f), foundation, true);
                Block(court, "Pillar", new Vector3(sign * 2.15f, .86f, 2.60f), new Vector3(.62f, 1.02f, .62f), tileA, true);
                Block(court, "Pillar Cap", new Vector3(sign * 2.15f, 1.39f, 2.60f), new Vector3(.75f, .12f, .75f), trim);
            }
        }

        private static Material Material(string name, Color color)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            material.SetFloat("_Smoothness", .18f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(block.GetComponent<BoxCollider>());
        }

        private static void Boundary(Transform parent, Vector3 position, Vector3 size)
        {
            var wall = new GameObject("Walk Boundary", typeof(BoxCollider));
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = position;
            wall.GetComponent<BoxCollider>().size = size;
        }

        private static void BuildHud(SpriteWalkPlaytest controls)
        {
            var ui = new GameObject("Playtest Controls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720f, 1604f);
            scaler.matchWidthOrHeight = .5f;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");

            var header = PanelAt(ui.transform, "Instructions", new Vector2(.5f, 1), new Vector2(0, -87), new Vector2(616, 132));
            Label(header, font, "Đi bộ 8 hướng", 44, Ink, new Vector2(0, 25), new Vector2(550, 54));
            Label(header, font, "WASD / phím mũi tên / cần trái", 25, Muted, new Vector2(0, -28), new Vector2(550, 34));

            var footer = PanelAt(ui.transform, "Direction Controls", new Vector2(.5f, 0), new Vector2(0, 117), new Vector2(616, 190));
            Label(footer, font, "Phím 1–8 hoặc chạm để xem từng hướng", 23, Muted, new Vector2(0, 61), new Vector2(565, 38));
            for (int i = 0; i < SourceDirections.Length; i++)
            {
                var key = PanelAt(footer, "Direction " + (i + 1), Vector2.one * .5f,
                    new Vector2(-211 + (i % 4) * 140, i < 4 ? 6 : -52), new Vector2(126, 49));
                var image = key.GetComponent<Image>();
                image.color = new Color32(36, 68, 79, 255);
                image.raycastTarget = true;
                var button = key.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                UnityEventTools.AddIntPersistentListener(button.onClick, controls.PreviewDirection, i);
                Label(key, font, $"{i + 1}  {(SpriteWalkAnimator.Direction)i}", 25, Amber, Vector2.zero, new Vector2(120, 45));
            }
        }

        private static RectTransform PanelAt(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            Place(rect, parent, anchor, position, size);
            var image = rect.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = Panel;
            image.raycastTarget = false;
            return rect;
        }

        private static void Label(Transform parent, TMP_FontAsset font, string text, int size, Color color, Vector2 position, Vector2 bounds)
        {
            var label = new GameObject(text, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            Place(label.rectTransform, parent, Vector2.one * .5f, position, bounds);
            label.font = font;
            label.fontSize = size;
            label.text = text;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
