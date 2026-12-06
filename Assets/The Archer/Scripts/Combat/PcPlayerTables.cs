using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;

namespace MrX.Combat
{
    /// <summary>Literal rows from attrib_level.txt and attrib_route.txt.</summary>
    public sealed class PcPlayerTables
    {
        private static readonly string[] levelColumns =
        {
            "LEVEL", "EXP_UPGRADE", "POTENTIAL", "STRENGTH", "DEXTERITY", "VITALITY", "ENERGY",
            "FIGHT_SKILL_POINT", "LIFE", "MANA", "STAMINA", "LUCK", "GATHER", "MAKE", "SPEED_WALK",
            "SPEED_RUN", "ATTACK_SPEED", "CAST_SPEED", "ATTACK_RATE", "DEFENCE", "DAMAGE_PHYSICS",
            "DAMAGE_MAGIC", "RESIST_METAL", "RESIST_WOOD", "RESIST_WATER", "RESIST_FIRE", "RESIST_EARTH",
            "RESIST_CONQUER", "RESIST_BE_CONQUER", "MOVESPEED_ADDP", "BASE_AWARD_EXP", "BASE_ANGERATK",
            "PRODUCTIVITY", "MAX_CARRY_MONEY"
        };

        private static readonly string[] routeColumns =
        {
            "FACTION", "ROUTE", "STRENGTH_2_DAMAGE_PHYSICS", "DEXTERITY_2_ATTACK_RATE", "DEXTERITY_2_DEFENCE",
            "DEXTERITY_2_DAMAGE_PHYSICS", "VITALITY_2_LIFE", "ENERGY_2_MANA", "ENERGY_2_DAMAGE_MAGIC",
            "POTENTIAL_STRENGTH", "POTENTIAL_DEXTERITY", "POTENTIAL_VITALITY", "POTENTIAL_ENERGY"
        };

        private readonly Dictionary<int, LevelRow> levels;
        private readonly Dictionary<(int faction, int route), RouteRow> routes;

        private PcPlayerTables(Dictionary<int, LevelRow> levels, Dictionary<(int, int), RouteRow> routes)
        {
            this.levels = levels;
            this.routes = routes;
        }

        public int LevelCount => levels.Count;
        public int RouteCount => routes.Count;

        public LevelRow GetLevel(int level) => levels.TryGetValue(level, out var row)
            ? row : throw new KeyNotFoundException($"No PC player level {level}.");

        public RouteRow GetRoute(int faction, int route) => routes.TryGetValue((faction, route), out var row)
            ? row : throw new KeyNotFoundException($"No PC player route {faction}/{route}.");

        public static PcPlayerTables Parse(string levelText, string routeText)
        {
            var levels = ReadLevels(levelText);
            var routes = new Dictionary<(int, int), RouteRow>();
            foreach (var raw in ReadRows(routeText, "attrib_route.txt", routeColumns))
            {
                var row = new RouteRow(raw);
                if (row.Faction < 0 || row.Route < 0 || !routes.TryAdd((row.Faction, row.Route), row))
                    throw new FormatException($"attrib_route.txt has an invalid or duplicate route {row.Faction}/{row.Route}.");
            }

            return new PcPlayerTables(levels, routes);
        }

        internal static Dictionary<int, LevelRow> ReadLevels(string levelText)
        {
            var levels = new Dictionary<int, LevelRow>();
            foreach (var raw in ReadRows(levelText, "attrib_level.txt", levelColumns))
            {
                var row = new LevelRow(raw);
                if (row.Level < 1 || !levels.TryAdd(row.Level, row))
                    throw new FormatException($"attrib_level.txt has an invalid or duplicate level {row.Level}.");
            }

            return levels;
        }

        internal static (int strength, int dexterity, int vitality, int energy) AllocatePotential(
            int unspent, int strength, int dexterity, int vitality, int energy)
        {
            if (unspent < 0) throw new ArgumentOutOfRangeException(nameof(unspent));

            double total = (double)strength + dexterity + vitality + energy;
            if (total == 0) return default;

            // autopotential.lua floors each share independently and leaves unassigned points.
            return ((int)Math.Floor(unspent * (strength / total)), (int)Math.Floor(unspent * (dexterity / total)),
                (int)Math.Floor(unspent * (vitality / total)), (int)Math.Floor(unspent * (energy / total)));
        }

