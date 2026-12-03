using MrX.Armory;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public class HeroPreviewBehavior : MonoBehaviour
    {
        private static readonly int UnarmedMovement = Animator.StringToHash("Base Layer. Movement Without Weapon");
        private static readonly int WeaponAttached = Animator.StringToHash("Weapon Attached");

        [SerializeField] protected RawImage rawImage;
        [SerializeField] private AspectRatioFitter previewAspect;
        [SerializeField] private int renderSize = 1024;
        [SerializeField] protected GameObject heroPreviewPrefab;
        [SerializeField] protected Vector3 previewPosition = new Vector3(100, 100, -100);
        [SerializeField] protected Vector3 previewRotation = new Vector3(0, 180, 0);

        protected GameObject heroPreview;
        protected Camera previewCamera;
        protected RenderTexture renderTexture;

        protected GameObject hero;
        protected virtual void Awake()
        {
            heroPreview = Instantiate(heroPreviewPrefab);
            heroPreview.transform.position = previewPosition;
            heroPreview.transform.rotation = Quaternion.Euler(previewRotation);

            previewCamera = heroPreview.GetComponentInChildren<Camera>();

            renderTexture = new RenderTexture(renderSize, renderSize, 16, RenderTextureFormat.ARGBHalf);
            previewCamera.targetTexture = renderTexture;

            rawImage.texture = renderTexture;
            if (previewAspect) previewAspect.aspectRatio = (float)renderTexture.width / renderTexture.height;

            heroPreview.gameObject.SetActive(false);
        }

        public void SetPreviewCameraEnabled(bool enabled)
        {
            if (previewCamera) previewCamera.enabled = enabled;
        }

        public virtual void Show()
        {
            heroPreview.gameObject.SetActive(true);
            OnHeroChanged();
            GameController.ArmoryManager.OnSelectedHeroChanged += OnHeroChanged;
        }

        internal static void PlayMenuAnimation(GameObject previewHero, HeroData heroData)
        {
            var animator = previewHero.GetComponentInChildren<Animator>();
            if (animator == null) return;

            animator.fireEvents = false;
            if (MenuHeroAnimationPlayer.TryPlay(animator, heroData.MenuAnimationSequence)) return;

            if (heroData.MenuAnimatorController != null)
            {
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = heroData.MenuAnimatorController;
            }
            else if (animator.HasState(0, UnarmedMovement))
            {
                animator.SetBool(WeaponAttached, false);
                animator.Play(UnarmedMovement, 0, 0f);
            }
        }

        protected virtual void OnHeroChanged()
        {
            if (hero != null)
            {
                hero.SetActive(false);
                Destroy(hero);
            }

            HeroData heroData = GameController.ArmoryManager.EquippedHero;
            hero = Instantiate(heroData.Prefab, heroPreview.transform);
            PlayMenuAnimation(hero, heroData);
        }

        public virtual void Clear()
        {
            var armory = GameController.ArmoryManager;
            if (armory != null) armory.OnSelectedHeroChanged -= OnHeroChanged;

            if (hero != null) Destroy(hero);
            hero = null;

            if (heroPreview != null) heroPreview.SetActive(false);
        }

        protected virtual void OnDestroy()
        {
            Clear();
            if (previewCamera != null) previewCamera.targetTexture = null;
            if (rawImage != null) rawImage.texture = null;
            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
            }
            if (heroPreview != null) Destroy(heroPreview);
        }
    }
}
