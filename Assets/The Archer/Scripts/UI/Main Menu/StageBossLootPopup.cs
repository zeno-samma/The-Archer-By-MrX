using System;
using System.Collections.Generic;
using System.Globalization;
using MrX.Enemy;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class StageBossLootPopup : MonoBehaviour
    {
        [SerializeField] private AbstractEnemiesDatabase enemies;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text stageLabel;
        [SerializeField] private TMP_Text note;
        [SerializeField] private TMP_Text emptyState;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] difficultyButtons;
        [SerializeField] private TMP_Text[] difficultyLabels;
        [SerializeField] private GameObject[] selectedIndicators;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private StageBossLootCard cardTemplate;

        private readonly List<StageBossLootCard> cards = new();
        private StageData stage;
        private StageSave stageSave;
        private StageDifficulty difficulty;
        private int stageNumber;

        public event Action CloseRequested;

        private void Awake()
        {
            closeButton.onClick.AddListener(RequestClose);
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                var option = (StageDifficulty)i;
                difficultyButtons[i].onClick.AddListener(() => SelectDifficulty(option));
            }
        }

        private void OnEnable() => MenuLanguage.Changed += Refresh;
        private void OnDisable() => MenuLanguage.Changed -= Refresh;
        private void RequestClose() => CloseRequested?.Invoke();

        public void Show(StageData data, int number, StageDifficulty selectedDifficulty, StageSave progress)
        {
            stage = data;
            stageSave = progress;
            stageNumber = number;
            difficulty = stageSave.IsJourneyDifficultyVisible(stage, selectedDifficulty)
                ? selectedDifficulty
                : StageDifficulty.Hard;
            gameObject.SetActive(true);
            Refresh();
            EventSystem.current?.SetSelectedGameObject(closeButton.gameObject);
        }

        private void SelectDifficulty(StageDifficulty option)
        {
            if (stage == null || difficulty == option || !stageSave.IsJourneyDifficultyVisible(stage, option)) return;
            difficulty = option;
            GameController.AudioManager?.PlayButtonClick();
            Refresh();
        }

        private void Refresh()
        {
            if (stage == null) return;

            var culture = MenuLanguage.Code == "en" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(MenuLanguage.Code);
            title.text = MenuLanguage.Text("Boss loot");
            stageLabel.text = $"{string.Format(MenuLanguage.Text("Stage {0}"), stageNumber)} · {MenuLanguage.Text(stage.StageName)}";
            if (difficulty == StageDifficulty.Nightmare) stageLabel.text += $" · {MenuLanguage.Text("Nightmare")}";
            note.text = MenuLanguage.Text(difficulty == StageDifficulty.Nightmare
                ? "Stone rewards follow the selected stage. Collect the chest to receive loot."
                : "Equipment chance is per boss defeat. Collect the chest to receive loot.");
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                var option = (StageDifficulty)i;
                difficultyButtons[i].gameObject.SetActive(stageSave.IsJourneyDifficultyVisible(stage, option));
                difficultyLabels[i].text = stage.CampaignNumber > 0
                    ? stage.GetCampaignCode(option)
                    : MenuLanguage.Text(option.ToString());
                selectedIndicators[i].SetActive(option == difficulty);
            }

            var encounters = StageBossLootInfo.GetBosses(stage, difficulty, enemies);
            var nightmareStone = stage.NightmareBossStoneReward;
            bool showNightmareStone = difficulty == StageDifficulty.Nightmare && nightmareStone.ChancePercent > 0f;
            int cardCount = showNightmareStone ? 1 : encounters.Count;
            emptyState.gameObject.SetActive(cardCount == 0);
            emptyState.text = MenuLanguage.Text(difficulty == StageDifficulty.Nightmare
                ? "Nightmare encounters vary by run. Select another difficulty to see its boss loot."
                : "No boss loot preview is configured for this stage and difficulty.");
            note.gameObject.SetActive(cardCount > 0);
            for (int i = 0; i < cardCount; i++)
            {
                if (i == cards.Count) cards.Add(Instantiate(cardTemplate, scroll.content));
                if (showNightmareStone) cards[i].BindNightmare(nightmareStone, culture);
                else cards[i].Bind(i + 1, encounters[i], difficulty, culture);
                cards[i].gameObject.SetActive(true);
            }
            for (int i = cardCount; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform.parent);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
    }
}
