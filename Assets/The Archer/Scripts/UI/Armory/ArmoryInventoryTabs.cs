using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class ArmoryInventoryTabs : MonoBehaviour
    {
        [SerializeField] private Button equipmentTab, runeTab;
        [SerializeField] private GameObject equipmentSelected, runeSelected;
        [SerializeField] private GameObject equipmentNotice, runeNotice;
        [SerializeField] private Button workshopButton;
        [SerializeField] private TMP_Text workshopLabel;

        public event Action<bool> SelectionChanged;
        public event Action<bool, Button> WorkshopRequested;
        public Button SelectedButton => showRunes ? runeTab : equipmentTab;
        internal Button WorkshopButton => workshopButton;

        private bool showRunes;

        private void Awake()
        {
            equipmentTab.onClick.AddListener(SelectEquipment);
            runeTab.onClick.AddListener(SelectRunes);
            if (workshopButton != null) workshopButton.onClick.AddListener(OpenWorkshop);
        }

        private void OnDestroy()
        {
            equipmentTab.onClick.RemoveListener(SelectEquipment);
            runeTab.onClick.RemoveListener(SelectRunes);
            if (workshopButton != null) workshopButton.onClick.RemoveListener(OpenWorkshop);
        }

        public void Render(bool runes, Selectable firstCell, Button filter, bool externalFilterNavigation = false)
        {
            showRunes = runes;
            equipmentSelected.SetActive(!runes);
            runeSelected.SetActive(runes);
            var bag = GameController.ArmoryManager.Bag.Save;
            if (equipmentNotice) equipmentNotice.SetActive(runes && bag.HasNewEquipment);
            if (runeNotice) runeNotice.SetActive(!runes && bag.HasNewRunes);
            if (workshopLabel != null) workshopLabel.text = runes ? "Fuse" : "Salvage";
            if (filter != null && (!filter.isActiveAndEnabled || !filter.IsInteractable())) filter = null;
            if (filter && !externalFilterNavigation && workshopButton)
            {
                SetNavigation(equipmentTab, workshopButton, runeTab, firstCell);
                SetNavigation(runeTab, equipmentTab, filter, firstCell);
                SetNavigation(filter, runeTab, workshopButton, firstCell);
                SetNavigation(workshopButton, filter, equipmentTab, firstCell);
                return;
            }
            SetNavigation(equipmentTab, filter ?? workshopButton ?? runeTab, runeTab, firstCell);
            SetNavigation(runeTab, equipmentTab, workshopButton ?? filter ?? equipmentTab, firstCell);
            if (workshopButton != null) SetNavigation(workshopButton, runeTab, filter ?? equipmentTab, firstCell);
            if (filter != null && !externalFilterNavigation)
                SetNavigation(filter, workshopButton ?? runeTab, equipmentTab, firstCell);
        }

        private void SelectEquipment() => SelectionChanged?.Invoke(false);
        private void SelectRunes() => SelectionChanged?.Invoke(true);
        private void OpenWorkshop() => WorkshopRequested?.Invoke(showRunes, workshopButton);

        private static void SetNavigation(Button tab, Button left, Button right, Selectable firstCell)
        {
            tab.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = tab.FindSelectable(Vector3.up),
                selectOnLeft = left,
                selectOnRight = right,
                selectOnDown = firstCell != null ? firstCell : tab.FindSelectable(Vector3.down)
            };
        }
    }
}
