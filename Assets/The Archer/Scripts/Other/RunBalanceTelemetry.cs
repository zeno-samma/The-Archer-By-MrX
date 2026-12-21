#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
using System;
using System.Globalization;
using System.IO;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Save;
using UnityEngine;

namespace MrX
{
    public static partial class RunTelemetry
    {
        public const string RunSummaryFileName = "run_summary_v2.csv";
        public const string BossWaveFileName = "boss_wave_v1.csv";
        public const string LegacyRunSummaryFileName = "run_summary_v1.csv";
        public const string LegacyRunSummaryHeader =
            "RunId;StageId;StageName;Difficulty;Resumed;Trial;Outcome;ActiveSec;Room;Wave;Gold;Gems;AccountXp";
        public const string RunSummaryHeader =
            LegacyRunSummaryHeader + ";Equipment;HeroShards";
        public const string BossWaveHeader =
            "RunId;StageId;StageName;Difficulty;Resumed;Trial;Outcome;Room;Wave;Cycle;Bosses;ActiveSec;PlayerDamage;PlayerMaxHp;BossHpMultiplier;BossDamageMultiplier;Equipment";

        private sealed class BalanceRun
        {
            public string Prefix;
            public string Equipment;
            public SortedDictionary<string, int> StartingHeroShards;
            public int Room;
            public int Wave;
        }

        private static BalanceRun balanceRun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBalanceTelemetry()
        {
            balanceRun = null;
            activeRoom = activeWave = null;
            UnbindPlayerHealthbar(playerHealthbar);
            runId = null;
        }

        internal static void BeginBalanceRun(string id, StageData stage, StageDifficulty difficulty, bool resumed, bool trial)
        {
            balanceRun = null;
            activeRoom = activeWave = null;
            if (!Enabled) return;
            runId = id;
#if UNITY_EDITOR
            trial |= !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(SerializationHelper.VerificationDirectoryKey, ""));
#endif
            balanceRun = new BalanceRun
            {
                Prefix = string.Join(";", id, CsvCell(stage.StageId), CsvCell(stage.StageName),
                    difficulty.ToString(), resumed ? "1" : "0", trial ? "1" : "0"),
                Equipment = CaptureEquipment(),
                StartingHeroShards = CaptureHeroShards()
            };
        }

        private static string CaptureEquipment()
        {
            var armory = GameController.ArmoryManager;
            if (armory == null) return string.Empty;
            var items = new List<string>();
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                if (slot == EquipmentSlot.SecondRing) continue;
                var item = armory.GetEquippedItemSave(slot);
                if (item != null) items.Add(FormattableString.Invariant($"{item.Id}:{item.Level + 1}"));
            }
            return string.Join("|", items);
        }

        private static SortedDictionary<string, int> CaptureHeroShards()
        {
            var armory = GameController.ArmoryManager;
            var heroes = armory?.GetAllHeroDataList();
            if (heroes == null) return null;

            var amounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var hero in heroes)
                if (hero && !string.IsNullOrEmpty(hero.Id))
                    amounts[hero.Id] = Math.Max(0, armory.GetHeroSave(hero.Id)?.Shards ?? 0);
            return amounts;
        }

        private static string FormatHeroShardGains(SortedDictionary<string, int> startingAmounts,
            SortedDictionary<string, int> finalAmounts)
        {
            if (startingAmounts == null || finalAmounts == null) return "-";

            var gains = new List<string>();
            foreach (var entry in finalAmounts)
            {
                startingAmounts.TryGetValue(entry.Key, out int start);
                int earned = entry.Value - start;
                if (earned > 0)
                    gains.Add(FormattableString.Invariant($"{Uri.EscapeDataString(entry.Key)}:{earned}"));
            }
            return string.Join("|", gains);
        }

        internal static void EndBalanceRun(string outcome, double activeSeconds, int gold, int gems, int accountXp)
        {
            if (outcome == "Loss") FailRoom();
            if (balanceRun == null) return;
            var run = balanceRun;
            if (activeWave != null) CompleteWave("Interrupted");
            balanceRun = null;
            string heroShards = FormatHeroShardGains(run.StartingHeroShards, CaptureHeroShards());
            AppendBalanceRow(RunSummaryFileName, RunSummaryHeader, run.Prefix + ";" +
                FormattableString.Invariant($"{outcome};{Math.Max(0d, activeSeconds):0.###};{run.Room};{run.Wave};{gold};{gems};{accountXp};{run.Equipment};{heroShards}"));
        }

        private static void WriteBossWave(RoomSample sample, string outcome)
        {
            if (balanceRun == null || string.IsNullOrEmpty(sample.BossTypes)) return;
            float maxHp = playerHealthbar != null ? playerHealthbar.MaxHP : sample.MaxHP;
            AppendBalanceRow(BossWaveFileName, BossWaveHeader, balanceRun.Prefix + ";" +
                FormattableString.Invariant($"{outcome};{sample.RoomNumber};{sample.WaveNumber};{sample.NightmareCycle};{CsvCell(sample.BossTypes)};{Mathf.Max(0, Time.time - sample.StartedAt):0.###};{sample.DamageTaken:0.###};{maxHp:0.###};{sample.BossHpMultiplier:0.###};{sample.BossDamageMultiplier:0.###};{balanceRun.Equipment}"));
        }

        private static string CsvCell(string value) =>
            (value ?? string.Empty).Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ');

        private static void AppendBalanceRow(string fileName, string header, string row)
        {
            try
            {
                string path = SerializationHelper.GetPersistentFilePath(fileName);
                bool hasData = File.Exists(path) && new FileInfo(path).Length > 0;
                File.AppendAllText(path, hasData ? row + "\n" : header + "\n" + row + "\n");
            }
            catch (IOException error)
            {
                Debug.LogWarning($"[RunTelemetry] {fileName}: {error.Message}");
            }
            catch (UnauthorizedAccessException error)
            {
                Debug.LogWarning($"[RunTelemetry] {fileName}: {error.Message}");
            }
        }
    }
}
#endif
