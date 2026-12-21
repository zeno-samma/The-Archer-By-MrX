using System;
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
    public sealed class EquipmentEnhancementPopup : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Equipment Enhancement";

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private EquipmentDetailBody details;
        [SerializeField] private Button backdrop, closeButton, confirmButton;
        [SerializeField] private Button previousStone, nextStone, removeStone, addStone, fillStones, clearStones;
        [SerializeField] private Image stoneIcon;
        [SerializeField] private TMP_Text walletName, walletCounts, stoneName, stoneCounts, selection, chance, status;
        private readonly int[] selectedStones = new int[EquipmentEnhancementRules.Stones.Count];
        [Header("Maya enhancement summary")]
        [SerializeField] private GameObject summary, expanded, locked, ready, warning;
        [SerializeField] private Button detailsButton, collapseButton;
        [SerializeField] private Image equipment, frame, chanceFill;
        [SerializeField] private TMP_Text equipmentName, quality, setTitle, levelText, badge, price, stoneTarget;
        [SerializeField] private TMP_Text goldShort, goldReady, stoneShort, stoneReady;
        [SerializeField] private TMP_Text title, caption, feeTitle, statsHeader, nowTitle, nextTitle, detailsLabel,
            collapseLabel, fillLabel, clearLabel, chanceTitle, confirmLabel, lockedLabel;
        [SerializeField] private TMP_Text[] statNames, statValues, statAfter, statChanged;
        private readonly Selectable[] navigation = new Selectable[11];

        private MainMenuScreenBehavior menu;
        private ArmoryManager armory;
        private ItemData item;
        private ItemSaveData owned;
        private Button opener;
        private CurrencySave wallet;
        private InputAction cancel;
        private int displayedLevel;
        private int stoneIndex;
        private ForgeResult lastResult;
        private int spentGold, spentStones;
        private bool applying;

        private void Awake()
        {
            backdrop.onClick.AddListener(Close);
            var canvas = GetComponent<Canvas>();
            closeButton.onClick.AddListener(Close);
            confirmButton.onClick.AddListener(Enhance);
            previousStone.onClick.AddListener(() => ChangeStone(-1));
            nextStone.onClick.AddListener(() => ChangeStone(1));
            removeStone.onClick.AddListener(() => ChangeQuantity(-1));
            addStone.onClick.AddListener(() => ChangeQuantity(1));
            fillStones.onClick.AddListener(FillSelection);
            clearStones.onClick.AddListener(ClearSelection);
            navigation[0] = closeButton;
            navigation[1] = scroll.verticalScrollbar;
            navigation[2] = previousStone;
            navigation[3] = nextStone;
            navigation[4] = removeStone;
            navigation[5] = addStone;
            navigation[6] = fillStones;
            navigation[7] = clearStones;
            navigation[8] = confirmButton;
            navigation[9] = detailsButton;
            navigation[10] = collapseButton;
            detailsButton.onClick.AddListener(() => Expand(true));
            collapseButton.onClick.AddListener(() => Expand(false));
            canvas.overrideSorting = true;
        }

        public void Open(ItemData data, ItemSaveData saved, Button source)
        {
            var screen = GameController.MainMenuScreenBehavior;
            var manager = GameController.ArmoryManager;
            if (gameObject.activeSelf || screen == null || !screen.IsDockEnabled || manager == null) return;
            if (data == null || saved == null || data.Id != saved.Id || !manager.GetItemSaveList().Contains(saved)) return;

            menu = screen;
            armory = manager;
            item = data;
            owned = saved;
            opener = source;
            stoneIndex = 0;
            lastResult = ForgeResult.Ready;
            Array.Clear(selectedStones, 0, selectedStones.Length);
            stoneIndex = FindStockedStone(-1, 1);
            transform.SetAsLastSibling();
            menu.DisableDock();
            summary.SetActive(true);
            expanded.SetActive(false);
            gameObject.SetActive(true);
            armory.OnItemEquipmentChanged += Refresh;
            armory.OnInventoryChanged += Refresh;
            if (armory.Crafting != null) armory.Crafting.Changed += Refresh;
            owned.OnItemLevelChanged += ItemLevelChanged;
            MenuLanguage.Changed += Refresh;
            PlayerProgression.Changed += Refresh;
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += Cancel;

            Refresh();
            if (!gameObject.activeSelf) return;
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            FocusPreferredControl();
        }

        public void Close() => gameObject.SetActive(false);

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= Cancel;
            cancel = null;
            PlayerProgression.Changed -= Refresh;
            MenuLanguage.Changed -= Refresh;
            if (owned != null) owned.OnItemLevelChanged -= ItemLevelChanged;
            if (armory != null)
            {
                armory.OnItemEquipmentChanged -= Refresh;
                armory.OnInventoryChanged -= Refresh;
                if (armory.Crafting != null) armory.Crafting.Changed -= Refresh;
            }
            WatchWallet(null);
            if (menu != null)
            {
                menu.EnableDock();
                if (opener != null && opener.IsActive() && opener.IsInteractable())
                    EventSystem.current?.SetSelectedGameObject(opener.gameObject);
            }
            menu = null;
            armory = null;
            item = null;
            owned = null;
            opener = null;
        }

        private void Cancel(InputAction.CallbackContext _)
        {
            if (expanded.activeSelf) Expand(false);
            else Close();
        }

        private void Expand(bool show)
        {
            summary.SetActive(!show);
            expanded.SetActive(show);
            if (show)
            {
                scroll.StopMovement();
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 1;
            }
            RefreshNavigation();
            EventSystem.current?.SetSelectedGameObject((show ? collapseButton : detailsButton).gameObject);
        }
        private void ItemLevelChanged(ItemSaveData _, int level)
        {
            if (!applying && level != displayedLevel) ClearSelection();
            else Refresh();
        }
        private void WalletChanged(CurrencySave _) => Refresh();

        private void WatchWallet(CurrencySave value)
        {
            if (wallet == value) return;
            if (wallet != null) wallet.OnAmountChanged -= WalletChanged;
            wallet = value;
            if (wallet != null) wallet.OnAmountChanged += WalletChanged;
        }

        private void Refresh()
        {
            if (applying || armory == null) return;
            if (!armory.GetItemSaveList().Contains(owned))
            {
                Close();
                return;
            }

            int stockedTypes = 0;
            for (int i = 0; i < selectedStones.Length; i++)
            {
                long available = armory.Forge.GetStoneCount(i);
                selectedStones[i] = (int)Math.Min(selectedStones[i], available);
                if (available > 0) stockedTypes++;
            }

            if (stockedTypes > 0 && armory.Forge.GetStoneCount(stoneIndex) == 0)
                stoneIndex = FindStockedStone(stoneIndex, 1);

            var quote = armory.Forge.GetQuoteForItem(owned, selectedStones);
            displayedLevel = quote.level;
            WatchWallet(quote.wallet);
            details.gameObject.SetActive(details.BindUpgrade(item, owned, armory, quote.current, quote.next));

            var displayWallet = quote.wallet ?? GameController.CurrenciesManager?.GetCurrency("gold", false);
            var stone = EquipmentEnhancementRules.Stones[stoneIndex];
            long ownedCount = armory.Forge.GetStoneCount(stoneIndex);
            if (stoneIcon != null)
                stoneIcon.overrideSprite = armory.Crafting?.Database?.Material(stone.Material)?.icon;
            BindSummary(quote, displayWallet?.Amount ?? 0, stone, ownedCount);

            bool hasNext = quote.next != null;
            previousStone.interactable = nextStone.interactable = hasNext && stockedTypes > 1;
            previousStone.gameObject.SetActive(previousStone.interactable);
            nextStone.gameObject.SetActive(nextStone.interactable);
            removeStone.interactable = hasNext && selectedStones[stoneIndex] > 0;
            addStone.interactable = hasNext && selectedStones[stoneIndex] < ownedCount && quote.requiredStones < int.MaxValue;
            fillStones.interactable = AdditionalStonesForGuarantee(quote) > 0;
            clearStones.interactable = hasNext && quote.requiredStones > 0;
            confirmButton.interactable = quote.result == ForgeResult.Ready;
            ready.SetActive(confirmButton.interactable);
            locked.SetActive(!confirmButton.interactable);
            RefreshNavigation();
            if (EventSystem.current?.currentSelectedGameObject is GameObject selected &&
                Array.Exists(navigation, control => control && control.gameObject == selected && !control.IsInteractable()))
                FocusPreferredControl();
        }


        private static string Local(string vi, string en) => MenuLanguage.Code == "vi" ? vi : MenuLanguage.Text(en);

        private void BindSummary(ForgeQuote quote, int balance, EnhancementStone stone, long count)
        {
            int fee = quote.price?.Amount ?? 0;
            bool hasPrice = quote.price != null && quote.next != null;
            title.text = Local("CƯỜNG HÓA", "ENHANCE");
            caption.text = Local("Cường hóa", "Enhancement");
            feeTitle.text = Local("Chi phí cho một lần", "Cost per attempt");
            statsHeader.text = Local("Chỉ số sau cường hóa", "Enhancement preview");
            nowTitle.text = Local("Hiện tại", "Current");
            nextTitle.text = Local("Cấp sau", "Next");
            selection.text = Local("Chỉ số", "Stats");
            detailsLabel.text = Local("Chỉ số cơ bản và bộ trang bị", "Base stats and set details");
            collapseLabel.text = Local("Quay lại", "Back");
            fillLabel.text = Local("Thêm đủ 100%", "Fill to 100%");
            clearLabel.text = Local("Bỏ chọn", "Clear");
            chanceTitle.text = Local("Tỷ lệ thành công", "Success chance");
            confirmLabel.text = lockedLabel.text = title.text;
            equipment.overrideSprite = item.Icon;
            frame.overrideSprite = quote.current == null ? null : armory.GetItemRarityData(quote.current.ItemRarity)?.NarrowBorderBackground;
            equipmentName.text = MenuLanguage.Text(item.ItemName);
            var set = item.EquipmentSet;
            var rarity = quote.current == null ? "" : MenuLanguage.Text(quote.current.ItemRarity.ToString());
            int tier = set ? set.Tier : owned.Level + 1;
            quality.text = rarity + Local($" · Cấp {tier}", $" · Lv. {tier}");
            setTitle.text = set ? MenuLanguage.Text(set.DisplayName) : MenuLanguage.Text(item.ItemType.ToString());
            badge.text = "+" + owned.Level;
            levelText.text = hasPrice ? $"+{owned.Level} → +{owned.Level + 1}" : badge.text;
            BindStats(quote.current, quote.next);

            walletName.text = Local("Phí vàng", "Gold fee");
            walletCounts.text = Local($"Đang có {balance:N0}", $"Owned {balance:N0}");
            price.text = hasPrice ? fee.ToString("N0") : "—";
            Balance(goldShort, goldReady, fee > balance,
                fee > balance ? Local($"Thiếu {fee - balance:N0} vàng", $"Missing {fee - balance:N0} gold")
                : hasPrice ? Local("Đủ vàng", "Enough gold") : "");
            stoneName.text = stone.IsBound ? Local($"Đá khóa cấp {stone.Grade}", $"Grade {stone.Grade} bound stone")
                : Local($"Đá cấp {stone.Grade}", $"Grade {stone.Grade} stone");
            int selected = selectedStones[stoneIndex];
            stoneCounts.text = $"{selected:N0} / {count:N0}";
            long needed = 0;
            stoneTarget.text = "";
            if (hasPrice && stone.ItemValue > 0)
            {
                decimal required = EquipmentEnhancementRules.Settings.Cost(item.ItemType, quote.level + 1).StoneValue;
                int threshold = quote.level + 1 >= quote.guaranteedFromLevel ? 100 : quote.minimumChance;
                long ToReach(int percent) => (long)decimal.Ceiling(Math.Max(0m, required * percent / 100m - quote.stoneValue) / stone.ItemValue);
                needed = ToReach(threshold);
                long total = selected + ToReach(100);
                stoneTarget.text = quote.requiredStones > selected
                    ? Local($"Tổng đã chọn {quote.requiredStones:N0} đá", SelectedStoneCount(quote.requiredStones))
                    : Local($"{total:N0} đá để đạt 100%", total == 1 ? "1 stone for 100%" : $"{total:N0} stones for 100%");
            }
            long shortage = Math.Max(0, needed - (count - selected));
            Balance(stoneShort, stoneReady, shortage > 0,
                !hasPrice ? "" : shortage > 0 ? Local($"Thiếu {shortage:N0} đá để thử", shortage == 1 ? "Need 1 more stone" : $"Need {shortage:N0} more stones")
                : needed > 0 ? Local($"Chọn thêm {needed:N0} đá để thử", $"Select {needed:N0} more")
                : quote.successChance == 100 ? Local("Đã chọn đủ đá", "Enough stones selected")
                : Local($"Đã chọn {selected:N0} đá", SelectedStoneCount(selected)));
            chance.text = hasPrice ? quote.successChance + "%" : "—";
            chanceFill.fillAmount = quote.successChance / 100f;
            bool result = lastResult is ForgeResult.Success or ForgeResult.RollFailed;
            warning.SetActive(!result && hasPrice && quote.successChance < 100);
            status.text = lastResult switch
            {
                ForgeResult.Success => Local($"Đã cường hóa lên +{owned.Level}", $"Enhanced to +{owned.Level}"),
                ForgeResult.RollFailed => Local($"Thất bại. Đã mất {spentStones:N0} đá và {spentGold:N0} vàng.",
                    $"Failed. Lost {spentStones:N0} {(spentStones == 1 ? "stone" : "stones")} and {spentGold:N0} gold."),
                _ when quote.result == ForgeResult.MaxLevel => Local("Đã đạt cấp tối đa", "Max Level"),
                _ when !hasPrice || quote.result == ForgeResult.ExcessStones => MenuLanguage.Text(quote.BlockReason ?? ""),
                _ when quote.successChance < 100 => Local($"Thất bại sẽ mất số đá đã chọn và {fee:N0} vàng.", $"If this fails, you lose the selected stones and {fee:N0} gold."),
                _ when balance < fee => Local("Không đủ vàng để cường hóa.", "Not enough gold to enhance."),
                _ => Local("Đã đủ vàng và đá cho một lần cường hóa.", "Ready to enhance.")
            };
        }

        private static string SelectedStoneCount(int count) =>
            count == 1 ? "1 stone selected" : $"{count:N0} stones selected";

        private static void Balance(TMP_Text missing, TMP_Text sufficient, bool shortfall, string message)
        {
            missing.gameObject.SetActive(shortfall);
            sufficient.gameObject.SetActive(!shortfall);
            (shortfall ? missing : sufficient).text = message;
        }

        private void BindStats(ItemLevel current, ItemLevel next)
        {
            // Show changed rolls first. Full roll ranges remain in the details panel.
            var remaining = next?.Stats == null ? new System.Collections.Generic.List<EquipmentStatData>()
                : next.Stats.FindAll(s => s != null && s.IsVisibleOnUI);
            var values = new System.Collections.Generic.List<(EquipmentStatData from, EquipmentStatData to)>();
            if (current?.Stats != null)
            {
                foreach (var entry in current.Stats)
                {
                    if (entry == null || !entry.IsVisibleOnUI) continue;
                    var other = remaining.Find(s => s.StatType == entry.StatType);
                    if (other != null) remaining.Remove(other);
                    values.Add((entry, other));
                }
            }
            foreach (var value in remaining) values.Add((null, value));
            int row = 0;
            for (int pass = 0; pass < 2; pass++)
            foreach (var (from, to) in values)
            {
                bool changed = next != null && (from?.Value != to?.Value || from?.RecoveryIntervalSeconds != to?.RecoveryIntervalSeconds);
                if (changed != (pass == 0) || row >= statNames.Length) continue;
                var entry = from ?? to;
                statNames[row].text = EquipmentDetailBody.StatName(entry.StatType, entry.RecoveryIntervalSeconds, to?.RecoveryIntervalSeconds ?? 0);
                statValues[row].text = Value(from);
                statAfter[row].gameObject.SetActive(!changed);
                statChanged[row].gameObject.SetActive(changed);
                (changed ? statChanged[row] : statAfter[row]).text = Value(to);
                row++;
            }
            if (values.Count > row) detailsLabel.text += $"  (+{values.Count - row})";
            for (; row < statNames.Length; row++)
            {
                statNames[row].text = statValues[row].text = "";
                statAfter[row].gameObject.SetActive(false);
                statChanged[row].gameObject.SetActive(false);
            }
            static string Value(EquipmentStatData stat) => stat == null ? "—" :
                EquipmentDetailBody.FormatEquipmentStat(stat.StatType, stat.Value, !EquipmentStatData.UsesPercentUnits(stat.StatType));
        }

        private int FindStockedStone(int current, int direction)
        {
            int count = selectedStones.Length;
            for (int step = 1; step <= count; step++)
            {
                int index = (current + direction * step + count) % count;
                if (armory.Forge.GetStoneCount(index) > 0) return index;
            }
            return 0;
        }

        private void ChangeStone(int direction)
        {
            if (armory == null) return;
            stoneIndex = FindStockedStone(stoneIndex, direction);
            Refresh();
        }

        private void ChangeQuantity(int amount)
        {
            if (armory == null || (amount < 0 ? !removeStone.interactable : !addStone.interactable)) return;
            selectedStones[stoneIndex] += amount;
            lastResult = ForgeResult.Ready;
            Refresh();
        }

        private int AdditionalStonesForGuarantee(ForgeQuote quote)
        {
            long missing = quote.requiredStoneValue - quote.stoneValue;
            if (quote.next == null || missing <= 0) return 0;

            int value = EquipmentEnhancementRules.Stones[stoneIndex].ItemValue;
            if (value <= 0) return 0;
            long needed = (missing + value - 1) / value;
            long available = armory.Forge.GetStoneCount(stoneIndex) - selectedStones[stoneIndex];
            return (int)Math.Clamp(needed, 0, Math.Min(Math.Max(0, available), int.MaxValue - quote.requiredStones));
        }

        private void FillSelection()
        {
            if (armory == null || !fillStones.interactable) return;
            int added = AdditionalStonesForGuarantee(armory.Forge.GetQuoteForItem(owned, selectedStones));
            if (added == 0) return;

            selectedStones[stoneIndex] += added;
            lastResult = ForgeResult.Ready;
            Refresh();
        }

        private void ClearSelection()
        {
            Array.Clear(selectedStones, 0, selectedStones.Length);
            lastResult = ForgeResult.Ready;
            Refresh();
        }

        private void Enhance()
        {
            if (applying || !confirmButton.interactable || armory == null || !armory.GetItemSaveList().Contains(owned)) return;

            applying = true;
            try
            {
                var quote = armory.Forge.GetQuoteForItem(owned, selectedStones);
                lastResult = armory.Forge.TryUpgradeItem(owned, displayedLevel, selectedStones);
                if (lastResult is ForgeResult.Success or ForgeResult.RollFailed)
                {
                    spentGold = quote.price.Amount;
                    spentStones = quote.requiredStones;
                    Array.Clear(selectedStones, 0, selectedStones.Length);
                    GameController.AudioManager?.PlayButtonClick();
                }
            }
            finally
            {
                applying = false;
                Refresh();
            }
        }

        private void FocusPreferredControl()
        {
            var control = confirmButton.interactable ? confirmButton : addStone.interactable ? addStone : closeButton;
            EventSystem.current?.SetSelectedGameObject(control.gameObject);
        }

        private void RefreshNavigation()
        {
            if (expanded.activeSelf) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            var bar = scroll.verticalScrollbar;
            bool canScroll = details.gameObject.activeSelf && scroll.content.rect.height > scroll.viewport.rect.height + .01f;
            bar.interactable = canScroll;
            bar.gameObject.SetActive(canScroll);
            Selectable previous = null;
            foreach (var control in navigation)
            {
                if (control == null || !control.IsActive() || !control.IsInteractable()) continue;
                control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = control == bar ? null : previous, selectOnLeft = previous };
                if (previous != null)
                {
                    var links = previous.navigation;
                    links.selectOnRight = control;
                    links.selectOnDown = previous == bar ? null : control;
                    previous.navigation = links;
                }
                previous = control;
            }
        }
    }
}
