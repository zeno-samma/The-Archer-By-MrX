using System.Collections.Generic;
using MrX.Abilities;
using MrX.Armory;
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
        [SerializeField] private GameObject runePanel, equipmentPanel, runeTabSelected, equipmentTabSelected;
        [SerializeField] private RectTransform equipmentRowsParent;
        [SerializeField] private EquippedItemRuneRow[] runeRows;
        [SerializeField] private EquippedItemLevelRow levelRowPrefab;
        [SerializeField] private ScrollRect equipmentScroll;
        [SerializeField] private AbilitiesDatabase abilitiesDatabase;

        private readonly List<EquippedItemLevelRow> levelRows = new List<EquippedItemLevelRow>();
        private readonly List<Selectable> navigation = new List<Selectable>();
        private ArmoryManager armory;
        private MainMenuScreenBehavior menu;
        private InputAction cancel;
        private Button opener;
        private EquipmentSlot slot;
        private ItemData item;
        private ItemSaveData itemSave;
        private CurrencySave upgradeWallet, hammerWallet;
        private RuneSocketPicker picker;
        private bool showingRunes;
        private int lastLevel = -1;
        private ItemData lastLevelItem;
        private float nextUpgradeTime;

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

        public void Open(EquipmentSlot position, Button source, int preferredSocketIndex = -1)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (IsShown || screen == null || !screen.IsDockEnabled || !EquipmentRuneSockets.IsValidSlot(position) ||
                GameController.ArmoryManager == null) return;

            menu = screen;
            armory = GameController.ArmoryManager;
            opener = source;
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
            if (armory != null)
            {
                armory.OnItemEquipmentChanged -= Refresh;
                armory.OnInventoryChanged -= Refresh;
            }
            if (hammerWallet != null) hammerWallet.OnAmountChanged -= OnWalletChanged;
            hammerWallet = null;
            WatchUpgradeWallet(null);
            if (picker != null && picker.gameObject.activeSelf) picker.Close();
            if (menu != null) menu.EnableDock();
            if (opener != null && opener.IsActive() && opener.IsInteractable()) Focus(opener);
            menu = null;
            armory = null;
            opener = null;
            item = null;
            itemSave = null;
        }

        private void WatchUpgradeWallet(CurrencySave wallet)
        {
            if (upgradeWallet == wallet) return;
            if (upgradeWallet != null) upgradeWallet.OnAmountChanged -= OnWalletChanged;
            upgradeWallet = wallet;
            if (upgradeWallet != null) upgradeWallet.OnAmountChanged += OnWalletChanged;
        }

        private void OnWalletChanged(CurrencySave _) => Refresh();

        private void SelectTab(bool runes)
        {
            showingRunes = runes || itemSave == null;
            Refresh();
            Focus(showingRunes ? runeTabButton : equipmentTabButton);
        }

        private void Refresh()
        {
            item = armory.GetEquippedItemData(slot);
            itemSave = armory.GetEquippedItemSave(slot);
            int level = itemSave?.Level ?? -1;
            bool hasEquipment = item != null && itemSave != null;
            if (!hasEquipment) showingRunes = true;

            titleText.text = hasEquipment ? item.ItemName : slot.ToString();
            var current = item?.GetItemLevel(level);
            levelText.text = current != null ? $"Lv. {level + 1}/{item.ItemLevelCount} · {current.ItemRarity}" :
                hasEquipment ? "Level data unavailable" : "Empty equipment slot";
            itemIcon.sprite = hasEquipment ? item.Icon : armory.GetItemTypeData(slot.ToItemType())?.ItemTypeIcon;
            itemIcon.enabled = itemIcon.sprite != null;
            equipmentTabButton.interactable = hasEquipment;
            runePanel.SetActive(showingRunes);
            equipmentPanel.SetActive(!showingRunes);
            runeTabSelected.SetActive(showingRunes);
            equipmentTabSelected.SetActive(!showingRunes);

            BindRunes();
            if (!showingRunes) BindEquipment(level);
            BindActions();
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
            if (runeCountText != null) runeCountText.text = $"Rune sockets {unlocked}/{EquipmentRuneSockets.MaxSockets}";
            for (int i = 0; i < runeRows.Length; i++)
            {
                string runeId = EquipmentRuneSockets.GetRuneId(slot, i);
                runeRows[i].Bind(i, i < unlocked, unlocked > 0 && i == unlocked,
                    runeId, RuneInventory.Find(runeId));
            }
        }

        private void BindEquipment(int level)
        {
            if (lastLevelItem == item && lastLevel == level) return;
            lastLevelItem = item;
            lastLevel = level;
            for (int i = 0; i < item.ItemLevelCount; i++)
            {
                if (i == levelRows.Count)
                    levelRows.Add(Instantiate(levelRowPrefab, equipmentRowsParent, false));
                var row = levelRows[i];
                row.gameObject.SetActive(true);
                row.Bind(i, level, item.GetItemLevel(i), abilitiesDatabase, RevealLevel);
            }
            for (int i = item.ItemLevelCount; i < levelRows.Count; i++) levelRows[i].gameObject.SetActive(false);

            if (equipmentScroll == null) return;
            equipmentScroll.StopMovement();
            equipmentScroll.verticalNormalizedPosition = 1;
            if (level >= 0 && level < item.ItemLevelCount)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(equipmentRowsParent);
                RevealLevel((RectTransform)levelRows[level].transform);
            }
        }

        private void RevealLevel(RectTransform row)
        {
            if (equipmentScroll == null || equipmentScroll.viewport == null) return;
            var viewport = equipmentScroll.viewport;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, row);
            float above = viewport.rect.yMax - bounds.max.y;
            float below = viewport.rect.yMin - bounds.min.y;
            float adjustment = above < 0 ? above : Mathf.Max(0, below);
            if (Mathf.Approximately(adjustment, 0)) return;
            equipmentScroll.StopMovement();
            equipmentRowsParent.anchoredPosition += Vector2.up * adjustment;
        }

        private void BindActions()
        {
            var quote = itemSave == null ? default : armory.Forge.GetQuote(item.Id);
            WatchUpgradeWallet(quote.wallet);
            upgradeButton.interactable = itemSave != null && quote.result == ForgeResult.Ready;
            string price = quote.price == null ? "Upgrade" :
                $"Upgrade · {quote.price.Amount:N0} {quote.wallet?.Data?.Name ?? quote.price.CurrencyId}";
            upgradeText.text = quote.result == ForgeResult.MaxLevel ? "Max level" : price;

            string block = itemSave == null ? null : armory.GetItemUnequipBlockReason(item.Id);
            unequipButton.interactable = itemSave != null && block == null;
            statusText.text = itemSave == null ? "Rune bonuses activate when this slot has equipment." :
                block ?? (quote.result == ForgeResult.InsufficientFunds ? "Not enough currency to upgrade." : string.Empty);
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
            if (itemSave == null || Time.unscaledTime < nextUpgradeTime) return;
            var result = armory.Forge.TryUpgrade(item.Id, itemSave.Level);
            Refresh();
            if (result != ForgeResult.Success) return;
            nextUpgradeTime = Time.unscaledTime + .35f;
            GameController.AudioManager?.PlayButtonClick();
            if (!upgradeButton.IsInteractable()) Focus(showingRunes ? runeTabButton : equipmentTabButton);
        }

        private void Unequip()
        {
            if (itemSave == null) return;
            if (!armory.TrySetItemEquipped(item.Id, false)) { Refresh(); return; }
            GameController.AudioManager?.PlayButtonClick();
            Close();
        }

        private void UpdateNavigation()
        {
            navigation.Clear();
            AddNavigation(closeButton);
            AddNavigation(runeTabButton);
            AddNavigation(equipmentTabButton);
            if (showingRunes)
                foreach (var row in runeRows) AddNavigation(row.ActionButton);
            else
                foreach (var row in levelRows) AddNavigation(row.FocusTarget);
            AddNavigation(upgradeButton);
            AddNavigation(unequipButton);

            for (int i = 0; i < navigation.Count; i++)
            {
                var previous = navigation[(i + navigation.Count - 1) % navigation.Count];
                var next = navigation[(i + 1) % navigation.Count];
                navigation[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = previous,
                    selectOnLeft = previous,
                    selectOnDown = next,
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
