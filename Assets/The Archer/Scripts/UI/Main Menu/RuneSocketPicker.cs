using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using MrX.Localization;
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
        [SerializeField] private Image currentRarityFrame;
        [SerializeField] private GameObject emptyIcon;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button removeButton, inlayButton;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Button previousPageButton, nextPageButton;
        [SerializeField] private Choice[] choices;

        internal event Action Closed;

        private Button opener;
        private Func<RuneData, bool> equip;
        private Func<bool> confirmAction;
        private Action beginReplacement;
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
            inlayButton.onClick.AddListener(() => beginReplacement?.Invoke());
            foreach (var choice in choices)
            {
                choice.Button.onClick.AddListener(() =>
                {
                    var rune = choice.Rune;
                    if (rune != null && equip?.Invoke(rune) == true) Close();
                });
            }
        }

        internal void OpenSlot(EquipmentSlot slot, int index, Button source, bool previewLocked = false)
        {
            int opened = EquipmentRuneSockets.GetUnlockedCount(slot);
            if (index < 0 || opened == 0 || index >= RuneBalanceSettings.MaxSocketsPerSlot || (index > opened && !previewLocked)) return;

            if (index >= opened)
            {
                OpenUnlock(slot, index, opened, source);
                return;
            }

            string equippedId = EquipmentRuneSockets.GetRuneId(slot, index);
            opener = source;
            bool occupied = !string.IsNullOrEmpty(equippedId);
            title.text = Format("Rune Slot {0}", index + 1);
            if (!occupied)
            {
                ShowChoices(
                    rune => EquipmentRuneSockets.CanSocket(slot, index, rune),
                    rune => EquipmentRuneSockets.TrySocket(slot, index, rune));
                return;
            }

            equip = null;
            confirmAction = () => EquipmentRuneSockets.GetRuneId(slot, index) == equippedId &&
                EquipmentRuneSockets.TryRemove(slot, index);
            beginReplacement = () => ShowChoices(
                rune => EquipmentRuneSockets.CanReplace(slot, index, equippedId, rune),
                rune => EquipmentRuneSockets.TryReplace(slot, index, equippedId, rune));
            var current = RuneInventory.Find(equippedId);
            available = Array.Empty<RuneData>();
            page = 0;
            currentRune.text = current?.Name ?? MenuLanguage.Text("Rune unavailable");
            currentBonus.text = RuneAvailabilitySettings.IsBanned(current)
                ? MenuLanguage.Text("Rune unavailable") : current?.BonusDescription ?? string.Empty;
            ShowIcon(current?.Icon, current);
            removeButton.gameObject.SetActive(true);
            removeButton.interactable = true;
            actionLabel.text = MenuLanguage.Text("Remove Rune");
            inlayButton.gameObject.SetActive(RuneInventory.InBag(GameController.ArmoryManager?.Bag?.Save)
                .Any(candidate => EquipmentRuneSockets.CanReplace(slot, index, equippedId, candidate)));

            Show();
        }

        private void ShowChoices(Func<RuneData, bool> canEquip, Func<RuneData, bool> onEquip)
        {
            equip = onEquip;
            confirmAction = null;
            beginReplacement = null;
            available = RuneInventory.InBag(GameController.ArmoryManager?.Bag?.Save)
                .Where(canEquip).ToArray();
            page = 0;
            currentRune.text = MenuLanguage.Text(available.Length > 0 ? "Choose a rune" : "No compatible runes.");
            currentBonus.text = string.Empty;
            ShowIcon(null);
            removeButton.gameObject.SetActive(false);
            inlayButton.gameObject.SetActive(false);
            Show();
        }

        private void OpenUnlock(EquipmentSlot slot, int index, int opened, Button source)
        {
            opener = source;
            equip = null;
            confirmAction = () => EquipmentRuneSockets.TryUnlockNext(slot, index);
            beginReplacement = null;
            available = Array.Empty<RuneData>();
            page = 0;
            title.text = Format("Open rune slot {0}", index + 1);
            currentRune.text = index == opened ? MenuLanguage.Text(slot.ToString()) : Format("Drill rune slot {0} first", opened + 1);
            currentBonus.text = Format("Hammers owned {0} / {1} needed", EquipmentRuneSockets.GetHammerBalance(),
                EquipmentRuneSockets.GetUnlockHammerCost(index));
            ShowIcon(GameController.CurrenciesManager?.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false)?.Data?.Icon);
            removeButton.gameObject.SetActive(true);
            removeButton.interactable = index == opened && EquipmentRuneSockets.CanUnlockNext(slot);
            actionLabel.text = MenuLanguage.Text("Use hammers");
            inlayButton.gameObject.SetActive(false);
            Show();
        }

        private void ShowIcon(Sprite icon, RuneData current = null)
        {
            currentIcon.sprite = icon;
            currentIcon.gameObject.SetActive(icon != null);
            if (currentRarityFrame != null)
            {
                currentRarityFrame.overrideSprite = ArmoryDashboard.GetRuneFrame(current);
                currentRarityFrame.gameObject.SetActive(current != null && icon != null);
            }
        }

        private static string Format(string key, params object[] values) => string.Format(MenuLanguage.Text(key), values);

        private void Show()
        {
            if (emptyIcon != null) emptyIcon.SetActive(equip != null && available.Length == 0);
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
            if (inlayButton.gameObject.activeSelf && inlayButton.interactable) navigation.Add(inlayButton);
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
            beginReplacement = null;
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
            [SerializeField] private Image rarityFrame;
            [SerializeField] private TMP_Text label;

            public Button Button => button;
            public RuneData Rune { get; private set; }

            public bool Bind(RuneData rune)
            {
                Rune = rune;
                bool available = rune != null;
                if (rarityFrame != null) rarityFrame.overrideSprite = ArmoryDashboard.GetRuneFrame(rune);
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
