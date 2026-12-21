using System;
using System.Linq;
using System.Text.RegularExpressions;
using MrX.Abilities;
using MrX.Localization;
using MrX.Save;
using MrX.UI;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class LanguageVerification
    {
        private static readonly Regex placeholder = new Regex(@"\{(\d+)(?::loc)?\}");

        private static readonly string[] legacyCodes = { "es", "pt", "fr" };

        public static string Verify()
        {
            var table = Resources.Load<MenuTranslations>("Menu Translations");
            Require(table != null && table.latinFont != null, "Missing translation table or font");
            Require(MenuLanguage.Codes.SequenceEqual(new[] { "en", "vi" }), "Only English and Vietnamese should be selectable");
            VerifyLanguageSettings(table);
            VerifyPicker("MainMenu_Android");
            VerifyPicker("MainMenu_PC");

            var translationCodes = MenuLanguage.Codes.Where(code => code != "en").Concat(legacyCodes).ToArray();

            foreach (var entry in table.entries)
            {
                Require(!string.IsNullOrWhiteSpace(entry.english) && !string.IsNullOrWhiteSpace(entry.vietnamese),
                    "Missing English or Vietnamese: " + entry.english);
                var sourceArguments = Arguments(entry.english);
                foreach (string code in translationCodes)
                {
                    string translated = entry.Get(code);
                    if (!string.IsNullOrWhiteSpace(translated))
                        Require(sourceArguments.SequenceEqual(Arguments(translated)), "Wrong placeholders: " + entry.english + " (" + code + ")");
                }
            }

            foreach (char character in LanguageAuthoring.GetVietnameseGlyphs(table))
                Require(table.latinFont.HasCharacter(character), "Vietnamese font is missing: " + character);

            Require(table.Translate("START", "vi") == "BẮT ĐẦU", "Static menu label");
            Require(table.Translate("Stage 3", "vi") == "Màn 3", "Dynamic menu label");
            Require(table.Translate("Intermediate\nLocked", "vi") == "Trung bình\nĐã khóa", "Multiline difficulty label");
            string stats = table.Translate("<size=120%><b>Combat</b></size>\nAttack Damage: <b>50</b>\n\n<size=120%><b>Survival</b></size>\n", "vi");
            var statLines = stats.Split('\n');
            Require(statLines.Length == 5 && statLines[0] == "<size=120%><b>Chiến đấu</b></size>" &&
                statLines[1].EndsWith(": <b>50</b>") && statLines[2] == "" &&
                statLines[3] == "<size=120%><b>Sinh tồn</b></size>", "Rich-text stat groups keep translation and spacing");
            Require(table.Translate("Clear Secrets Pyramid on Hard to unlock.", "vi") == "Vượt Kim tự tháp bí ẩn ở mức Khó để mở khóa.", "Localized stage name inside unlock message");
            Require(table.Translate("1984", "vi") == "1984", "Numeric values remain intact");
            Require(table.Translate("Unknown Item Name", "vi") == "Unknown Item Name", "Unknown contents use English");
            foreach (string code in legacyCodes)
            {
                var untranslated = table.entries.FirstOrDefault(entry =>
                    string.IsNullOrWhiteSpace(entry.Get(code)) && !placeholder.IsMatch(entry.english));
                if (untranslated != null)
                    Require(table.Translate(untranslated.english, code) == untranslated.english, "Incomplete locales use English");
            }
            Require(table.Translate("Intermediate\nLocked", "en") == "Intermediate\nLocked", "English rendering preserves source layout");

            var stages = AssetDatabase.LoadAssetAtPath<StageDatabase>("Assets/The Archer/Scriptables/Stages/Stage Database.asset");
            foreach (var stage in stages.Stages)
            {
                VerifyVietnamese(table, stage.StageName);
                VerifyVietnamese(table, stage.StageObjective);
            }

            var abilities = AssetDatabase.LoadAssetAtPath<AbilitiesDatabase>("Assets/The Archer/Scriptables/Abilities/Abilities Database.asset");
            for (int i = 0; i < abilities.AbilitiesCount; i++)
            {
                var ability = abilities.GetAbility(i);
                VerifyVietnamese(table, ability.Title);
                VerifyVietnamese(table, ability.Description);
            }

            return $"Verified EN/VI pickers, legacy saves, {table.entries.Count} translations, {abilities.AbilitiesCount} abilities and {stages.StagesAmount} stages.";
        }

        private static void VerifyLanguageSettings(MenuTranslations table)
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Language save checks require Edit Mode");
            var unsupported = legacyCodes.Concat(new[] { "unknown", "", null }).ToArray();
            try
            {
                foreach (string saved in MenuLanguage.Codes.Concat(unsupported))
                {
                    var saves = new MemorySaves();
                    saves.Settings.code = saved;
                    MenuLanguage.Reset();
                    MenuLanguage.Initialize(saves, table);
                    string expected = saved == "vi" ? "vi" : "en";
                    Require(MenuLanguage.Code == expected && saves.Settings.code == expected, "Loaded language: " + saved);
                    Require(MenuLanguage.Text("START") == (expected == "vi" ? "BẮT ĐẦU" : "START"), "Rendered language: " + saved);

                    int changes = 0;
                    MenuLanguage.Changed += () => changes++;
                    foreach (var code in unsupported)
                        Require(!MenuLanguage.Select(code), "Accepted unsupported code: " + code);
                    Require(!MenuLanguage.Select(expected) && saves.Writes == 0 && changes == 0, "Redundant save or event");
                    string next = expected == "en" ? "vi" : "en";
                    Require(MenuLanguage.Select(next) && saves.Settings.code == next && changes == 1 && saves.Writes == 1,
                        "Changing language must save and notify exactly once");
                    MenuLanguage.Reset();
                    MenuLanguage.Initialize(saves, table);
                    Require(MenuLanguage.Code == next && saves.Writes == 1, "Reload changed the selected language");
                }
            }
            finally { MenuLanguage.Reset(); }
        }

        private sealed class MemorySaves : ISaveManager
        {
            public readonly LanguageSave Settings = new LanguageSave();
            public int Writes;
            public T GetSave<T>(string id) where T : ISave, new() => GetSave<T>(id.GetHashCode());
            public T GetSave<T>(int hash) where T : ISave, new()
            {
                Require(hash == "Language Settings".GetHashCode() && typeof(T) == typeof(LanguageSave), "Unexpected save key or type");
                return (T)(ISave)Settings;
            }
            public void Save(bool multithreading = false) => Writes++;
        }

        private static void VerifyPicker(string menu)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/The Archer/Prefabs/UI/Menu Pages/{menu}.prefab");
            Require(prefab != null, "Missing menu: " + menu);
            var pickers = prefab.GetComponentsInChildren<LanguagePicker>(true);
            Require(pickers.Length == 1, "Expected one language picker on " + menu);
            using var picker = new SerializedObject(pickers[0]);
            foreach (var field in new[] { "openButton", "closeButton", "panel", "currentLabel" })
                Require(picker.FindProperty(field).objectReferenceValue != null, "Missing " + field + " on " + menu);

            var choices = picker.FindProperty("choices");
            Require(choices.arraySize == MenuLanguage.Codes.Length, "Wrong button count on " + menu);
            var names = Enumerable.Range(0, choices.arraySize)
                .Select(i => choices.GetArrayElementAtIndex(i).objectReferenceValue?.name).ToArray();
            foreach (string code in MenuLanguage.Codes)
                Require(names.Contains(code), $"Missing {code} button on {menu}");
        }

        private static string[] Arguments(string value) =>
            placeholder.Matches(value).Cast<Match>().Select(token => token.Groups[1].Value).Distinct().OrderBy(value => value).ToArray();

        private static void VerifyVietnamese(MenuTranslations table, string source)
        {
            Require(!string.IsNullOrWhiteSpace(source) && table.Translate(source, "vi") != source, "Missing Vietnamese: " + source);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
