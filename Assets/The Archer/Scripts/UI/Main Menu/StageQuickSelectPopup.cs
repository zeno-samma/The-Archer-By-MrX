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
        [SerializeField] private Sprite[] chapterBanners = Array.Empty<Sprite>();
        [SerializeField] private TMP_Text unlockHint;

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
                int art = stage.CampaignNumber - 1;
                var current = row.Bind(stage, i, save, difficulty, Choose,
                    art < chapterBanners.Length ? chapterBanners[art] : null);
                if (current != null) selected = current;
            }
            for (int i = count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
            if (unlockHint)
            {
                string hint = GetUnlockHint(database, save);
                unlockHint.transform.parent.gameObject.SetActive(hint != null);
                if (hint != null) unlockHint.text = MenuLanguage.Text(hint);
            }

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

        // Show the next real campaign gate. Nightmare becomes visible only after it unlocks.
        private static string GetUnlockHint(StageDatabase database, StageSave save)
        {
            for (int index = 0; index < database.StagesAmount; index++)
            {
                var stage = database.GetStageData(index);
                if (!stage || stage.CampaignNumber <= 0) continue;
                if (!save.CanPlayDifficulty(stage, StageDifficulty.Basic))
                {
                    var condition = stage.GetDifficultyUnlock(index);
                    var previous = condition?.GetRequiredStage(database, index);
                    if (previous && previous.CampaignNumber > 0)
                        return $"Clear {previous.GetCampaignCode(condition.RequiredDifficulty)} to unlock {stage.GetCampaignCode(StageDifficulty.Basic)}";
                    continue;
                }
                if (!stage.UsesDifficulties) continue;
                for (var level = StageDifficulty.Intermediate; level <= StageDifficulty.Hard; level++)
                    if (!save.CanPlayDifficulty(stage, level))
                        return $"Clear {stage.GetCampaignCode(level - 1)} to unlock {stage.GetCampaignCode(level)}";
            }
            return null;
        }

        private void FollowFocusedOption()
        {
            var focused = EventSystem.current?.currentSelectedGameObject;
            if (focused == lastFocused) return;
            lastFocused = focused;
            if (focused == null || !focused.transform.IsChildOf(scroll.content)) return;

            var viewport = scroll.viewport.rect;
            var row = focused.GetComponentInParent<StageQuickSelectRow>();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,
                row && ((RectTransform)row.transform).rect.height <= viewport.height ? row.transform : focused.transform);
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
