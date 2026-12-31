using UnityEngine;

namespace MrX
{
    [System.Serializable]
    [UnlockCondition("Clear Stage Through Difficulty")]
    public class ClearStageThroughDifficultyCondition : StageUnlockCondition
    {
        private enum CampaignDifficulty { [InspectorName("Basic · X-1 Cơ bản")] Basic = 0, [InspectorName("Intermediate · X-2 Trung bình")] Intermediate = 1, [InspectorName("Hard · X-3 Khó")] Hard = 2, [InspectorName("Nightmare · Ác Mộng")] Nightmare = 3 }

        [InspectorName("Xét ải ngay trước"), Tooltip("Bật thì dùng ải đứng trước trong danh sách và bỏ qua ô Stage.")]
        [SerializeField] private bool usePreviousStage = true;
        [InspectorName("Ải phải thắng")]
        [SerializeField] private StageData stage;
        [InspectorName("Độ khó phải thắng")]
        [SerializeField] private CampaignDifficulty requiredDifficulty = CampaignDifficulty.Hard;

        public StageDifficulty RequiredDifficulty => (StageDifficulty)requiredDifficulty;
        internal StageData ExplicitStage => usePreviousStage ? null : stage;

        public ClearStageThroughDifficultyCondition() { }

        public ClearStageThroughDifficultyCondition(StageData previousStage, StageDifficulty difficulty)
        {
            usePreviousStage = false;
            stage = previousStage;
            requiredDifficulty = (CampaignDifficulty)difficulty;
        }

        public StageData GetRequiredStage(StageDatabase database, int stageIndex)
        {
            if (stageIndex <= 0 || stageIndex >= database.StagesAmount) return null;
            if (usePreviousStage) return database.GetStageData(stageIndex - 1);

            int targetIndex = System.Array.IndexOf(database.Stages, stage);
            return targetIndex >= 0 && targetIndex < stageIndex ? stage : null;
        }

        public override bool IsMet(StageDatabase database, int stageIndex, StageSave stageSave)
        {
            var requiredStage = GetRequiredStage(database, stageIndex);
            return requiredStage != null && stageSave.HasClearedThrough(requiredStage, RequiredDifficulty);
        }

        public string GetDescription(StageDatabase database, int stageIndex)
        {
            var requiredStage = GetRequiredStage(database, stageIndex);
            if (requiredStage != null && requiredStage.CampaignNumber > 0)
                return $"Clear {requiredStage.GetCampaignCode(RequiredDifficulty)} to unlock.";
            return requiredStage == null
                ? "This stage has an invalid difficulty requirement."
                : $"Clear {requiredStage.StageName} on {RequiredDifficulty} to unlock.";
        }
    }
}
