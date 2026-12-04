using System;
using System.Collections.Generic;
using System.Globalization;
using MrX.Development;
using MrX.Armory;
using MrX.Rewards;
using MrX.Progression;
using MrX.Localization;
using MrX.Save;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    [DefaultExecutionOrder(70)]
    public sealed class DeveloperToolsPanel : MonoBehaviour
    {
        [SerializeField] private DeveloperToolsSettings settings;
        internal DeveloperToolsSettings Settings => settings;
        [SerializeField] private GameObject shortcut, panel;
        [SerializeField] private Button openButton, closeButton, amountButton, goldButton, gemButton, previousItem, nextItem, grantItem;
        [SerializeField] private TMP_Text amountLabel, itemLabel, status;
        [SerializeField] private Image itemIcon;
        [SerializeField] private Button addXpButton, resetXpButton;
        [SerializeField] private TMP_Text addXpLabel;
        [SerializeField] private Button hammerButton, categoryButton;
        [SerializeField] private Button enhancementStoneButton;
        [SerializeField] private TMP_Text categoryLabel, grantItemLabel;
        [SerializeField] private Button grantsTabButton, stagesTabButton;
        [SerializeField] private GameObject[] grantsView;
        [SerializeField] private GameObject stagesView;
        [SerializeField] private ScrollRect stageScroll;
        [SerializeField] private Toggle stageRowTemplate;
        [SerializeField] private Button itemsTabButton, unlockAllStagesButton, clearStageOverridesButton;
        [SerializeField] private GameObject itemsView, amountView;
        [SerializeField] private Button[] quickAmountButtons, categoryButtons;
        [SerializeField] private TMP_InputField itemSearch;
        [SerializeField] private TMP_Text stageCountLabel, accountXpLabel;
        [SerializeField] private Button resetProfileButton, cancelResetButton, confirmResetButton;
        [SerializeField] private GameObject resetConfirmation;
        [SerializeField] private CanvasGroup resetModalBackground;

        private enum GrantCategory { Equipment, HeroCards, Runes }
        private enum ToolsTab { Resources, Items, Stages }

        private static readonly int[] QuickAmounts = { 100, 1_000, 10_000 };

        private DeveloperGrantService service;
        private readonly List<HeroShardDefinition> shardEntries = new();
        private readonly List<Toggle> stageRows = new();
        private readonly List<int> matchingEntries = new();
        private StageSave stageProgress;
        private ContinuePlayingSave currentRun;
        private GrantCategory category;
        private ToolsTab currentTab;
        private int amountIndex = 1, itemIndex;
        private bool ownsDock;
        private GameObject previousSelection;
        private Selectable selectionBeforeReset;
        private void Start()
        {
            if (!openButton || !closeButton || !panel || !shortcut) return;
            service = new DeveloperGrantService(settings, new LuckyRewardDelivery(GameController.ArmoryManager,
                GameController.CurrenciesManager), GameController.SaveManager, Application.isEditor, Debug.isDebugBuild);
            stageProgress = GameController.SaveManager.GetSave<StageSave>("Stage");
            stageProgress.SetDeveloperToolsSettings(settings);
            currentRun = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            if (settings && settings.heroShard) shardEntries.Add(settings.heroShard);
            if (settings && settings.armory)
                foreach (var hero in settings.armory.Heroes)
                    if (hero && hero.Shard && !shardEntries.Contains(hero.Shard)) shardEntries.Add(hero.Shard);
            openButton.onClick.AddListener(Open); closeButton.onClick.AddListener(Close);
            amountButton.onClick.AddListener(() => { amountIndex++; Refresh(); });
            if (quickAmountButtons != null)
            {
                for (int i = 0; i < Mathf.Min(quickAmountButtons.Length, QuickAmounts.Length); i++)
                {
                    int amount = QuickAmounts[i];
                    if (quickAmountButtons[i]) quickAmountButtons[i].onClick.AddListener(() => SelectAmount(amount));
                }
            }
            goldButton.onClick.AddListener(() => Currency("gold")); gemButton.onClick.AddListener(() => Currency("gem"));
            if (hammerButton) hammerButton.onClick.AddListener(() => Currency(EquipmentRuneSockets.HammerCurrencyId));
            if (enhancementStoneButton) enhancementStoneButton.onClick.AddListener(GrantEnhancementStones);
            if (categoryButton) categoryButton.onClick.AddListener(SelectNextCategory);
            if (categoryButtons != null)
            {
                for (int i = 0; i < Mathf.Min(categoryButtons.Length, 3); i++)
                {
                    var selected = (GrantCategory)i;
                    if (categoryButtons[i]) categoryButtons[i].onClick.AddListener(() => SelectCategory(selected));
                }
            }
            if (itemSearch) itemSearch.onValueChanged.AddListener(_ => RebuildItemMatches());
            previousItem.onClick.AddListener(() => SelectItem(-1)); nextItem.onClick.AddListener(() => SelectItem(1));
            grantItem.onClick.AddListener(GrantItem);
            if (addXpButton) addXpButton.onClick.AddListener(() => ChangeXp(false));
            if (resetXpButton) resetXpButton.onClick.AddListener(() => ChangeXp(true));
            if (grantsTabButton) grantsTabButton.onClick.AddListener(() => ShowTab(ToolsTab.Resources));
            if (itemsTabButton) itemsTabButton.onClick.AddListener(() => ShowTab(ToolsTab.Items));
            if (stagesTabButton) stagesTabButton.onClick.AddListener(() => ShowTab(ToolsTab.Stages));
            if (unlockAllStagesButton) unlockAllStagesButton.onClick.AddListener(() => ChangeAllStageUnlocks(true));
            if (clearStageOverridesButton) clearStageOverridesButton.onClick.AddListener(() => ChangeAllStageUnlocks(false));
            if (resetProfileButton && resetConfirmation && resetModalBackground && cancelResetButton && confirmResetButton)
            {
                resetProfileButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
                resetProfileButton.onClick.AddListener(OpenResetConfirmation);
                cancelResetButton.onClick.AddListener(CancelResetConfirmation);
                confirmResetButton.onClick.AddListener(ConfirmProfileReset);
            }
            if (settings) settings.Changed += Availability;
            MenuLanguage.Changed += RefreshSearchLanguage;
            Availability();
            RebuildItemMatches();
        }
        private void Availability()
        {
            bool available = settings && settings.IsAvailable;
            shortcut.SetActive(available);
            if (!available) Close();
            if (GameController.MainMenuScreenBehavior?.CurrentPage is MainMenuStagesPageBehavior stagesPage)
                stagesPage.RefreshDeveloperStageAccess();
            if (ownsDock && currentTab == ToolsTab.Stages) RefreshStageRows();
        }
        private void Open()
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (!settings || !settings.IsAvailable || !screen.IsDockEnabled || screen.CurrentPageType != MainMenuPageType.Stages) return;
            previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            panel.SetActive(true); panel.transform.SetAsLastSibling(); ownsDock = true; screen.DisableDock();
            panel.GetComponent<Canvas>().overrideSorting = true;
            GameController.InputManager.InputAsset.UI.Cancel.performed += Cancel;
            status.text = addXpButton && !accountXpLabel ? XpStatus() : "Ready";
            RebuildItemMatches();
            ShowTab(currentTab);
        }

        private void ShowTab(ToolsTab tab)
        {
            if (currentTab != tab) status.text = "Ready";
            currentTab = tab;
            bool showStages = tab == ToolsTab.Stages;
            if (itemSearch && tab != ToolsTab.Items && itemSearch.isFocused) itemSearch.DeactivateInputField();
            if (grantsView != null)
                foreach (var section in grantsView)
                    if (section) section.SetActive(tab == ToolsTab.Resources);
            if (itemsView) itemsView.SetActive(tab == ToolsTab.Items);
            if (amountView) amountView.SetActive(!showStages);
            if (stagesView) stagesView.SetActive(showStages);
            if (grantsTabButton) grantsTabButton.interactable = tab != ToolsTab.Resources;
            if (itemsTabButton) itemsTabButton.interactable = tab != ToolsTab.Items;
            if (stagesTabButton) stagesTabButton.interactable = !showStages;
            if (showStages)
            {
                RefreshStageRows();
                Canvas.ForceUpdateCanvases();
                if (stageScroll) stageScroll.verticalNormalizedPosition = 1f;
            }
            if (EventSystem.current)
            {
                Selectable focus = tab switch
                {
                    ToolsTab.Stages when unlockAllStagesButton && unlockAllStagesButton.interactable => unlockAllStagesButton,
                    ToolsTab.Stages when stageRows.Count > 0 && stageRows[0].isActiveAndEnabled && stageRows[0].interactable => stageRows[0],
                    ToolsTab.Stages => grantsTabButton,
                    ToolsTab.Items when grantItem.interactable => grantItem,
                    ToolsTab.Items => grantsTabButton,
                    _ => goldButton
                };
                EventSystem.current.SetSelectedGameObject(focus ? focus.gameObject : null);
            }
        }

        private static MainMenuStagesPageBehavior StagePage =>
            GameController.MainMenuScreenBehavior?.CurrentPage as MainMenuStagesPageBehavior;

        private void RefreshStageRows()
        {
            if (!stageScroll || !stageScroll.content || !stageRowTemplate) return;
            var database = StagePage?.StageDatabase;
            var stages = database != null ? database.Stages : null;
            int visibleRows = 0, unlockedCount = 0;
            bool hasConfiguredAccess = stageProgress.HasConfiguredAlphaStageAccess;
            bool canChangeStages = !hasConfiguredAccess && !currentRun.HasUnfinishedStageData;
            for (int stageIndex = 0; stages != null && stageIndex < stages.Length; stageIndex++)
            {
                var stage = stages[stageIndex];
                if (stage == null || string.IsNullOrEmpty(stage.StageId)) continue;
                if (visibleRows == stageRows.Count)
                    stageRows.Add(Instantiate(stageRowTemplate, stageScroll.content));
                var row = stageRows[visibleRows++];
                row.onValueChanged.RemoveAllListeners();
                bool isUnlocked = stageProgress.IsDeveloperStageUnlocked(stage);
                if (isUnlocked) unlockedCount++;
                row.SetIsOnWithoutNotify(isUnlocked);
                row.interactable = canChangeStages;
                row.GetComponentInChildren<TMP_Text>(true).text = $"Stage {stageIndex + 1} · {stage.StageName}";
                row.onValueChanged.AddListener(unlocked => ChangeStageUnlock(database, stage, row, unlocked));
                row.gameObject.SetActive(true);
            }
            for (int i = visibleRows; i < stageRows.Count; i++)
                stageRows[i].gameObject.SetActive(false);
            if (stageCountLabel) stageCountLabel.text = $"{unlockedCount} / {visibleRows} stages unlocked";
            if (unlockAllStagesButton) unlockAllStagesButton.interactable = canChangeStages && unlockedCount < visibleRows;
            if (clearStageOverridesButton) clearStageOverridesButton.interactable = canChangeStages && unlockedCount > 0;
            if (hasConfiguredAccess) status.text = "All stages are unlocked by the Alpha Test settings.";
            else if (!canChangeStages) status.text = "Finish the current run before changing stage unlocks.";
        }

        private void ChangeStageUnlock(StageDatabase database, StageData stage, Toggle row, bool unlocked)
        {
            if (!ownsDock || !stagesView.activeInHierarchy)
            {
                row.SetIsOnWithoutNotify(stageProgress.IsDeveloperStageUnlocked(stage));
                return;
            }

            bool applied = service.SetStageUnlockedForTesting(database, stage, unlocked, out string message);
            status.text = message;
            if (!applied) row.SetIsOnWithoutNotify(stageProgress.IsDeveloperStageUnlocked(stage));
            else
            {
                RefreshStageRows();
                StagePage?.RefreshDeveloperStageAccess();
            }
        }

        private void ChangeAllStageUnlocks(bool unlocked)
        {
            if (!ownsDock || currentTab != ToolsTab.Stages || !stagesView.activeInHierarchy) return;
            bool applied = service.SetAllStagesUnlockedForTesting(StagePage?.StageDatabase, unlocked, out string message);
            status.text = message;
            if (!applied) return;

            RefreshStageRows();
            StagePage?.RefreshDeveloperStageAccess();
            if (EventSystem.current && unlockAllStagesButton && clearStageOverridesButton)
                EventSystem.current.SetSelectedGameObject((unlocked ? clearStageOverridesButton : unlockAllStagesButton).gameObject);
        }
        private int Amount => settings && settings.currencyAmounts != null && settings.currencyAmounts.Length > 0 ?
            settings.currencyAmounts[amountIndex % settings.currencyAmounts.Length] : 0;
        private int EntryCount => matchingEntries.Count;
        private int SelectedEntry => itemIndex >= 0 && itemIndex < EntryCount ? matchingEntries[itemIndex] : -1;
        private HeroShardDefinition Shard => category == GrantCategory.HeroCards && SelectedEntry >= 0
            ? shardEntries[SelectedEntry] : null;
        private RuneData Rune => category == GrantCategory.Runes && SelectedEntry >= 0
            ? RuneInventory.Available[SelectedEntry] : null;
        private ItemData Item => category == GrantCategory.Equipment && SelectedEntry >= 0
            ? settings.armory.Items[SelectedEntry] : null;

        private void SelectAmount(int amount)
        {
            if (!settings || settings.currencyAmounts == null) return;
            int index = Array.IndexOf(settings.currencyAmounts, amount);
            if (index < 0) return;
            amountIndex = index;
            Refresh();
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject((currentTab == ToolsTab.Items ? amountButton : goldButton).gameObject);
        }

        private void SelectNextCategory() => SelectCategory(category == GrantCategory.Runes ? GrantCategory.Equipment : category + 1);

        private void SelectCategory(GrantCategory selected)
        {
            category = selected;
            if (itemSearch) itemSearch.SetTextWithoutNotify(string.Empty);
            RebuildItemMatches();
            if (EventSystem.current && currentTab == ToolsTab.Items && grantItem.interactable)
                EventSystem.current.SetSelectedGameObject(grantItem.gameObject);
        }

        private void RefreshSearchLanguage()
        {
            if (itemSearch && !string.IsNullOrWhiteSpace(itemSearch.text)) RebuildItemMatches();
        }

        private void RebuildItemMatches()
        {
            matchingEntries.Clear();
            string query = itemSearch ? itemSearch.text.Trim() : string.Empty;
            switch (category)
            {
                case GrantCategory.HeroCards:
                    for (int i = 0; i < shardEntries.Count; i++)
                        if (shardEntries[i].Hero && Matches(shardEntries[i].Hero.Name, query)) matchingEntries.Add(i);
                    break;
                case GrantCategory.Runes:
                    for (int i = 0; i < RuneInventory.Available.Count; i++)
                    {
                        var rune = RuneInventory.Available[i];
                        if (rune && (Matches(rune.Name, query) || Matches(rune.ShortName, query) || Matches(rune.TargetSlot.ToString(), query)))
                            matchingEntries.Add(i);
                    }
                    break;
                default:
                    if (settings && settings.armory)
                        for (int i = 0; i < settings.armory.ItemsCount; i++)
                        {
                            var item = settings.armory.Items[i];
                            if (item && Matches(item.ItemName, query)) matchingEntries.Add(i);
                        }
                    break;
            }
            itemIndex = 0;
            Refresh();
        }

        private static bool Matches(string name, string query)
        {
            if (query.Length == 0) return true;
            if (string.IsNullOrEmpty(name)) return false;
            const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            var compare = CultureInfo.InvariantCulture.CompareInfo;
            return compare.IndexOf(name, query, options) >= 0 || compare.IndexOf(MenuLanguage.Text(name), query, options) >= 0;
        }

        private void SelectItem(int direction)
        {
            int count = EntryCount;
            itemIndex = count == 0 ? 0 : (itemIndex + direction + count) % count;
            Refresh();
        }
        private void Refresh()
        {
            amountIndex = settings && settings.currencyAmounts != null && settings.currencyAmounts.Length > 0 ? amountIndex % settings.currencyAmounts.Length : 0;
            itemIndex = Mathf.Clamp(itemIndex, 0, Mathf.Max(0, EntryCount - 1));
            int amount = Amount;
            amountLabel.text = amountView ? $"Amount {amount:N0}" : $"AMOUNT: {amount:N0}   >";
            goldButton.interactable = gemButton.interactable = Amount > 0;
            if (hammerButton) hammerButton.interactable = Amount > 0;
            if (enhancementStoneButton) enhancementStoneButton.interactable = amount > 0;
            if (addXpButton) addXpButton.interactable = Amount > 0;
            if (addXpLabel) addXpLabel.text = $"XP +{amount:N0}";
            if (accountXpLabel) accountXpLabel.text = XpStatus();
            if (quickAmountButtons != null)
            {
                for (int i = 0; i < Mathf.Min(quickAmountButtons.Length, QuickAmounts.Length); i++)
                    if (quickAmountButtons[i])
                        quickAmountButtons[i].interactable = settings && settings.currencyAmounts != null &&
                            Array.IndexOf(settings.currencyAmounts, QuickAmounts[i]) >= 0 && QuickAmounts[i] != amount;
            }
            if (categoryButtons != null)
                for (int i = 0; i < categoryButtons.Length; i++)
                    if (categoryButtons[i]) categoryButtons[i].interactable = (GrantCategory)i != category;
            if (categoryLabel) categoryLabel.text = category switch
            {
                GrantCategory.HeroCards => "Hero Cards  >",
                GrantCategory.Runes => "Runes  >",
                _ => "Equipment  >"
            };
            previousItem.interactable = nextItem.interactable = EntryCount > 1;
            var item = Item;
            var shard = Shard;
            var rune = Rune;
            var armory = GameController.ArmoryManager;
            var heroSave = shard && shard.Hero ? armory?.GetHeroSave(shard.Hero.Id) : null;
            string position = $"{itemIndex + 1} / {EntryCount}";
            if (rune)
            {
                itemLabel.text = $"{rune.Name}\nFor {rune.TargetSlot} · {armory?.Bag?.Save.AvailableRuneAmount(rune.Id) ?? 0:N0} in bag\n{position}";
                itemIcon.sprite = rune.Icon;
            }
            else if (shard && shard.Hero)
            {
                itemLabel.text = $"{shard.Hero.Name} Hero Cards\n{heroSave?.Shards ?? 0:N0} owned\n{position}";
                itemIcon.sprite = shard.Icon;
            }
            else
            {
                itemLabel.text = item ? $"{item.ItemName}\n{position}" :
                    itemSearch && !string.IsNullOrWhiteSpace(itemSearch.text) ? "No matches" : "No reward registered";
                itemIcon.sprite = item ? item.Icon : null;
            }
            itemIcon.enabled = itemIcon.sprite != null;
            grantItem.interactable = item != null || (amount > 0 && (heroSave != null || rune != null));
            if (grantItemLabel) grantItemLabel.text = $"Grant ×{(category == GrantCategory.Equipment ? 1 : amount):N0}";
        }
        private static string XpStatus() =>
            $"Account XP {PlayerProgression.TotalXp:N0} · Lv. {PlayerProgression.Current.Level}";

        private void ChangeXp(bool reset)
        {
            if (!settings || !settings.IsAvailable) return;
            status.text = PlayerProgression.ChangeDeveloperXp(Amount, reset)
                ? XpStatus() : "Cannot change XP during an active run.";
            if (accountXpLabel) accountXpLabel.text = XpStatus();
        }

        private void Currency(string id)
        { service.GrantCurrency(id, Amount, out var message); status.text = message; }

        private void GrantEnhancementStones()
        {
            if (!ownsDock || currentTab != ToolsTab.Resources || !enhancementStoneButton.interactable) return;
            service.GrantEnhancementStones(Amount, out var message);
            status.text = message;
        }
        private void GrantItem()
        {
            if (!grantItem.interactable) return;
            string message;
            switch (category)
            {
                case GrantCategory.HeroCards: service.GrantHeroCards(Shard, Amount, out message); break;
                case GrantCategory.Runes: service.GrantRune(Rune, Amount, out message); break;
                default: service.GrantItem(Item, out message); break;
            }
            status.text = message;
            Refresh();
        }

        private void OpenResetConfirmation()
        {
            if (!ownsDock || currentTab != ToolsTab.Resources || !settings || !settings.IsAvailable ||
                !(GameController.SaveManager is SaveManager saves) || !saves.CanResetLocalProfile) return;

            selectionBeforeReset = EventSystem.current?.currentSelectedGameObject?.GetComponent<Selectable>();
            resetModalBackground.interactable = resetModalBackground.blocksRaycasts = false;
            resetConfirmation.SetActive(true);
            resetConfirmation.transform.SetAsLastSibling();
            EventSystem.current?.SetSelectedGameObject(cancelResetButton.gameObject);
        }

        private void CancelResetConfirmation()
        {
            HideResetConfirmation();
            var focus = selectionBeforeReset != null && selectionBeforeReset.isActiveAndEnabled && selectionBeforeReset.IsInteractable()
                ? selectionBeforeReset : resetProfileButton;
            EventSystem.current?.SetSelectedGameObject(focus.gameObject);
        }

        private void HideResetConfirmation()
        {
            if (resetConfirmation) resetConfirmation.SetActive(false);
            if (resetModalBackground) resetModalBackground.interactable = resetModalBackground.blocksRaycasts = true;
        }

        private void ConfirmProfileReset()
        {
            if (!ownsDock || !resetConfirmation.activeInHierarchy || !settings || !settings.IsAvailable) return;
            if (!(GameController.SaveManager is SaveManager saves) || !saves.TryResetLocalProfile())
            {
                CancelResetConfirmation();
                status.text = "Could not reset the local profile.";
                return;
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Cancel(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (resetConfirmation && resetConfirmation.activeInHierarchy) CancelResetConfirmation();
            else if (itemSearch && itemSearch.isFocused) itemSearch.DeactivateInputField();
            else Close();
        }
        public void Close()
        {
            HideResetConfirmation();
            panel.SetActive(false);
            if (!ownsDock) return;
            ownsDock = false;
            if (GameController.InputManager != null) GameController.InputManager.InputAsset.UI.Cancel.performed -= Cancel;
            if (GameController.MainMenuScreenBehavior != null) GameController.MainMenuScreenBehavior.EnableDock();
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy) EventSystem.current.SetSelectedGameObject(previousSelection);
        }
        private void OnDisable() { if (panel) Close(); }
        private void OnDestroy()
        {
            if (settings) settings.Changed -= Availability;
            MenuLanguage.Changed -= RefreshSearchLanguage;
        }
    }
}
