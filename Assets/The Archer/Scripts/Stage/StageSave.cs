using MrX.Save;
using MrX.Development;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


namespace MrX
{
    public class StageSave : ISave
    {
        [SerializeField] protected StageSaveData[] stages;
        protected List<StageSaveData> Stages { get; set; }

        [Obsolete]
        [SerializeField] protected int maxReachedStageId;
        [SerializeField] protected int selectedStageId;

        [SerializeField] protected TestingData testingData;

        [SerializeField] protected ItemDropSaveData[] itemDrops;
        [SerializeField] private List<string> developerStageIds;
        private DeveloperToolsSettings developerTools;

        public event UnityAction<int> onSelectedStageChanged;

        public int SelectedStageId => selectedStageId;
        [Obsolete]
        public int MaxReachedStageId => maxReachedStageId;

        public bool IsFirstStageSelected => selectedStageId == 0;

        [Obsolete]
        public bool IsMaxReachedStageSelected => selectedStageId == maxReachedStageId;

        public virtual void Init()
        {
            if(stages == null) stages = new StageSaveData[0];
            Stages = new List<StageSaveData>(stages);
        }

        #region Stage

        public virtual bool IsStageUnlocked(StageData stageData)
        {
            return IsDeveloperStageUnlocked(stageData) || IsCampaignStageUnlocked(stageData);
        }

        internal bool IsCampaignStageUnlocked(StageData stage)
        {
            if (!GetStageSave(stage).IsUnlocked) return false;
            var gate = stage.CampaignUnlockCondition;
            var prerequisite = gate?.ExplicitStage;
            return prerequisite == null || HasClearedThrough(prerequisite, gate.RequiredDifficulty);
        }

        internal void SetDeveloperToolsSettings(DeveloperToolsSettings settings) => developerTools = settings;

        internal bool RecordsAlphaProgress => developerTools != null && developerTools.IsAlphaTest;

        internal bool HasConfiguredAlphaStageAccess => RecordsAlphaProgress && developerTools.alphaUnlockAllStages;

        internal bool HasDeveloperStageUnlocks =>
            HasConfiguredAlphaStageAccess ||
            (developerTools != null && developerTools.IsAvailable && developerStageIds?.Count > 0);

        internal bool IsDeveloperStageUnlocked(StageData stage) =>
            stage != null && !string.IsNullOrEmpty(stage.StageId) &&
            (HasConfiguredAlphaStageAccess ||
                (developerTools != null && developerTools.IsAvailable && developerStageIds?.Contains(stage.StageId) == true));

        internal bool IsDeveloperStageRun(StageData stage, StageDifficulty difficulty, StageDatabase database)
        {
            if (RecordsAlphaProgress) return false;
            if (IsDeveloperStageUnlocked(stage)) return true;
            if (difficulty != StageDifficulty.Nightmare || !HasDeveloperStageUnlocks) return false;
            if (database == null) return true;
            if (!database.MixNightmareRooms || stage?.IsEndless(difficulty) != true) return false;

            foreach (var source in database.Stages)
                if (source != null && source.UsesDifficulties && IsDeveloperStageUnlocked(source) &&
                    !IsCampaignStageUnlocked(source)) return true;
            return false;
        }

        internal bool SetDeveloperStageUnlocked(StageData stage, bool enabled)
        {
            if (stage == null || string.IsNullOrEmpty(stage.StageId) ||
                developerTools == null || !developerTools.IsAvailable || HasConfiguredAlphaStageAccess) return false;
            if (!enabled) return developerStageIds?.Remove(stage.StageId) == true;
            developerStageIds ??= new List<string>();
            if (developerStageIds.Contains(stage.StageId)) return false;
            developerStageIds.Add(stage.StageId);
            return true;
        }

        public virtual void UnlockStage(StageData stageData)
        {
            GetStageSave(stageData).Unlock();
        }

        public virtual bool IsStageCompleted(StageData stageData)
        {
            return GetStageSave(stageData).IsCompleted;
        }

        public virtual void CompleteStage(StageData stageData)
        {
            GetStageSave(stageData).Complete();
        }

