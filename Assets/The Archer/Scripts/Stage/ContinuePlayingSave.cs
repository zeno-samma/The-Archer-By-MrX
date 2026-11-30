using MrX.Save;
using UnityEngine;

namespace MrX
{
    public class ContinuePlayingSave : ISave
    {
        [SerializeField] private string runToken;
        public string RunToken => string.IsNullOrEmpty(runToken) ? runToken = System.Guid.NewGuid().ToString("N") : runToken;
        [SerializeField] private string stageContentId;
        public string StageContentId => stageContentId;
        public void RememberStage(string contentId) { stageContentId = contentId; }
        [SerializeField] private StageDifficulty difficulty;
        public StageDifficulty Difficulty => difficulty;
        [SerializeField] private int stageLayoutRevision;
        public int StageLayoutRevision => stageLayoutRevision;
        [SerializeField] private bool endlessRun;
        [SerializeField] private int endlessCycle;
        [SerializeField] private int endlessWaveOffset;
        [SerializeField] private int lastEndlessWavePaid;
        [SerializeField] private int endlessWavesCleared;
        [SerializeField] private int nightmareKills;
        public bool IsEndlessRun => endlessRun;
        public int EndlessCycle => endlessCycle;
        public int EndlessWaveOffset => endlessWaveOffset;
        public int LastEndlessWavePaid => lastEndlessWavePaid;
        public int EndlessWavesCleared => endlessWavesCleared;
        public int NightmareKills => nightmareKills;

        public void RecordNightmareEnemyDefeat()
        {
            if (difficulty == StageDifficulty.Nightmare && nightmareKills < int.MaxValue)
                nightmareKills++;
        }

        public void RememberRun(StageData stage, StageDifficulty runDifficulty, int? layoutRevision = null)
        {
            RememberStage(stage.StageId);
            difficulty = runDifficulty;
            stageLayoutRevision = layoutRevision ?? stage.LayoutRevision;
            if (!HasUnfinishedStageData) endlessRun = stage.IsEndless(runDifficulty);
        }

        public void AdvanceEndlessCycle(int waveCount)
        {
            endlessCycle++;
            endlessWaveOffset += waveCount;
            ActiveRoomId = 0;
            ActiveWaveId = 0;
            KilledAllEnemies = false;
        }

        public void MarkEndlessWavePaid(int waveNumber) => lastEndlessWavePaid = waveNumber;
        public void RecordEndlessWaveCleared(int waveNumber) => endlessWavesCleared = Mathf.Max(endlessWavesCleared, waveNumber);
        [SerializeField] protected bool hasUnfinishedStageData;
        public bool HasUnfinishedStageData { get => hasUnfinishedStageData; protected set => hasUnfinishedStageData = value; }

        [SerializeField] protected int[] shuffledRoomIndices;
        [SerializeField] protected ArrayWrapper[] shuffledWavesIndices;

        [SerializeField] protected int activeRoomId;
        [SerializeField] protected int activeWaveId;
        [SerializeField] private bool waveRewardsPaid;
        [SerializeField] private int achievementRoomWatermark;
        public int AchievementRoomWatermark { get => achievementRoomWatermark; set => achievementRoomWatermark = value; }

        [SerializeField] protected int xpLevel;
        [SerializeField] protected float xp;

        [SerializeField] protected float hp;

        [SerializeField] protected bool killedAllEnemies;
        [SerializeField] protected int revivedTimes;

        [SerializeField] protected int rerollsCount;

        [SerializeField] protected StageSave.ItemDropSaveData[] pickedUpItems;

        public int[] ShuffledRoomIndices => shuffledRoomIndices;
        public ArrayWrapper[] ShuffledWaveIndices => shuffledWavesIndices;
        public StageSave.ItemDropSaveData[] PickedUpItems => pickedUpItems;

        public int ActiveRoomId
        {
            get => activeRoomId;
            set
            {
                if (activeRoomId != value) waveRewardsPaid = false;
                activeRoomId = value;
            }
        }

        public int ActiveWaveId
        {
            get => activeWaveId;
            set
            {
                if (activeWaveId != value) waveRewardsPaid = false;
                activeWaveId = value;
            }
        }

        internal bool WaveRewardsPaid => waveRewardsPaid;
        internal void MarkWaveRewardsPaid() => waveRewardsPaid = true;

        public int XPLevel { get => xpLevel; set => xpLevel = value; }
        public float XP { get => xp; set => xp = value; }

        public float HP { get => hp; set => hp = value; }

        public bool KilledAllEnemies { get => killedAllEnemies; set => killedAllEnemies = value; }
        public int RevivedTimes { get => revivedTimes; set => revivedTimes = value; }

        public int RerollsCount { get => rerollsCount; set => rerollsCount = value; }

        public virtual void Flush()
        {

        }

        public virtual void Enable()
        {
            HasUnfinishedStageData = true;
        }

        public virtual void SaveShuffleData(int[] shuffledRoomIndices, ArrayWrapper[] shuffledWavesIndices)
        {
            this.shuffledRoomIndices = shuffledRoomIndices;
            this.shuffledWavesIndices = shuffledWavesIndices;
        }

        public virtual void SavePickedUpItems(StageSave.ItemDropSaveData[] pickedUpItems)
        {
            this.pickedUpItems = pickedUpItems;
        }

        public virtual void Disable()
        {
            runToken = null;
            stageContentId = null;
            difficulty = StageDifficulty.Basic;
            stageLayoutRevision = 0;
            endlessRun = false;
            endlessCycle = 0;
            endlessWaveOffset = 0;
            lastEndlessWavePaid = 0;
            endlessWavesCleared = 0;
            nightmareKills = 0;
            HasUnfinishedStageData = false;

            ActiveRoomId = 0;
            ActiveWaveId = 0;
            waveRewardsPaid = false;
            achievementRoomWatermark = 0;

            XPLevel = 0;
            XP = 0;
            HP = 0;

            killedAllEnemies = false;
            revivedTimes = 0;
            rerollsCount = 0;
        }

        [System.Serializable]
        public class ArrayWrapper
        {
            [SerializeField] protected int[] array;
            public virtual int this[int index] => array[index];

            public virtual int Length => array.Length;

            public static implicit operator ArrayWrapper(int[] array)
            {
                return new ArrayWrapper { array = array };
            }
        }
    }
}
