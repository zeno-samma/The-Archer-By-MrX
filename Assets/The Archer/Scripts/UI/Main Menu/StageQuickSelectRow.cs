using System;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class StageQuickSelectRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private Image scenery;
        [SerializeField] private DifficultyOption[] options;

        [Serializable]
        private struct DifficultyOption
        {
            public Button button;
            public TMP_Text label;
            public GameObject locked;
            public GameObject selected;
        }

        private int stageIndex;
        private Action<int, StageDifficulty> select;

        private void Awake()
        {
            for (int i = 0; i < options.Length; i++)
            {
                var difficulty = (StageDifficulty)i;
                options[i].button.onClick.AddListener(() => select?.Invoke(stageIndex, difficulty));
            }
        }

        internal Button Bind(StageData stage, int index, StageSave save, StageDifficulty currentDifficulty,
            Action<int, StageDifficulty> onSelect, Sprite banner)
        {
            stageIndex = index;
            select = onSelect;
            stageName.text = MenuLanguage.Text(stage.StageName);
            if (scenery) scenery.sprite = banner ? banner : stage.StageImage;
            Button selected = null;
            for (int i = 0; i < options.Length; i++)
            {
                var difficulty = (StageDifficulty)i;
                var option = options[i];
                bool visible = save.IsJourneyDifficultyVisible(stage, difficulty);
                bool current = visible && save.SelectedStageId == index && currentDifficulty == difficulty;
                option.button.gameObject.SetActive(visible);
                option.label.text = stage.GetCampaignCode(difficulty);
                option.locked.SetActive(!save.CanPlayDifficulty(stage, difficulty));
                option.selected.SetActive(current);
                if (current) selected = option.button;
            }
            return selected;
        }

        internal Button GetVisibleButton(int index)
        {
            for (int i = Mathf.Min(index, options.Length - 1); i >= 0; i--)
                if (options[i].button.gameObject.activeSelf) return options[i].button;
            return null;
        }

        internal void ConnectNavigation(StageQuickSelectRow previous, StageQuickSelectRow next, Button closeButton)
        {
            for (int i = 0; i < options.Length; i++)
            {
                var button = options[i].button;
                if (!button.gameObject.activeSelf) continue;

                button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = GetVisibleButton(i - 1),
                    selectOnRight = i + 1 < options.Length && options[i + 1].button.gameObject.activeSelf
                        ? options[i + 1].button
                        : null,
                    selectOnUp = previous == null ? closeButton : previous.GetVisibleButton(i),
                    selectOnDown = next == null ? null : next.GetVisibleButton(i),
                };
            }
        }
    }
}
