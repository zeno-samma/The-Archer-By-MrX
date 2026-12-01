using MrX.Armory;
using MrX.Player;
using MrX.Weapon;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public class HeroPreviewBehavior : MonoBehaviour
    {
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
        protected GameObject weapon;

        protected HeroData heroData;
        protected WeaponData weaponData;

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
            heroData = GameController.ArmoryManager.EquippedHero;

            hero = Instantiate(heroData.Prefab, heroPreview.transform);

            heroPreview.gameObject.SetActive(true);

            GameController.ArmoryManager.OnSelectedHeroChanged += OnHeroChanged;
        }

        public virtual void SetWeaponData(WeaponData weaponData)
        {
            if (this.weaponData == weaponData) return;

            this.weaponData = weaponData;

            if (weapon != null)
            {
                Destroy(weapon);
                weapon = null;
            }

            if (weaponData == null)
            {
                if (hero != null) OnHeroChanged();
                return;
            }

            weapon = Instantiate(weaponData.WeaponPrefab);
            var weaponBehavior = weapon.GetComponent<AbstractWeaponBehavior>();
            weaponBehavior.Init(weaponData);

            var animationsSet = GameController.ArmoryManager.GetWeaponAnimationsSet(heroData.Id, weaponData.Id);
            hero.GetComponent<IHeroBehavior>().PlaceWeapon(weaponBehavior, animationsSet);
        }

        protected virtual void OnHeroChanged()
        {
            if (hero != null)
            {
                if (weapon != null)
                {
                    weapon.transform.SetParent(null);
                }

                Destroy(hero);
            }

            heroData = GameController.ArmoryManager.EquippedHero;

            hero = Instantiate(heroData.Prefab, heroPreview.transform);

            if (weapon != null)
            {
                var animationsSet = GameController.ArmoryManager.GetWeaponAnimationsSet(heroData.Id, weaponData.Id);
                hero.GetComponent<IHeroBehavior>().PlaceWeapon(weapon.GetComponent<AbstractWeaponBehavior>(), animationsSet);
            }
        }

        public virtual void Clear()
        {
            var armory = GameController.ArmoryManager;
            if (armory != null) armory.OnSelectedHeroChanged -= OnHeroChanged;

            weaponData = null;
            if (weapon != null) Destroy(weapon);
            weapon = null;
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
