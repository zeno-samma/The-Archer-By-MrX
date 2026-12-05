using System;
using MrX.Combat;
using MrX.Enemy;
using MrX.Save;
using UnityEngine;

namespace MrX
{
    public enum WuxingElement
    {
        [InspectorName("Không hệ (None)")]
        None = 0,
        [InspectorName("Kim (Metal)")]
        Metal = 1,
        [InspectorName("Mộc (Wood)")]
        Wood = 2,
        [InspectorName("Thổ (Earth)")]
        Earth = 3,
        [InspectorName("Thủy (Water)")]
        Water = 4,
        [InspectorName("Hỏa (Fire)")]
        Fire = 5
    }

    [Serializable]
    public sealed class WuxingLoadoutSave : ISave
    {
        [SerializeField] private WuxingElement main = WuxingElement.Metal;

        public WuxingElement Element => WuxingEncounter.IsElement(main) ? main : WuxingElement.Metal;

        public static WuxingLoadoutSave Load() => GameController.SaveManager.GetSave<WuxingLoadoutSave>("Wuxing Loadout");

        public bool TrySet(WuxingElement element)
        {
            if (!WuxingEncounter.IsElement(element) || element == Element) return false;

            main = element;
            GameController.SaveManager.Save();
            GameController.ArmoryManager?.OnWuxingSealChanged();
            return true;
        }

        public void Flush() { }
    }

    [Serializable]
    internal sealed class WuxingRunState
    {
        [SerializeField] internal WuxingElement main;
        [SerializeField] internal WuxingElement boss;
        [SerializeField] internal bool confirmed;

        public void ResetWave()
        {
            boss = WuxingElement.None;
            confirmed = false;
        }
    }

    public static class WuxingEncounter
    {
        private static WuxingRunState run;
        private static (float countering, float countered)? damagePercents;
        private static int enemyElementSeed;
        private static bool hasBoss;
        private static EnemyType bossType;
        private static int bossSpawnIndex;
        private static EnemyType? partnerBossType;

        public static WuxingElement CombatElement => run?.main ?? WuxingElement.None;
        public static WuxingElement BossElement => hasBoss ? run.boss : WuxingElement.None;
        public static bool IsPreviewing => hasBoss && !run.confirmed;

        internal static bool IsElement(WuxingElement element) => (int)element >= (int)WuxingElement.Metal &&
            (int)element <= (int)WuxingElement.Fire;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void EndRun()
        {
            EndEncounter();
            run = null;
            damagePercents = null;
            enemyElementSeed = 0;
        }

        internal static void BeginRun(ContinuePlayingSave save, PcCharacterBaseStats characterBaseStats)
        {
            EndEncounter();
            run = save.Wuxing;
            damagePercents = characterBaseStats != null
                ? (characterBaseStats.CounteringDamagePercent, characterBaseStats.CounteredDamagePercent)
                : null;
            enemyElementSeed = Guid.TryParse(save.RunToken, out var runId) ? runId.GetHashCode() : 0;
            if (!save.HasUnfinishedStageData) run.ResetWave();
            if (!save.HasUnfinishedStageData || !IsElement(run.main))
                run.main = WuxingLoadoutSave.Load().Element;
        }

        internal static void EndEncounter()
        {
            hasBoss = false;
            partnerBossType = null;
        }

        internal static void BeginEncounter(EnemyType type, int spawnIndex, bool showPreview, EnemyType? partner)
        {
            hasBoss = true;
            bossType = type;
            bossSpawnIndex = spawnIndex;
            partnerBossType = partner;

            if (!IsElement(run.boss))
            {
                run.boss = RollElement();
                run.confirmed = !showPreview;
                SaveCheckpoint();
            }
            else if (!showPreview && !run.confirmed)
            {
                run.confirmed = true;
                SaveCheckpoint();
            }
        }

        public static void ConfirmPreview()
        {
            if (!IsPreviewing) return;
            run.confirmed = true;
            SaveCheckpoint();
        }

        private static void SaveCheckpoint()
        {
            if (GameController.SaveManager is SaveManager saveManager)
                saveManager.SaveGameplayCheckpoint();
        }

        internal static WuxingElement GetEnemyElement(EnemyData enemy, int waveSpawnIndex)
        {
            if (hasBoss && enemy.IsBoss &&
                (waveSpawnIndex == bossSpawnIndex && enemy.EnemyType == bossType ||
                 waveSpawnIndex < 0 && enemy.EnemyType == partnerBossType))
                return BossElement;

            var room = StageController.Room;
            if (run == null || room == null || waveSpawnIndex < 0) return RollElement();

            // Keep each authored enemy's roll stable when its wave is restored from a checkpoint.
            int seed = unchecked(enemyElementSeed ^ StageController.EndlessWaveOffset * 16777619 ^
                StageController.CurrentRoomIndex * 73856093 ^ room.CurrentWaveIndex * 19349663 ^ waveSpawnIndex * 83492791);
            return (WuxingElement)new System.Random(seed).Next((int)WuxingElement.Metal, (int)WuxingElement.Fire + 1);
        }

        private static WuxingElement RollElement() =>
            (WuxingElement)UnityEngine.Random.Range((int)WuxingElement.Metal, (int)WuxingElement.Fire + 1);

        public static float GetDamageMultiplier(WuxingElement attackElement, WuxingElement defendingElement)
        {
            if (!IsElement(attackElement) || !IsElement(defendingElement)) return 1f;
            if (Overcomes(attackElement) == defendingElement)
                return 1f + (damagePercents?.countering ?? PcCharacterBaseStats.DefaultCounteringDamagePercent) / 100f;
            if (Overcomes(defendingElement) == attackElement)
                return 1f + (damagePercents?.countered ?? PcCharacterBaseStats.DefaultCounteredDamagePercent) / 100f;
            return 1f;
        }

        private static WuxingElement Overcomes(WuxingElement element) =>
            element == WuxingElement.Fire ? WuxingElement.Metal : (WuxingElement)((int)element + 1);
    }
}
