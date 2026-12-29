using MrX.Save;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX
{
    public class ContinuePlayingSave : ISave
    {
        internal const int MaxEnemyScalingLevel = 150;

        [SerializeField] private string runToken;
        public string RunToken => string.IsNullOrEmpty(runToken) ? runToken = System.Guid.NewGuid().ToString("N") : runToken;
        [SerializeField] private string stageContentId;
        public string StageContentId => stageContentId;
        public void RememberStage(string contentId) { stageContentId = contentId; }
        [SerializeField] private StageDifficulty difficulty;
        public StageDifficulty Difficulty => difficulty;
        [SerializeField] private int stageLayoutRevision;
        public int StageLayoutRevision => stageLayoutRevision;
        [SerializeField] private int enemyScalingLevel;
        // Old campaignElapsed measured the whole run. Never charge that time to a boss.
        [SerializeField] private double bossElapsed;
        internal double BossElapsed { get => bossElapsed; set => bossElapsed = value; }

        [Serializable]
        internal sealed class BossCheckpoint
        {
            public int spawnIndex;
            public float healthFraction = 1f;
            public bool enraged;
        }

        [SerializeField] private List<BossCheckpoint> bossCheckpoints;

        internal BossCheckpoint GetBossCheckpoint(int spawnIndex)
        {
            if (spawnIndex < 0) return null;
            bossCheckpoints ??= new List<BossCheckpoint>();
            foreach (var checkpoint in bossCheckpoints)
                if (checkpoint.spawnIndex == spawnIndex) return checkpoint;

            var entry = new BossCheckpoint { spawnIndex = spawnIndex };
            bossCheckpoints.Add(entry);
            return entry;
        }

        internal int EnemyScalingLevel => enemyScalingLevel;
        [SerializeField] private Vector3 campaignEquipmentScale;
        internal Vector3 CampaignEquipmentScale => campaignEquipmentScale.x >= 1f ? campaignEquipmentScale : Vector3.one;
        [SerializeField] private bool endlessRun;
        [SerializeField] private int endlessCycle;
        [SerializeField] private int endlessWaveOffset;
        [SerializeField] private int lastEndlessWavePaid;
        [SerializeField] private int endlessWavesCleared;
        [SerializeField] private int nightmareKills;
        [SerializeField] private bool developerStageTest;
        internal bool IsDeveloperStageTest { get => developerStageTest; set => developerStageTest = value; }
        [SerializeField] private bool towerRun;
        internal bool IsTowerRun { get => towerRun; set => towerRun = value; }
        [SerializeField] private bool alphaProgressRun;
        internal bool IsAlphaProgressRun { get => alphaProgressRun; set => alphaProgressRun = value; }
        [SerializeField] private bool hasNightmareRooms;
        [SerializeField] private bool nightmareAssault;
        internal bool IsNightmareAssault { get => nightmareAssault; set => nightmareAssault = value; }
        [SerializeField] private NightmareRoomPlan nightmareRooms;
        internal NightmareRoomPlan NightmareRooms
        {
            get => hasNightmareRooms ? nightmareRooms : null;
            set
            {
                nightmareRooms = value;
                hasNightmareRooms = value != null;
            }
        }
        [SerializeField] private int runeGoldRemainder;
        [SerializeField] private WuxingRunState wuxing = new WuxingRunState();
        internal WuxingRunState Wuxing => wuxing ??= new WuxingRunState();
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

        internal int AddWaveGoldRuneBonus(int gold, float bonus)
        {
            if (gold <= 0 || bonus <= 0f) return gold;

            const int scale = 10000;
            int rate = Mathf.RoundToInt(Mathf.Clamp01(bonus) * scale);
            long scaledBonus = (long)gold * rate + runeGoldRemainder;
            runeGoldRemainder = (int)(scaledBonus % scale);
            return (int)Math.Min(int.MaxValue, gold + scaledBonus / scale);
        }

        public void RememberRun(StageData stage, StageDifficulty runDifficulty, int? layoutRevision = null)
        {
            RememberStage(stage.StageId);
            difficulty = runDifficulty;
            stageLayoutRevision = layoutRevision ?? stage.LayoutRevision;
            if (!HasUnfinishedStageData) endlessRun = stage.IsEndless(runDifficulty);
        }

        internal int GetOrCaptureEnemyScalingLevel(int accountLevel)
        {
            // Older checkpoints have no snapshot until their first load after the update.
            if (enemyScalingLevel <= 0) enemyScalingLevel = accountLevel;
            enemyScalingLevel = Mathf.Clamp(enemyScalingLevel, 1, MaxEnemyScalingLevel);
            return enemyScalingLevel;
        }

        internal void RememberCampaignEquipmentScale(Vector3 scale) => campaignEquipmentScale = scale;

        public void AdvanceEndlessCycle(int waveCount)
        {
            endlessCycle++;
            endlessWaveOffset += waveCount;
            ActiveRoomId = 0;
            ActiveWaveId = 0;
            ResetWaveCheckpoint();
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
        [SerializeField] private float waveStartMaxHP;
        internal float WaveStartMaxHP => waveStartMaxHP;
        [SerializeField] private float killToHealHPThisWave;
        internal float KillToHealHPThisWave { get => killToHealHPThisWave; set => killToHealHPThisWave = value; }
        [SerializeField] private List<int> resolvedChestIndices;
        [SerializeField] private bool evilChestCheckpointMigrated;
        [SerializeField] private float evilChestMaxHpLoss;
        [SerializeField] private int achievementRoomWatermark;
        public int AchievementRoomWatermark { get => achievementRoomWatermark; set => achievementRoomWatermark = value; }
        [SerializeField] private int dailyEnemyDefeatWatermark;
        [SerializeField] private int dailyBossDefeatWatermark;
        [SerializeField] private bool dailyAchievementTrial;

        internal bool IsDailyAchievementTrial => dailyAchievementTrial;

        internal void MarkDailyAchievementTrial() => dailyAchievementTrial = true;

        internal bool TryAdvanceDailyEnemyDefeats(int defeatedThisLoad)
        {
            if (defeatedThisLoad <= dailyEnemyDefeatWatermark) return false;
            dailyEnemyDefeatWatermark = defeatedThisLoad;
            return true;
        }

        internal bool TryAdvanceDailyBossDefeats(int defeatedThisLoad)
        {
            if (defeatedThisLoad <= dailyBossDefeatWatermark) return false;
            dailyBossDefeatWatermark = defeatedThisLoad;
            return true;
        }

        [SerializeField] protected int xpLevel;
        [SerializeField] protected float xp;

        [SerializeField] protected float hp;
        [SerializeField] private float heroMaxHP;
        [SerializeField] private Player.HeroRunResourceSnapshot heroResources;
        [SerializeField] private Player.HeroSkillProgress heroSkill;
        [SerializeField] private Player.RunSkillProgress runSkills;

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
                if (activeRoomId != value) ResetWaveCheckpoint();
                activeRoomId = value;
            }
        }

        public int ActiveWaveId
        {
            get => activeWaveId;
            set
            {
                if (activeWaveId != value) ResetWaveCheckpoint();
                activeWaveId = value;
            }
        }

        internal bool WaveRewardsPaid => waveRewardsPaid;
        internal void MarkWaveRewardsPaid() => waveRewardsPaid = true;
        internal bool IsWaveRewardPaid(int endlessWave) => endlessWave > 0
            ? endlessWave <= lastEndlessWavePaid
            : WaveRewardsPaid;

        internal void MigrateEvilChestCheckpoint(bool replacesEvilChestEncounter, int endlessWave)
        {
            if (evilChestCheckpointMigrated) return;

            evilChestCheckpointMigrated = true;
            // Chest-only waves marked enemies as defeated before the encounter could finish.
            if (replacesEvilChestEncounter && !IsWaveRewardPaid(endlessWave))
                killedAllEnemies = false;
        }

        internal bool IsChestResolved(int chestIndex) => resolvedChestIndices?.Contains(chestIndex) == true;

        internal void MarkChestResolved(int chestIndex)
        {
            resolvedChestIndices ??= new List<int>();
            if (!resolvedChestIndices.Contains(chestIndex)) resolvedChestIndices.Add(chestIndex);
        }

        internal float EvilChestMaxHpMultiplier => 1f - evilChestMaxHpLoss;

        internal void RecordEvilChestMaxHpPenalty(float lossProportion)
        {
            evilChestMaxHpLoss = 1f - EvilChestMaxHpMultiplier * (1f - lossProportion);
        }

        internal void CaptureWaveStartMaxHP(float maxHP)
        {
            // Resuming a wave keeps its original cap, even if max HP has changed.
            if (waveStartMaxHP <= 0f && maxHP > 0f) waveStartMaxHP = maxHP;
        }

        private void ResetWaveCheckpoint()
        {
            bossElapsed = 0d;
            bossCheckpoints?.Clear();
            killedAllEnemies = false;
            waveRewardsPaid = false;
            waveStartMaxHP = 0f;
            killToHealHPThisWave = 0f;
            dailyEnemyDefeatWatermark = 0;
            dailyBossDefeatWatermark = 0;
            resolvedChestIndices?.Clear();
            wuxing?.ResetWave();
        }

        public int XPLevel { get => xpLevel; set => xpLevel = value; }
        public float XP { get => xp; set => xp = value; }

        public float HP { get => hp; set => hp = value; }
        internal float HeroMaxHP { get => heroMaxHP; set => heroMaxHP = value; }
        internal Player.HeroRunResourceSnapshot HeroResources { get => heroResources; set => heroResources = value; }
        internal Player.HeroSkillProgress HeroSkill { get => heroSkill; set => heroSkill = value; }
        internal Player.RunSkillProgress RunSkills { get => runSkills; set => runSkills = value; }

        public bool KilledAllEnemies { get => killedAllEnemies; set => killedAllEnemies = value; }
        public int RevivedTimes { get => revivedTimes; set => revivedTimes = value; }

        public int RerollsCount { get => rerollsCount; set => rerollsCount = value; }

        public virtual void Flush()
        {

        }

        public virtual void Enable()
        {
            HasUnfinishedStageData = true;
            evilChestCheckpointMigrated = true;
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
            enemyScalingLevel = 0;
            campaignEquipmentScale = default;
            endlessRun = false;
            endlessCycle = 0;
            endlessWaveOffset = 0;
            lastEndlessWavePaid = 0;
            endlessWavesCleared = 0;
            nightmareKills = 0;
            developerStageTest = false;
            towerRun = false;
            alphaProgressRun = false;
            NightmareRooms = null;
            nightmareAssault = false;
            runeGoldRemainder = 0;
            dailyAchievementTrial = false;
            wuxing = new WuxingRunState();
            HasUnfinishedStageData = false;

            ActiveRoomId = 0;
            ActiveWaveId = 0;
            ResetWaveCheckpoint();
            achievementRoomWatermark = 0;
            evilChestCheckpointMigrated = false;
            evilChestMaxHpLoss = 0f;

            XPLevel = 0;
            XP = 0;
            HP = 0;
            heroMaxHP = 0f;
            heroResources = default;
            heroSkill = default;
            runSkills = default;

            revivedTimes = 0;
            rerollsCount = 0;
        }

        [System.Serializable]
        public class ArrayWrapper
        {
            [SerializeField] protected int[] array;
            public virtual int this[int index] => array[index];

            public virtual int Length => array?.Length ?? 0;

            public static implicit operator ArrayWrapper(int[] array)
            {
                return new ArrayWrapper { array = array };
            }
        }
    }
}
