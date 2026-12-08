using System;
using System.Collections.Generic;
using System.Globalization;
using MrX.Armory;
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
        [SerializeField] private EquipmentTooltip itemDetailsPrefab;

        private readonly List<StageBossLootCard> cards = new();
        private readonly List<Button> equipmentButtons = new();
        private EquipmentTooltip itemDetails;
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
        private void OnDisable()
        {
            MenuLanguage.Changed -= Refresh;
            TryCloseItemDetails();
        }
        private void RequestClose() => CloseRequested?.Invoke();

        internal bool TryCloseItemDetails()
        {
            if (itemDetails == null || !itemDetails.gameObject.activeSelf) return false;
            itemDetails.Close();
            return true;
        }

        private void OpenItemDetails(ItemData item, Button opener)
        {
            if (itemDetailsPrefab == null) return;
            if (itemDetails == null) itemDetails = Instantiate(itemDetailsPrefab, transform, false);
            if (itemDetails.OpenRewardPreview(item, opener)) GameController.AudioManager?.PlayButtonClick();
        }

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
            TryCloseItemDetails();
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
            bool isNightmare = difficulty == StageDifficulty.Nightmare;
            bool showNightmare = isNightmare && nightmareStone.ChancePercent > 0f;
            bool guaranteedEquipment = encounters.Count > 0 && encounters.TrueForAll(encounter => encounter.Table.dropChance == 100f);
            note.text = MenuLanguage.Text(isNightmare
                ? "Stone rewards follow the selected stage. Collect the chest to receive loot."
                : guaranteedEquipment ? "Each boss drops one item. Select an item to see its stats."
                : "Equipment chance is per boss defeat. Collect the chest to receive loot.");
            int cardCount = showNightmare ? 1 : encounters.Count;
            emptyState.gameObject.SetActive(cardCount == 0);
            emptyState.text = MenuLanguage.Text(difficulty == StageDifficulty.Nightmare
                ? "Nightmare encounters vary by run. Select another difficulty to see its boss loot."
                : "No boss loot preview is configured for this stage and difficulty.");
            note.gameObject.SetActive(cardCount > 0);
            for (int i = 0; i < cardCount; i++)
            {
                if (i == cards.Count) cards.Add(Instantiate(cardTemplate, scroll.content));
                if (showNightmare) cards[i].BindNightmare(nightmareStone, culture);
                else cards[i].Bind(i + 1, encounters[i], difficulty, culture, OpenItemDetails);
                cards[i].gameObject.SetActive(true);
            }
            for (int i = cardCount; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
            BindEquipmentNavigation(cardCount);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform.parent);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }

        private void BindEquipmentNavigation(int cardCount)
        {
            equipmentButtons.Clear();
            for (int i = 0; i < cardCount; i++) cards[i].CollectEquipmentButtons(equipmentButtons);

            var scrollbar = scroll.verticalScrollbar;
            foreach (var button in difficultyButtons)
            {
                var navigation = button.navigation;
                navigation.selectOnDown = equipmentButtons.Count > 0 ? equipmentButtons[0] : scrollbar;
                button.navigation = navigation;
            }
            for (int i = 0; i < equipmentButtons.Count; i++)
            {
                equipmentButtons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i == 0 ? difficultyButtons[(int)difficulty] : equipmentButtons[i - 1],
                    selectOnDown = i + 1 < equipmentButtons.Count ? equipmentButtons[i + 1] : null,
                    selectOnRight = scrollbar
                };
            }
        }
    }
}
