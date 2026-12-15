using System.Collections.Generic;
using UnityEngine;

namespace MrX
{
    [CreateAssetMenu(menuName = "MrX Studio/Stage/Stage Database", fileName = "Stage Database")]
    public class StageDatabase : ScriptableObject
    {
        [SerializeField] protected StageData[] stages;
        [SerializeField] private StageData towerStage;
        public StageData TowerStage => towerStage;

        public static bool IsValidTowerLayout(StageData stage)
        {
            if (stage == null || stage.RoomsCount != 1 || stage.UsesDifficulties) return false;
            var room = stage.GetRoom(0);
            if (room?.Prefabs == null || room.Prefabs.Length == 0 || room.Waves == null || room.Waves.Length == 0)
                return false;

            var types = new HashSet<Enemy.EnemyType>();
            foreach (var wave in room.Waves)
            {
                if (wave?.EnemySpawns == null || wave.EnemySpawns.Count != 1 ||
                    wave.ChestSpawns?.Count > 0 || wave.GroupId != 0) return false;
                var spawn = wave.EnemySpawns[0];
                if (spawn == null || (int)spawn.EnemyType < 100 ||
                    !System.Enum.IsDefined(typeof(Enemy.EnemyType), spawn.EnemyType) || !types.Add(spawn.EnemyType)) return false;
            }
            return true;
        }
        [SerializeField] private bool mixNightmareRooms;
        [SerializeField] private bool nightmareAssault;
        internal bool MixNightmareRooms => mixNightmareRooms;
        internal bool NightmareAssault => nightmareAssault;
        public int StagesAmount => Stages.Length;
        public StageData[] Stages
        {
            get
            {
#if UNITY_EDITOR
                return StageDifficultyTrial.GetStageList(this, stages);
#else
                return stages;
#endif
            }
        }

        [Header("Rewards for winning a run")]
        [SerializeField] private StageClearReward basicClearReward = new StageClearReward(40, 3, 1);
        [SerializeField] private StageClearReward intermediateClearReward = new StageClearReward(60, 5, 2);
        [SerializeField] private StageClearReward hardClearReward = new StageClearReward(80, 7, 3);

        public StageClearReward GetClearReward(StageDifficulty difficulty, int campaignNumber)
        {
            var reward = GetClearReward(difficulty);
            if (reward == null || reward.CommonRunes == 0 || campaignNumber <= 0 ||
                campaignNumber >= Armory.RuneBalanceSettings.FirstBossRuneStage)
                return reward;

            // Never change the shared template. The next campaign may already grant runes.
            return new StageClearReward(reward.HeroCards, reward.Hammers, 0);
        }

        public StageClearReward GetClearReward(StageDifficulty difficulty) => difficulty switch
        {
            StageDifficulty.Basic => basicClearReward,
            StageDifficulty.Intermediate => intermediateClearReward,
            StageDifficulty.Hard => hardClearReward,
            _ => null
        };

#if UNITY_EDITOR
        [Header("Editor Settings")]

        [SerializeField] protected ExperienceData experienceData;
        public ExperienceData ExperienceData => experienceData;

        [Space]
        [SerializeField] protected List<Color> randomGroupColor = new List<Color>();
        [SerializeField] protected List<Sprite> waveIcons = new List<Sprite>();

        [SerializeField, HideInInspector] protected int lastSelectedStageId = -1;
        [SerializeField, HideInInspector] protected int lastSelectedRoomId = -1;
        [SerializeField, HideInInspector] protected int lastSelectedWaveId = -1;

        public virtual Color GetRandomGroupColor(int index)
        {
            if (index < 0 || index >= randomGroupColor.Count)
            {
                return Color.white;
            }
            return randomGroupColor[index];
        }

        public virtual List<Sprite> GetWaveIcons()
        {
            return waveIcons;
        }
#endif

        public virtual StageData GetStageData(int index)
        {
            var activeStages = Stages;
            return activeStages[index % activeStages.Length];
        }

        internal bool TryGetResumeLayout(ContinuePlayingSave run, out int stageIndex, out StageData layout,
            int legacyStageIndex = -1)
        {
            stageIndex = -1;
            layout = null;
            if (run == null || !run.HasUnfinishedStageData || !StageDifficultyTrial.IsValid(run.Difficulty))
                return false;

            var activeStages = Stages;
            if (activeStages == null) return false;
            if (!string.IsNullOrEmpty(run.StageContentId))
            {
                for (int index = 0; index < activeStages.Length; index++)
                {
                    if (activeStages[index] == null || activeStages[index].StageId != run.StageContentId) continue;
                    if (stageIndex >= 0) return false;
                    stageIndex = index;
                }
            }
            else if (run.StageLayoutRevision == 0)
            {
                // The selected stage was the only stage identity in legacy checkpoints.
                stageIndex = legacyStageIndex;
            }

            if (stageIndex < 0 || stageIndex >= activeStages.Length) return false;
            var stage = activeStages[stageIndex];
            if (stage == null || string.IsNullOrEmpty(stage.StageId) ||
                !stage.TryGetRunLayout(run.StageLayoutRevision, out var candidate)) return false;

            var mixedRooms = run.NightmareRooms;
            if (mixedRooms != null)
            {
                if (run.Difficulty != StageDifficulty.Nightmare || !run.IsEndlessRun ||
                    mixedRooms.Cycle != run.EndlessCycle ||
                    run.ActiveWaveId != 0 || run.ActiveRoomId < 0 || run.ActiveRoomId >= mixedRooms.Count ||
                    !mixedRooms.TryResolve(this, out _)) return false;
            }
            else if (!RoomsShuffler.HasValidCheckpoint(candidate, run)) return false;

            layout = candidate;
            return true;
        }
    }
}
