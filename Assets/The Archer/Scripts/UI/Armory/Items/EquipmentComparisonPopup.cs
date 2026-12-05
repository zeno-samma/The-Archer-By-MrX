using System;
using MrX.Armory;
using MrX.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentComparisonPopup : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Equipment Comparison Popup";

        [SerializeField] private EquipmentDetailBody equippedBody, selectedBody;
        [SerializeField] private RectTransform panel;
        [SerializeField] private ScrollRect comparisonScroll;
        [SerializeField] private Button closeButton, equipButton;
        [SerializeField] private TMP_Text equipmentType, equipLabel;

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
            gameObject.SetActive(true);
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += Cancel;
            armory.OnItemEquipmentChanged += Refresh;
            armory.OnSelectedHeroChanged += Refresh;
            armory.OnInventoryChanged += CheckOwnership;
            owned.OnItemLevelChanged += OnLevelChanged;
            PlayerProgression.Changed += Refresh;
            Refresh();
            if (!isActiveAndEnabled) return true;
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

        private void Cancel(InputAction.CallbackContext _) => Close();

        private void OnLevelChanged(ItemSaveData _, int __) => Refresh();

        private void OnRectTransformDimensionsChange()
        {
            if (candidate != null && panel != null) FitPanel();
        }

        private void FitPanel()
        {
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
            if (armory.TrySetItemEquipped(candidate.Id, true))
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

            var before = armory.GetResolvedItemLevel(current, currentSave.Level);
            var after = armory.GetResolvedItemLevel(candidate, owned.Level);

            equipmentType.text = candidate.ItemType.ToString();
            if (equippedSave != currentSave)
            {
                if (equippedSave != null) equippedSave.OnItemLevelChanged -= OnLevelChanged;
                equippedSave = currentSave;
                equippedSave.OnItemLevelChanged += OnLevelChanged;
            }
            bool available = selectedBody.Bind(candidate, owned, armory, before, showDeltas: true);
            equippedBody.Bind(current, currentSave, armory, after);
            FitPanel();
            string blockReason = armory.GetItemEquipBlockReason(candidate.Id);
            equipLabel.text = blockReason ?? "Replace";
            equipButton.interactable = available && !owned.IsEquipped && blockReason == null;
            var closeNavigation = closeButton.navigation;
            closeNavigation.selectOnUp = closeNavigation.selectOnDown = equipButton.interactable ? equipButton : null;
            closeButton.navigation = closeNavigation;
            var events = EventSystem.current;
            if (!equipButton.interactable && events?.currentSelectedGameObject == equipButton.gameObject)
                events.SetSelectedGameObject(closeButton.gameObject);
        }
    }
}
