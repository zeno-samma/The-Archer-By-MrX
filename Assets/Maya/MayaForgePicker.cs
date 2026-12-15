using System;
using System.Collections.Generic;
using MrX.Crafting;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    // All cells and visual states are part of the menu prefab. The filtered list
    // stores catalog indices so a selection never depends on its position in a page.
    public sealed class MayaForgePicker : MonoBehaviour
    {
        [Serializable]
        public class Filter
        {
            public Button button;
            public GameObject marker;
            [NonSerialized] public UnityAction clicked;
        }

        [Serializable]
        public class Cell
        {
            public Button button;
            public Image frame, icon;
            public GameObject available, selected;
            public TMP_Text number;
            [NonSerialized] public UnityAction clicked;
            public int RecipeIndex { get; internal set; } = -1;
        }

        public Button open, close, readyOnly, first, previous, next, last;
        public CanvasGroup workshop;
        public GameObject layer, readyMarker, empty;
        public TMP_Text results, pageNumber;
        public Filter[] filters;
        public Cell[] cells;
        public MayaForgeView forge;
        public bool Showing => layer && layer.activeSelf;
        public int PageIndex { get; private set; }
        public int MatchCount => matches.Count;

        private readonly List<int> matches = new();
        private EquipmentCrafting service;
        private Action<int> choose;
        private int slot, selected;
        private bool ready;
        private int LastPage => Mathf.Max(0, (matches.Count - 1) / cells.Length);

        private void Awake()
        {
            close.onClick.AddListener(Dismiss);
            readyOnly.onClick.AddListener(ToggleReady);
            first.onClick.AddListener(FirstPage);
            previous.onClick.AddListener(PreviousPage);
            next.onClick.AddListener(NextPage);
            last.onClick.AddListener(Last);
            for (int i = 0; i < filters.Length; ++i)
            {
                int index = i;
                var filter = filters[i];
                filter.clicked = () => ApplyFilter(index);
                filter.button.onClick.AddListener(filter.clicked);
            }
            foreach (var cell in cells)
            {
                cell.clicked = () => Pick(cell.RecipeIndex);
                cell.button.onClick.AddListener(cell.clicked);
            }
        }

        private void OnDestroy()
        {
            if (close) close.onClick.RemoveListener(Dismiss);
            if (readyOnly) readyOnly.onClick.RemoveListener(ToggleReady);
            if (first) first.onClick.RemoveListener(FirstPage);
            if (previous) previous.onClick.RemoveListener(PreviousPage);
            if (next) next.onClick.RemoveListener(NextPage);
            if (last) last.onClick.RemoveListener(Last);
            foreach (var f in filters) if (f.button && f.clicked != null) f.button.onClick.RemoveListener(f.clicked);
            foreach (var c in cells) if (c.button && c.clicked != null) c.button.onClick.RemoveListener(c.clicked);
        }

        internal void Show(EquipmentCrafting source, int index, Action<int> select)
        {
            if (Showing) return;
            service = source;
            selected = index;
            choose = select;
            slot = 0;
            ready = false;
            PageIndex = selected / cells.Length;
            workshop.interactable = false;
            GameController.MainMenuScreenBehavior.DisableDock();
            layer.SetActive(true);
            RefreshMatches();
            Focus(cells[selected % cells.Length].button);
            GameController.AudioManager.PlayButtonClick();
        }

        public void Dismiss()
        {
            if (!Showing) return;
            layer.SetActive(false);
            workshop.interactable = true;
            service = null;
            choose = null;
            var menu = GameController.MainMenuScreenBehavior;
            if (menu && menu.CurrentPage == GetComponentInParent<ForgePageBehavior>())
            {
                menu.EnableDock();
                Focus(open);
            }
        }

        private void Pick(int index)
        {
            if (!Showing || index < 0) return;
            var apply = choose;
            Dismiss();
            apply?.Invoke(index);
        }

        private void ToggleReady()
        {
            ready = !ready;
            ApplyFilter(slot);
        }

        private void ApplyFilter(int value)
        {
            slot = value;
            PageIndex = 0;
            RefreshMatches();
            GameController.AudioManager.PlayButtonClick();
        }

        private static void ShowFilterState(Button button, GameObject marker, bool selected)
        {
            button.image.enabled = !selected;
            marker.SetActive(selected);
        }

        internal void RefreshMatches()
        {
            if (!Showing || service == null) return;
            matches.Clear();
            var items = service.Recipes;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (slot != 0 && (int)item.ItemType + 1 != slot) continue;
                if (ready && service.GetQuote(item.Id).result != CraftResult.Ready) continue;
                matches.Add(i);
            }
            for (int i = 0; i < filters.Length; i++)
                ShowFilterState(filters[i].button, filters[i].marker, slot == i);
            ShowFilterState(readyOnly, readyMarker, ready);
            results.text = MenuLanguage.Text($"{MatchCount} recipes");
            empty.SetActive(MatchCount == 0);
            ShowPage(Mathf.Min(PageIndex, LastPage));
        }

        private void FirstPage() => Go(0);
        private void PreviousPage() => Go(PageIndex - 1);
        private void NextPage() => Go(PageIndex + 1);
        private void Last() => Go(LastPage);

        private void Go(int index)
        {
            if (index < 0 || index > LastPage) return;
            ShowPage(index);
            GameController.AudioManager.PlayButtonClick();
        }

        private void ShowPage(int page)
        {
            PageIndex = page;
            int offset = page * cells.Length;
            for (int i = 0; i < cells.Length; ++i)
            {
                var cell = cells[i];
                int recipe = cell.RecipeIndex = offset+i < matches.Count ? matches[offset+i] : -1;
                cell.button.gameObject.SetActive(recipe >= 0);
                if (recipe < 0) continue;
                var item = service.Recipes[recipe];
                var quote = service.GetQuote(item.Id);
                int grade = quote.output == null ? 0 : (int)quote.output.ItemRarity;
                cell.frame.sprite = forge.frames[Mathf.Clamp(grade, 0, forge.frames.Length - 1)];
                cell.icon.sprite = item.Icon;
                cell.number.text = (recipe+1).ToString();
                cell.available.SetActive(quote.result == CraftResult.Ready);
                cell.selected.SetActive(recipe == selected);
            }
            first.interactable = previous.interactable = page > 0;
            last.interactable = next.interactable = page < LastPage;
            pageNumber.text = MatchCount == 0 ? "—" : $"{page+1} / {LastPage+1}";
            ConnectPage(Mathf.Min(cells.Length, MatchCount - offset));
            if (EventSystem.current && EventSystem.current.currentSelectedGameObject is { } go &&
                go.transform.IsChildOf(layer.transform) && go.TryGetComponent<Button>(out var b) &&
                (!b.isActiveAndEnabled || !b.IsInteractable()))
                Focus(MatchCount == 0 ? readyOnly : cells[0].button);
        }

        // The dock stays visible behind the overlay. Explicit links keep keyboard focus
        // in the picker, including when a filter leaves a partially filled final row.
        private void ConnectPage(int count)
        {
            const int columns = 5;
            Button all = filters[0].button;
            Connect(close, readyOnly, null, null, readyOnly);
            Connect(all, null, readyOnly, close, filters[1].button);
            Connect(readyOnly, all, close, close, filters[4].button);
            for (int i = 1; i < filters.Length; i++)
            {
                int col = (i-1) % columns;
                var up = i > columns ? filters[i-columns].button : col < 2 ? all : readyOnly;
                var down = i <= columns ? filters[i+columns].button : count > 0 ? cells[Mathf.Min(col,count-1)].button : null;
                Connect(filters[i].button, col > 0 ? filters[i-1].button : null,
                    col < columns-1 ? filters[i+1].button : null, up, down);
            }
            if (count == 0) return;
            for (int i = 0; i < count; i++)
            {
                int col = i % columns;
                var up = i >= columns ? cells[i-columns].button : filters[columns+1+i].button;
                var down = i+columns < count ? cells[i+columns].button :
                    previous.interactable && (col < 2 || !next.interactable) ? previous :
                    next.interactable ? next : null;
                Connect(cells[i].button, col > 0 ? cells[i-1].button : null,
                    col < columns-1 && i+1 < count ? cells[i+1].button : null, up, down);
            }
            var left = cells[(count-1)/columns*columns].button;
            var right = cells[count-1].button;
            Connect(first, null, previous, left, null);
            Connect(previous, first, next.interactable ? next : null, left, null);
            Connect(next, previous.interactable ? previous : null, last, right, null);
            Connect(last, next, null, right, null);
        }

        private static void Connect(Button b, Button left, Button right, Button up, Button down) =>
            b.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
                selectOnUp = up, selectOnDown = down
            };

        private static void Focus(Button button)
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
