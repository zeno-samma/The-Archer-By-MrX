using System;
using MrX.Armory;
using MrX.Localization;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    // Slot zero clears the filter. The remaining buttons follow the serialized ItemType values.
    public sealed class InventoryTypeFilters : MonoBehaviour, ICancelHandler
    {
        [SerializeField] private Button[] buttons = Array.Empty<Button>();
        [SerializeField] private GameObject[] selectedMarkers = Array.Empty<GameObject>();
        [SerializeField] private Button toggle;
        [SerializeField] private GameObject[] compactIcons = Array.Empty<GameObject>();
        [SerializeField] private TMP_Text caption, title;
        [SerializeField] private GameObject itemGrid, openMarker;
        private UnityAction[] actions;
        private InputAction cancelAction;
        private int cancelFrame = -1;
        internal bool HasPicker => toggle && itemGrid;

        public event Action<ItemType?> SelectionChanged;
        private static readonly ItemType[] Types = (ItemType[])Enum.GetValues(typeof(ItemType));
        private int selectedIndex;

        internal Button SelectedButton => selectedIndex < buttons.Length ? buttons[selectedIndex] : null;

        private void Awake()
        {
            actions = new UnityAction[buttons.Length];
            for (int i = 0; i < buttons.Length && i <= Types.Length; i++)
            {
                var button = buttons[i];
                if (button == null) continue;
                ItemType? filter = i == 0 ? null : Types[i - 1];
                actions[i] = () =>
                {
                    Close();
                    SelectionChanged?.Invoke(filter);
                    if (HasPicker && EventSystem.current) EventSystem.current.SetSelectedGameObject(toggle.gameObject);
                };
                button.onClick.AddListener(actions[i]);
            }
        }

        private void OnEnable()
        {
            if (!HasPicker) return;
            cancelAction = GameController.InputManager?.InputAsset?.UI.Cancel;
            if (cancelAction != null) cancelAction.performed += OnCancelPerformed;
        }

        private void OnDisable()
        {
            if (cancelAction != null) cancelAction.performed -= OnCancelPerformed;
            cancelAction = null;
        }

        private void OnDestroy()
        {
            if (actions == null) return;
            for (int i = 0; i < actions.Length; ++i)
                if (buttons[i] && actions[i] != null) buttons[i].onClick.RemoveListener(actions[i]);
        }

        internal void Toggle()
        {
            if (!HasPicker) return;
            if (gameObject.activeSelf) { Close(); return; }
            itemGrid.SetActive(false);
            openMarker.SetActive(true);
            gameObject.SetActive(true);
            if (EventSystem.current && SelectedButton) EventSystem.current.SetSelectedGameObject(SelectedButton.gameObject);
        }

        internal void Close()
        {
            if (!HasPicker || !gameObject.activeSelf) return;
            gameObject.SetActive(false);
            openMarker.SetActive(false);
            itemGrid.SetActive(true);
        }

        private void OnCancelPerformed(InputAction.CallbackContext context)
        {
            // A modal may close before the EventSystem delivers the same Cancel to this picker.
            cancelFrame = Time.frameCount;
            TryCancel();
        }

        public void OnCancel(BaseEventData evt)
        {
            if (cancelFrame != Time.frameCount && TryCancel()) evt.Use();
        }

        private bool TryCancel()
        {
            var menu = GameController.MainMenuScreenBehavior;
            if (!isActiveAndEnabled || !HasPicker || !menu || !menu.IsDockEnabled ||
                !menu.CurrentPage || !transform.IsChildOf(menu.CurrentPage.transform)) return false;
            Close();
            EventSystem.current?.SetSelectedGameObject(toggle.gameObject);
            return true;
        }

        internal void Render(ItemType? filter, bool runes)
        {
            selectedIndex = filter.HasValue ? Array.IndexOf(Types, filter.Value) + 1 : 0;
            if (HasPicker)
            {
                for (int i = 0; i < compactIcons.Length; ++i) compactIcons[i].SetActive(i == selectedIndex);
                caption.gameObject.SetActive(selectedIndex == 0);
                (caption.text, title.text) = MenuLanguage.Code switch
                {
                    "vi" => ("Loại", runes ? "Rune theo vị trí khảm" : "Loại trang bị"),
                    "es" => ("Tipo", runes ? "Runas por ranura" : "Tipo de equipo"),
                    "pt" => ("Tipo", runes ? "Runas por encaixe" : "Tipo de equipamento"),
                    "fr" => ("Type", runes ? "Runes par emplacement" : "Type d’équipement"),
                    _ => ("Type", runes ? "Runes by slot" : "Equipment type")
                };
            }
            for (int i = 0; i < selectedMarkers.Length; i++)
                if (selectedMarkers[i] != null)
                    selectedMarkers[i].SetActive(i == selectedIndex);
        }

        internal void UpdateNavigation(Selectable firstCell, Selectable header)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                if (HasPicker)
                {
                    buttons[i].navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnUp = i == 0 ? toggle : buttons[i > 5 ? i - 5 : 0],
                        selectOnDown = i == 0 ? buttons[1] : i <= 5 ? buttons[i + 5] : toggle,
                        selectOnLeft = i == 0 ? toggle : buttons[i % 5 == 1 ? i + 4 : i - 1],
                        selectOnRight = i == 0 ? toggle : buttons[i % 5 == 0 ? i - 4 : i + 1]
                    };
                    continue;
                }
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
