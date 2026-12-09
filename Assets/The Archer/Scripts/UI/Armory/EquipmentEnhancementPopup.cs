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
        [SerializeField] private TMP_Text walletName, walletCounts, stoneName, stoneCounts, selection, chance, status;
        private readonly int[] selectedStones = new int[EquipmentEnhancementRules.Stones.Count];
        private readonly Selectable[] navigation = new Selectable[9];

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

        private void Cancel(InputAction.CallbackContext _) => Close();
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
            walletName.text = MenuLanguage.Text(displayWallet?.Data?.Name ?? "Gold");
            walletCounts.text = string.Format(MenuLanguage.Text("Owned {0} · Required {1}"),
                (displayWallet?.Amount ?? 0).ToString("N0"), (quote.price?.Amount ?? 0).ToString("N0"));

            var stone = EquipmentEnhancementRules.Stones[stoneIndex];
            long ownedCount = armory.Forge.GetStoneCount(stoneIndex);
            stoneName.text = string.Format(MenuLanguage.Text(stone.IsBound ? "Bound Huyen Tinh {0}" : "Huyen Tinh {0}"), stone.Grade);
            stoneCounts.text = string.Format(MenuLanguage.Text("Owned {0} · Selected {1}"),
                ownedCount.ToString("N0"), selectedStones[stoneIndex].ToString("N0"));
            selection.text = string.Format(MenuLanguage.Text("{0} enhancement stones selected"), quote.requiredStones.ToString("N0"));
            chance.text = string.Format(MenuLanguage.Text("Enhancement chance: {0}%"), quote.successChance);
            status.text = lastResult switch
            {
                ForgeResult.Success => string.Format(MenuLanguage.Text("Enhanced to {0}"), "+" + owned.Level),
                ForgeResult.RollFailed => string.Format(MenuLanguage.Text("Enhancement failed. {0} {1} and {2} stones were consumed."),
                    spentGold.ToString("N0"), MenuLanguage.Text(displayWallet?.Data?.Name ?? "Gold"), spentStones.ToString("N0")),
                _ => MenuLanguage.Text(quote.BlockReason ?? string.Empty)
            };

            bool hasNext = quote.next != null;
            previousStone.interactable = nextStone.interactable = hasNext && stockedTypes > 1;
            removeStone.interactable = hasNext && selectedStones[stoneIndex] > 0;
            addStone.interactable = hasNext && selectedStones[stoneIndex] < ownedCount && quote.requiredStones < int.MaxValue;
            fillStones.interactable = AdditionalStonesForGuarantee(quote) > 0;
            clearStones.interactable = hasNext && quote.requiredStones > 0;
            confirmButton.interactable = quote.result == ForgeResult.Ready;
            RefreshNavigation();
            if (EventSystem.current?.currentSelectedGameObject is GameObject selected &&
                Array.Exists(navigation, control => control.gameObject == selected && !control.IsInteractable()))
                FocusPreferredControl();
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
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            var bar = scroll.verticalScrollbar;
            bool canScroll = details.gameObject.activeSelf && scroll.content.rect.height > scroll.viewport.rect.height + .01f;
            bar.interactable = canScroll;
            bar.gameObject.SetActive(canScroll);
            Selectable previous = null;
            foreach (var control in navigation)
            {
                if (control == null || !control.IsActive() || !control.IsInteractable()) continue;
                control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous, selectOnLeft = previous };
                if (previous != null)
                {
                    var links = previous.navigation;
                    links.selectOnDown = links.selectOnRight = control;
                    previous.navigation = links;
                }
                previous = control;
            }
        }
    }
}