        public bool IsDifficultyCompleted(StageData stage, StageDifficulty difficulty) =>
            StageDifficultyTrial.IsValid(difficulty) && GetStageSave(stage).IsDifficultyCompleted(difficulty);

        public bool HasClearedThrough(StageData stage, StageDifficulty difficulty)
        {
            if (!StageDifficultyTrial.IsValid(difficulty)) return false;
            var save = GetStageSave(stage);
            for (int level = 0; level <= (int)difficulty; level++)
            {
                if (!save.IsDifficultyCompleted((StageDifficulty)level)) return false;
            }

            return true;
        }

        public bool CanPlayDifficulty(StageData stage, StageDifficulty difficulty) =>
            stage != null && StageDifficultyTrial.IsValid(difficulty) &&
            (CanPlayCampaignDifficulty(stage, difficulty) ||
                (IsDeveloperStageUnlocked(stage) && (difficulty == StageDifficulty.Basic || stage.UsesDifficulties)));

        internal bool IsJourneyDifficultyVisible(StageData stage, StageDifficulty difficulty) =>
            difficulty != StageDifficulty.Nightmare || stage.CampaignNumber <= 0 ||
            CanPlayDifficulty(stage, difficulty);

        internal bool CanPlayCampaignDifficulty(StageData stage, StageDifficulty difficulty) =>
            stage != null && StageDifficultyTrial.IsValid(difficulty) && IsCampaignStageUnlocked(stage) &&
            (difficulty == StageDifficulty.Basic ||
                (stage.UsesDifficulties && HasClearedThrough(stage, (StageDifficulty)((int)difficulty - 1))));

        public void CompleteDifficulty(StageData stage, StageDifficulty difficulty)
        {
            if (CanPlayCampaignDifficulty(stage, difficulty))
                GetStageSave(stage).CompleteDifficulty(difficulty);
        }

        internal void CompleteRunDifficulty(StageData stage, StageDifficulty difficulty, ContinuePlayingSave run)
        {
            // Alpha tools can open a difficulty directly. Count that win without adding earlier clears.
            if (run.IsAlphaProgressRun && stage != null && run.StageContentId == stage.StageId &&
                run.Difficulty == difficulty && StageDifficultyTrial.IsValid(difficulty) &&
                (difficulty == StageDifficulty.Basic || stage.UsesDifficulties))
            {
                var save = GetStageSave(stage);
                save.Unlock();
                save.CompleteDifficulty(difficulty);
                return;
            }

            CompleteDifficulty(stage, difficulty);
        }

        public int GetBestStars(StageData stage, StageDifficulty difficulty) =>
            stage != null && StageStarRewards.Supports(difficulty) ? GetStageSave(stage).GetBestStars(difficulty) : 0;

        public bool IsStarRewardClaimed(StageData stage, StageDifficulty difficulty, int star) =>
            stage != null && StageStarRewards.Supports(difficulty) && IsStarTier(star) &&
            GetStageSave(stage).IsStarRewardClaimed(difficulty, star);

        internal void RecordStarClear(StageData stage, StageDifficulty difficulty, float hp, float maxHP)
        {
            if (stage == null || !StageStarRewards.Supports(difficulty)) return;
            var save = GetStageSave(stage);
            if (save.IsDifficultyCompleted(difficulty))
                save.RecordStars(difficulty, StageStarRewards.CountStars(hp, maxHP));
        }

        internal bool TryMarkStarRewardClaimed(StageData stage, StageDifficulty difficulty, int star) =>
            stage != null && StageStarRewards.Supports(difficulty) && IsStarTier(star) &&
            GetStageSave(stage).TryMarkStarRewardClaimed(difficulty, star);

        private static bool IsStarTier(int star) => star >= 1 && star <= 3;

        public int GetNightmareBestWave(StageData stage, bool developerStageTest = false) =>
            GetStageSave(stage).GetNightmareBestWave(developerStageTest);
        public int? GetNightmareRecordKills(StageData stage, bool developerStageTest = false) =>
            GetStageSave(stage).GetNightmareRecordKills(developerStageTest);

        public void RecordNightmareResult(StageData stage, int wave, int kills, bool developerStageTest = false) =>
            GetStageSave(stage).RecordNightmareResult(wave, kills, developerStageTest);

