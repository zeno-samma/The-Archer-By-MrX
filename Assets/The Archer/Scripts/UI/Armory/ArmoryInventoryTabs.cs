using System;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class ArmoryInventoryTabs : MonoBehaviour
    {
        [SerializeField] private Button equipmentTab, runeTab;
        [SerializeField] private GameObject equipmentSelected, runeSelected;

        public event Action<bool> SelectionChanged;
        public Button SelectedButton => showRunes ? runeTab : equipmentTab;

        private bool showRunes;

        private void Awake()
        {
            equipmentTab.onClick.AddListener(SelectEquipment);
            runeTab.onClick.AddListener(SelectRunes);
        }

        private void OnDestroy()
        {
            equipmentTab.onClick.RemoveListener(SelectEquipment);
            runeTab.onClick.RemoveListener(SelectRunes);
        }

        public void Render(bool runes, Selectable firstCell)
        {
            showRunes = runes;
            equipmentSelected.SetActive(!runes);
            runeSelected.SetActive(runes);
            SetNavigation(equipmentTab, runeTab, firstCell);
            SetNavigation(runeTab, equipmentTab, firstCell);
        }

        private void SelectEquipment() => SelectionChanged?.Invoke(false);
        private void SelectRunes() => SelectionChanged?.Invoke(true);

        private static void SetNavigation(Button tab, Button sibling, Selectable firstCell)
        {
            tab.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = tab.FindSelectable(Vector3.up),
                selectOnLeft = sibling,
                selectOnRight = sibling,
                selectOnDown = firstCell != null ? firstCell : tab.FindSelectable(Vector3.down)
            };
        }
    }
}
