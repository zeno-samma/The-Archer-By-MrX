using System;
using System.Linq;
using MrX.GiftCodes;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    /// <summary>Checks the rules of a gift code and the authored list without touching a player save.</summary>
    public static class GiftCodeVerification
    {
        private const string Version = "1.0.9";
        private static readonly DateTime Start = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime End = new DateTime(2027, 1, 31, 12, 30, 0, DateTimeKind.Utc);
        private static int checks;

        [MenuItem("Tools/MrX Studio/Gift Code/Run Logic Checks")]
        private static void Run() => Debug.Log(Verify());

        public static string Verify()
        {
            checks = 0;
            var database = Resources.Load<GiftCodeDatabase>(GiftCodeDatabase.ResourcePath);
            Require(database != null, "The database must load from Resources.");
            var problems = GiftCodeDatabaseEditor.FindProblems(database);
            Require(problems.Count == 0, string.Join("\n", problems));
            VerifyTyping();
            VerifyTime();
            VerifyUses();
            VerifyAudience();
            VerifyInspector();
            return $"Gift code: {checks} isolated checks passed. No player save modified.";
        }

        private static void VerifyTyping()
        {
            Require(GiftCodeDatabase.Normalize(" hero-Test 01\n") == "HEROTEST01", "Case, spaces and dashes must not matter.");
            Require(GiftCodeDatabase.Normalize(null) == "" && GiftCodeDatabase.Normalize("  - ") == "", "An empty box is not a code.");
            var off = Create("{\"code\":\"HERO\",\"enabled\":false,\"hasEnd\":false}");
            Expect(off, "HERO", Start, GiftCodeStatus.Unknown, "A disabled code must look unknown.");
            Expect(Create("{\"code\":\"\",\"hasEnd\":false}"), "", Start, GiftCodeStatus.Unknown, "A blank code must never match.");
            var on = Create("{\"code\":\"he-ro\",\"hasEnd\":false}");
            Expect(on, "HERO", Start, GiftCodeStatus.Success, "A code authored with dashes must match.");
            Expect(on, "HERO1", Start, GiftCodeStatus.Unknown, "Only the whole code matches.");
        }

        private static void VerifyTime()
        {
            var dated = Create("{\"code\":\"TIME\",\"hasStart\":true,\"startsAt\":{\"day\":10,\"month\":1,\"year\":2027},\"hasEnd\":true," +
                "\"endsAt\":{\"day\":31,\"month\":1,\"year\":2027,\"hour\":12,\"minute\":30}}");
            Expect(dated, "TIME", Start.AddSeconds(-1), GiftCodeStatus.NotStarted, "Closed one second before the start.");
            Expect(dated, "TIME", Start, GiftCodeStatus.Success, "Open at the start.");
            Expect(dated, "TIME", End.AddSeconds(-1), GiftCodeStatus.Success, "Open one second before the end.");
            Expect(dated, "TIME", End, GiftCodeStatus.Expired, "Closed at the end.");
            Expect(dated, "TIME", TrustedClock.Unconfirmed, GiftCodeStatus.NotStarted, "An unconfirmed clock opens nothing.");
            Require(GiftCodeRedeemer.Evaluate(dated, new GiftCodeSave(), "TIME", End, 1, Version).Time == End, "The player must see when the code ended.");

            var impossible = Create("{\"code\":\"TIME\",\"hasEnd\":true,\"endsAt\":{\"day\":30,\"month\":2,\"year\":2027}}");
            Expect(impossible, "TIME", Start, GiftCodeStatus.Unknown, "A date that does not exist must close the code.");
            Expect(Create("{\"code\":\"TIME\",\"hasEnd\":false}"), "TIME", Start.AddYears(20), GiftCodeStatus.Success, "No end means no end.");
        }

        private static void VerifyUses()
        {
            var twice = Create("{\"code\":\"TWICE\",\"hasEnd\":false,\"usesPerPlayer\":2}");
            var save = new GiftCodeSave();
            save.Record(twice.Codes[0], Start);
            Expect(twice, "TWICE", Start, GiftCodeStatus.Success, "The second use is allowed.", save);
            save.Record(twice.Codes[0], Start);
            save = JsonUtility.FromJson<GiftCodeSave>(JsonUtility.ToJson(save));
            Expect(twice, "TWICE", Start.AddYears(1), GiftCodeStatus.AlreadyUsed, "The third use is refused forever, also after reloading.", save);

            var daily = Create("{\"code\":\"DAILY\",\"hasEnd\":false,\"usesPerPlayer\":1,\"repeat\":1}");
            save = new GiftCodeSave();
            var evening = new DateTime(2027, 1, 10, 23, 59, 59, DateTimeKind.Utc);
            save.Record(daily.Codes[0], evening);
            Expect(daily, "DAILY", evening, GiftCodeStatus.UsedToday, "One use per day.", save);
            Require(GiftCodeRedeemer.Evaluate(daily, save, "DAILY", evening, 1, Version).Time == evening.AddSeconds(1), "The next use opens at 00:00 UTC.");
            Expect(daily, "DAILY", evening.AddSeconds(1), GiftCodeStatus.Success, "A new day opens the code again.", save);
            save.Record(daily.Codes[0], evening.AddSeconds(1));
            Expect(daily, "DAILY", evening.AddSeconds(1), GiftCodeStatus.UsedToday, "The new day counts on its own.", save);
            Expect(daily, "DAILY", evening, GiftCodeStatus.UsedToday, "An earlier day must not open it again.", save);

            var unlimited = Create("{\"code\":\"FREE\",\"hasEnd\":false,\"usesPerPlayer\":0}");
            save = new GiftCodeSave();
            for (int i = 0; i < 5; i++) save.Record(unlimited.Codes[0], Start);
            Expect(unlimited, "FREE", Start, GiftCodeStatus.Success, "Zero means unlimited.", save);

            var grouped = Create("{\"code\":\"ALPHA\",\"hasEnd\":false,\"group\":\"kol\"},{\"code\":\"BETA\",\"hasEnd\":false,\"group\":\" kol \"},{\"code\":\"GAMMA\",\"hasEnd\":false}");
            save = new GiftCodeSave();
            save.Record(grouped.Codes[0], Start);
            Expect(grouped, "BETA", Start, GiftCodeStatus.GroupUsed, "One code per group.", save);
            Expect(grouped, "ALPHA", Start, GiftCodeStatus.AlreadyUsed, "The used code reports itself.", save);
            Expect(grouped, "GAMMA", Start, GiftCodeStatus.Success, "Other codes are not affected.", save);
        }

        private static void VerifyAudience()
        {
            var levels = Create("{\"code\":\"LEVEL\",\"hasEnd\":false,\"minimumAccountLevel\":10,\"maximumAccountLevel\":20}");
            Expect(levels, "LEVEL", Start, GiftCodeStatus.LevelTooLow, "Level 9 is too low.", level: 9);
            Expect(levels, "LEVEL", Start, GiftCodeStatus.Success, "Level 10 is allowed.", level: 10);
            Expect(levels, "LEVEL", Start, GiftCodeStatus.Success, "Level 20 is allowed.", level: 20);
            Expect(levels, "LEVEL", Start, GiftCodeStatus.LevelTooHigh, "Level 21 is too high.", level: 21);

            Expect(Create("{\"code\":\"BUILD\",\"hasEnd\":false,\"versions\":[\"1.0.8\",\" 1.0.9 \"]}"), "BUILD", Start, GiftCodeStatus.Success, "A listed version is allowed.");
            Expect(Create("{\"code\":\"BUILD\",\"hasEnd\":false,\"versions\":[\"1.0.8\"]}"), "BUILD", Start, GiftCodeStatus.WrongVersion, "Another version is refused.");
            Expect(Create("{\"code\":\"BUILD\",\"hasEnd\":false,\"versions\":[\"\"]}"), "BUILD", Start, GiftCodeStatus.Success, "A blank row means every version.");
        }

        private static void VerifyInspector()
        {
            var broken = Create("{\"code\":\"AB\",\"hasEnd\":false},{\"code\":\"QUÀ1\",\"hasEnd\":false},{\"code\":\"SAME\",\"hasEnd\":false},{\"code\":\"sa-me\",\"hasEnd\":false}," +
                "{\"code\":\"MONEY\",\"hasEnd\":false,\"rewards\":[{\"kind\":0,\"currencyId\":\"golds\",\"amount\":1}]},{\"code\":\"HEROES\",\"hasEnd\":false,\"rewards\":[{\"kind\":4,\"amount\":1}]}");
            var problems = GiftCodeDatabaseEditor.FindProblems(broken);
            foreach (string expected in new[] { "AB: mã cần", "QUÀ1: mã chỉ", "SAME: bị trùng", "SAME: chưa có món quà", "MONEY: món quà 0: không có loại tiền", "HEROES: món quà 0: chưa chọn hero" })
                Require(problems.Any(problem => problem.StartsWith(expected)), $"The Inspector must report \"{expected}\".");
        }

        private static GiftCodeDatabase Create(string codes)
        {
            var database = ScriptableObject.CreateInstance<GiftCodeDatabase>();
            database.hideFlags = HideFlags.HideAndDontSave;
            JsonUtility.FromJsonOverwrite($"{{\"codes\":[{codes}]}}", database);
            return database;
        }

        private static void Expect(GiftCodeDatabase database, string code, DateTime now, GiftCodeStatus expected, string message, GiftCodeSave save = null, int level = 1)
        {
            var actual = GiftCodeRedeemer.Evaluate(database, save ?? new GiftCodeSave(), code, now, level, Version).Status;
            Require(actual == expected, $"{message} Expected {expected}, got {actual}.");
        }

        private static void Require(bool condition, string message)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
