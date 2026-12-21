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
    public sealed partial class EquipmentComparisonPopup : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Equipment Comparison Popup";

        [SerializeField] private EquipmentDetailBody equippedBody, selectedBody;
        [SerializeField] private RectTransform panel;
        [SerializeField] private ScrollRect comparisonScroll;
        [SerializeField] private Button closeButton, equipButton;
        [SerializeField] private TMP_Text equipmentType, equipLabel;
        [SerializeField] private TMP_Text lockedReason;

        private ItemData candidate;
        private ItemSaveData owned;
        private Button opener;
        private MainMenuScreenBehavior menu;
        private ArmoryManager armory;
        private InputAction cancel;
        private Action onSlotEmptied;
        private ItemSaveData equippedSave;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            equipButton.onClick.AddListener(Equip);
            if (summary)
            {
                summaryClose.onClick.AddListener(Close);
                replaceButton.onClick.AddListener(Equip);
                detailsButton.onClick.AddListener(() => SwitchDetails(true));
                backButton.onClick.AddListener(() => SwitchDetails(false));
            }
        }

        private void RefreshDetailControls()
        {
            var bar = comparisonScroll.verticalScrollbar;
            if (bar)
            {
                bool overflow = comparisonScroll.content.rect.height > comparisonScroll.viewport.rect.height + 1f;
                bar.gameObject.SetActive(overflow);
                // AutoHide also handles a resized viewport, so keep the thumb interactive.
            }
            Selectable last = closeButton;
            void Add(Selectable next)
            {
                if (!next || !next.IsActive() || !next.IsInteractable()) return;
                var links = last.navigation;
                links.mode = Navigation.Mode.Explicit;
                links.selectOnRight = next;
                links.selectOnDown = last == bar ? null : next;
                last.navigation = links;
                links = next.navigation;
                links.mode = Navigation.Mode.Explicit;
                links.selectOnLeft = last;
                links.selectOnUp = next == bar ? null : last;
                next.navigation = links;
                last = next;
            }
            Add(bar);
            Add(backButton);
            Add(equipButton);
            Add(closeButton);
        }

        public bool Open(ItemData candidate, ItemSaveData owned, Button opener, Action onSlotEmptied = null)
        {
            var currentMenu = GameController.MainMenuScreenBehavior;
            var currentArmory = GameController.ArmoryManager;
            if (gameObject.activeSelf || candidate == null || owned == null || owned.Id != candidate.Id ||
                owned.IsEquipped || candidate.GetItemLevel(owned.Level) == null || currentMenu == null ||
                !currentMenu.IsDockEnabled || currentArmory == null ||
                !currentArmory.GetItemSaveList().Contains(owned) ||
                currentArmory.GetEquippedItemSave(candidate.RuneTargetSlot) == null)
                return false;

            this.candidate = candidate;
            this.owned = owned;
            this.opener = opener;
            this.onSlotEmptied = onSlotEmptied;
            armory = currentArmory;
            menu = currentMenu;
            transform.SetAsLastSibling();
            menu.DisableDock();
            if (summary)
            {
                panel.gameObject.SetActive(false);
                summary.SetActive(true);
            }
            gameObject.SetActive(true);
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += Cancel;
            armory.OnItemEquipmentChanged += Refresh;
            armory.OnSelectedHeroChanged += Refresh;
            armory.OnInventoryChanged += CheckOwnership;
            owned.OnItemLevelChanged += OnLevelChanged;
            PlayerProgression.Changed += Refresh;
            MenuLanguage.Changed += Refresh;
            Refresh();
            if (!isActiveAndEnabled) return true;
            if (summary)
            {
                SwitchDetails(false);
                return true;
            }
            Canvas.ForceUpdateCanvases();
            comparisonScroll.verticalNormalizedPosition = 1f;
            EventSystem.current?.SetSelectedGameObject((equipButton.interactable ? equipButton : closeButton).gameObject);
            return true;
        }

        public void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            MenuLanguage.Changed -= Refresh;
            PlayerProgression.Changed -= Refresh;
            if (cancel != null) cancel.performed -= Cancel;
            cancel = null;
            if (armory != null)
            {
                armory.OnItemEquipmentChanged -= Refresh;
                armory.OnSelectedHeroChanged -= Refresh;
                armory.OnInventoryChanged -= CheckOwnership;
            }
            if (owned != null) owned.OnItemLevelChanged -= OnLevelChanged;
            if (menu != null) menu.EnableDock();
            if (opener != null && opener.IsActive() && opener.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(opener.gameObject);

            armory = null;
            menu = null;
            opener = null;
            owned = null;
            candidate = null;
            if (equippedSave != null) equippedSave.OnItemLevelChanged -= OnLevelChanged;
            equippedSave = null;
            onSlotEmptied = null;
        }

        private void Cancel(InputAction.CallbackContext _)
        {
            if (summary && panel.gameObject.activeSelf) SwitchDetails(false);
            else Close();
        }

        private void OnLevelChanged(ItemSaveData _, int __) => Refresh();

        private void OnRectTransformDimensionsChange()
        {
            if (candidate != null && panel != null) FitPanel();
        }

        private void FitPanel()
        {
            if (summary) return;
            var bounds = ((RectTransform)panel.parent).rect.size;
            if (bounds.x <= 0f || bounds.y <= 0f) return;

            var size = panel.sizeDelta;
            size.x = Mathf.Min(bounds.x, 1420f);
            panel.sizeDelta = size;
            LayoutRebuilder.ForceRebuildLayoutImmediate(comparisonScroll.content);
            size.y = Mathf.Min(bounds.y, LayoutUtility.GetPreferredHeight(comparisonScroll.content) + 258f);
            panel.sizeDelta = size;
        }

        private void CheckOwnership()
        {
            if (armory != null && !armory.GetItemSaveList().Contains(owned)) Close();
        }

        private void Equip()
        {
            if (!equipButton.interactable || candidate == null || owned == null || owned.IsEquipped) return;
            if (armory.TrySetItemEquipped(owned, true))
            {
                GameController.AudioManager.PlayButtonClick();
                Close();
            }
            else Refresh();
        }

        private void Refresh()
        {
            if (candidate == null || owned == null || armory == null) return;

            if (owned.IsEquipped)
            {
                Close();
                return;
            }

            var slot = candidate.RuneTargetSlot;
            var current = armory.GetEquippedItemData(slot);
            var currentSave = armory.GetEquippedItemSave(slot);
            if (currentSave == null)
            {
                var openDetails = onSlotEmptied;
                Close();
                openDetails?.Invoke();
                return;
            }

            var before = currentSave.ResolveLevel(current, currentSave.Level);
            var after = owned.ResolveLevel(candidate, owned.Level);

            equipmentType.text = MenuLanguage.Text(candidate.ItemType.ToString());
            if (equippedSave != currentSave)
            {
                if (equippedSave != null) equippedSave.OnItemLevelChanged -= OnLevelChanged;
                equippedSave = currentSave;
                equippedSave.OnItemLevelChanged += OnLevelChanged;
            }
            bool available = after != null;
            if (!summary || panel.gameObject.activeSelf)
            {
                available = selectedBody.Bind(candidate, owned, armory, before, showDeltas: true);
                equippedBody.Bind(current, currentSave, armory, after);
            }
            FitPanel();
            string blockReason = armory.GetItemEquipBlockReason(owned);
            equipLabel.text = MenuLanguage.Text(blockReason ?? "Replace");
            equipButton.interactable = available && !owned.IsEquipped && blockReason == null;
            if (lockedReason)
            {
                bool blocked = !equipButton.interactable && !string.IsNullOrWhiteSpace(blockReason);
                lockedReason.transform.parent.gameObject.SetActive(blocked);
                equipLabel.gameObject.SetActive(!blocked);
                if (blocked) lockedReason.text = MenuLanguage.Text(blockReason);
            }
            if (summary)
            {
                if (before == null || after == null) { Close(); return; }
                RefreshSummary(current, before, after, blockReason);
                if (panel.gameObject.activeSelf)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(comparisonScroll.content);
                    RefreshDetailControls();
                }
                return;
            }
            var closeNavigation = closeButton.navigation;
            closeNavigation.selectOnUp = closeNavigation.selectOnDown = equipButton.interactable ? equipButton : null;
            closeButton.navigation = closeNavigation;
            var events = EventSystem.current;
            if (!equipButton.interactable && events?.currentSelectedGameObject == equipButton.gameObject)
                events.SetSelectedGameObject(closeButton.gameObject);
        }
    }
}
