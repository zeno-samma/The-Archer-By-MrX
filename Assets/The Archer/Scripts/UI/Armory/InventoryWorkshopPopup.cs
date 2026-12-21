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
using static MrX.UI.MayaDecision;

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
        [Header("Salvage safety")]
        [SerializeField] private TMP_Text quickHint, riskName, riskTotals, riskCount, salvageCount, salvageYield;
        [SerializeField] private GameObject salvageBreakdown;
        [SerializeField] private Image riskIcon, riskFrame, riskStone, salvageStone;
        [SerializeField] private MayaDecision decision = new();

        private sealed class Entry
        {
            internal RuneFusionQuote Fusion;
            internal ItemSaveData Equipment;
            internal EquipmentSalvageRewards Salvage;
            internal Sprite Icon;
            internal Sprite Frame;
            internal string Title, Description;
            internal long Amount;
            internal int Level;
            internal ItemRarityType Rarity;
            internal bool Protected => Equipment != null && (Level != 0 || Rarity != ItemRarityType.Common);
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
            decision.Bind(CancelDecision, AcceptDecision);
        }

        internal void Open(bool runes, Button source, RuneData primary = null)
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
            RefreshEntries(primary);
            Focus(closeButton);
        }

        internal void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnCancel(InputAction.CallbackContext _)
        {
            if (decision.Visible) CancelDecision();
            else Close();
        }

        private void OnDisable()
        {
            decision.Hide();
            if (cancel != null) cancel.performed -= OnCancel;
            if (menu != null) menu.EnableDock();
            if (opener != null && opener.IsActive() && opener.IsInteractable()) Focus(opener);
            cancel = null;
            menu = null;
            armory = null;
            opener = null;
            entries.Clear();
        }

        private void RefreshEntries(RuneData primary = null)
        {
            entries.Clear();
            if (fusing)
            {
                var quotes = RuneInventory.InBag(armory.Bag.Save)
                    .OrderByDescending(rune => rune == primary)
                    .ThenByDescending(rune => primary != null && rune.BonusType == primary.BonusType && rune.Quality == primary.Quality)
                    .ThenBy(rune => rune.Quality).ThenBy(rune => rune.BonusType).ThenBy(rune => rune.TargetSlot)
                    .Select(RuneFusion.GetQuote).ToArray();
                var materials = quotes.Where(q => q.Result == RuneFusionResult.Ready)
                    .SelectMany(q => q.Ingredients.Keys).ToHashSet();
                foreach (var quote in quotes)
                {
                    // A usable input can have a disabled next tier for its own slot.
                    // Keep it visible in the cost preview without offering it as a primary.
                    var rune = quote.Rune;
                    if (!materials.Contains(rune)) continue;
                    entries.Add(new Entry
                    {
                        Fusion = quote,
                        Selected = rune == primary && quote.Result == RuneFusionResult.Ready,
                        Icon = rune.Icon,
                        Frame = ArmoryDashboard.GetRuneFrame(rune),
                        Title = $"{MenuLanguage.Text(rune.ShortName)} · {MenuLanguage.Text(rune.TargetSlot.ToString())}",
                        Description = $"{MenuLanguage.Text(rune.Quality.DisplayName())} ×{quote.AvailableCopies:N0}" +
                            (quote.Output == null ? "" : $" → {MenuLanguage.Text(quote.Output.Quality.DisplayName())}"),
                        Amount = quote.BatchCount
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
                    string description = $"{MenuLanguage.Text(rarity.Value.ToString())} +{owned.Level}";
                    if (reward.Gold > 0) description += $" · +{GoldAmount(reward.Gold)}";
                    entries.Add(new Entry
                    {
                        Equipment = owned,
                        Salvage = reward,
                        Icon = item.Icon,
                        Frame = armory.GetItemRarityData(rarity.Value)?.NarrowBorderBackground,
                        Title = MenuLanguage.Text(item.ItemName),
                        Description = description,
                        Amount = reward.MaterialAmount,
                        Rarity = rarity.Value,
                        Level = owned.Level
                    });
                }
            }

            titleText.text = fusing ? MenuLanguage.Text("Quick Fusion") : Text("PHÂN RÃ TRANG BỊ", "EQUIPMENT SALVAGE");
            summaryIcon.sprite = fusing ? entries.FirstOrDefault()?.Icon : armory.GetSalvageMaterialIcon();
            summaryIcon.enabled = summaryIcon.sprite != null;
            BindRows();
            ResetScroll();
        }

        private void BindRows()
        {
            var inputs = fusing && !completed
                ? entries.Where(e => e.Selected).SelectMany(e => e.Fusion.Ingredients).ToDictionary(p => p.Key, p => p.Value)
                : null;
            for (int index = 0; index < entries.Count; index++)
            {
                if (index == rows.Count) rows.Add(Instantiate(rowPrefab, rowsParent, false));
                var view = rows[index];
                var entry = entries[index];
                view.gameObject.SetActive(true);
                bool materialOnly = fusing && !completed && entry.Fusion.Result != RuneFusionResult.Ready;
                string amount = completed ? $"×{entry.Amount:N0}" : materialOnly ? "" : fusing
                    ? $"{entry.Amount * entry.Fusion.CopiesPerFusion:N0} → {entry.Amount:N0}"
                    : $"+{entry.Salvage.StoneAmount:N0}";
                string detail = entry.Description;
                if (inputs != null && inputs.TryGetValue(entry.Fusion.Rune, out var used))
                {
                    // Show every stack the selection will consume, including other slots.
                    amount = entry.Selected ? $"-{used:N0}\n+{entry.Amount:N0}" : $"-{used:N0}";
                    if (entry.Selected)
                        detail = $"{MenuLanguage.Text(entry.Fusion.Output.Quality.DisplayName())} · " +
                            MenuLanguage.Text(entry.Fusion.Output.BonusDescription);
                }
                view.Bind(entry.Icon, entry.Frame, entry.Title, detail, amount, entry.Selected,
                    completed || materialOnly ? null : () => Toggle(entry, view), RevealRow,
                    !fusing && !completed, entry.Protected);
            }
            for (int index = entries.Count; index < rows.Count; index++)
                rows[index].gameObject.SetActive(false);
            RefreshSelection();
        }

        private void Toggle(Entry entry, InventoryWorkshopRow row)
        {
            if (completed || committing || decision.Visible) return;
            entry.Selected = !entry.Selected;
            if (fusing)
            {
                // Rows with the same effect and tier draw on a single pool. Pick
                // one destination slot per pool before explicitly confirming.
                if (entry.Selected)
                    foreach (var other in entries)
                        if (other != entry && other.Fusion.Group == entry.Fusion.Group)
                            other.Selected = false;
                BindRows();
                return;
            }
            row.SetSelected(entry.Selected);
            RefreshSelection();
        }

        private void ToggleAll()
        {
            if (completed || committing || decision.Visible || entries.Count == 0) return;
            bool select = !AllAvailableSelected();
            foreach (var entry in entries) entry.Selected = select && !fusing && !entry.Protected;
            if (select && fusing)
            {
                var primaries = RuneFusion.QuickSelection(entries.Select(e => e.Fusion)).Select(q => q.Rune).ToHashSet();
                foreach (var entry in entries) entry.Selected = primaries.Contains(entry.Fusion.Rune);
            }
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
            if (fusing) return entries.GroupBy(e => e.Fusion.Group).All(group => group.Any(e => e.Selected));
            return entries.Any(entry => entry.Selected);
        }

        private ItemSaveData[] SelectedEquipment() => entries.Where(entry => entry.Selected)
            .Select(entry => entry.Equipment).ToArray();

        private void RefreshSelection()
        {
            quickButton.gameObject.SetActive(!completed && entries.Count > 0);
            quickButton.interactable = fusing || entries.Any(e => e.Selected || !e.Protected);
            if (!completed) quickLabel.text = AllAvailableSelected()
                ? Text("Bỏ chọn", "Clear selection") : Text("Chọn nhanh", "Quick select");
            confirmLabel.text = completed ? MenuLanguage.Text("Done") : MenuLanguage.Text("Confirm fusion");
            bool showBreakdown = !fusing && !completed && salvageBreakdown != null;
            if (salvageBreakdown) salvageBreakdown.SetActive(showBreakdown);
            summaryText.gameObject.SetActive(!showBreakdown);
            summaryIcon.gameObject.SetActive(!showBreakdown);
            if (quickHint)
            {
                quickHint.gameObject.SetActive(!completed && !fusing && entries.Count > 0);
                quickHint.text = Text("Chọn nhanh chỉ lấy đồ Thường +0", "Quick select only picks Common +0 gear");
            }
            if (!completed)
            {
                int count = entries.Count(entry => entry.Selected);
                if (!fusing) confirmLabel.text = Text($"Phân rã ({count})", $"Salvage ({count})");
                EquipmentSalvageRewards reward = null;
                string block = !fusing && count > 0 ? armory.GetSalvageBlockReason(SelectedEquipment(), out reward) : null;
                confirmButton.interactable = count > 0 && block == null;
                if (fusing)
                {
                    long output = entries.Where(entry => entry.Selected).Sum(entry => entry.Amount);
                    summaryText.text = MenuLanguage.Code == "en" && count == 1
                        ? output == 1 ? "1 rune from 1 group" : $"{output:N0} runes from 1 group"
                        : MenuLanguage.Text($"{output:N0} runes from {count:N0} groups");
                }
                else if (showBreakdown)
                {
                    salvageCount.text = Text($"Đã chọn {count:N0} món", $"Selected {count:N0}");
                    long stones = reward?.StoneAmount ?? 0;
                    salvageYield.text = Text($"+{stones:N0} đá", stones == 1 ? "+1 stone" : $"+{stones:N0} stones");
                    if (reward != null && reward.Gold > 0) salvageYield.text += $"\n+{GoldAmount(reward.Gold)}";
                    salvageStone.overrideSprite = summaryIcon.sprite;
                }
                statusText.text = fusing
                    ? MenuLanguage.Text(entries.Count > 0
                        ? "Choose the main slot. Uses runes of the same tier and effect from any slot."
                        : "Not enough runes of the same tier and effect.")
                    : block != null ? MenuLanguage.Text(block) : entries.Count > 0
                        ? Text("Trang bị đã phân rã sẽ mất vĩnh viễn.", "Salvaged gear is permanently lost.")
                        : MenuLanguage.Text("No equipment can be salvaged.");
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
            if (committing || decision.Visible || !confirmButton.interactable) return;
            if (!fusing && entries.Any(e => e.Selected && e.Protected))
            {
                PreviewSalvage();
                return;
            }
            Commit();
        }

        private void PreviewSalvage()
        {
            var chosen = entries.Where(e => e.Selected).ToArray();
            if (chosen.Any(SalvageQuoteChanged) ||
                armory.GetSalvageBlockReason(SelectedEquipment(), out var reward) != null || reward == null)
            {
                RejectChangedSelection();
                return;
            }

            var protectedItems = chosen.Where(e => e.Protected).OrderByDescending(e => e.Rarity)
                .ThenByDescending(e => e.Level).ToArray();
            var top = protectedItems[0];
            int count = chosen.Length;
            int risks = protectedItems.Length;
            string detail = risks == 1 && top.Rarity != ItemRarityType.Common
                ? Text($"Có 1 món {MenuLanguage.Text(top.Rarity.ToString())}", $"Includes 1 {top.Rarity} item")
                : Text($"Có {risks} món được bảo vệ", $"Protected items: {risks}");
            riskIcon.sprite = top.Icon;
            riskIcon.enabled = top.Icon != null;
            riskFrame.overrideSprite = top.Frame;
            riskName.text = $"{top.Title} +{top.Level}" + (risks > 1
                ? Text($" và {risks - 1} món khác", $" and {risks - 1} more") : "");
            riskCount.text = Text($"{count} món →", count == 1 ? "1 item →" : $"{count} items →");
            riskStone.overrideSprite = summaryIcon.sprite;
            riskTotals.text = Text($"{reward.StoneAmount:N0} đá cường hóa",
                reward.StoneAmount == 1 ? "1 enhancement stone" : $"{reward.StoneAmount:N0} enhancement stones");
            if (reward.Gold > 0) riskTotals.text += $"\n+{GoldAmount(reward.Gold)}";
            scroll.StopMovement();
            decision.Show(Text("XÁC NHẬN PHÂN RÃ", "CONFIRM SALVAGE"), detail,
                Text(count == 1 ? "Món này sẽ mất vĩnh viễn." : $"Cả {count} món sẽ mất vĩnh viễn.",
                    count == 1 ? "This item will be lost forever." : $"All {count} items will be lost forever."),
                Text("GIỮ LẠI", "KEEP"), Text("PHÂN RÃ", "SALVAGE"));
        }

        private void CancelDecision()
        {
            if (!decision.Visible) return;
            decision.Hide();
            Focus(confirmButton);
        }

        private void AcceptDecision()
        {
            if (!decision.Visible || committing || completed || fusing) return;
            decision.Hide();
            Commit();
        }

        private void Commit()
        {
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
                    Frame = ArmoryDashboard.GetRuneFrame(reward.Rune),
                    Title = $"{MenuLanguage.Text(reward.Rune.ShortName)} · {MenuLanguage.Text(reward.Rune.TargetSlot.ToString())}",
                    Description = $"{MenuLanguage.Text(reward.Rune.Quality.DisplayName())} · {MenuLanguage.Text(reward.Rune.BonusDescription)}",
                    Amount = reward.Amount
                });
            }
            titleText.text = MenuLanguage.Text("Fusion Rewards");
            long total = entries.Sum(entry => entry.Amount);
            summaryText.text = MenuLanguage.Code == "en" && total == 1 ? "1 new rune" : MenuLanguage.Text($"{total:N0} new runes");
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
            summaryText.text = MenuLanguage.Code == "en" && chosen.Length == 1 ? "1 item salvaged"
                : string.Format(MenuLanguage.Text("{0} items salvaged"), chosen.Length.ToString("N0"));
            Finish();
        }

        private bool SalvageQuoteChanged(Entry entry)
        {
            if (entry.Equipment.Level != entry.Level) return true;
            var reward = armory.GetItemSalvageRewards(entry.Equipment);
            return reward == null || !entry.Salvage.Matches(reward) ||
                ArmoryManager.GetSalvageRarity(armory.GetItemData(entry.Equipment.Id), entry.Level) != entry.Rarity;
        }

        private static string GoldAmount(long amount) => string.Format(MenuLanguage.Text("{0} Gold"), amount.ToString("N0"));

        private void RejectChangedSelection()
        {
            RefreshEntries();
            statusText.text = "The bag changed. Check the selection and confirm again.";
            Focus(quickButton.gameObject.activeSelf && quickButton.IsInteractable() ? quickButton : closeButton);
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
            if (quickButton.gameObject.activeSelf && quickButton.IsInteractable()) navigation.Add(quickButton);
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