        public virtual void IncrementStageAttempts(StageData stageData)
        {
            GetStageSave(stageData).IncrementAttempts();
        }

        public virtual int GetStageAttempts(StageData stageData)
        {
            return GetStageSave(stageData).AttemptsCount;
        }

        protected StageSaveData GetStageSave(StageData stageData)
        {
            for(int i = 0; i < Stages.Count; i++)
            {
                if(stageData.StageId == Stages[i].StageId) return Stages[i];
            }

            var stageSaveData = new StageSaveData(stageData.StageId);
            Stages.Add(stageSaveData);

            return stageSaveData;
        }

        public virtual void SetSelectedStageId(int selectedStageId)
        {
            this.selectedStageId = selectedStageId;

            onSelectedStageChanged?.Invoke(selectedStageId);
        }

        [Obsolete]
        public virtual void SetMaxReachedStageId(int maxReachedStageId)
        {
            this.maxReachedStageId = maxReachedStageId;
        }

        #endregion 

        public virtual void SetTestingData(int stageId, int roomId, int waveId)
        {
            testingData = new TestingData(stageId, roomId, waveId);
        }

        public virtual void ClearTestingData()
        {
            if (testingData != null) testingData.Clear();
        }

        public virtual TestingData GetTestingData()
        {
            if (testingData == null) return null;
            if (testingData.IsActive) return testingData;
            return null;
        }

        public virtual bool HasDroppedBefore(ItemDropSaveData itemSaveData)
        {
            if (itemDrops == null) return false;

            for (int i = 0; i < itemDrops.Length; i++)
            {
                if (itemDrops[i] == itemSaveData) return true;
            }

            return false;
        }

        public virtual void AddDropData(List<ItemDropSaveData> newItemDrops)
        {
            List<ItemDropSaveData> itemDropsList;
            if (itemDrops == null)
            {
                itemDropsList = new List<ItemDropSaveData>();
            }
            else
            {
                itemDropsList = new List<ItemDropSaveData>(itemDrops);
            }

            itemDropsList.AddRange(newItemDrops);

            itemDrops = itemDropsList.ToArray();
        }

        public virtual void Flush()
        {
            stages = Stages.ToArray();
        }

        [System.Serializable]
        public class TestingData
        {
            [SerializeField] protected int stageId = -1;
            [SerializeField] protected int roomId = -1;
            [SerializeField] protected int waveId = -1;
            [SerializeField] protected bool isActive = false;

            public int StageId => stageId;
            public int RoomId => roomId;
            public int WaveId => waveId;
            public bool IsActive => isActive;

            public TestingData(int stageId, int roomId, int waveId)
            {
                this.stageId = stageId;
                this.roomId = roomId;
                this.waveId = waveId;

                isActive = true;
            }

            public virtual void Clear()
            {
                stageId = -1;
                roomId = -1;
                waveId = -1;
                isActive = false;
            }
        }

        [System.Serializable]
        public class ItemDropSaveData
        {
            [SerializeField] protected int stageId;
            [SerializeField] protected int roomId;
            [SerializeField] protected int waveId;
            [SerializeField] protected string itemId;
            [SerializeField] private int equipmentRollSeed;

            public string ItemId => itemId;
            internal int EquipmentRollSeed => equipmentRollSeed;

            public ItemDropSaveData(int stageId, int roomId, int waveId, string itemId, int equipmentRollSeed = 0)
            {
                this.itemId = itemId;
                this.stageId = stageId;
                this.roomId = roomId;
                this.waveId = waveId;
                this.equipmentRollSeed = equipmentRollSeed;
            }

            public static bool operator ==(ItemDropSaveData first, ItemDropSaveData second) => first.Equals(second);
            public static bool operator !=(ItemDropSaveData first, ItemDropSaveData second) => !first.Equals(second);

            public override bool Equals(object obj)
            {
                if (obj is ItemDropSaveData item)
                {
                    return item.itemId == itemId &&
                        item.stageId == stageId &&
                        item.waveId == waveId &&
                        item.roomId == roomId;
                }

                return false;
            }

            public override int GetHashCode()
            {
                return $"{itemId}{stageId}{roomId}{waveId}".GetHashCode();
            }
        }

