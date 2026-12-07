using System;
using MrX.Armory;
using MrX.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    internal sealed class StageEncounterPreviewEditor
    {
        private const double RefreshInterval = 1.0 / 20.0;

        private static StageEncounterPreviewEditor current;
        private static double nextRefresh;

        private readonly StageEncounterPreview encounter;
        private readonly SerializedObject settings;
        private Scene previewScene;
        private RawImage mapImage;
        private RawImage fightersImage;
        private Texture mapTexture;
        private RenderTexture previewTexture;
        private Camera previewCamera;
        private Transform boss;
        private Transform hero;
        private GameObject bossPrefab;
        private HeroData heroData;

        static StageEncounterPreviewEditor()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseCurrent;
        }

        private StageEncounterPreviewEditor(StageEncounterPreview encounter)
        {
            this.encounter = encounter;
            settings = new SerializedObject(encounter);
        }

        private static void Update()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;

            double now = EditorApplication.timeSinceStartup;
            if (now < nextRefresh) return;
            nextRefresh = now + RefreshInterval;

            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            var next = prefabStage == null
                ? Object.FindFirstObjectByType<StageEncounterPreview>()
                : prefabStage.prefabContentsRoot.GetComponentInChildren<StageEncounterPreview>();
            if (current != null && (!current.encounter || current.encounter != next))
                ReleaseCurrent();
            if (current == null && next) current = new StageEncounterPreviewEditor(next);

            current?.Refresh();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) ReleaseCurrent();
        }

        private static void ReleaseCurrent()
        {
            current?.ReleasePreview();
            current = null;
        }

        private void Refresh()
        {
            settings.Update();
            var image = (RawImage)settings.FindProperty("fightersImage").objectReferenceValue;
            var map = (RawImage)settings.FindProperty("mapImage").objectReferenceValue;
            var page = (MainMenuStagesPageBehavior)settings.FindProperty("page").objectReferenceValue;
            var stage = page && page.StageDatabase && page.StageDatabase.StagesAmount > 0
                ? page.StageDatabase.GetStageData(0)
                : null;
            var catalogue = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath);
            var defaultHero = catalogue && catalogue.armory ? catalogue.armory.GetDefaultHero() : null;
            if (!image || !image.isActiveAndEnabled || !map || !map.isActiveAndEnabled ||
                !stage || !stage.JourneyMap || !defaultHero || !defaultHero.Prefab)
            {
                if (previewCamera) ReleasePreview();
                return;
            }

            var nextBoss = settings.FindProperty("showBossPreview").boolValue ? stage.JourneyBossPrefab : null;
            bool rebuilt = !previewCamera || fightersImage != image || mapImage != map ||
                bossPrefab != nextBoss || heroData != defaultHero;
            if (rebuilt)
            {
                ReleasePreview();
                BuildPreview(image, map, nextBoss, defaultHero);
            }

            bool mapChanged = mapTexture != stage.JourneyMap;
            mapTexture = stage.JourneyMap;
            var previousHeroPlacement = hero.localToWorldMatrix;
            encounter.ApplyHeroPlacement(hero, stage);
            bool render = rebuilt || !previewTexture.IsCreated() || hero.localToWorldMatrix != previousHeroPlacement;
            if (boss)
            {
                var previousBossPlacement = boss.localToWorldMatrix;
                encounter.ApplyBossPlacement(boss);
                render |= boss.localToWorldMatrix != previousBossPlacement;
            }

            if (render) previewCamera.Render();
            if (!render && !mapChanged) return;
            ApplyTextures();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        private void BuildPreview(RawImage fighters, RawImage map, GameObject nextBoss, HeroData nextHero)
        {
            fightersImage = fighters;
            mapImage = map;
            bossPrefab = nextBoss;
            heroData = nextHero;
            previewScene = EditorSceneManager.NewPreviewScene();
            var rig = new GameObject("Journey Fighter Editor Preview");
            SceneManager.MoveGameObjectToScene(rig, previewScene);
            rig.SetActive(false);

            previewCamera = new GameObject("Camera").AddComponent<Camera>();
            previewCamera.transform.SetParent(rig.transform, false);
            previewCamera.scene = previewScene;
            previewCamera.enabled = false;
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(rig.transform, false);
            StageEncounterPreview.ConfigurePreviewRig(previewCamera, light);
            previewTexture = StageEncounterPreview.CreatePreviewTexture();
            previewTexture.hideFlags = HideFlags.HideAndDontSave;
            previewCamera.targetTexture = previewTexture;

            boss = bossPrefab ? CreateModel(bossPrefab, rig.transform) : null;
            hero = CreateModel(heroData.Prefab, rig.transform, StageEncounterPreview.GetEditModeHeroPose(heroData));
            rig.SetActive(true);

            _ = CanvasUpdateRegistry.instance;
            Canvas.willRenderCanvases += ApplyTextures;
        }

        private static Transform CreateModel(GameObject prefab, Transform rig, AnimationClip heroPose = null)
        {
            var holder = new GameObject(prefab.name).transform;
            holder.SetParent(rig, false);
            var model = Object.Instantiate(prefab, holder);
            foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
            foreach (var part in model.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = StageEncounterPreview.FighterPreviewLayer;

            var heroAnimator = heroPose ? model.GetComponentInChildren<Animator>(true) : null;
            foreach (var animator in model.GetComponentsInChildren<Animator>(true))
            {
                var controller = animator.runtimeAnimatorController;
                var pose = animator == heroAnimator ? heroPose : null;
                if (!pose && controller)
                    pose = Array.Find(controller.animationClips,
                        clip => clip && clip.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0);

                // An enabled controller creates a graph as soon as the preview rig is activated.
                animator.enabled = false;
                animator.fireEvents = false;
                animator.runtimeAnimatorController = null;
                if (pose) pose.SampleAnimation(animator.gameObject, 0f);
            }
            return holder;
        }

        private void ApplyTextures()
        {
            // Preview the materials without writing to the authored RawImages.
            if (mapImage && mapTexture) mapImage.canvasRenderer.SetTexture(mapTexture);
            if (fightersImage && previewTexture) fightersImage.canvasRenderer.SetTexture(previewTexture);
        }

        private void ReleasePreview()
        {
            Canvas.willRenderCanvases -= ApplyTextures;
            if (mapImage) mapImage.canvasRenderer.SetTexture(mapImage.mainTexture);
            if (fightersImage) fightersImage.canvasRenderer.SetTexture(fightersImage.mainTexture);

            if (previewScene.IsValid()) EditorSceneManager.ClosePreviewScene(previewScene);
            previewScene = default;
            if (previewTexture) Object.DestroyImmediate(previewTexture);
            mapImage = null;
            fightersImage = null;
            previewCamera = null;
            previewTexture = null;
        }
    }
}
