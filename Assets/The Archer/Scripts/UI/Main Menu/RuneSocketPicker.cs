using System;
using System.Collections.Generic;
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
        [SerializeField] private TMP_Text currentBonus, pageLabel;
        [SerializeField] private Image currentIcon;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button removeButton;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Button previousPageButton, nextPageButton;
        [SerializeField] private Choice[] choices;

        internal event Action Closed;

        private Button opener;
        private Func<RuneData, bool> equip;
        private Func<bool> confirmAction;
        private RuneData[] available = Array.Empty<RuneData>();
        private readonly List<Button> navigation = new List<Button>();
        private int page;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            previousPageButton.onClick.AddListener(() => TurnPage(-1));
            nextPageButton.onClick.AddListener(() => TurnPage(1));
            removeButton.onClick.AddListener(() =>
            {
                if (confirmAction?.Invoke() == true) Close();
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

        internal void OpenSlot(EquipmentSlot slot, int index, Button source)
        {
            int opened = EquipmentRuneSockets.GetUnlockedCount(slot);
            if (index < 0 || opened == 0 || index > opened || index >= EquipmentRuneSockets.MaxSockets) return;

            if (index == opened)
            {
                OpenUnlock(slot, index, source, () => EquipmentRuneSockets.TryUnlockNext(slot, index));
                return;
            }

            string equippedId = EquipmentRuneSockets.GetRuneId(slot, index);
            Open(slot, index, equippedId, source,
                rune => EquipmentRuneSockets.TrySocket(slot, index, rune),
                () => EquipmentRuneSockets.GetRuneId(slot, index) == equippedId &&
                    EquipmentRuneSockets.TryRemove(slot, index));
        }

        private void Open(EquipmentSlot slot, int index, string equippedId, Button source,
            Func<RuneData, bool> onEquip, Func<bool> onUnequip)
        {
            opener = source;
            bool occupied = !string.IsNullOrEmpty(equippedId);
            equip = occupied ? null : onEquip;
            confirmAction = occupied ? onUnequip : null;
            title.text = $"Rune Slot {index + 1}";
            var rune = RuneInventory.Find(equippedId);
            available = occupied ? Array.Empty<RuneData>()
                : RuneInventory.InBag(GameController.ArmoryManager?.Bag?.Save)
                    .Where(entry => EquipmentRuneSockets.CanSocket(slot, index, entry)).ToArray();
            page = 0;
            currentRune.text = occupied ? rune?.Name ?? "Rune unavailable"
                : available.Length > 0 ? "Choose a rune" : "No compatible runes.";
            currentBonus.text = rune?.BonusDescription ?? string.Empty;
            currentIcon.sprite = rune?.Icon;
            currentIcon.gameObject.SetActive(currentIcon.sprite != null);
            removeButton.gameObject.SetActive(occupied);
            removeButton.interactable = occupied;
            actionLabel.text = "Remove Rune";

            Show();
        }

        private void OpenUnlock(EquipmentSlot slot, int index, Button source, Func<bool> onUnlock)
        {
            opener = source;
            equip = null;
            confirmAction = onUnlock;
            available = Array.Empty<RuneData>();
            page = 0;
            title.text = $"Open rune slot {index + 1}";
            currentRune.text = slot.ToString();
            currentBonus.text = $"Hammers owned {EquipmentRuneSockets.GetHammerBalance()} / {EquipmentRuneSockets.HammerCost} needed";
            currentIcon.sprite = GameController.CurrenciesManager?.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false)?.Data?.Icon;
            currentIcon.gameObject.SetActive(currentIcon.sprite != null);
            removeButton.gameObject.SetActive(true);
            removeButton.interactable = EquipmentRuneSockets.CanUnlockNext(slot);
            actionLabel.text = "Use hammers";
            Show();
        }

        private void Show()
        {
            var first = RefreshChoices();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(first.gameObject);
        }

        private Button RefreshChoices()
        {
            int pageCount = (available.Length + choices.Length - 1) / choices.Length;
            bool hasPages = pageCount > 1;
            pageLabel.gameObject.SetActive(hasPages);
            pageLabel.text = $"{page + 1} / {pageCount}";
            previousPageButton.gameObject.SetActive(hasPages);
            nextPageButton.gameObject.SetActive(hasPages);
            previousPageButton.interactable = page > 0;
            nextPageButton.interactable = page < pageCount - 1;

            navigation.Clear();
            navigation.Add(closeButton);
            if (removeButton.gameObject.activeSelf && removeButton.interactable) navigation.Add(removeButton);
            int cursor = page * choices.Length;
            bool center = available.Length - cursor == 1;
            for (int i = 0; i < choices.Length; i++)
            {
                var choice = choices[i];
                bool show = cursor < available.Length && (!center || i == choices.Length / 2);
                if (choice.Bind(show ? available[cursor++] : null)) navigation.Add(choice.Button);
            }
            if (hasPages && previousPageButton.interactable) navigation.Add(previousPageButton);
            if (hasPages && nextPageButton.interactable) navigation.Add(nextPageButton);
            for (int i = 0; i < navigation.Count; i++)
            {
                var before = navigation[(i + navigation.Count - 1) % navigation.Count];
                var after = navigation[(i + 1) % navigation.Count];
                SetNavigation(navigation[i], before, after);
            }
            return navigation.Count > 1 ? navigation[1] : closeButton;
        }

        private void TurnPage(int delta)
        {
            int next = page + delta;
            if (next < 0 || next * choices.Length >= available.Length) return;

            page = next;
            var first = RefreshChoices();
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected == null || !selected.TryGetComponent<Button>(out var button) ||
                !button.isActiveAndEnabled || !button.interactable)
                EventSystem.current?.SetSelectedGameObject(first.gameObject);
        }

        private void OnDisable()
        {
            opener = null;
            equip = null;
            confirmAction = null;
        }

        internal void Close()
        {
            if (!gameObject.activeSelf) return;
            var selection = opener;
            gameObject.SetActive(false);
            if (selection != null && selection.isActiveAndEnabled && selection.interactable && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selection.gameObject);
            Closed?.Invoke();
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
                    string bonus = rune.BonusDescription;
                    label.text = string.IsNullOrEmpty(bonus) ? rune.Name : $"{rune.ShortName}\n{bonus}";
                }

                return available;
            }
        }
    }
}
