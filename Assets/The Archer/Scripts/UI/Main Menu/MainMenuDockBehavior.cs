using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MrX.UI
{
    public class MainMenuDockBehavior : MonoBehaviour
    {
        [SerializeField] protected List<MainMenuDockItemBehavior> dockItems;
        [SerializeField] private Sprite normalTabFrame, activeTabFrame;

        [Header("Tab notifications")]
        [SerializeField] private GameObject achievementsNotice, armoryNotice, heroNotice, upgradesNotice;
        [SerializeField, Min(0.25f)] private float noticeBlinkInterval = 0.45f;
        private float nextNoticeBlink;

        // [Space]
        // [SerializeField] protected GameObject leftGamepadIndicator;
        // [SerializeField] protected GameObject rightGamepadIndicator;

        public event UnityAction<MainMenuPageType> onPageSelected;
        public MainMenuPageType SelectedPage { get; protected set; }

        public bool IsDockEnabled { get; set; } = true;

#if UNITY_EDITOR
        public virtual void RegisterDailyQuests(Sprite icon)
        { RegisterPageSlot(MainMenuPageType.DailyQuests, "QUESTS", icon, "ui_5"); }

        public virtual void RegisterAchievements(Sprite icon)
        { RegisterPageSlot(MainMenuPageType.Achievements, "ACHIEVEMENTS", icon, "ui_6"); }

        public virtual void RegisterForge(Sprite icon)
        { RegisterPageSlot(MainMenuPageType.Forge, "FORGE", icon, "ui_4"); }

        private void RegisterPageSlot(MainMenuPageType type, string title, Sprite icon, string slotSprite)
        {
            if (dockItems.Exists(item => item.PageType == type)) return;
            // The existing scroll-art slot is a visual placeholder, not a registered
            // tab. Replace that slot instead of appending a seventh layout cell.
            Transform placeholder = null;
            foreach (var image in GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (image.sprite == null || image.sprite.name != slotSprite) continue;
                placeholder = image.transform;
                while (placeholder.parent != transform && placeholder.parent != null) placeholder = placeholder.parent;
                break;
            }
            var questTab = Instantiate(dockItems[dockItems.Count - 1], dockItems[0].transform.parent);
            if (placeholder != null)
            {
                questTab.transform.SetSiblingIndex(placeholder.GetSiblingIndex());
                placeholder.gameObject.SetActive(false);
            }
            questTab.gameObject.SetActive(true);
            questTab.Configure(type, title, icon);
            dockItems.Add(questTab);
        }

#endif

        public bool IsPageUnlocked(MainMenuPageType pageType)
        {
            if (GameController.GetOptionalMenuPageAvailability(pageType) == false) return false;

            if (pageType == MainMenuPageType.Pets)
                return Pets.PetSystem.IsUnlocked;

            int requiredLevel = Progression.PlayerProgression.RequiredLevel(pageType);
            if (requiredLevel > 0)
                return Progression.PlayerProgression.Current.Level >= requiredLevel;

            var achievements = GameController.AchievementsManager;
            string featureId = pageType.ToString();
            if (achievements?.GetFeatureRequirement(featureId) != null)
                return achievements.IsFeatureUnlocked(featureId);

            var item = dockItems.Find(tab => tab.PageType == pageType);
            return item == null || !item.TryGetComponent<FeatureUnlockDockItem>(out var lockView) || lockView.UsesAccountLevel;
        }

        public virtual bool TrySelectPage(MainMenuPageType pageType)
        {
            if (!IsDockEnabled || !IsPageUnlocked(pageType)) return false;
            var item = dockItems.Find(tab => tab.PageType == pageType);
            if (item == null || !item.isActiveAndEnabled) return false;
            item.Select();
            OnPageSelected(pageType);
            return true;
        }

        private void OnEnable() => nextNoticeBlink = 0f;

        // Check on the blink tick, after the menu managers have started. Card grants
        // and restored rewards can arrive without a page or inventory change event.
        private void LateUpdate()
        {
            if (Time.unscaledTime < nextNoticeBlink) return;
            nextNoticeBlink = Time.unscaledTime + Mathf.Max(0.25f, noticeBlinkInterval);

            var armory = GameController.ArmoryManager;
            var bag = armory?.Bag?.Save;
            Blink(achievementsNotice, MainMenuPageType.Achievements, GameController.AchievementsManager?.HasClaimableReward == true);
            Blink(armoryNotice, MainMenuPageType.Armory, bag != null && (bag.HasNewEquipment || bag.HasNewRunes));
            Blink(heroNotice, MainMenuPageType.Heroes, armory && armory.HasHeroUpgradeCards());
            Blink(upgradesNotice, MainMenuPageType.Upgrades, Skills.SkillTree.CanSpendPoints);
        }

        private void Blink(GameObject notice, MainMenuPageType page, bool pending)
        {
            if (!notice) return;
            if (notice.activeSelf) notice.SetActive(false);
            else if (pending && IsPageUnlocked(page)) notice.SetActive(true);
        }

        protected virtual void Start()
        {
            GameController.InputManager.onInputChanged += OnInputChanged;
            GameController.InputManager.InputAsset.UI.Triggers.performed += OnTriggersPerformed;
        }

        public virtual void Init(MainMenuPageType firstPageType)
        {
            RebuildLayout();

            for (int i = 0; i < dockItems.Count; i++)
            {
                dockItems[i].BindFrameStyle(normalTabFrame, activeTabFrame);
                if (dockItems[i].PageType == firstPageType)
                {
                    dockItems[i].Select();
                }
                else
                {
                    dockItems[i].Deselect();
                }

                dockItems[i].onSelected += OnPageSelected;
            }

            SelectedPage = firstPageType;
            CheckGamepadIndicators();
        }

        internal void RefreshFeatureTabs()
        {
            bool visibilityChanged = false;
            foreach (var item in dockItems)
            {
                var available = GameController.GetOptionalMenuPageAvailability(item.PageType);
                if (!available.HasValue || item.gameObject.activeSelf == available.Value) continue;

                item.gameObject.SetActive(available.Value);
                visibilityChanged = true;
            }

            if (visibilityChanged) RebuildLayout();
        }

        private void RebuildLayout()
        {
            if (TryGetComponent<MainMenuDockWidthFit>(out var fit) && fit.enabled) fit.PrepareLayout();
            else UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
            SortByVisualOrder();
        }

        public virtual int GetDockItemIndex(MainMenuPageType pageType)
        {
            SortByVisualOrder();
            return dockItems.FindIndex(item => item.PageType == pageType);
        }

        private void SortByVisualOrder() =>
            dockItems.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        protected virtual void OnPageSelected(MainMenuPageType pageType)
        {
            if (!IsPageUnlocked(pageType))
            {
                var lockedItem = dockItems.Find(item => item.PageType == pageType);
                if (lockedItem != null)
                {
                    lockedItem.Deselect();
                    if (lockedItem.TryGetComponent<FeatureUnlockDockItem>(out var lockView))
                        lockView.Refresh();
                }
                return;
            }

            SelectedPage = pageType;
            for (int i = 0; i < dockItems.Count; i++)
            {
                if (dockItems[i].PageType != pageType)
                {
                    if (dockItems[i].IsSelected)
                    {
                        dockItems[i].Deselect();
                    }
                }
            }

            onPageSelected?.Invoke(pageType);

            CheckGamepadIndicators();
        }

        protected virtual void CheckGamepadIndicators()
        {
            if (GameController.InputManager.ActiveInput == Input.InputType.Gamepad)
            {
                var selectedIndex = GetDockItemIndex(SelectedPage);

                // leftGamepadIndicator.SetActive(selectedIndex != 0);
                // rightGamepadIndicator.SetActive(selectedIndex != dockItems.Count - 1);
            }
        }

        protected virtual void OnInputChanged(Input.InputType prevInput, Input.InputType newInput)
        {
            if (newInput == Input.InputType.Gamepad)
            {
                var selectedIndex = GetDockItemIndex(SelectedPage);

                // if (selectedIndex != 0) leftGamepadIndicator.SetActive(true);
                // if (selectedIndex != dockItems.Count - 1) rightGamepadIndicator.SetActive(true);
            }
        }

        protected virtual void OnTriggersPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
        {
            if (!IsDockEnabled) return;
            var selectedIndex = GetDockItemIndex(SelectedPage);

            var value = ctx.ReadValue<float>();

            int step = value > 0 ? 1 : -1;
            for (int index = selectedIndex + step; index >= 0 && index < dockItems.Count; index += step)
            {
                var item = dockItems[index];
                if (!item.isActiveAndEnabled || !IsPageUnlocked(item.PageType)) continue;

                OnPageSelected(item.PageType);
                item.Select();
                break;
            }
        }

        protected virtual void OnDestroy()
        {
            if (GameController.InputManager == null) return;
            GameController.InputManager.onInputChanged -= OnInputChanged;
            GameController.InputManager.InputAsset.UI.Triggers.performed -= OnTriggersPerformed;
        }
    }
}
