using MrX.Development;
using MrX.UI.Armory;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.UI
{
    public class MainMenuScreenBehavior : MonoBehaviour
    {
        [SerializeField] protected MainMenuDockBehavior dockBehavior;

        [Header("Pages")]
        [SerializeField] protected MainMenuPageType defaultPageType;
        [SerializeField] protected List<MainMenuPageBehavior> pages;

        [Space]
        [SerializeField] protected ExpandedUpgradePopup expandedUpgradePopup;
        [SerializeField] protected ExpandedHeroPopup expandedHeroPopup;
        [SerializeField] protected ExpandedItemPopup expandedItemPopup;
        [SerializeField] protected MainMenuSettingsPopup settingsPopup;
        [SerializeField] protected ContinuePlayingPopup continuePlayingPopup;
        [SerializeField] protected MainMenuInfoPopup infoPopup;

        public MainMenuPageType CurrentPageType => CurrentPage.PageType;
        public MainMenuPageBehavior CurrentPage { get; protected set; }
        public bool IsDockEnabled => dockBehavior.IsDockEnabled;
        private MainMenuPageType returnPage = MainMenuPageType.Stages;
        private DeveloperToolsSettings developerSettings;
        private TowerEntryButton[] towerEntryButtons;
        private volatile bool featureVisibilityDirty;

        internal MenuEconomyPanel GetEconomyPanel()
        {
            if (CurrentPage == null) return null;
            var pageWallet = CurrentPage.GetComponentInChildren<MenuEconomyPanel>();
            return pageWallet != null ? pageWallet : GetSharedEconomyPanel();
        }

        internal MenuEconomyPanel GetSharedEconomyPanel()
        {
            foreach (Transform child in CurrentPage.transform.parent)
                if (child.gameObject.activeInHierarchy && child.TryGetComponent<MenuEconomyPanel>(out var wallet)) return wallet;
            return null;
        }

        public ExpandedUpgradePopup ExpandedUpgradePopup => expandedUpgradePopup;
        public ExpandedHeroPopup ExpandedHeroPopup => expandedHeroPopup;
        public ExpandedItemPopup ExpandedItemPopup => expandedItemPopup;

        public MainMenuSettingsPopup SettingsPopup => settingsPopup;
        public ContinuePlayingPopup ContinuePlayingPopup => continuePlayingPopup;
        public MainMenuInfoPopup InfoPopup => infoPopup;

        protected virtual void Awake()
        {
            CurrentPage = pages.Find(page => page.PageType == defaultPageType && dockBehavior.IsPageUnlocked(page.PageType))
                ?? pages.Find(page => page.PageType == MainMenuPageType.Stages && dockBehavior.IsPageUnlocked(page.PageType))
                ?? pages.Find(page => dockBehavior.IsPageUnlocked(page.PageType));

            if (CurrentPage == null)
            {
                Debug.LogError("Main Menu: no unlocked page is available.", this);
                enabled = false;
                return;
            }

            GameController.RegisterMainMenuScreenBehavior(this);
            foreach (var page in pages) page.PrepareInitialState(page == CurrentPage);
            developerSettings = GameController.DeveloperSettings;
            towerEntryButtons = GetComponentsInChildren<TowerEntryButton>(true);
            RefreshFeatureVisibility();
        }

        private void OnEnable()
        {
            if (developerSettings != null) developerSettings.Changed += QueueFeatureVisibilityRefresh;
            QueueFeatureVisibilityRefresh();
        }

        private void OnDisable()
        {
            if (developerSettings != null) developerSettings.Changed -= QueueFeatureVisibilityRefresh;
        }

        private void QueueFeatureVisibilityRefresh() => featureVisibilityDirty = true;

        private void Update()
        {
            Rewards.AdPrivacy.InMenu();
            if (!featureVisibilityDirty) return;
            featureVisibilityDirty = false;
            GameController.ApplyConfiguredStarterProfile();
            RefreshFeatureVisibility();
        }

        private void RefreshFeatureVisibility()
        {
            dockBehavior.RefreshFeatureTabs();

            foreach (var entry in towerEntryButtons)
                entry.gameObject.SetActive(GameController.IsTowerEnabled);

            if (IsDockEnabled && GameController.GetOptionalMenuPageAvailability(CurrentPageType) == false)
                ReturnToPreviousPage();

            foreach (var page in pages)
            {
                if (page == CurrentPage) continue;
                var available = GameController.GetOptionalMenuPageAvailability(page.PageType);
                if (available.HasValue) page.gameObject.SetActive(available.Value);
            }
        }

        public virtual bool OpenPage(MainMenuPageType pageType)
        {
            if (!pages.Exists(page => page.PageType == pageType)) return false;
            return dockBehavior.TrySelectPage(pageType);
        }

        internal void ReturnToPreviousPage()
        {
            if (!OpenPage(returnPage)) OpenPage(MainMenuPageType.Stages);
        }

        public virtual bool OpenHeroUpgrades()
        {
            if (pages.Exists(page => page.PageType == MainMenuPageType.Heroes))
                return OpenPage(MainMenuPageType.Heroes);

            // Older menu prefabs host the hero selector inside Armory.
            if (!OpenPage(MainMenuPageType.Armory)) return false;
            var armory = CurrentPage as MainMenuArmoryPageBehavior;
            if (armory != null) armory.OpenHeroesTab();
            return armory != null;
        }

        protected virtual void Start()
        {
            dockBehavior.Init(CurrentPage.PageType);
            dockBehavior.onPageSelected += OnPageSelected;
            if (CurrentPage.PageType != defaultPageType)
                Easing.EasingManager.DoNextFrame(() => OpenPage(defaultPageType));
        }

        protected virtual void OnPageSelected(MainMenuPageType pageType)
        {
            if (CurrentPage.PageType == pageType || !dockBehavior.IsPageUnlocked(pageType))
            {
                return;
            }

            var currentIndex = dockBehavior.GetDockItemIndex(CurrentPageType);
            var targetIndex = dockBehavior.GetDockItemIndex(pageType);
            var targetPage = pages.Find(page => page.PageType == pageType);
            if (targetPage == null || targetIndex < 0) return;

            if (CurrentPageType is not (MainMenuPageType.Forge or MainMenuPageType.Shop))
                returnPage = CurrentPageType;

            if (targetIndex > currentIndex)
            {
                CurrentPage.MoveLeft();
                targetPage.SpawnRight();
            }
            else
            {
                CurrentPage.MoveRight();
                targetPage.SpawnLeft();
            }

            targetPage.MoveCenter();

            CurrentPage = targetPage;
        }

        public virtual void EnableDock()
        {
            dockBehavior.IsDockEnabled = true;
            if (CurrentPage != null && GameController.GetOptionalMenuPageAvailability(CurrentPageType) == false)
                QueueFeatureVisibilityRefresh();
        }

        public virtual void DisableDock()
        {
            dockBehavior.IsDockEnabled = false;
        }
    }
}
