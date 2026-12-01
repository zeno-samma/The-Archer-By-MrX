using System;
using System.Linq;
using MrX.Armory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class RuneSocketPicker : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text currentRune;
        [SerializeField] private Image currentIcon;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button removeButton;
        [SerializeField] private Choice[] choices;

        private Button opener;
        private Func<RuneData, bool> equip;
        private Func<bool> unequip;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            removeButton.onClick.AddListener(() =>
            {
                if (unequip?.Invoke() == true) Close();
            });
            foreach (var choice in choices)
            {
                choice.Button.onClick.AddListener(() =>
                {
                    var rune = choice.Rune;
                    if (rune != null && equip?.Invoke(rune) == true) Close();
                });
            }
        }

        internal void Open(ItemData item, int slot, string equippedId, Button source,
            Func<RuneData, bool> onEquip, Func<bool> onUnequip)
        {
            opener = source;
            bool occupied = !string.IsNullOrEmpty(equippedId);
            equip = occupied ? null : onEquip;
            unequip = occupied ? onUnequip : null;
            title.text = $"Rune Slot {slot + 1}";
            var rune = RuneInventory.Find(equippedId);
            var available = RuneInventory.Available.Where(entry => EquipmentRuneSockets.IsCompatible(item, entry)).ToArray();
            currentRune.text = occupied ? rune?.Name ?? "Rune unavailable"
                : available.Length > 0 ? "Choose a rune" : "No compatible runes.";
            currentIcon.sprite = rune?.Icon;
            currentIcon.gameObject.SetActive(currentIcon.sprite != null);
            removeButton.gameObject.SetActive(occupied);

            var first = occupied ? removeButton : closeButton;
            var previous = closeButton;
            Button beforePrevious = null;
            int cursor = 0;
            for (int i = 0; i < choices.Length; i++)
            {
                var choice = choices[i];
                bool show = !occupied && cursor < available.Length && (available.Length != 1 || i == choices.Length / 2);
                if (!choice.Bind(show ? available[cursor++] : null)) continue;
                if (first == closeButton) first = choice.Button;
                SetNavigation(previous, beforePrevious, choice.Button);
                SetNavigation(choice.Button, previous, closeButton);
                beforePrevious = previous;
                previous = choice.Button;
            }
            SetNavigation(closeButton, previous == closeButton ? first : previous, first);
            if (occupied) SetNavigation(removeButton, closeButton, closeButton);

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void OnDisable()
        {
            opener = null;
            equip = null;
            unequip = null;
        }

        internal void Close()
        {
            var selection = opener;
            gameObject.SetActive(false);
            if (selection != null && selection.isActiveAndEnabled && selection.interactable && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selection.gameObject);
        }

        private static void SetNavigation(Button button, Button previous, Button next)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = previous,
                selectOnLeft = previous,
                selectOnDown = next,
                selectOnRight = next
            };
        }

        [Serializable]
        private sealed class Choice
        {
            [SerializeField] private Button button;
            [SerializeField] private Image icon;
            [SerializeField] private TMP_Text label;

            public Button Button => button;
            public RuneData Rune { get; private set; }

            public bool Bind(RuneData rune)
            {
                Rune = rune;
                bool available = rune != null;
                button.gameObject.SetActive(available);
                if (available)
                {
                    icon.sprite = rune.Icon;
                    label.text = rune.Name;
                }

                return available;
            }
        }
    }
}
