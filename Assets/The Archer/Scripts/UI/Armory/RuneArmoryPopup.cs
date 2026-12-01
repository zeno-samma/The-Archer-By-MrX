using System;
using System.Collections.Generic;
using MrX.Armory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class RuneArmoryPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text runeName, targetName, status;
        [SerializeField] private TMP_Text bonusDescription;
        [SerializeField] private Image runeIcon;
        [SerializeField] private Button closeButton, refineButton, socketButton;
        [SerializeField] private RectTransform equipmentList;
        [SerializeField] private RuneEquipmentOption optionTemplate;
        [SerializeField] private EquipmentRuneSocketPanel socketPanel;
        [SerializeField] private ScrollRect equipmentScroll;

        public event Action<RuneData> RefineRequested;

        private readonly List<Button> navigation = new List<Button>();
        private RuneData rune;
        private RuneEquipmentOption equipmentOption;
        private RuneEquipmentOption target;
        private ArmoryManager armory;
        private Button opener;
        private InputAction cancelAction;
        private MainMenuScreenBehavior menu;
        private int selectedSocket;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            refineButton.onClick.AddListener(Refine);
            socketButton.onClick.AddListener(Socket);
        }

        public void Open(RuneData data, Button source)
        {
            if (data == null) return;
            menu = GameController.MainMenuScreenBehavior;
            var currentArmory = GameController.ArmoryManager;
            if (menu == null || !menu.IsDockEnabled || currentArmory == null) return;

            armory = currentArmory;
            opener = source;
            rune = data;
            transform.SetAsLastSibling();
            menu.DisableDock();
            gameObject.SetActive(true);
            cancelAction = GameController.InputManager.InputAsset.UI.Cancel;
            cancelAction.performed += OnCancel;

            runeName.text = rune.Name;
            targetName.text = $"For {rune.TargetSlot}";
            bonusDescription.text = rune.BonusDescription;
            runeIcon.sprite = rune.Icon;
            armory.OnItemEquipmentChanged += BindEquipment;
            BindEquipment();
        }

        public void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnCancel(InputAction.CallbackContext _)
        {
            if (!socketPanel.TryClosePicker()) Close();
        }

        private void OnDisable()
        {
            if (cancelAction != null) cancelAction.performed -= OnCancel;
            cancelAction = null;
            if (armory != null) armory.OnItemEquipmentChanged -= BindEquipment;
            armory = null;
            if (menu != null) menu.EnableDock();
            menu = null;
            if (opener != null && opener.IsActive() && opener.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(opener.gameObject);
            opener = null;
            rune = null;
            target = null;
        }

        private void BindEquipment()
        {
            var item = armory.GetEquippedItemData(rune.TargetSlot);
            var save = armory.GetEquippedItemSave(rune.TargetSlot);
            bool compatible = EquipmentRuneSockets.IsCompatible(item, rune) && EquipmentRuneSockets.IsEquipped(item, save);
            if (compatible)
            {
                if (equipmentOption == null) equipmentOption = Instantiate(optionTemplate, equipmentList, false);
                equipmentOption.Bind(item, save, SelectEquipment, RevealRow);
            }
            if (equipmentOption != null) equipmentOption.gameObject.SetActive(compatible);

            SelectEquipment(compatible ? equipmentOption : null);
            LayoutRebuilder.ForceRebuildLayoutImmediate(equipmentList);
            equipmentScroll.StopMovement();
            equipmentScroll.verticalNormalizedPosition = 1;
            EventSystem.current?.SetSelectedGameObject((target != null ? target.Button : refineButton).gameObject);
        }

        private void RevealRow(RuneEquipmentOption row)
        {
            var viewport = equipmentScroll.viewport;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, row.transform);
            float below = viewport.rect.yMin - bounds.min.y;
            float above = viewport.rect.yMax - bounds.max.y;
            float adjustment = below > 0 ? below : Mathf.Min(above, 0);
            if (adjustment == 0) return;
            equipmentScroll.StopMovement();
            equipmentList.anchoredPosition += Vector2.up * adjustment;
        }

        private void SelectEquipment(RuneEquipmentOption row)
        {
            if (target != null) target.SetSelected(false);
            target = row;
            if (target != null) target.SetSelected(true);
            selectedSocket = FirstFreeSocket(target);
            RepaintSelection();
        }

        private void SelectSocket(int index)
        {
            selectedSocket = index;
            RepaintSelection();
        }

        private void RepaintSelection()
        {
            socketPanel.gameObject.SetActive(target != null);
            if (target != null)
                socketPanel.BindForSelection(target.Item, target.Save, rune, selectedSocket, SelectSocket, (RectTransform)transform);

            socketButton.interactable = target != null &&
                EquipmentRuneSockets.CanSocket(target.Item, target.Save, selectedSocket, rune);
            status.text = target == null ? "Equip a compatible item to socket this rune."
                : !RuneInventory.HasAvailableCopy(rune, armory.Bag.Save) ? "No copies of this rune in the bag."
                : selectedSocket < 0 ? "This equipment has no open sockets."
                : "Select an empty socket.";
            UpdateNavigation();
        }

        private void Socket()
        {
            if (target == null) return;
            if (!EquipmentRuneSockets.TrySocket(target.Item, target.Save, selectedSocket, rune))
            {
                BindEquipment();
                return;
            }
            GameController.SaveManager.Save(false);
            selectedSocket = FirstFreeSocket(target);
            RepaintSelection();
            status.text = "Rune socketed.";
            EventSystem.current?.SetSelectedGameObject(target.Button.gameObject);
        }

        private void Refine()
        {
            if (RefineRequested != null) RefineRequested(rune);
            else status.text = "Refinement is coming soon.";
        }

        private int FirstFreeSocket(RuneEquipmentOption row)
        {
            if (row == null) return -1;
            for (int index = 0; index < EquipmentRuneSockets.GetUnlockedCount(row.Item, row.Save); index++)
                if (EquipmentRuneSockets.CanSocket(row.Item, row.Save, index, rune)) return index;
            return -1;
        }

        private void UpdateNavigation()
        {
            navigation.Clear();
            navigation.Add(closeButton);
            if (target != null)
            {
                navigation.Add(target.Button);
                socketPanel.CollectAvailableButtons(navigation);
            }
            navigation.Add(refineButton);
            if (socketButton.interactable) navigation.Add(socketButton);

            for (int index = 0; index < navigation.Count; index++)
            {
                var previous = navigation[(index + navigation.Count - 1) % navigation.Count];
                var next = navigation[(index + 1) % navigation.Count];
                navigation[index].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = previous,
                    selectOnLeft = previous,
                    selectOnDown = next,
                    selectOnRight = next
                };
            }
        }

    }
}
