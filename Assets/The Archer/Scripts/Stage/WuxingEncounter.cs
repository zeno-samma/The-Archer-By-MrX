using System;
using MrX.Enemy;
using MrX.Save;
using UnityEngine;

namespace MrX
{
    public enum WuxingElement
    {
        None = 0,
        Metal = 1,
        Wood = 2,
        Earth = 3,
        Water = 4,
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
        private static bool hasBoss;
        private static EnemyType bossType;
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
        }

        internal static void BeginRun(ContinuePlayingSave save)
        {
            EndEncounter();
            run = save.Wuxing;
            if (!save.HasUnfinishedStageData) run.ResetWave();
            if (!save.HasUnfinishedStageData || !IsElement(run.main))
                run.main = WuxingLoadoutSave.Load().Element;
        }

        internal static void EndEncounter()
        {
            hasBoss = false;
            partnerBossType = null;
        }

        internal static void BeginEncounter(EnemyType type, bool showPreview) => BeginDuoEncounter(type, showPreview, null);

        internal static void BeginDuoEncounter(EnemyType type, bool showPreview, EnemyType? partner)
        {
            hasBoss = true;
            bossType = type;
            partnerBossType = partner;

            if (!IsElement(run.boss))
            {
                run.boss = (WuxingElement)UnityEngine.Random.Range((int)WuxingElement.Metal, (int)WuxingElement.Fire + 1);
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

        public static float GetBossDamageMultiplier(WuxingElement attackElement, EnemyBehavior enemy)
        {
            var target = enemy?.Data;
            return hasBoss && run.confirmed && target != null && target.IsBoss &&
                (target.EnemyType == bossType || target.EnemyType == partnerBossType)
                ? GetDamageMultiplier(attackElement, BossElement) : 1f;
        }

        public static float GetDamageMultiplier(WuxingElement attackElement, WuxingElement bossElement)
        {
            if (!IsElement(attackElement) || !IsElement(bossElement)) return 1f;
            if (Overcomes(attackElement) == bossElement) return 1.5f;
            if (Overcomes(bossElement) == attackElement) return .75f;
            return 1f;
        }

        private static WuxingElement Overcomes(WuxingElement element) =>
            element == WuxingElement.Fire ? WuxingElement.Metal : (WuxingElement)((int)element + 1);
    }
}
