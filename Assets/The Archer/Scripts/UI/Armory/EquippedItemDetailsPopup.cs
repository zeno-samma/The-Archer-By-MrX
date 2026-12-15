using System;
using System.Collections.Generic;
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
    public sealed class EquippedItemDetailsPopup : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Equipped Item Details";

        [SerializeField] private Button closeButton, runeTabButton, equipmentTabButton, upgradeButton, unequipButton;
        [SerializeField] private TMP_Text titleText, levelText, statusText, upgradeText, runeCountText;
        [SerializeField] private Image itemIcon;
        [SerializeField] private Image rarityFrame;
        [SerializeField] private GameObject runePanel, equipmentPanel, runeTabSelected, equipmentTabSelected;
        [SerializeField] private EquippedItemRuneRow[] runeRows;
        [SerializeField] private EquipmentDetailBody equipmentDetails;
        [SerializeField] private ScrollRect equipmentScroll;

        private readonly List<Selectable> navigation = new List<Selectable>();
        private ArmoryManager armory;
        private MainMenuScreenBehavior menu;
        private InputAction cancel;
        private Button opener;
        private EquipmentSlot slot;
        private ItemData item;
        private ItemSaveData itemSave;
        private CurrencySave hammerWallet;
        private RuneSocketPicker picker;
        private Action openEnhancement;
        private bool showingRunes;
        private int lastLevel = -1;
        private ItemData lastLevelItem;

        public bool IsShown => gameObject.activeSelf;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            runeTabButton.onClick.AddListener(() => SelectTab(true));
            equipmentTabButton.onClick.AddListener(() => SelectTab(false));
            upgradeButton.onClick.AddListener(Upgrade);
            unequipButton.onClick.AddListener(Unequip);
            for (int i = 0; i < runeRows.Length; i++)
            {
                int socket = i;
                runeRows[i].ActionButton.onClick.AddListener(() => OpenRunePicker(socket));
            }
        }

        public void Open(EquipmentSlot position, Button source, int preferredSocketIndex, Action onEnhance)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (IsShown || screen == null || !screen.IsDockEnabled || !EquipmentRuneSockets.IsValidSlot(position) ||
                GameController.ArmoryManager == null) return;

            menu = screen;
            armory = GameController.ArmoryManager;
            opener = source;
            openEnhancement = onEnhance;
            slot = position;
            showingRunes = true;
            lastLevelItem = null;
            transform.SetAsLastSibling();
            menu.DisableDock();
            gameObject.SetActive(true);

            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += OnCancel;
            EquipmentRuneSockets.Changed += RefreshRunes;
            armory.OnItemEquipmentChanged += Refresh;
            armory.OnInventoryChanged += Refresh;
            MenuLanguage.Changed += Refresh;
            PlayerProgression.Changed += Refresh;
            hammerWallet = GameController.CurrenciesManager?.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false);
            if (hammerWallet != null) hammerWallet.OnAmountChanged += OnWalletChanged;

            Refresh();
            var preferred = preferredSocketIndex >= 0 && preferredSocketIndex < runeRows.Length
                ? runeRows[preferredSocketIndex].ActionButton : null;
            Focus(preferred != null && preferred.IsInteractable() ? preferred : runeTabButton);
        }

        public void Close()
        {
            if (IsShown) gameObject.SetActive(false);
        }

        private void OnCancel(InputAction.CallbackContext _)
        {
            if (picker != null && picker.gameObject.activeSelf) picker.Close();
            else Close();
        }

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= OnCancel;
            cancel = null;
            EquipmentRuneSockets.Changed -= RefreshRunes;
            MenuLanguage.Changed -= Refresh;
            PlayerProgression.Changed -= Refresh;
            WatchItem(null);
            if (armory != null)
            {
                armory.OnItemEquipmentChanged -= Refresh;
                armory.OnInventoryChanged -= Refresh;
            }
            if (hammerWallet != null) hammerWallet.OnAmountChanged -= OnWalletChanged;
            hammerWallet = null;
            if (picker != null && picker.gameObject.activeSelf) picker.Close();
            if (menu != null) menu.EnableDock();
            if (opener != null && opener.IsActive() && opener.IsInteractable()) Focus(opener);
            menu = null;
            armory = null;
            opener = null;
            openEnhancement = null;
            item = null;
        }

        private void OnWalletChanged(CurrencySave _) => Refresh();
        private void OnItemLevelChanged(ItemSaveData _, int __) => Refresh();

        private void WatchItem(ItemSaveData saved)
        {
            if (itemSave == saved) return;
            if (itemSave != null) itemSave.OnItemLevelChanged -= OnItemLevelChanged;
            itemSave = saved;
            if (itemSave != null) itemSave.OnItemLevelChanged += OnItemLevelChanged;
        }

        private void SelectTab(bool runes)
        {
            bool wasShowingRunes = showingRunes;
            showingRunes = runes || itemSave == null;
            if (wasShowingRunes && !showingRunes) lastLevelItem = null;
            Refresh();
            Focus(showingRunes ? runeTabButton : equipmentTabButton);
        }

        private void Refresh()
        {
            item = armory.GetEquippedItemData(slot);
            WatchItem(armory.GetEquippedItemSave(slot));
            int level = itemSave?.Level ?? -1;
            bool hasEquipment = item != null && itemSave != null;
            var quote = hasEquipment ? armory.Forge.GetQuote(item.Id) : default;
            if (!hasEquipment) showingRunes = true;

            titleText.text = hasEquipment ? EquipmentQualityText.ColorName(item, MenuLanguage.Text(item.ItemName)) : MenuLanguage.Text(slot.ToString());
            var current = quote.current;
            int cap = Mathf.Max(level, EquipmentEnhancementRules.MaximumLevel(item));
            string progress = item?.EquipmentSet != null ? $"+{level}/{cap}" : $"Lv. {level + 1}/{cap + 1}";
            levelText.text = current != null ? EquipmentQualityText.WithStars(item, $"{progress} · {MenuLanguage.Text(current.ItemRarity.ToString())}")
                : hasEquipment ? "Level data unavailable" : "Empty equipment slot";
            itemIcon.sprite = hasEquipment ? item.Icon : armory.GetItemTypeData(slot.ToItemType())?.ItemTypeIcon;
            itemIcon.enabled = itemIcon.sprite != null;
            if (rarityFrame != null)
            {
                var rarity = current != null ? armory.GetItemRarityData(current.ItemRarity) : null;
                rarityFrame.overrideSprite = rarity?.WideBorderBackground ?? rarity?.NarrowBorderBackground;
            }
            equipmentTabButton.interactable = hasEquipment;
            runePanel.SetActive(showingRunes);
            equipmentPanel.SetActive(!showingRunes);
            runeTabSelected.SetActive(showingRunes);
            equipmentTabSelected.SetActive(!showingRunes);

            BindRunes();
            if (!showingRunes) BindEquipment(level);
            BindActions(quote);
            UpdateNavigation();
        }

        private void RefreshRunes(EquipmentSlot changedSlot)
        {
            if (changedSlot != slot) return;
            BindRunes();
            UpdateNavigation();
        }

        private void BindRunes()
        {
            int unlocked = EquipmentRuneSockets.GetUnlockedCount(slot);
            int max = RuneBalanceSettings.MaxSocketsPerSlot;
            string access = EquipmentRuneSockets.GetAccessMessage(slot);
            if (runeCountText != null)
                runeCountText.text = access ?? string.Format(MenuLanguage.Text("Rune sockets {0}/{1}"), unlocked, max);
            for (int i = 0; i < runeRows.Length; i++)
            {
                string runeId = i < unlocked ? EquipmentRuneSockets.GetRuneId(slot, i) : null;
                runeRows[i].Bind(i, i < unlocked, unlocked > 0 && i == unlocked && i < max,
                    runeId, RuneInventory.Find(runeId), access ?? (i >= max ? MenuLanguage.Text("Rune unavailable") : null));
            }
        }

        private void BindEquipment(int level)
        {
            bool resetScroll = lastLevelItem != item || lastLevel != level;
            lastLevelItem = item;
            lastLevel = level;
            bool hasDetails = equipmentDetails.Bind(item, itemSave, armory, showSetUpgrade: true);
            equipmentDetails.gameObject.SetActive(hasDetails);
            LayoutRebuilder.ForceRebuildLayoutImmediate(equipmentScroll.content);
            var scrollbar = equipmentScroll.verticalScrollbar;
            bool canScroll = hasDetails && equipmentScroll.content.rect.height > equipmentScroll.viewport.rect.height + .01f;
            if (!canScroll && EventSystem.current?.currentSelectedGameObject == scrollbar.gameObject)
                Focus(equipmentTabButton);
            scrollbar.interactable = canScroll;
            scrollbar.gameObject.SetActive(canScroll);
            if (!resetScroll) return;
            equipmentScroll.StopMovement();
            equipmentScroll.verticalNormalizedPosition = 1f;
        }

        private void BindActions(ForgeQuote quote)
        {
            upgradeButton.interactable = quote.next != null && openEnhancement != null;
            upgradeText.text = MenuLanguage.Text(quote.result == ForgeResult.MaxLevel ? "Max level" : "Enhance");

            string block = itemSave == null ? null : armory.GetItemUnequipBlockReason(itemSave);
            unequipButton.interactable = itemSave != null && block == null;
            statusText.text = itemSave == null ? "Rune bonuses activate when this slot has equipment." :
                block ?? string.Empty;
        }

        private void OpenRunePicker(int index)
        {
            if (!showingRunes || !runeRows[index].ActionButton.interactable) return;
            if (picker == null)
            {
                var pickerRoot = Resources.Load<GameObject>("Rune Socket Picker");
                if (pickerRoot == null || !pickerRoot.TryGetComponent(out RuneSocketPicker prefab)) return;
                picker = Instantiate(prefab, transform, false);
            }
            picker.OpenSlot(slot, index, runeRows[index].ActionButton);
        }

        private void Upgrade()
        {
            if (!upgradeButton.interactable || openEnhancement == null) return;
            var show = openEnhancement;
            Close();
            show();
        }

        private void Unequip()
        {
            if (itemSave == null) return;
            if (!armory.TrySetItemEquipped(itemSave, false)) { Refresh(); return; }
            GameController.AudioManager?.PlayButtonClick();
            Close();
        }

        private void UpdateNavigation()
        {
            var scrollbar = equipmentScroll.verticalScrollbar;
            navigation.Clear();
            AddNavigation(closeButton);
            AddNavigation(runeTabButton);
            AddNavigation(equipmentTabButton);
            if (showingRunes)
                foreach (var row in runeRows) AddNavigation(row.ActionButton);
            else
                AddNavigation(scrollbar);
            AddNavigation(upgradeButton);
            AddNavigation(unequipButton);

            for (int i = 0; i < navigation.Count; i++)
            {
                var previous = navigation[(i + navigation.Count - 1) % navigation.Count];
                var next = navigation[(i + 1) % navigation.Count];
                var selectable = navigation[i];
                // A vertical Scrollbar uses up/down to scroll when those links are empty.
                selectable.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = selectable == scrollbar ? null : previous,
                    selectOnLeft = previous,
                    selectOnDown = selectable == scrollbar ? null : next,
                    selectOnRight = next
                };
            }
        }

        private void AddNavigation(Selectable button)
        {
            if (button != null && button.IsActive() && button.IsInteractable()) navigation.Add(button);
        }

        private static void Focus(Selectable selectable) => EventSystem.current?.SetSelectedGameObject(selectable.gameObject);
    }
}
