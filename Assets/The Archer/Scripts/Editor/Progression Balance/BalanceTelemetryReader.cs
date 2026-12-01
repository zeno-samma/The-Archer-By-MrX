using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MrX.Save;

namespace MrX.EditorTools
{
    internal static class BalanceTelemetryReader
    {
        internal sealed class Run
        {
            public StageDifficulty Difficulty;
            public string StageId;
            public bool Trial;
            public bool Won;
            public double Seconds;
            public double Gold;
            public double Gems;
            public double Xp;
            public IReadOnlyDictionary<string, int> HeroShards;
        }

        internal sealed class Boss
        {
            public StageDifficulty Difficulty;
            public string StageId;
            public string Types;
            public string Equipment;
            public bool Trial;
            public bool Cleared;
            public int Room;
            public int Wave;
            public int Cycle;
            public double Seconds;
            public double Damage;
            public double MaxHp;
            public double HpFactor;
            public double DamageFactor;
        }

        internal static string BossKey(IEnumerable<string> names) =>
            string.Join("|", names.OrderBy(name => name, StringComparer.Ordinal));

        internal static string DefaultDirectory => SerializationHelper.persistentDataPath;

        internal static bool TryReadRuns(string folder, out List<Run> runs, out string error) =>
            TryReadRuns(folder, out runs, out _, out error);

        internal static bool TryReadRuns(string folder, out List<Run> runs, out int ignored, out string error)
        {
            var current = new List<Run>();
            runs = new List<Run>();
            var runIds = new HashSet<string>(StringComparer.Ordinal);
            ignored = ReadRunFile(folder, current, runIds, hasShards: true, out string currentError);
            ignored += ReadRunFile(folder, runs, runIds, hasShards: false, out string previousError);
            runs.AddRange(current);
            error = JoinErrors(currentError, previousError);
            return error == null;
        }

        internal static bool TryReadBosses(string folder, out List<Boss> bosses, out int ignored, out string error)
        {
            bosses = new List<Boss>();
            ignored = 0;
            error = null;

            try
            {
                var waveIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (string[] cells in ReadRows(folder, RunTelemetry.BossWaveFileName, RunTelemetry.BossWaveHeader))
                {
                    if (cells.Length != 17 || !ReadContext(cells, out var difficulty) ||
                        (cells[6] != "Cleared" && cells[6] != "Failed") ||
                        !int.TryParse(cells[7], out int room) || room < 1 || !int.TryParse(cells[8], out int wave) || wave < 1 ||
                        !int.TryParse(cells[9], out int cycle) || cycle < 0 || string.IsNullOrEmpty(cells[10]) ||
                        !Number(cells[11], out double seconds) || seconds < 0 || !Number(cells[12], out double damage) || damage < 0 ||
                        !Number(cells[13], out double maxHp) || !Number(cells[14], out double hp) ||
                        !Number(cells[15], out double attack) || !waveIds.Add(cells[0] + ";" + room + ";" + wave + ";" + cycle))
                    {
                        ignored++;
                        continue;
                    }
                    bosses.Add(new Boss { StageId = cells[1], Difficulty = difficulty, Trial = cells[5] == "1",
                        Cleared = cells[6] == "Cleared", Room = room, Wave = wave, Cycle = cycle,
                        Types = BossKey(cells[10].Split('|')), Seconds = seconds, Damage = damage, MaxHp = maxHp,
                        HpFactor = hp, DamageFactor = attack, Equipment = cells[16] });
                }
                return true;
            }
            catch (Exception exception) when (IsReadError(exception))
            {
                error = exception.Message;
                return false;
            }
        }

        private static bool IsReadError(Exception exception) => exception is IOException || exception is InvalidDataException ||
            exception is UnauthorizedAccessException || exception is ArgumentException;

        private static string JoinErrors(string current, string previous) => current == null ? previous :
            previous == null ? current : current + Environment.NewLine + previous;

        private static int ReadRunFile(string folder, List<Run> runs, HashSet<string> runIds, bool hasShards, out string error)
        {
            int ignored = 0;
            error = null;
            var rows = hasShards
                ? ReadRows(folder, RunTelemetry.RunSummaryFileName, RunTelemetry.RunSummaryHeader)
                : ReadRows(folder, RunTelemetry.LegacyRunSummaryFileName, RunTelemetry.LegacyRunSummaryHeader + ";Equipment",
                    RunTelemetry.LegacyRunSummaryHeader);
            try
            {
                foreach (string[] cells in rows)
                {
                    if (cells.Length == 0 || !ReadContext(cells, out var difficulty) ||
                        (cells[6] != "Win" && cells[6] != "Loss") || !Number(cells[7], out double seconds) || seconds <= 0 ||
                        !Number(cells[10], out double gold) || !Number(cells[11], out double gems) ||
                        !Number(cells[12], out double xp) || xp < 0 ||
                        !TryReadShards(hasShards ? cells[14] : "-", out var shards) || !runIds.Add(cells[0]))
                    {
                        ignored++;
                        continue;
                    }
                    runs.Add(new Run { StageId = cells[1], Difficulty = difficulty, Trial = cells[5] == "1",
                        Won = cells[6] == "Win", Seconds = seconds, Gold = gold, Gems = gems, Xp = xp, HeroShards = shards });
                }
            }
            catch (Exception exception) when (IsReadError(exception))
            {
                error = exception.Message;
            }
            return ignored;
        }

        private static bool TryReadShards(string column, out IReadOnlyDictionary<string, int> shards)
        {
            shards = null;
            if (column == "-") return true;

            var values = new Dictionary<string, int>(StringComparer.Ordinal);
            if (column.Length > 0)
                foreach (string entry in column.Split('|'))
                {
                    int separator = entry.IndexOf(':');
                    if (separator <= 0 || !int.TryParse(entry.Substring(separator + 1), NumberStyles.None,
                        CultureInfo.InvariantCulture, out int count) || count <= 0 ||
                        !values.TryAdd(Uri.UnescapeDataString(entry.Substring(0, separator)), count))
                        return false;
                }
            shards = values;
            return true;
        }

        private static IEnumerable<string[]> ReadRows(string directory, string file, string header, string legacyHeader = null)
        {
            string path = Path.Combine(directory, file);
            if (!File.Exists(path)) yield break;
            using var reader = new StreamReader(path);
            string actual = reader.ReadLine();
            if (actual != header && (legacyHeader == null || actual != legacyHeader))
                throw new InvalidDataException($"Header không khớp trong {file}.");
            int columns = actual.Count(c => c == ';') + 1;
            while (reader.ReadLine() is string row)
            {
                if (row.Length == 0) continue;
                string[] cells = row.Split(';');
                yield return cells.Length == columns ? cells : Array.Empty<string>();
            }
        }

        private static bool ReadContext(string[] cells, out StageDifficulty difficulty) =>
            Enum.TryParse(cells[3], out difficulty) && Enum.IsDefined(typeof(StageDifficulty), difficulty) &&
            !string.IsNullOrEmpty(cells[0]) && !string.IsNullOrEmpty(cells[1]) &&
            cells[4] == "0" && (cells[5] == "0" || cells[5] == "1");

        private static bool Number(string text, out double value) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
