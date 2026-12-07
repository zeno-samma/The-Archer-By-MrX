using System;
using System.Collections.Generic;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class StageQuickSelectPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button closeButton;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private StageQuickSelectRow rowPrefab;
        [SerializeField] private List<StageQuickSelectRow> rows = new();

        internal event Action Closed;
        internal event Action<int, StageDifficulty> EntrySelected;

        private GameObject lastFocused;

        private void Awake() => closeButton.onClick.AddListener(RequestClose);

        private void OnDestroy() => closeButton.onClick.RemoveListener(RequestClose);

        private void RequestClose() => Closed?.Invoke();

        private void Choose(int index, StageDifficulty difficulty) => EntrySelected?.Invoke(index, difficulty);

        internal void Show(StageDatabase database, StageSave save, StageDifficulty difficulty)
        {
            gameObject.SetActive(true);
            title.text = MenuLanguage.Text("Choose Stage");

            int count = 0;
            Button selected = null;
            for (int i = 0; i < database.StagesAmount; i++)
            {
                var stage = database.GetStageData(i);
                if (stage == null || stage.CampaignNumber <= 0) continue;

                if (count == rows.Count) rows.Add(Instantiate(rowPrefab, scroll.content));
                var row = rows[count++];
                row.gameObject.SetActive(true);
                var current = row.Bind(stage, i, save, difficulty, Choose);
                if (current != null) selected = current;
            }
            for (int i = count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);

            for (int i = 0; i < count; i++)
                rows[i].ConnectNavigation(i > 0 ? rows[i - 1] : null, i + 1 < count ? rows[i + 1] : null, closeButton);
            closeButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnDown = count > 0 ? rows[0].GetVisibleButton(0) : null,
            };

            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            lastFocused = null;
            EventSystem.current?.SetSelectedGameObject((selected != null ? selected : closeButton).gameObject);
            FollowFocusedOption();
        }

        private void LateUpdate() => FollowFocusedOption();

        private void FollowFocusedOption()
        {
            var focused = EventSystem.current?.currentSelectedGameObject;
            if (focused == lastFocused) return;
            lastFocused = focused;
            if (focused == null || !focused.transform.IsChildOf(scroll.content)) return;

            var viewport = scroll.viewport.rect;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, focused.transform);
            float delta = bounds.min.y < viewport.yMin
                ? viewport.yMin - bounds.min.y
                : Mathf.Min(0f, viewport.yMax - bounds.max.y);
            if (Mathf.Approximately(delta, 0f)) return;

            float height = Mathf.Max(0f, scroll.content.rect.height - viewport.height);
            var position = scroll.content.anchoredPosition;
            position.y = Mathf.Clamp(position.y + delta, 0f, height);
            scroll.StopMovement();
            scroll.content.anchoredPosition = position;
        }
    }
}
