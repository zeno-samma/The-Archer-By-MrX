using System.Collections.Generic;
using MrX.Development;
using MrX.Armory;
using MrX.Rewards;
using MrX.Progression;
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

        private enum GrantCategory { Equipment, HeroCards, Runes }

        private DeveloperGrantService service;
        private readonly List<HeroShardDefinition> shardEntries = new();
        private GrantCategory category;
        private int amountIndex = 1, itemIndex;
        private bool ownsDock;
        private GameObject previousSelection;
        private void Start()
        {
            service = new DeveloperGrantService(settings, new LuckyRewardDelivery(GameController.ArmoryManager,
                GameController.CurrenciesManager), GameController.SaveManager, Application.isEditor, Debug.isDebugBuild);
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
            if (settings) settings.Changed += Availability;
            Availability(); Refresh();
        }
        private void Availability()
        {
            bool available = settings && settings.IsAvailable;
            shortcut.SetActive(available);
            if (!available) Close();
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
            Refresh();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(goldButton.gameObject);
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
        private void OnDisable() => Close();
        private void OnDestroy() { if (settings) settings.Changed -= Availability; }
    }
}
