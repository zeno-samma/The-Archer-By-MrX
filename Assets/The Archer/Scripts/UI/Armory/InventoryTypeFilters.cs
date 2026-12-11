using System;
using MrX.Armory;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    // Slot zero clears the filter. The remaining buttons follow the serialized ItemType values.
    public sealed class InventoryTypeFilters : MonoBehaviour
    {
        [SerializeField] private Button[] buttons = Array.Empty<Button>();
        [SerializeField] private GameObject[] selectedMarkers = Array.Empty<GameObject>();

        public event Action<ItemType?> SelectionChanged;
        private static readonly ItemType[] Types = (ItemType[])Enum.GetValues(typeof(ItemType));
        private int selectedIndex;

        internal Button SelectedButton => selectedIndex < buttons.Length ? buttons[selectedIndex] : null;

        private void Awake()
        {
            for (int i = 0; i < buttons.Length && i <= Types.Length; i++)
            {
                var button = buttons[i];
                if (button == null) continue;
                ItemType? filter = i == 0 ? null : Types[i - 1];
                button.onClick.AddListener(() => SelectionChanged?.Invoke(filter));
            }
        }

        internal void Render(ItemType? filter)
        {
            selectedIndex = filter.HasValue ? Array.IndexOf(Types, filter.Value) + 1 : 0;
            for (int i = 0; i < selectedMarkers.Length; i++)
                if (selectedMarkers[i] != null)
                    selectedMarkers[i].SetActive(i == selectedIndex);
        }

        internal void UpdateNavigation(Selectable firstCell, Selectable header)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = firstCell != null ? firstCell : header,
                    selectOnUp = i == 0 ? header : buttons[i - 1],
                    selectOnDown = i + 1 < buttons.Length ? buttons[i + 1] : null
                };
            }
        }
    }
}
