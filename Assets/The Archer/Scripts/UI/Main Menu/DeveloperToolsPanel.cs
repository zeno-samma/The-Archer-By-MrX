using System.Collections.Generic;
using MrX.Development;
using MrX.Armory;
using MrX.Rewards;
using MrX.Progression;
using MrX.Localization;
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
        [SerializeField] private GameObject shortcut, panel;
        [SerializeField] private Button openButton, closeButton, amountButton, goldButton, gemButton, previousItem, nextItem, grantItem;
        [SerializeField] private TMP_Text amountLabel, itemLabel, status;
        [SerializeField] private Image itemIcon;
        [SerializeField] private Button addXpButton, resetXpButton;
        [SerializeField] private TMP_Text addXpLabel;
        [SerializeField] private Button hammerButton, categoryButton;
        [SerializeField] private TMP_Text categoryLabel, grantItemLabel;
        [SerializeField] private Button grantsTabButton, stagesTabButton;
        [SerializeField] private GameObject[] grantsView;
        [SerializeField] private GameObject stagesView;
        [SerializeField] private ScrollRect stageScroll;
        [SerializeField] private Toggle stageRowTemplate;

        private enum GrantCategory { Equipment, HeroCards, Runes }

        private DeveloperGrantService service;
        private readonly List<HeroShardDefinition> shardEntries = new();
        private readonly List<Toggle> stageRows = new();
        private StageSave stageProgress;
        private ContinuePlayingSave currentRun;
        private GrantCategory category;
        private int amountIndex = 1, itemIndex;
        private bool ownsDock;
        private GameObject previousSelection;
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
            goldButton.onClick.AddListener(() => Currency("gold")); gemButton.onClick.AddListener(() => Currency("gem"));
            if (hammerButton) hammerButton.onClick.AddListener(() => Currency(EquipmentRuneSockets.HammerCurrencyId));
            if (categoryButton) categoryButton.onClick.AddListener(SelectNextCategory);
            previousItem.onClick.AddListener(() => SelectItem(-1)); nextItem.onClick.AddListener(() => SelectItem(1));
            grantItem.onClick.AddListener(GrantItem);
            if (addXpButton) addXpButton.onClick.AddListener(() => ChangeXp(false));
            if (resetXpButton) resetXpButton.onClick.AddListener(() => ChangeXp(true));
            if (grantsTabButton) grantsTabButton.onClick.AddListener(() => ShowStagesTab(false));
            if (stagesTabButton) stagesTabButton.onClick.AddListener(() => ShowStagesTab(true));
            if (settings) settings.Changed += Availability;
            Availability(); Refresh();
        }
        private void Availability()
        {
            bool available = settings && settings.IsAvailable;
            shortcut.SetActive(available);
            if (!available) Close();
            if (GameController.MainMenuScreenBehavior?.CurrentPage is MainMenuStagesPageBehavior stagesPage)
                stagesPage.RefreshDeveloperStageAccess();
        }
        private void Open()
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (!settings || !settings.IsAvailable || !screen.IsDockEnabled || screen.CurrentPageType != MainMenuPageType.Stages) return;
            previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            panel.SetActive(true); panel.transform.SetAsLastSibling(); ownsDock = true; screen.DisableDock();
            panel.GetComponent<Canvas>().overrideSorting = true;
            GameController.InputManager.InputAsset.UI.Cancel.performed += Cancel;
            status.text = addXpButton ? XpStatus() : "Grants are saved to this player profile.";
            ShowStagesTab(false);
            Refresh();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(goldButton.gameObject);
        }

        private void ShowStagesTab(bool showStages)
        {
            if (grantsView == null || !stagesView || !grantsTabButton || !stagesTabButton) return;
            foreach (var section in grantsView)
                if (section) section.SetActive(!showStages);
            stagesView.SetActive(showStages);
            grantsTabButton.interactable = showStages;
            stagesTabButton.interactable = !showStages;
            if (showStages)
            {
                RefreshStageRows();
                Canvas.ForceUpdateCanvases();
                if (stageScroll) stageScroll.verticalNormalizedPosition = 1f;
            }
            if (EventSystem.current)
            {
                GameObject focus = showStages && stageRows.Count > 0 && stageRows[0].gameObject.activeInHierarchy &&
                    stageRows[0].interactable ? stageRows[0].gameObject : showStages ? grantsTabButton.gameObject : goldButton.gameObject;
                EventSystem.current.SetSelectedGameObject(focus);
            }
        }

        private void RefreshStageRows()
        {
            if (!stageScroll || !stageScroll.content || !stageRowTemplate) return;
            var page = GameController.MainMenuScreenBehavior?.CurrentPage as MainMenuStagesPageBehavior;
            var database = page != null ? page.StageDatabase : null;
            var stages = database != null ? database.Stages : null;
            int visibleRows = 0;
            for (int stageIndex = 0; stages != null && stageIndex < stages.Length; stageIndex++)
            {
                var stage = stages[stageIndex];
                if (stage == null || string.IsNullOrEmpty(stage.StageId)) continue;
                if (visibleRows == stageRows.Count)
                    stageRows.Add(Instantiate(stageRowTemplate, stageScroll.content));
                var row = stageRows[visibleRows++];
                row.onValueChanged.RemoveAllListeners();
                row.SetIsOnWithoutNotify(stageProgress.IsDeveloperStageUnlocked(stage));
                row.interactable = !currentRun.HasUnfinishedStageData;
                var stageNumber = string.Format(MenuLanguage.Text("Stage {0}"), stageIndex + 1);
                row.GetComponentInChildren<TMP_Text>(true).text = $"{stageNumber} · {MenuLanguage.Text(stage.StageName)}";
                row.onValueChanged.AddListener(unlocked => ChangeStageUnlock(database, stage, row, unlocked));
                row.gameObject.SetActive(true);
            }
            for (int i = visibleRows; i < stageRows.Count; i++)
                stageRows[i].gameObject.SetActive(false);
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
            else if (GameController.MainMenuScreenBehavior?.CurrentPage is MainMenuStagesPageBehavior stagesPage)
                stagesPage.RefreshDeveloperStageAccess();
        }
        private int Amount => settings && settings.currencyAmounts != null && settings.currencyAmounts.Length > 0 ?
            settings.currencyAmounts[amountIndex % settings.currencyAmounts.Length] : 0;
        private HeroShardDefinition Shard => category == GrantCategory.HeroCards && itemIndex < shardEntries.Count
            ? shardEntries[itemIndex] : null;
        private RuneData Rune => category == GrantCategory.Runes && itemIndex < RuneInventory.Available.Count
            ? RuneInventory.Available[itemIndex] : null;
        private int EntryCount => category switch
        {
            GrantCategory.HeroCards => shardEntries.Count,
            GrantCategory.Runes => RuneInventory.Available.Count,
            _ => settings && settings.armory ? settings.armory.ItemsCount : 0
        };
        private ItemData Item => category == GrantCategory.Equipment && itemIndex < EntryCount
            ? settings.armory.Items[itemIndex] : null;

        private void SelectNextCategory()
        {
            category = category == GrantCategory.Runes ? GrantCategory.Equipment : category + 1;
            itemIndex = 0;
            Refresh();
        }

        private void SelectItem(int direction)
        {
            int count = EntryCount;
            itemIndex = count == 0 ? 0 : (itemIndex + direction + count) % count; Refresh();
        }
        private void Refresh()
        {
            amountIndex = settings && settings.currencyAmounts != null && settings.currencyAmounts.Length > 0 ? amountIndex % settings.currencyAmounts.Length : 0;
            itemIndex = Mathf.Clamp(itemIndex, 0, Mathf.Max(0, EntryCount - 1));
            amountLabel.text = "AMOUNT: " + Amount.ToString("N0") + "   >";
            goldButton.interactable = gemButton.interactable = Amount > 0;
            if (hammerButton) hammerButton.interactable = Amount > 0;
            if (addXpButton) addXpButton.interactable = Amount > 0;
            if (addXpLabel) addXpLabel.text = $"+{Amount:N0} XP";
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
            if (rune)
            {
                var slot = rune.TargetSlot.ToItemType().ToEquipmentSlot();
                itemLabel.text = $"{rune.Name}\nFor {slot} · {armory?.Bag?.Save.AvailableRuneAmount(rune.Id) ?? 0:N0} in bag";
                itemIcon.sprite = rune.Icon;
            }
            else if (shard && shard.Hero)
            {
                itemLabel.text = $"{shard.Hero.Name} Hero Cards\n{heroSave?.Shards ?? 0:N0} owned";
                itemIcon.sprite = shard.Icon;
            }
            else
            {
                itemLabel.text = item ? $"{item.ItemName}\n{itemIndex + 1} / {EntryCount}" : "No reward registered";
                itemIcon.sprite = item ? item.Icon : null;
            }
            itemIcon.enabled = itemIcon.sprite != null;
            grantItem.interactable = item != null || (Amount > 0 && (heroSave != null || rune != null));
            if (grantItemLabel) grantItemLabel.text = $"Grant ×{(category == GrantCategory.Equipment ? 1 : Amount):N0}";
        }
        private static string XpStatus() =>
            $"Account XP: {PlayerProgression.TotalXp:N0} | Lv. {PlayerProgression.Current.Level}";

        private void ChangeXp(bool reset)
        {
            if (!settings || !settings.IsAvailable) return;
            status.text = PlayerProgression.ChangeDeveloperXp(Amount, reset)
                ? XpStatus() + " (saved)" : "Cannot change XP during an active run.";
        }

        private void Currency(string id)
        { service.GrantCurrency(id, Amount, out var message); status.text = message; }
        private void GrantItem()
        {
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
        private void Cancel(UnityEngine.InputSystem.InputAction.CallbackContext context) => Close();
        public void Close()
        {
            panel.SetActive(false);
            if (!ownsDock) return;
            ownsDock = false;
            if (GameController.InputManager != null) GameController.InputManager.InputAsset.UI.Cancel.performed -= Cancel;
            if (GameController.MainMenuScreenBehavior != null) GameController.MainMenuScreenBehavior.EnableDock();
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy) EventSystem.current.SetSelectedGameObject(previousSelection);
        }
        private void OnDisable() { if (panel) Close(); }
        private void OnDestroy() { if (settings) settings.Changed -= Availability; }
    }
}
