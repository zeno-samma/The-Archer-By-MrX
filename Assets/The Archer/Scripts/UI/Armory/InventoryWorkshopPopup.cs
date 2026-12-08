using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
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
            internal Sprite Icon;
            internal string Title, Description;
            internal int Amount, Level;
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
                foreach (var owned in armory.GetItemSaveList())
                {
                    int amount = armory.GetItemSalvageYield(owned);
                    var item = amount > 0 ? armory.GetItemData(owned.Id) : null;
                    var level = item?.GetItemLevel(owned.Level);
                    if (level == null) continue;
                    entries.Add(new Entry
                    {
                        Equipment = owned,
                        Icon = item.Icon,
                        Title = item.ItemName,
                        Description = $"Lv. {owned.Level + 1} · {level.ItemRarity}",
                        Amount = amount,
                        Level = owned.Level
                    });
                }
            }

            titleText.text = fusing ? "Quick Fusion" : "Equipment Salvage";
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
                    : fusing ? $"{(long)entry.Amount * RuneFusion.CopiesPerFusion:N0} → {entry.Amount:N0}"
                    : $"+{entry.Amount:N0}";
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
                var reserve = entries.Where(entry => armory.GetItemData(entry.Equipment.Id)?.ItemType == ItemType.Weapon)
                    .OrderByDescending(entry => entry.Level).ThenByDescending(entry => entry.Amount).FirstOrDefault();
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
                long amount = entries.Where(entry => entry.Selected).Sum(entry => (long)entry.Amount);
                string block = !fusing && count > 0 ? armory.GetSalvageBlockReason(SelectedEquipment()) : null;
                confirmButton.interactable = count > 0 && block == null;
                summaryText.text = fusing
                    ? $"{amount:N0} runes from {count:N0} groups"
                    : $"{count:N0} selected · +{amount:N0} Enhancement Stone";
                statusText.text = block ?? (fusing
                    ? entries.Count > 0 ? $"Fuse {RuneFusion.CopiesPerFusion} identical runes into one higher-tier rune for the same slot."
                        : "No identical rune groups can be fused."
                    : entries.Count > 0 ? "Salvaged equipment is permanently consumed." : "No equipment can be salvaged.");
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
            summaryText.text = $"{entries.Sum(entry => (long)entry.Amount):N0} new runes";
            summaryIcon.sprite = entries.FirstOrDefault()?.Icon;
            Finish();
        }

        private void CommitSalvage()
        {
            var chosen = entries.Where(entry => entry.Selected).ToArray();
            var equipment = chosen.Select(entry => entry.Equipment).ToArray();
            if (chosen.Any(entry => entry.Equipment.Level != entry.Level ||
                    armory.GetItemSalvageYield(entry.Equipment) != entry.Amount) ||
                !armory.TrySalvageItems(equipment, out int amount))
            {
                RejectChangedSelection();
                return;
            }
            completed = true;
            entries.Clear();
            summaryIcon.sprite = null;
            entries.Add(new Entry { Icon = armory.GetSalvageMaterialIcon(), Title = "Enhancement Stone", Amount = amount });
            titleText.text = "Salvage Rewards";
            summaryText.text = $"{chosen.Length:N0} items salvaged";
            Finish();
        }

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
