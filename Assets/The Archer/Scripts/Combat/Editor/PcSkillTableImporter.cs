using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace MrX.Combat
{
    public static class PcSkillTableImporter
    {
        private const string SkillTable = "setting/fightskill/skill.txt";
        private const string Settings = "setting/fightskill/skillsetting.ini";
        private const string NormalAttack = "script/fightskill/normal/normalattack.lua";
        private const string NpcSkill = "script/fightskill/normal/npcskill.lua";

        private static readonly Regex LuaComments = new Regex(@"--\[\[.*?\]\]|--[^\r\n]*", RegexOptions.Singleline);
        private static readonly Regex NamedTable = new Regex(@"\b([A-Za-z_]\w*)\s*=\s*\{");
        private static readonly Regex SlotIndex = new Regex(@"^\[(\d+)\]\s*=\s*");

        // Point and percent units shown in script/fightskill/magicdesc.lua. The deadly strike rating stays raw.
        private static readonly Dictionary<string, string> AttributeUnits = new Dictionary<string, string>
        {
            ["appenddamage_p"] = "Percent",
            ["physicsenhance_p"] = "Percent",
            ["physicsdamage_v"] = "Points",
            ["physicsenhance_v"] = "Points",
            ["colddamage_v"] = "Points",
            ["firedamage_v"] = "Points",
            ["lightingdamage_v"] = "Points",
            ["magicdamage_v"] = "Points",
            ["attackrating_v"] = "Points",
            ["attackrating_p"] = "Percent",
            ["ignoredefense_v"] = "Points",
            ["ignoredefense_p"] = "Percent",
            ["skill_deadlystrike_r"] = "RawRating",
        };

        public static PcSkillTable Read(string serverRoot, params int[] skillIds)
        {
            if (skillIds == null || skillIds.Length == 0 || skillIds.Any(id => id <= 0))
                throw new ArgumentException("Provide the positive PC skill IDs to import.", nameof(skillIds));

            string[] lines = File.ReadAllLines(Path.Combine(serverRoot, SkillTable));
            var header = lines[0].Split('\t');
            var columns = header.Select((column, index) => (column, index)).ToDictionary(entry => entry.column, entry => entry.index);

            var selectedIds = new HashSet<int>(skillIds);
            var normalClasses = ReadClasses(serverRoot, NormalAttack);
            var npcClasses = ReadClasses(serverRoot, NpcSkill);
            var rows = new List<PcSkillRow>(selectedIds.Count);
            foreach (string line in lines.Skip(1))
            {
                string[] row = line.Split('\t');
                if (row.Length <= columns["SkillId"] || !int.TryParse(row[columns["SkillId"]], out int id) || !selectedIds.Contains(id)) continue;
                string Column(string name) => row[columns[name]].Trim();
                int Value(string name) => Column(name).Length == 0 ? 0 : Integer(Column(name));
                string name = Column("ClassName");
                string append = Column("AppendDamageP");

                string curveSource = "";
                if (normalClasses.TryGetValue(name, out string body)) curveSource = NormalAttack;
                else if (npcClasses.TryGetValue(name, out body)) curveSource = NpcSkill;

                rows.Add(new PcSkillRow
                {
                    Id = id,
                    Name = Column("SkillName"),
                    ClassName = name,
                    Style = Column("SkillStyle"),
                    Relation = Column("Relation"),
                    AttackRadius = Value("AttackRadius"),
                    IsPhysical = Value("IsPhysical") == 1,
                    IsDamage = Value("IsDamage") == 1,
                    IsMelee = Value("IsMelee") == 1,
                    UsesAttackRating = Value("IsUseAR") == 1,
                    HasAppendDamagePercent = append.Length > 0,
                    AppendDamagePercent = append.Length > 0 ? Integer(append) : 0,
                    SkillCostType = Value("SkillCostType"),
                    CostValue = Value("CostValue"),
                    TimePerCast = Value("TimePerCast"),
                    RequiredLevel = Value("ReqLevel"),
                    MaxLevel = Value("MaxLevel"),
                    Series = Value("Series"),
                    ChildSkillId = Value("ChildSkillId"),
                    HitSkillId = Value("HitSkillId"),
                    CollidSkillId = Value("CollidSkillId"),
                    CurveSource = curveSource,
                    Curves = body != null ? ReadCurves(body) : Array.Empty<PcSkillAttributeCurve>(),
                });
            }

            if (rows.Select(row => row.Id).Distinct().Count() != rows.Count)
                throw new InvalidDataException("Duplicate PC skill IDs in skill.txt.");
            var missing = selectedIds.Except(rows.Select(row => row.Id)).ToArray();
            if (missing.Length > 0)
                throw new InvalidDataException($"PC skill IDs missing from skill.txt: {string.Join(", ", missing)}.");

            return new PcSkillTable
            {
                Limits = ReadLimits(Path.Combine(serverRoot, Settings)),
                Skills = rows.OrderBy(row => row.Id).ToArray(),
            };
        }

        private static PcCombatLimits ReadLimits(string file)
        {
            string section = "";
            var values = new Dictionary<string, string>();
            foreach (string line in File.ReadLines(file))
            {
                string value = line.Trim();
                if (value.StartsWith("[", StringComparison.Ordinal) && value.EndsWith("]", StringComparison.Ordinal))
                    section = value;
                if (section != "[Mix]" && section != "[State]") continue;
                int index = value.IndexOf('=');
                if (index >= 0) values[value.Substring(0, index).Trim()] = value.Substring(index + 1).Trim();
            }

            int Read(string key) => values.TryGetValue(key, out string raw)
                ? Integer(raw)
                : throw new InvalidDataException($"Missing {key} in {Settings}.");

            return new PcCombatLimits
            {
                HitPercentMin = Read("HitPercentMin"),
                HitPercentMax = Read("HitPercentMax"),
                DeadlyStrikeBaseRate = Read("DeadlyStrikeBaseRate"),
                DeadlyStrikeDamagePercent = Read("DeadlyStrikeDamagePercent"),
                DefenceMaxPercent = Read("DefenceMaxPercent"),
                FatallyStrikePercent = Read("FatallyStrikePercent"),
                IgnoreResistMaxPercent = Read("IngoreResistMaxP"),
                AttackFrameMin = Read("AttackFrameMin"),
                AttackFrameMax = Read("AttackFrameMax"),
                CastFrameMin = Read("CastFrameMin"),
                CastFrameMax = Read("CastFrameMax"),
                NpcAttackMotionFrames = Read("NPCAttackMotionFrameFixedNum"),
                SeriesTrimMax = Read("SeriesTrimMax"),
                SeriesTrimParam1 = Read("SeriesTrimParam1"),
                SeriesTrimParam2 = Read("SeriesTrimParam2"),
                SeriesTrimParam3 = Read("SeriesTrimParam3"),
                SeriesTrimParam4 = Read("SeriesTrimParam4"),
                SeriesTrimParam5 = Read("SeriesTrimParam5"),
                ExcessResistParameter = Read("ExcessRisPer"),
                DefenceLevelConstValue = Read("DefenceLevelConstValue"),
                DefenceLevelConstValue2 = Read("DefenceLevelConstValue2"),
                FightPowerIncDamage = Read("FightPowerIncDamage"),
                FightPowerDecDamage = Read("FightPowerDecDamage"),
                WeakDamagePercent = Read("WeakDamagePercent"),
                SlowAllPercent = Read("SlowAllPercent"),
                BurnDamagePercent = Read("BurnDamagePercent"),
            };
        }

        private static Dictionary<string, string> ReadClasses(string root, string relativePath)
        {
            // Field names and curves are ASCII. The input has legacy-encoded comments which are removed before parsing.
            string source = LuaComments.Replace(File.ReadAllText(Path.Combine(root, relativePath)), "");
            var table = Regex.Match(source, @"\blocal\s+tb\s*=\s*\{");
            if (!table.Success) throw new InvalidDataException($"No static class table in {relativePath}.");
            int start = table.Index + table.Length - 1;
            int end = FindTableEnd(source, start);
            return ReadNamedTables(source.Substring(start + 1, end - start - 1));
        }

        private static Dictionary<string, string> ReadNamedTables(string body)
        {
            var result = new Dictionary<string, string>();
            for (var field = NamedTable.Match(body); field.Success;)
            {
                int start = field.Index + field.Length - 1;
                int end = FindTableEnd(body, start);
                result[field.Groups[1].Value] = body.Substring(start + 1, end - start - 1);
                field = NamedTable.Match(body, end + 1);
            }

            return result;
        }

        private static int FindTableEnd(string text, int start)
        {
            int depth = 0;
            char quote = '\0';
            for (int i = start; i < text.Length; i++)
            {
                char token = text[i];
                if (quote != '\0')
                {
                    if (token == '\\') i++;
                    else if (token == quote) quote = '\0';
                }
                else if (token == '\'' || token == '"') quote = token;
                else if (token == '{') depth++;
                else if (token == '}' && --depth == 0) return i;
            }

            throw new InvalidDataException("An unterminated PC skill table was found.");
        }

        private static PcSkillAttributeCurve[] ReadCurves(string body)
        {
            var curves = new List<PcSkillAttributeCurve>();
            foreach (var field in ReadNamedTables(body).OrderBy(field => field.Key, StringComparer.Ordinal))
            {
                if (!AttributeUnits.TryGetValue(field.Key, out string unit)) continue;
                var slots = new Dictionary<int, string>();
                int implicitSlot = 1;
                foreach (string value in Fields(field.Value))
                {
                    var index = SlotIndex.Match(value);
                    if (index.Success)
                        slots[Integer(index.Groups[1].Value)] = value.Substring(index.Length).Trim();
                    else
                        slots[implicitSlot++] = value;
                }

                foreach (var slot in slots.OrderBy(entry => entry.Key))
                {
                    var curve = new PcSkillAttributeCurve { Attribute = field.Key, Slot = slot.Key, Unit = unit };
                    if (slot.Value.StartsWith("{", StringComparison.Ordinal))
                    {
                        curve.Points = Fields(Unwrap(slot.Value)).Select(ReadPoint).ToArray();
                        if (curve.Points.Length < 2 || curve.Points.Zip(curve.Points.Skip(1), (a, b) => b.level < a.level).Any(invalid => invalid))
                            throw new InvalidDataException($"Invalid curve in {field.Key}, slot {slot.Key}.");
                    }
                    else
                    {
                        curve.Constant = Number(slot.Value);
                    }

                    curves.Add(curve);
                }
            }

            return curves.ToArray();
        }

        private static PcNpcCurvePoint ReadPoint(string table)
        {
            string[] fields = Fields(Unwrap(table)).ToArray();
            if (fields.Length < 2 || fields.Length > 3) throw new InvalidDataException($"Invalid skill point {table}.");
            var mode = PcNpcCurveMode.Line;
            if (fields.Length == 3 && (!Enum.TryParse(fields[2].Trim('\'', '"'), out mode) || !Enum.IsDefined(typeof(PcNpcCurveMode), mode)))
                throw new InvalidDataException($"Unknown skill interpolation mode {fields[2]}.");
            return new PcNpcCurvePoint { level = Integer(fields[0]), value = Number(fields[1]), mode = mode };
        }

        private static IEnumerable<string> Fields(string text)
        {
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '{') i = FindTableEnd(text, i);
                else if (text[i] == ',')
                {
                    string item = text.Substring(start, i - start).Trim();
                    if (item.Length > 0) yield return item;
                    start = i + 1;
                }
            }

            string tail = text.Substring(start).Trim();
            if (tail.Length > 0) yield return tail;
        }

        private static string Unwrap(string table)
        {
            if (table.Length < 2 || table[0] != '{' || table[table.Length - 1] != '}')
                throw new InvalidDataException($"Invalid Lua table {table}.");
            return table.Substring(1, table.Length - 2);
        }

        private static int Integer(string value) => int.Parse(value, CultureInfo.InvariantCulture);

        private static double Number(string expression)
        {
            // Only literal values and products such as 45*0.8 are accepted. Lua is never executed.
            double value = 1;
            foreach (string factor in expression.Split('*'))
                value *= double.Parse(factor.Trim(), CultureInfo.InvariantCulture);
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new InvalidDataException($"Invalid Lua skill value {expression}.");
            return value;
        }
    }
}
