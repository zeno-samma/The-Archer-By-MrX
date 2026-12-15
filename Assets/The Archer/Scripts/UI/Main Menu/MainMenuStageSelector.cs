using TMPro;
using UnityEngine;

namespace MrX.UI
{
    public class MainMenuStageSelector : HorizontalSelector<MainMenuStageIcon>
    {
        [Space]
        [SerializeField] protected TMP_Text stageNameText;
        [SerializeField] protected TMP_Text stageNumberText;
        [SerializeField] private GameObject editorStagePreview;
        [SerializeField] private GameObject starTrack;
        [SerializeField] private GameObject[] earnedStars;
        [SerializeField] private string campaignLabel = "Stage {0}";

        protected MainMenuStagesPageBehavior Page { get; set; }

        protected StageDatabase stageDatabase;
        protected StageSave stageSave;

        public override int SelectedId => stageSave.SelectedStageId;

        public void Init(MainMenuStagesPageBehavior page)
        {
            if (editorStagePreview) editorStagePreview.SetActive(false);
            Page = page;

            stageDatabase = page.StageDatabase;
            stageSave = page.StageSave;

            stageSave.onSelectedStageChanged += InitStage;

            CurrentSelectable = SpawnSelectable(stageSave.SelectedStageId);

            InitStage(stageSave.SelectedStageId);
        }

        public virtual void InitStage(int stageId)
        {
            var stage = stageDatabase.GetStageData(stageId);
            if (stage == null)
            {
                Debug.LogError($"Stage with ID {stageSave.SelectedStageId} not found in the database.");
                return;
            }

            stageNameText.text = stage.StageName;
            RefreshStageNumber(stage, stageId, Page.SelectedDifficulty);

            CurrentSelectable.SetIcon(stage.StageImage, !stageSave.IsStageUnlocked(stage));
        }

        internal void RefreshStageNumber(StageData stage, int index, StageDifficulty difficulty)
        {
            stageNumberText.text = stage.CampaignNumber > 0
                ? string.Format(campaignLabel, stage.GetCampaignCode(difficulty))
                : $"Stage {index + 1}";
            if (starTrack && stageSave != null)
            {
                starTrack.SetActive(StageStarRewards.Supports(difficulty));
                int best = stageSave.GetBestStars(stage, difficulty);
                for (int i = 0; i < earnedStars.Length; i++)
                    if (earnedStars[i]) earnedStars[i].SetActive(i < best);
            }
            if (stageSave != null) InitButtons();
        }

        protected override bool IsLeftAvailable() => TryGetAdjacentEntry(-1, out _, out _);

        protected override bool IsRightAvailable() => TryGetAdjacentEntry(1, out _, out _);

        private bool TryGetAdjacentEntry(int step, out int index, out StageDifficulty difficulty)
        {
            index = 0;
            difficulty = StageDifficulty.Basic;
            if (Page == null || stageSave == null || Page.ContinuePlayingSave.HasUnfinishedStageData) return false;

            index = SelectedId;
            var stage = stageDatabase.GetStageData(index);
            var adjacentDifficulty = Page.SelectedDifficulty + step;
            if (stage.CampaignNumber > 0 && StageDifficultyTrial.IsValid(adjacentDifficulty) &&
                stageSave.IsJourneyDifficultyVisible(stage, adjacentDifficulty))
            {
                difficulty = adjacentDifficulty;
                return true;
            }

            index += step;
            if (index < 0 || index >= stageDatabase.StagesAmount) return false;
            var target = stageDatabase.GetStageData(index);
            if (step < 0 && target.CampaignNumber > 0)
                difficulty = stageSave.IsJourneyDifficultyVisible(target, StageDifficulty.Nightmare)
                    ? StageDifficulty.Nightmare
                    : StageDifficulty.Hard;
            return true;
        }

        protected override void OnLeftButtonClicked() => MoveEntry(-1);

        protected override void OnRightButtonClicked() => MoveEntry(1);

        private void MoveEntry(int step)
        {
            if (!TryGetAdjacentEntry(step, out int index, out var difficulty) || !Page.CanNavigateEntries) return;

            if (index == SelectedId || !selectablesParent.gameObject.activeInHierarchy)
                GameController.AudioManager.PlayButtonClick();
            else if (step < 0) base.OnLeftButtonClicked();
            else base.OnRightButtonClicked();

            Page.SelectStageEntry(index, stageDatabase.GetStageData(index).CampaignNumber > 0 ? difficulty : null);
        }

        protected override MainMenuStageIcon SpawnSelectable(int stageId) => selectablesPool.GetEntity();

        protected virtual void OnDestroy()
        {
            if (GameController.InputManager != null) UnsubscribeFromInputEvents();

            if (stageSave != null) stageSave.onSelectedStageChanged -= InitStage;
        }
    }
}
