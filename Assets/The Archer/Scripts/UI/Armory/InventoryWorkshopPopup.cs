using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using MrX.Localization;
using MrX.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class InventoryWorkshopPopup : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Inventory Workshop";

        [SerializeField] private TMP_Text titleText, summaryText, statusText, quickLabel, confirmLabel;
        [SerializeField] private Image summaryIcon;
        [SerializeField] private Button closeButton, quickButton, confirmButton;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Transform rowsParent;
        [SerializeField] private InventoryWorkshopRow rowPrefab;

        private sealed class Entry
        {
            internal RuneFusionQuote Fusion;
            internal ItemSaveData Equipment;
            internal EquipmentSalvageRewards Salvage;
            internal Sprite Icon;
            internal string Title, Description;
            internal long Amount;
            internal int Level;
            internal bool Selected;
        }

        private readonly List<Entry> entries = new();
        private readonly List<InventoryWorkshopRow> rows = new();
        private readonly List<Selectable> navigation = new();
        private MainMenuScreenBehavior menu;
        private ArmoryManager armory;
        private InputAction cancel;
        private Button opener;
        private bool fusing, completed, committing;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            quickButton.onClick.AddListener(ToggleAll);
            confirmButton.onClick.AddListener(Confirm);
        }

        internal void Open(bool runes, Button source)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (gameObject.activeSelf || screen == null || !screen.IsDockEnabled ||
                GameController.ArmoryManager == null) return;

            menu = screen;
            armory = GameController.ArmoryManager;
            opener = source;
            fusing = runes;
            completed = false;
            committing = false;
            transform.SetAsLastSibling();
            menu.DisableDock();
            gameObject.SetActive(true);
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += OnCancel;
            RefreshEntries();
            Focus(fusing && confirmButton.interactable ? confirmButton : closeButton);
        }

        internal void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnCancel(InputAction.CallbackContext _) => Close();

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= OnCancel;
            if (menu != null) menu.EnableDock();
            if (opener != null && opener.IsActive() && opener.IsInteractable()) Focus(opener);
            cancel = null;
            menu = null;
            armory = null;
            opener = null;
            entries.Clear();
        }

        private void RefreshEntries(bool preselectRunes = true)
        {
            entries.Clear();
            if (fusing)
            {
                foreach (var rune in RuneInventory.InBag(armory.Bag.Save))
                {
                    var quote = RuneFusion.GetQuote(rune);
                    if (quote.Result != RuneFusionResult.Ready) continue;
                    entries.Add(new Entry
                    {
                        Fusion = quote,
                        Icon = rune.Icon,
                        Title = rune.ShortName,
                        Description = $"{rune.Quality.DisplayName()} → {quote.NextQuality.DisplayName()}",
                        Amount = quote.BatchCount,
                        Selected = preselectRunes
                    });
                }
            }
            else
            {
                foreach (var owned in armory.GetItemSaveList().Where(owned => owned != null)
                    .OrderByDescending(owned => owned.Level > 0))
                {
                    var reward = armory.GetItemSalvageRewards(owned);
                    if (reward == null) continue;
                    var item = armory.GetItemData(owned.Id);
                    var rarity = ArmoryManager.GetSalvageRarity(item, owned.Level);
                    if (!rarity.HasValue) continue;
                    string description = $"+{owned.Level} · {MenuLanguage.Text(rarity.Value.ToString())}";
                    if (reward.Gold > 0) description += $" · +{GoldAmount(reward.Gold)}";
                    entries.Add(new Entry
                    {
                        Equipment = owned,
                        Salvage = reward,
                        Icon = item.Icon,
                        Title = item.ItemName,
                        Description = description,
                        Amount = reward.MaterialAmount,
                        Level = owned.Level
                    });
                }
            }

            titleText.text = fusing ? "Quick Fusion" : MenuLanguage.Text("Equipment Salvage");
            summaryIcon.sprite = fusing ? entries.FirstOrDefault()?.Icon : armory.GetSalvageMaterialIcon();
            summaryIcon.enabled = summaryIcon.sprite != null;
            BindRows();
            ResetScroll();
        }

        private void BindRows()
        {
            for (int index = 0; index < entries.Count; index++)
            {
                if (index == rows.Count) rows.Add(Instantiate(rowPrefab, rowsParent, false));
                var view = rows[index];
                var entry = entries[index];
                view.gameObject.SetActive(true);
                string amount = completed ? $"×{entry.Amount:N0}"
                    : fusing ? $"{entry.Amount * RuneFusion.CopiesPerFusion:N0} → {entry.Amount:N0}"
                    : $"+{entry.Salvage.StoneAmount:N0}";
                view.Bind(entry.Icon, entry.Title, entry.Description, amount, entry.Selected,
                    completed ? null : () => Toggle(entry, view), RevealRow);
            }
            for (int index = entries.Count; index < rows.Count; index++)
                rows[index].gameObject.SetActive(false);
            RefreshSelection();
        }

        private void Toggle(Entry entry, InventoryWorkshopRow row)
        {
            if (completed || committing) return;
            entry.Selected = !entry.Selected;
            row.SetSelected(entry.Selected);
            RefreshSelection();
        }

        private void ToggleAll()
        {
            if (completed || committing || entries.Count == 0) return;
            bool select = !AllAvailableSelected();
            foreach (var entry in entries) entry.Selected = select;
            // Quick selection leaves the highest-level carried weapon when one must stay.
            if (select && !fusing && armory.GetSalvageBlockReason(SelectedEquipment()) == "Last weapon protected")
            {
                int playerLevel = PlayerProgression.Current.Level;
                var reserve = entries.Where(entry => entry.Selected && armory.GetItemData(entry.Equipment.Id)?.ItemType == ItemType.Weapon)
                    .OrderByDescending(entry => armory.GetItemData(entry.Equipment.Id).MeetsPlayerLevelRequirement(playerLevel))
                    .ThenByDescending(entry => entry.Level).ThenByDescending(entry => entry.Amount).FirstOrDefault();
                if (reserve != null) reserve.Selected = false;
            }
            BindRows();
        }

        private bool AllAvailableSelected()
        {
            if (entries.Count == 0) return false;
            if (entries.All(entry => entry.Selected)) return true;
            if (fusing || entries.Count(entry => !entry.Selected) != 1) return false;
            var excluded = entries.First(entry => !entry.Selected);
            return armory.GetItemData(excluded.Equipment.Id)?.ItemType == ItemType.Weapon &&
                armory.GetSalvageBlockReason(entries.Select(entry => entry.Equipment).ToArray()) == "Last weapon protected";
        }

        private ItemSaveData[] SelectedEquipment() => entries.Where(entry => entry.Selected)
            .Select(entry => entry.Equipment).ToArray();

        private void RefreshSelection()
        {
            quickButton.gameObject.SetActive(!completed && entries.Count > 0);
            if (!completed) quickLabel.text = AllAvailableSelected() ? "Clear selection" : "Quick select";
            confirmLabel.text = completed ? "Done" : fusing ? "Confirm fusion" : "Salvage";
            if (!completed)
            {
                int count = entries.Count(entry => entry.Selected);
                EquipmentSalvageRewards reward = null;
                string block = !fusing && count > 0 ? armory.GetSalvageBlockReason(SelectedEquipment(), out reward) : null;
                confirmButton.interactable = count > 0 && block == null;
                summaryText.text = fusing
                    ? $"{entries.Where(entry => entry.Selected).Sum(entry => entry.Amount):N0} runes from {count:N0} groups"
                    : SalvageSummary(count, reward);
                statusText.text = fusing
                    ? entries.Count > 0 ? $"Fuse {RuneFusion.CopiesPerFusion} identical runes into one higher-tier rune for the same slot."
                        : "No identical rune groups can be fused."
                    : MenuLanguage.Text(block ?? (entries.Count > 0
                        ? "Salvaged equipment is permanently consumed." : "No equipment can be salvaged."));
            }
            else
            {
                confirmButton.interactable = true;
            }
            UpdateNavigation();
        }

        private void Confirm()
        {
            if (completed) { Close(); return; }
            if (committing || !confirmButton.interactable) return;
            committing = true;
            try
            {
                if (fusing) CommitFusion();
                else CommitSalvage();
            }
            finally { committing = false; }
        }

        private void CommitFusion()
        {
            var quotes = entries.Where(entry => entry.Selected).Select(entry => entry.Fusion).ToArray();
            if (RuneFusion.TryFuse(quotes, out var rewards) != RuneFusionResult.Success)
            {
                RejectChangedSelection();
                return;
            }
            completed = true;
            entries.Clear();
            foreach (var reward in rewards)
            {
                entries.Add(new Entry
                {
                    Icon = reward.Rune.Icon,
                    Title = reward.Rune.ShortName,
                    Description = $"{reward.Rune.Quality.DisplayName()}\n{reward.Rune.BonusDescription}",
                    Amount = reward.Amount
                });
            }
            titleText.text = "Fusion Rewards";
            summaryText.text = $"{entries.Sum(entry => entry.Amount):N0} new runes";
            summaryIcon.sprite = entries.FirstOrDefault()?.Icon;
            Finish();
        }

        private void CommitSalvage()
        {
            var chosen = entries.Where(entry => entry.Selected).ToArray();
            var equipment = chosen.Select(entry => entry.Equipment).ToArray();
            if (chosen.Any(SalvageQuoteChanged) || !armory.TrySalvageItemsWithRewards(equipment, out var rewards))
            {
                RejectChangedSelection();
                return;
            }
            completed = true;
            entries.Clear();
            summaryIcon.sprite = null;
            if (rewards.Gold > 0)
            {
                var gold = GameController.CurrenciesManager?.GetCurrency(EquipmentEnhancementSettings.CurrencyId, false)?.Data;
                entries.Add(new Entry { Icon = gold?.Icon, Title = MenuLanguage.Text(gold?.Name ?? "Gold"), Amount = rewards.Gold });
            }
            if (rewards.StoneAmount > 0)
            {
                entries.Add(new Entry
                {
                    Icon = armory.GetSalvageMaterialIcon(),
                    Title = MenuLanguage.Text("Enhancement Stone"),
                    Amount = rewards.StoneAmount
                });
            }
            titleText.text = MenuLanguage.Text("Salvage Rewards");
            summaryText.text = string.Format(MenuLanguage.Text("{0} items salvaged"), chosen.Length.ToString("N0"));
            Finish();
        }

        private bool SalvageQuoteChanged(Entry entry)
        {
            if (entry.Equipment.Level != entry.Level) return true;
            var reward = armory.GetItemSalvageRewards(entry.Equipment);
            return reward == null || !entry.Salvage.Matches(reward);
        }

        private static string SalvageSummary(int count, EquipmentSalvageRewards reward)
        {
            if (reward == null) return $"{MenuLanguage.Text("Selected")} {count:N0}";
            string summary = $"{MenuLanguage.Text("Selected")} {count:N0} · +{reward.StoneAmount:N0} {MenuLanguage.Text("Enhancement Stone")}";
            return reward.Gold > 0 ? $"{summary}\n+{GoldAmount(reward.Gold)}" : summary;
        }

        private static string GoldAmount(long amount) => string.Format(MenuLanguage.Text("{0} Gold"), amount.ToString("N0"));

        private void RejectChangedSelection()
        {
            RefreshEntries(false);
            statusText.text = "The bag changed. Check the selection and confirm again.";
            Focus(quickButton.gameObject.activeSelf ? quickButton : closeButton);
        }

        private void Finish()
        {
            statusText.text = string.Empty;
            summaryIcon.enabled = summaryIcon.sprite != null;
            BindRows();
            ResetScroll();
            Focus(confirmButton);
            GameController.AudioManager?.PlayButtonClick();
        }

        private void ResetScroll()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)rowsParent);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
        }

        private void RevealRow(RectTransform row)
        {
            var viewport = scroll.viewport;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, row);
            float above = viewport.rect.yMax - bounds.max.y;
            float below = viewport.rect.yMin - bounds.min.y;
            float adjustment = above < 0 ? above : Mathf.Max(0, below);
            if (Mathf.Approximately(adjustment, 0)) return;
            scroll.StopMovement();
            scroll.content.anchoredPosition += Vector2.up * adjustment;
        }

        private void UpdateNavigation()
        {
            navigation.Clear();
            navigation.Add(closeButton);
            foreach (var row in rows)
                if (row.gameObject.activeSelf && row.Selectable.IsInteractable()) navigation.Add(row.Selectable);
            if (quickButton.gameObject.activeSelf) navigation.Add(quickButton);
            if (confirmButton.interactable) navigation.Add(confirmButton);
            for (int index = 0; index < navigation.Count; index++)
            {
                var previous = navigation[(index + navigation.Count - 1) % navigation.Count];
                var next = navigation[(index + 1) % navigation.Count];
                navigation[index].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = previous, selectOnLeft = previous,
                    selectOnDown = next, selectOnRight = next
                };
            }
        }

        private void Focus(Selectable target)
        {
            EventSystem.current?.SetSelectedGameObject(target.gameObject);
        }
    }
}
