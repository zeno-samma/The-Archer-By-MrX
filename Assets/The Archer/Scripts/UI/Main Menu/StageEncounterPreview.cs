using MrX.Armory;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    [DefaultExecutionOrder(100)]
    public sealed class StageEncounterPreview : MonoBehaviour
    {
        public const int FighterPreviewLayer = 30;

        [SerializeField] private MainMenuStagesPageBehavior page;
        [SerializeField] private RawImage mapImage;
        [SerializeField] private GameObject encounterLayers;
        [SerializeField] private GameObject[] legacyVisuals;
        [SerializeField] private RawImage heroImage;
        [SerializeField] private RawImage fightersImage;
        [SerializeField] private Image selectorPlate;

        [Header("Fighter Placement")]
        [SerializeField, InspectorName("Hiện boss trong Phiêu Lưu")]
        private bool showBossPreview;
        [Tooltip("Position relative to the Journey preview rig.")]
        [SerializeField] private Vector3 bossPosition = new Vector3(-0.164856f, -13.721878f, 28.008347f);
        [SerializeField, Min(0.01f)] private float bossScale = 1.91f;
        [Tooltip("Vị trí gốc của hero. Mỗi Stage Data có thể cộng thêm Journey Hero Offset.")]
        [SerializeField] private Vector3 heroPosition = new Vector3(-0.012817f, 1.158997f, -13.409454f);
        [SerializeField, Min(0.01f)] private float heroScale = 0.94f;

        private Camera previewCamera;
        private GameObject rig;
        private GameObject hero;
        private HeroData displayedHero;
        private GameObject boss;
        private GameObject displayedBossPrefab;
        private RenderTexture texture;
        private bool? showing;
        private bool initialPlateVisibility;
        private bool initialHeroVisibility;
        private StageData selectedStage;
        private HeroPreviewBehavior legacyPreview;

        private void Start()
        {
            legacyPreview = heroImage.GetComponentInParent<HeroPreviewBehavior>(true);
            initialPlateVisibility = selectorPlate.enabled;
            initialHeroVisibility = heroImage.enabled;
            if (page.StageSave == null) return;
            page.StageSave.onSelectedStageChanged += OnStageChanged;
            OnStageChanged(page.StageSave.SelectedStageId);
        }

        private void OnStageChanged(int index) => selectedStage = page.StageDatabase.GetStageData(index);

        private void LateUpdate()
        {
            bool active = selectedStage && selectedStage.JourneyMap &&
                GameController.MainMenuScreenBehavior?.CurrentPage == page;
            if (active != showing) SetShowing(active);
            if (!active) return;

            if (mapImage.texture != selectedStage.JourneyMap)
                mapImage.texture = selectedStage.JourneyMap;

            var nextBossPrefab = showBossPreview ? selectedStage.JourneyBossPrefab : null;
            if (displayedBossPrefab != nextBossPrefab)
            {
                if (boss)
                {
                    boss.SetActive(false);
                    Destroy(boss);
                }
                boss = nextBossPrefab
                    ? CreateVisual(nextBossPrefab)
                    : null;
                displayedBossPrefab = nextBossPrefab;
            }
            if (boss) ApplyBossPlacement(boss.transform);

            var selectedHero = GameController.ArmoryManager.EquippedHero;
            if (displayedHero != selectedHero || (!hero && selectedHero))
            {
                if (hero)
                {
                    hero.SetActive(false);
                    Destroy(hero);
                }
                displayedHero = selectedHero;
                hero = selectedHero ? CreateVisual(selectedHero.Prefab, selectedHero) : null;
            }
            if (hero) ApplyHeroPlacement(hero.transform, selectedStage);
        }

        public void ApplyHeroPlacement(Transform model, StageData stage)
        {
            model.SetLocalPositionAndRotation(heroPosition + stage.JourneyHeroOffset,
                Quaternion.Euler(0, stage.JourneyHeroYaw, 0));
            model.localScale = Vector3.one * heroScale;
        }

        public void ApplyBossPlacement(Transform model)
        {
            model.SetLocalPositionAndRotation(bossPosition, Quaternion.Euler(0, 180, 0));
            model.localScale = Vector3.one * bossScale;
        }

#if UNITY_EDITOR
        public static AnimationClip GetEditModeHeroPose(HeroData heroData)
        {
            var sequence = heroData.MenuAnimationSequence;
            if (sequence == null) return null;
            foreach (var step in sequence.Steps)
            {
                if (step.Clip && !step.Clip.legacy) return step.Clip;
            }
            return null;
        }
#endif

        private void SetShowing(bool active)
        {
            showing = active;
            encounterLayers.SetActive(active);
            selectorPlate.enabled = !active && initialPlateVisibility;
            heroImage.enabled = !active && initialHeroVisibility;
            if (legacyPreview) legacyPreview.SetPreviewCameraEnabled(!active);
            foreach (var visual in legacyVisuals) visual.SetActive(!active);
            if (active)
            {
                if (!rig) BuildRig();
                rig.SetActive(true);
                return;
            }

            if (rig) rig.SetActive(false);
        }

        private void BuildRig()
        {
            rig = new GameObject("Journey Fighter Preview");
            rig.transform.position = new Vector3(240, 140, -180);
            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(rig.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();

            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(rig.transform, false);
            ConfigurePreviewRig(previewCamera, lightObject.AddComponent<Light>());

            texture = CreatePreviewTexture();
            previewCamera.targetTexture = texture;
            fightersImage.texture = texture;
        }

        public static RenderTexture CreatePreviewTexture() => new RenderTexture(540, 1203, 24, RenderTextureFormat.ARGB32);

        public static void ConfigurePreviewRig(Camera previewCamera, Light keyLight)
        {
            previewCamera.transform.SetLocalPositionAndRotation(new Vector3(-.01f, 23.58f, -49.19f), Quaternion.Euler(27, 0, 0));
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.cullingMask = 1 << FighterPreviewLayer;
            previewCamera.usePhysicalProperties = true;
            previewCamera.sensorSize = new Vector2(36, 24);
            previewCamera.gateFit = Camera.GateFitMode.Vertical;
            previewCamera.fieldOfView = 42;
            previewCamera.lensShift = new Vector2(0, .16f);
            keyLight.transform.localRotation = Quaternion.Euler(55, -30, 0);
            keyLight.type = LightType.Directional;
            keyLight.cullingMask = 1 << FighterPreviewLayer;
            keyLight.intensity = .76f;
        }

        private GameObject CreateVisual(GameObject prefab, HeroData previewHero = null)
        {
            var holder = new GameObject(prefab.name + " Preview");
            holder.SetActive(false);
            holder.transform.SetParent(rig.transform, false);
            var model = Instantiate(prefab, holder.transform);
            foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(behaviour);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.fireEvents = false;
            foreach (var part in model.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = FighterPreviewLayer;
            StartCoroutine(ActivateVisual(holder, previewHero));
            return holder;
        }

        private static System.Collections.IEnumerator ActivateVisual(GameObject holder, HeroData previewHero)
        {
            yield return null;
            if (!holder) yield break;
            holder.SetActive(true);
            if (previewHero != null) HeroPreviewBehavior.PlayMenuAnimation(holder, previewHero);
        }

        private void OnDestroy()
        {
            if (page && page.StageSave != null) page.StageSave.onSelectedStageChanged -= OnStageChanged;
            if (rig) Destroy(rig);
            if (texture) Destroy(texture);
        }
    }
}
