using MrX.Easing;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MrX.UI
{
    public class MainMenuDockItemBehavior : MonoBehaviour
    {
        [SerializeField] protected MainMenuPageType pageType;
        [SerializeField] protected Button button;

        [Header("Text")]
        [SerializeField] protected TMP_Text pageNameText;
        [SerializeField] private bool alwaysShowLabel;

        [Header("Icon")]
        [SerializeField] protected Image iconImage;

        [Space]
        [SerializeField] protected Vector2 selectedIconSize = new Vector2(165, 165);
        [SerializeField] protected Vector2 unselectedIconSize = new Vector2(140, 140);

        [Space]
        [SerializeField] protected Vector2 selectedIconPosition = new Vector2(0, 55);
        [SerializeField] protected Vector2 unselectedIconPosition = Vector2.zero;

        public MainMenuPageType PageType => pageType;

        public event UnityAction<MainMenuPageType> onSelected;

        public bool IsSelected { get; protected set; } = false;
        private Image tabFrame;
        private Sprite normalTabFrame, activeTabFrame;

        internal void BindFrameStyle(Sprite normal, Sprite active)
        {
            if (!normal || !active) return;
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                if (image.sprite != normal && image.sprite != active) continue;
                tabFrame = image;
                normalTabFrame = normal;
                activeTabFrame = active;
                RefreshFrame();
                break;
            }
        }

        private void RefreshFrame()
        {
            if (tabFrame) tabFrame.overrideSprite = IsSelected ? activeTabFrame : normalTabFrame;
        }

        public virtual void Configure(MainMenuPageType type, string title, Sprite icon)
        {
            Debug.Log($"BBB");
            pageType = type;
            gameObject.name = title + " Dock Item";
            pageNameText.text = title;
            pageNameText.textWrappingMode = TextWrappingModes.NoWrap;
            pageNameText.enableAutoSizing = true;
            pageNameText.fontSizeMin = 12;
            if (icon != null) iconImage.sprite = icon;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }

        protected virtual void Awake()
        {
            pageNameText.alpha = IsSelected || alwaysShowLabel ? 1f : 0f;
            button.onClick.AddListener(OnButtonClicked);
        }

        public virtual void Select()
        {
            pageNameText.alpha = 1f;
            if (!IsSelected)
            {
                IsSelected = true;

                iconImage.rectTransform.DoSizeDelta(selectedIconSize, 0.2f).SetEasing(EasingType.SineInOut);
                iconImage.rectTransform.DoAnchorPosition(selectedIconPosition, 0.2f).SetEasing(EasingType.SineInOut);
            }
            RefreshFrame();
        }

        public virtual void Deselect()
        {
            pageNameText.alpha = alwaysShowLabel ? 1f : 0f;
            if (IsSelected)
            {
                IsSelected = false;

                iconImage.rectTransform.DoSizeDelta(unselectedIconSize, 0.2f).SetEasing(EasingType.SineInOut);
                iconImage.rectTransform.DoAnchorPosition(unselectedIconPosition, 0.2f).SetEasing(EasingType.SineInOut);
            }
            RefreshFrame();
        }

        protected virtual void OnButtonClicked()
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (screen != null && !screen.IsDockEnabled) return;
            if (IsSelected)
            {
                if (pageType == MainMenuPageType.Stages && screen?.CurrentPage is MainMenuStagesPageBehavior stages)
                    stages.RestartBossLootNotice();
                return;
            }

            GameController.AudioManager.PlayButtonClick();
            Select();
            onSelected?.Invoke(pageType);
        }
    }
}