        [System.Serializable]
        public class StageSaveData
        {
            [SerializeField] protected string stageId;
            [SerializeField] protected bool isUnlocked = false;
            [SerializeField] protected bool isCompleted = false;
            [SerializeField] protected int attemptsCount = 0;
            [SerializeField] private int completedDifficultyMask;
            [SerializeField] private int bestStarsByDifficulty;
            [SerializeField] private int claimedStarRewards;
            [SerializeField] private int nightmareBestWave;
            [SerializeField] private int nightmareRecordKills;
            [SerializeField] private bool hasNightmareRecordKills;
            [SerializeField] private int developerNightmareBestWave;
            [SerializeField] private int developerNightmareRecordKills;
            [SerializeField] private bool hasDeveloperNightmareRecordKills;

            public string StageId => stageId;
            public bool IsUnlocked => isUnlocked;
            public bool IsCompleted => isCompleted;
            public int AttemptsCount => attemptsCount;
            internal int GetNightmareBestWave(bool developerStageTest) => developerStageTest ? developerNightmareBestWave : nightmareBestWave;
            internal int? GetNightmareRecordKills(bool developerStageTest) => developerStageTest
                ? hasDeveloperNightmareRecordKills ? developerNightmareRecordKills : (int?)null
                : hasNightmareRecordKills ? nightmareRecordKills : (int?)null;

            internal void RecordNightmareResult(int wave, int kills, bool developerStageTest)
            {
                if (developerStageTest)
                    RecordNightmareResult(wave, kills, ref developerNightmareBestWave, ref developerNightmareRecordKills,
                        ref hasDeveloperNightmareRecordKills);
                else
                    RecordNightmareResult(wave, kills, ref nightmareBestWave, ref nightmareRecordKills, ref hasNightmareRecordKills);
            }

            private static void RecordNightmareResult(int wave, int kills, ref int bestWave, ref int recordKills, ref bool hasRecordKills)
            {
                if (wave < bestWave) return;
                if (wave == bestWave && hasRecordKills && kills <= recordKills) return;

                bestWave = wave;
                recordKills = Mathf.Max(0, kills);
                hasRecordKills = true;
            }

            public StageSaveData(string stageId)
            {
                this.stageId = stageId;
            }

            public void Unlock()
            {
                isUnlocked = true;
            }

            public void Complete()
            {
                isCompleted = true;
            }

            public bool IsDifficultyCompleted(StageDifficulty difficulty) => difficulty == StageDifficulty.Basic
                ? isCompleted
                : (completedDifficultyMask & (1 << (int)difficulty)) != 0;

            public void CompleteDifficulty(StageDifficulty difficulty)
            {
                if (difficulty == StageDifficulty.Basic) Complete();
                else completedDifficultyMask |= 1 << (int)difficulty;
            }

            internal int GetBestStars(StageDifficulty difficulty)
            {
                int savedStars = (bestStarsByDifficulty >> (2 * (int)difficulty)) & 3;
                // A clear saved before stars were added proves the first milestone only.
                return IsDifficultyCompleted(difficulty) ? Mathf.Max(1, savedStars) : 0;
            }

            internal void RecordStars(StageDifficulty difficulty, int stars)
            {
                if (stars <= GetBestStars(difficulty)) return;
                int offset = 2 * (int)difficulty;
                bestStarsByDifficulty = (bestStarsByDifficulty & ~(3 << offset)) | (stars << offset);
            }

            internal bool IsStarRewardClaimed(StageDifficulty difficulty, int star) =>
                (claimedStarRewards & StarClaimBit(difficulty, star)) != 0;

            internal bool TryMarkStarRewardClaimed(StageDifficulty difficulty, int star)
            {
                if (!IsDifficultyCompleted(difficulty) || IsStarRewardClaimed(difficulty, star)) return false;
                claimedStarRewards |= StarClaimBit(difficulty, star);
                return true;
            }

            private static int StarClaimBit(StageDifficulty difficulty, int star) =>
                1 << (3 * (int)difficulty + star - 1);
            
            public void IncrementAttempts()
            {
                attemptsCount++;
            }
        }
    }
}