        private static IEnumerable<Dictionary<string, decimal>> ReadRows(string text, string file, string[] required)
        {
            using var reader = new StringReader(text ?? throw new ArgumentNullException(nameof(text)));
            var header = reader.ReadLine()?.TrimStart('\uFEFF').Split('\t');
            if (header == null) throw new FormatException($"{file} has no header.");

            var columns = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in header)
            {
                if (string.IsNullOrWhiteSpace(name) || !columns.Add(name))
                    throw new FormatException($"{file} has an empty or duplicate column '{name}'.");
            }

            foreach (string name in required)
            {
                if (!columns.Contains(name)) throw new FormatException($"{file} is missing column {name}.");
            }

            int lineNumber = 1;
            bool foundRow = false;
            while (reader.ReadLine() is { } line)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cells = line.Split('\t');
                if (cells.Length != header.Length)
                    throw new FormatException($"{file} line {lineNumber} has {cells.Length} columns. Expected {header.Length}.");

                var row = new Dictionary<string, decimal>(header.Length, StringComparer.Ordinal);
                for (int i = 0; i < header.Length; i++)
                {
                    string name = header[i];
                    NumberStyles style = NumberStyles.Integer;
                    if (name == "RESIST_CONQUER" || name == "RESIST_BE_CONQUER") style |= NumberStyles.AllowDecimalPoint;
                    if (!decimal.TryParse(cells[i], style, CultureInfo.InvariantCulture, out decimal value))
                        throw new FormatException($"{file} line {lineNumber}, column {name}, has an invalid value '{cells[i]}'.");
                    row.Add(name, value);
                }

                foundRow = true;
                yield return row;
            }

            if (!foundRow) throw new FormatException($"{file} has no rows.");
        }

        public sealed class LevelRow
        {
            internal LevelRow(Dictionary<string, decimal> raw)
            {
                RawValues = new ReadOnlyDictionary<string, decimal>(raw);
            }

            public IReadOnlyDictionary<string, decimal> RawValues { get; }
            public int Level => ReadInt("LEVEL");
            public long ExperienceToNextLevel => (long)RawValues["EXP_UPGRADE"];
            public int PotentialPoints => ReadInt("POTENTIAL");
            public int SkillPoints => ReadInt("FIGHT_SKILL_POINT");
            public int Strength => ReadInt("STRENGTH");
            public int Dexterity => ReadInt("DEXTERITY");
            public int Vitality => ReadInt("VITALITY");
            public int Energy => ReadInt("ENERGY");
            public int HitPoints => ReadInt("LIFE");
            public int Mana => ReadInt("MANA");
            public int Stamina => ReadInt("STAMINA");
            public int Accuracy => ReadInt("ATTACK_RATE");
            public int Defence => ReadInt("DEFENCE");
            public int PhysicalDamage => ReadInt("DAMAGE_PHYSICS");
            public int MagicDamage => ReadInt("DAMAGE_MAGIC");

            private int ReadInt(string column) => (int)RawValues[column];
        }

        public sealed class RouteRow
        {
            internal RouteRow(Dictionary<string, decimal> raw)
            {
                RawValues = new ReadOnlyDictionary<string, decimal>(raw);
            }

            public IReadOnlyDictionary<string, decimal> RawValues { get; }
            public int Faction => ReadInt("FACTION");
            public int Route => ReadInt("ROUTE");
            public int StrengthToPhysicalDamage => ReadInt("STRENGTH_2_DAMAGE_PHYSICS");
            public int DexterityToAccuracy => ReadInt("DEXTERITY_2_ATTACK_RATE");
            public int DexterityToDefence => ReadInt("DEXTERITY_2_DEFENCE");
            public int DexterityToPhysicalDamage => ReadInt("DEXTERITY_2_DAMAGE_PHYSICS");
            public int VitalityToHitPoints => ReadInt("VITALITY_2_LIFE");
            public int EnergyToMana => ReadInt("ENERGY_2_MANA");
            public int EnergyToMagicDamage => ReadInt("ENERGY_2_DAMAGE_MAGIC");

            public (int strength, int dexterity, int vitality, int energy) AllocatePotential(int unspent) =>
                PcPlayerTables.AllocatePotential(unspent, ReadInt("POTENTIAL_STRENGTH"), ReadInt("POTENTIAL_DEXTERITY"),
                    ReadInt("POTENTIAL_VITALITY"), ReadInt("POTENTIAL_ENERGY"));

            private int ReadInt(string column) => (int)RawValues[column];
        }
    }
}
