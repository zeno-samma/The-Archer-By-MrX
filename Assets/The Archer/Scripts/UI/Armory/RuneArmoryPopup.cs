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

        private readonly List<RuneEquipmentOption> rows = new List<RuneEquipmentOption>();
        private readonly List<Button> navigation = new List<Button>();
        private RuneData rune;
        private RuneEquipmentOption target;
        private Button opener;
        private InputAction cancelAction;
        private MainMenuScreenBehavior menu;
        private int rowCount;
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
            if (menu == null || !menu.IsDockEnabled) return;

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
            BindEquipment();
        }

        public void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnCancel(InputAction.CallbackContext _) => Close();

        private void OnDisable()
        {
            if (cancelAction != null) cancelAction.performed -= OnCancel;
            cancelAction = null;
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
            var armory = GameController.ArmoryManager;
            var owned = new List<ItemSaveData>(armory.GetItemSaveList());
            owned.Sort((left, right) =>
            {
                int equipped = right.IsEquipped.CompareTo(left.IsEquipped);
                return equipped != 0 ? equipped : string.CompareOrdinal(left.Id, right.Id);
            });

            rowCount = 0;
            RuneEquipmentOption firstWithRoom = null;
            foreach (var save in owned)
            {
                var item = armory.GetItemData(save.Id);
                if (!EquipmentRuneSockets.IsCompatible(item, rune)) continue;
                if (rowCount == rows.Count) rows.Add(Instantiate(optionTemplate, equipmentList, false));
                var row = rows[rowCount++];
                row.Bind(item, save, SelectEquipment, RevealRow);
                row.gameObject.SetActive(true);
                if (firstWithRoom == null && FirstFreeSocket(row) >= 0) firstWithRoom = row;
            }
            for (int index = rowCount; index < rows.Count; index++) rows[index].gameObject.SetActive(false);

            SelectEquipment(firstWithRoom ?? (rowCount > 0 ? rows[0] : null));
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
                socketPanel.BindForSelection(target.Item, target.Save, rune, selectedSocket, SelectSocket);

            socketButton.interactable = target != null && selectedSocket >= 0;
            status.text = target == null ? "No compatible equipment owned."
                : selectedSocket < 0 ? "This equipment has no open sockets."
                : "Select an empty socket.";
            UpdateNavigation();
        }

        private void Socket()
        {
            if (target == null || !EquipmentRuneSockets.TrySocket(target.Item, target.Save, selectedSocket, rune)) return;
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
            for (int index = 0; index < rowCount; index++) navigation.Add(rows[index].Button);
            if (target != null) socketPanel.CollectAvailableButtons(navigation);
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
