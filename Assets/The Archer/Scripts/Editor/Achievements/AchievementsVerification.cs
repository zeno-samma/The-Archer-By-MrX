using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MrX.Achievements;
using MrX.Currency;
using MrX.Save;
using MrX.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    // Disposable saves/wallets only. The player's actual save is never reset.
    public static class AchievementsVerification
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tools/MrX Studio/Achievements/Run Logic Checks")]
        private static void RunFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Run);
        public static void Run() { Debug.Log(Verify()); }

        public static string Verify()
        {
            var checks = 0;
            Action<bool, string> check = (ok, message) => { if (!ok) throw new Exception("Achievements: " + message); checks++; };
            var database = ScriptableObject.CreateInstance<AchievementsDatabase>();
            var root = new GameObject("Isolated Achievements Verification") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                check(database.IsValid(out _) && database.achievements.Count == 48, "valid 48 definitions");
                var saves = new MemorySaves(); var wallets = new MemoryCurrencies();
                var manager = root.AddComponent<AchievementsManager>(); manager.Initialize(database, saves, wallets);
                foreach (var category in database.categories) check(manager.GetCategory(category.category).Count == 12, "12 definitions per category");
                check(manager.CompletedCount == 0 && !manager.TryClaim("stage_clears_1") && !manager.TryClaim("missing") && !manager.TryClaim(null), "incomplete/unknown/null claims rejected");
                manager.RecordStageClear("stage-a"); manager.RecordStageClear("stage-a");
                check(manager.GetProgress(AchievementMetric.StagesCleared) == 2 && manager.GetProgress(AchievementMetric.UniqueStages) == 1, "repeat stage increments daily total but not unique count");
                manager.RecordItemOwned("item-a"); manager.RecordItemOwned("item-a");
                check(manager.GetProgress(AchievementMetric.UniqueItems) == 0 && manager.Save.Get(AchievementMetric.UniqueItems) == 1,
                    "existing ownership is lifetime-only");
                var collectEquipment = typeof(AchievementsManager).GetMethod("RecordEquipmentCollected", PrivateInstance);
                collectEquipment.Invoke(manager, new object[] { "item-a" });
                collectEquipment.Invoke(manager, new object[] { "item-a" });
                check(manager.GetProgress(AchievementMetric.UniqueItems) == 1, "daily gear pickups deduplicate already owned equipment");
                check(saves.SaveCalls == 0, "events batch persistence until flush");
                manager.FlushPending(); check(saves.SaveCalls == 1 && manager.enabled, "one flush and rollover remains active off-page");
                var claimable = manager.ClaimableCount;
                var firstReward = database.achievements[0].reward.Amount;
                bool reentered = true;
                wallets.Meta.OnAmountChanged += currency => reentered = manager.TryClaim("unique_stages_1");
                check(manager.TryClaim("stage_clears_1") && !reentered && wallets.Meta.Amount == firstReward && wallets.Gameplay.Amount == 0, "permanent wallet only and reentrant claims blocked");
                check(manager.ClaimableCount == claimable - 1 && manager.CompletedCount == 3, "claim preserves completion and decrements notification count");
                check(!manager.TryClaim("stage_clears_1") && wallets.Meta.Amount == firstReward && saves.SaveCalls == 2, "claim once and persist immediately");
                wallets.HasCurrency = false;
                check(!manager.TryClaim("unique_stages_1") && !manager.IsClaimed("unique_stages_1"), "missing currency does not consume reward");
                wallets.HasCurrency = true; wallets.Meta.Deposit(int.MaxValue - wallets.Meta.Amount);
                check(!manager.TryClaim("unique_stages_1") && !manager.IsClaimed("unique_stages_1"), "wallet overflow does not consume reward");
                manager.Record(AchievementMetric.EnemiesDefeated, long.MaxValue); manager.Record(AchievementMetric.EnemiesDefeated, 1);
                check(manager.GetProgress(AchievementMetric.EnemiesDefeated) == long.MaxValue, "daily counter saturates safely");
                manager.Record(AchievementMetric.BossesDefeated, -1);
                check(manager.GetProgress(AchievementMetric.BossesDefeated) == 0, "negative progress rejected");
                manager.Record(AchievementMetric.UniqueItems, 999);
                check(manager.GetProgress(AchievementMetric.UniqueItems) == 1, "unique counters require stable identities");
                var restored = JsonUtility.FromJson<DailyAchievementsSave>(JsonUtility.ToJson(saves.GetSave<DailyAchievementsSave>("Daily Achievements")));
                var restoredTiers = (AchievementsSave)typeof(DailyAchievementsSave).GetProperty("TierProgress", PrivateInstance).GetValue(restored);
                check(restoredTiers.IsClaimed("stage_clears_1") && !restoredTiers.TryClaim(database.achievements[0]) &&
                    restoredTiers.Get(AchievementMetric.EnemiesDefeated) == long.MaxValue && !manager.Save.IsClaimed("stage_clears_1"),
                    "JSON preserves long counters and daily claim flags independently from lifetime records");
                check(!restoredTiers.RecordUnique(AchievementMetric.UniqueItems, "item-a") &&
                    restoredTiers.RecordUnique(AchievementMetric.UniqueItems, "item-b"), "daily unique IDs survive reload");
                foreach (AchievementMetric metric in Enum.GetValues(typeof(AchievementMetric)))
                    if (metric != AchievementMetric.UniqueItems && metric != AchievementMetric.UniqueStages) manager.Record(metric, 10000);
                int expectedCompleted = 0, expectedClaimable = 0;
                foreach (var category in database.categories)
                {
                    int completed = 0, available = 0;
                    foreach (var definition in manager.GetCategory(category.category))
                        if (manager.IsComplete(definition)) { completed++; if (!manager.IsClaimed(definition.id)) available++; }
                    var summary = manager.GetSummary(category.category);
                    check(summary.completed == completed && summary.claimable == available, "cached category summary matches source data");
                    expectedCompleted += completed; expectedClaimable += available;
                }
                check(manager.CompletedCount == expectedCompleted && manager.ClaimableCount == expectedClaimable, "cached global summary matches categories");
                var asset = Resources.Load<AchievementsDatabase>(AchievementsDatabase.ResourcePath);
                check(asset != null && asset.IsValid(out _) && asset.slotSprite != null && asset.slotSprite.border.sqrMagnitude > 0 && asset.font != null, "real configuration has sliced art and font");
                var legacyStages = new StageSave(); legacyStages.Init(); legacyStages.CompleteStage(asset.stages.Stages[0]);
                var legacyArmory = JsonUtility.FromJson<ArmorySave>("{\"items\":[{\"id\":\"legacy-item\",\"level\":3}],\"heroes\":[{\"id\":\"legacy-hero\",\"isUlocked\":true,\"level\":2}]}");
                legacyArmory.Init();
                var legacyUpgrades = new MrX.Upgrades.UpgradesSave(); legacyUpgrades.Init();
                legacyUpgrades.SetUpgradeLevel(asset.upgrades.GetUpgrade(0).UpgradeType, 2);
                var legacyManager = root.AddComponent<AchievementsManager>();
                legacyManager.Initialize(asset, new MemorySaves(), new MemoryCurrencies());
                check(legacyManager.GetCategory(AchievementCategory.Adventure).All(definition =>
                    definition.metric != AchievementMetric.UniqueStages || definition.target <= asset.CountAvailableStages()),
                    "world explorer only shows targets supported by the stage catalog");
                check(legacyManager.GetCategory(AchievementCategory.Upgrade).Single(definition => definition.id == "hero_levels_10").target == 8,
                    "final hero training target is reachable and retains its claim ID");
                var oldExplorerSaves = new MemorySaves();
                var oldExplorer = oldExplorerSaves.GetSave<AchievementsSave>("Achievements");
                for (int i = 0; i < 4; i++) oldExplorer.RecordUnique(AchievementMetric.UniqueStages, "older-stage-" + i);
                var oldExplorerManager = root.AddComponent<AchievementsManager>();
                oldExplorerManager.Initialize(asset, oldExplorerSaves, new MemoryCurrencies());
                check(oldExplorerManager.GetCategory(AchievementCategory.Adventure).Any(definition => definition.id == "unique_stages_4") &&
                    oldExplorerManager.GetProgress(AchievementMetric.UniqueStages) == 0 &&
                    !oldExplorerManager.TryClaim("unique_stages_4") && oldExplorerManager.Save.Get(AchievementMetric.UniqueStages) == 4,
                    "the campaign supports the fourth explorer tier without crediting old clears as daily activity");

                var limited = UnityEngine.Object.Instantiate(asset);
                var shortCampaign = ScriptableObject.CreateInstance<StageDatabase>();
                try
                {
                    typeof(StageDatabase).GetField("stages", PrivateInstance).SetValue(shortCampaign, asset.stages.Stages.Take(3).ToArray());
                    limited.stages = shortCampaign;
                    var limitedManager = root.AddComponent<AchievementsManager>();
                    limitedManager.Initialize(limited, oldExplorerSaves, new MemoryCurrencies());
                    check(limited.CountAvailableStages() == 3 &&
                        limitedManager.GetCategory(AchievementCategory.Adventure).All(definition => definition.id != "unique_stages_4") &&
                        !limitedManager.TryClaim("unique_stages_4") && limitedManager.Save.Get(AchievementMetric.UniqueStages) == 4,
                        "unsupported explorer ranks retain history without creating a daily reward");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(shortCampaign);
                    UnityEngine.Object.DestroyImmediate(limited);
                }
                legacyManager.RestoreKnownProgress(legacyStages, legacyArmory, legacyUpgrades);
                check(legacyManager.Save.Get(AchievementMetric.UniqueStages) == 1 && legacyManager.Save.Get(AchievementMetric.StagesCleared) == 1, "legacy stage facts restored as lower bounds");
                check(legacyManager.Save.Get(AchievementMetric.UniqueItems) == 1 && legacyManager.Save.Get(AchievementMetric.ItemUpgrades) == 3 && legacyManager.Save.Get(AchievementMetric.HeroUpgrades) == 2 && legacyManager.Save.Get(AchievementMetric.PermanentUpgrades) == 3, "legacy ownership and upgrade facts restored");
                check(legacyManager.Save.Get(AchievementMetric.EnemiesDefeated) == 0 && legacyManager.Save.Get(AchievementMetric.ChestsOpened) == 0 && legacyManager.Save.Get(AchievementMetric.RoomsCompleted) == 0, "unknown history is never invented");
                check(legacyManager.GetProgress(AchievementMetric.StagesCleared) == 0 && legacyManager.GetProgress(AchievementMetric.HeroUpgrades) == 0 &&
                    !legacyManager.TryClaim("stage_clears_1"), "campaign history is not credited again as daily activity");
                var legacyCompleted = legacyManager.CompletedCount;
                legacyManager.RestoreKnownProgress(legacyStages, legacyArmory, legacyUpgrades);
                check(legacyManager.CompletedCount == legacyCompleted && legacyManager.Save.Get(AchievementMetric.HeroUpgrades) == 2, "legacy reconciliation idempotent");
                legacyManager.Record(AchievementMetric.HeroUpgrades, 5);
                legacyManager.RestoreKnownProgress(legacyStages, legacyArmory, legacyUpgrades);
                check(legacyManager.Save.Get(AchievementMetric.HeroUpgrades) == 7, "reconciliation never reduces accumulated progress");
                VerifyDailyRollover(root, database, check);
                VerifyActiveRewardTotals(root, asset, check);
                database.achievements[1].id = database.achievements[0].id;
                check(!database.IsValid(out _), "duplicate IDs rejected");
                return "Achievements: " + checks + " isolated logic checks passed. Player save/wallet untouched.";
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(database); }
        }

        private static void VerifyDailyRollover(GameObject root, AchievementsDatabase database, Action<bool, string> check)
        {
            var now = new DateTime(2026, 10, 20, 23, 59, 59, DateTimeKind.Utc);
            var saves = new MemorySaves();
            var wallets = new MemoryCurrencies();
            var manager = root.AddComponent<AchievementsManager>();
            manager.Initialize(database, saves, wallets, () => now);
            int firstDay = manager.CurrentDay;
            check(!manager.IsFeatureUnlocked("Pets"), "Pets requires its permanent achievement milestone");
            manager.RecordStageClear("stage-a");
            manager.RecordDaily(DailyAchievementType.BasicRunsPlayed);
            check(manager.IsFeatureUnlocked("Pets") && manager.TryClaim("stage_clears_1", firstDay) &&
                manager.TryClaimDaily(DailyAchievementType.BasicRunsPlayed, firstDay), "first day unlocks Pets and pays each reward kind once");

            var reloadedSaves = new MemorySaves();
            reloadedSaves.Store("Achievements", JsonUtility.FromJson<AchievementsSave>(JsonUtility.ToJson(manager.Save)));
            reloadedSaves.Store("Daily Achievements", JsonUtility.FromJson<DailyAchievementsSave>(
                JsonUtility.ToJson(saves.GetSave<DailyAchievementsSave>("Daily Achievements"))));
            var reloaded = root.AddComponent<AchievementsManager>();
            reloaded.Initialize(database, reloadedSaves, wallets, () => now);
            check(reloaded.IsClaimed("stage_clears_1") && reloaded.GetDailyAchievement(DailyAchievementType.BasicRunsPlayed).IsClaimed &&
                !reloaded.TryClaim("stage_clears_1", firstDay), "reload preserves the current day and both claim flags");

            now = now.AddSeconds(1);
            reloaded.RefreshDaily();
            check(reloaded.CurrentDay == firstDay + 1 && reloaded.CompletedCount == 0 && reloaded.ClaimableCount == 0 &&
                reloaded.GetProgress(AchievementMetric.StagesCleared) == 0 && !reloaded.IsClaimed("stage_clears_1") &&
                reloaded.GetDailyAchievement(DailyAchievementType.BasicRunsPlayed).Progress == 0 &&
                !reloaded.GetDailyAchievement(DailyAchievementType.BasicRunsPlayed).IsClaimed,
                "00:00 UTC clears all daily counters and claims together");
            check(reloaded.IsFeatureUnlocked("Pets"), "permanent Pets access survives daily reset and save reload");

            reloaded.RecordStageClear("stage-a");
            reloaded.RecordDaily(DailyAchievementType.BasicRunsPlayed);
            check(reloaded.GetProgress(AchievementMetric.UniqueStages) == 1 &&
                !reloaded.TryClaim("stage_clears_1", firstDay) && !reloaded.TryClaimDaily(DailyAchievementType.BasicRunsPlayed, firstDay),
                "same stage can count after midnight and stale buttons cannot claim the new rewards");
            check(reloaded.TryClaim("stage_clears_1", firstDay + 1) &&
                reloaded.TryClaimDaily(DailyAchievementType.BasicRunsPlayed, firstDay + 1) && wallets.Meta.Amount == 60 && wallets.Gems.Amount == 40,
                "new day pays both rewards again after new activity");

            now = now.AddSeconds(-1);
            reloaded.RefreshDaily();
            check(reloaded.CurrentDay == firstDay && reloaded.IsClaimed("stage_clears_1") &&
                reloaded.GetDailyAchievement(DailyAchievementType.BasicRunsPlayed).IsClaimed,
                "a day saved ahead of the real one becomes today without reopening paid rewards");

            now = new DateTime(2026, 10, 20, 18, 0, 0, DateTimeKind.Utc);
            int legacyDay = (int)(now.AddHours(7).Date.Ticks / TimeSpan.TicksPerDay);
            var legacyDaily = JsonUtility.FromJson<DailyAchievementsSave>(
                $"{{\"activeDay\":{legacyDay},\"progress\":[1,2,0,0],\"claimed\":1}}");
            var legacySaves = new MemorySaves();
            legacySaves.Store("Daily Achievements", legacyDaily);
            var legacy = root.AddComponent<AchievementsManager>();
            legacy.Initialize(database, legacySaves, wallets, () => now);
            check(legacy.CurrentDay == legacyDay - 1 &&
                legacy.GetDailyAchievement(DailyAchievementType.BasicRunsPlayed).IsClaimed &&
                legacy.GetDailyAchievement(DailyAchievementType.EnemiesKilled).Progress == 2 &&
                legacy.GetProgress(AchievementMetric.StagesCleared) == 0,
                "legacy UTC+7 save keeps gem progress and begins with empty tier progress");
        }

        private static void VerifyActiveRewardTotals(GameObject root, AchievementsDatabase database, Action<bool, string> check)
        {
            var manager = root.AddComponent<AchievementsManager>();
            var wallets = new MemoryCurrencies();
            manager.Initialize(database, new MemorySaves(), wallets);
            var definitions = database.categories.SelectMany(category => manager.GetCategory(category.category)).ToArray();
            var dailyTypes = (DailyAchievementType[])Enum.GetValues(typeof(DailyAchievementType));
            var gold = definitions.Where(definition => definition.reward.CurrencyId == "gold").Sum(definition => definition.reward.Amount);
            var gems = dailyTypes.Sum(type => manager.GetDailyAchievement(type).GemReward);
            check(manager.ActiveAchievementCount == 48 && gold == 3540 && dailyTypes.Length == 4 && gems == 240,
                "registered catalog totals 48 active gold tiers worth 3,540 gold and four gem goals worth 240 gems");

            foreach (var group in definitions.GroupBy(definition => definition.metric))
            {
                if (group.Key != AchievementMetric.UniqueStages && group.Key != AchievementMetric.UniqueItems)
                    manager.Record(group.Key, group.Max(definition => definition.target));
            }
            foreach (var stage in database.stages.Stages) manager.RecordStageClear(stage.StageId);
            var collectEquipment = typeof(AchievementsManager).GetMethod("RecordEquipmentCollected", PrivateInstance);
            foreach (var item in database.armory.Items) collectEquipment.Invoke(manager, new object[] { item.Id });
            foreach (var type in dailyTypes) manager.RecordDaily(type, manager.GetDailyAchievement(type).Target);

            check(definitions.All(definition => manager.TryClaim(definition.id, manager.CurrentDay)) &&
                dailyTypes.All(type => manager.TryClaimDaily(type, manager.CurrentDay)), "all active tiers and gem goals pay from one day");
            check(wallets.Meta.Amount == gold && wallets.Gems.Amount == gems && manager.ClaimableCount == 0,
                "the two wallets receive exactly the listed totals after all daily claims");
        }

        public static string VerifyLiveButtons()
        {
            var screen = GameController.MainMenuScreenBehavior;
            var page = screen != null ? screen.CurrentPage as AchievementsPageBehavior : null;
            if (!Application.isPlaying || page == null || !screen.IsDockEnabled) throw new Exception("Open achievements in Play Mode first.");
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var type = typeof(AchievementsPageBehavior);
            var managerField = type.GetField("manager", flags); var walletField = type.GetField("wallet", flags);
            var originalManager = managerField.GetValue(page); var originalWallet = walletField.GetValue(page);
            var originalCategory = type.GetField("selectedCategory", flags).GetValue(page);
            var feedback = (TMPro.TMP_Text)type.GetField("feedback", flags).GetValue(page);
            var originalFeedback = feedback?.text;
            var view = new SerializedObject(page);
            var rows = view.FindProperty("rowPool");
            var tabs = view.FindProperty("tabs");
            Button ButtonAt(SerializedProperty entries, int index) =>
                (Button)entries.GetArrayElementAtIndex(index).FindPropertyRelative("button").objectReferenceValue;
            var root = new GameObject("Isolated Achievement Button Test") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var wallets = new MemoryCurrencies(); var manager = root.AddComponent<AchievementsManager>();
                manager.Initialize(Resources.Load<AchievementsDatabase>(AchievementsDatabase.ResourcePath), new MemorySaves(), wallets);
                var firstReward = manager.Database.achievements.Find(definition => definition.id == "stage_clears_1").reward.Amount;
                manager.RecordStageClear("test-stage"); manager.Record(AchievementMetric.RoomsCompleted, 2);
                managerField.SetValue(page, manager); walletField.SetValue(page, wallets.Meta);
                ResetView(page, type, flags); page.SelectCategory(AchievementCategory.Adventure);
                var first = ButtonAt(rows, 0);
                if (!first.interactable) throw new Exception("Ready reward button disabled.");
                first.onClick.Invoke(); first.onClick.Invoke();
                if (wallets.Meta.Amount != firstReward || first.interactable || !manager.IsClaimed("stage_clears_1")) throw new Exception("Repeated click duplicated reward or rebound the row.");
                int before = page.GetComponentsInChildren<Button>(true).Length;
                foreach (AchievementCategory category in Enum.GetValues(typeof(AchievementCategory)))
                {
                    var index = Enumerable.Range(0, tabs.arraySize).Single(i =>
                        tabs.GetArrayElementAtIndex(i).FindPropertyRelative("category").intValue == (int)category);
                    var tab = ButtonAt(tabs, index);
                    tab.onClick.Invoke();
                    if ((AchievementCategory)type.GetField("selectedCategory", flags).GetValue(page) != category) throw new Exception("Category listener failed.");
                }
                if (page.GetComponentsInChildren<Button>(true).Length != before) throw new Exception("Category switch allocated UI objects.");
                manager.Record(AchievementMetric.StagesCleared, 100);
                manager.Record(AchievementMetric.RoomsCompleted, 100);
                manager.RecordStageClear("test-stage-b"); manager.RecordStageClear("test-stage-c"); manager.RecordStageClear("test-stage-d");
                page.SelectCategory(AchievementCategory.Adventure);
                var list = (ScrollRect)view.FindProperty("scroll").objectReferenceValue;
                var offscreenClaim = Enumerable.Range(0, rows.arraySize).Select(i => ButtonAt(rows, i))
                    .Last(button => button.isActiveAndEnabled && button.interactable);
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(offscreenClaim.gameObject);
                if (list.content.anchoredPosition.y < 1) throw new Exception("Gamepad focus did not scroll to the offscreen reward.");
                return "Live achievement buttons passed: four category listeners, one-time CLAIM, disabled CLAIMED state, stable row binding, reused UI pool and automatic scrolling to gamepad focus. Player save/wallet untouched.";
            }
            finally
            {
                managerField.SetValue(page, originalManager); walletField.SetValue(page, originalWallet);
                ResetView(page, type, flags); page.SelectCategory((AchievementCategory)originalCategory);
                if (feedback != null) feedback.text = originalFeedback;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ResetView(AchievementsPageBehavior page, Type type, BindingFlags flags)
        {
            foreach (var name in new[] { "lastCompleted", "lastTotal", "lastGold" }) type.GetField(name, flags).SetValue(page, -1);
            // Category view caches belong to the currently injected manager too.
            var tabs = (System.Collections.IEnumerable)type.GetField("tabs", flags).GetValue(page);
            foreach (var tab in tabs)
                foreach (var name in new[] { "lastCompleted", "lastTotal", "lastClaimable" }) tab.GetType().GetField(name).SetValue(tab, -1);
        }

        private class MemorySaves : ISaveManager
        {
            private readonly Dictionary<int, ISave> entries = new Dictionary<int, ISave>();
            public int SaveCalls;
            public T GetSave<T>(int id) where T : ISave, new() { if (!entries.ContainsKey(id)) entries[id] = new T(); return (T)entries[id]; }
            public T GetSave<T>(string id) where T : ISave, new() => GetSave<T>(id.GetHashCode());
            public void Store(string id, ISave value) => entries[id.GetHashCode()] = value;
            public void Save(bool multithreading = false) { SaveCalls++; }
        }
        private class MemoryCurrencies : ICurrenciesManager
        {
            public readonly CurrencySave Meta = new CurrencySave();
            public readonly CurrencySave Gems = new CurrencySave();
            public readonly CurrencySave Gameplay = new CurrencySave();
            public bool HasCurrency = true;
            public CurrencySave GetCurrency(string id, bool gameplay) => HasCurrency ? id switch
            {
                "gold" => gameplay ? Gameplay : Meta,
                "gem" when !gameplay => Gems,
                _ => null,
            } : null;
            public CurrencySave GetDefaultCurrency(bool gameplay) => GetCurrency("gold", gameplay);
            public void ApplyGameplayAmounts() { Meta.Deposit(Gameplay.Amount); Gameplay.Clear(); }
            public void EraseGameplayAmounts() { Gameplay.Clear(); }
            public List<CurrencySave> GetAllCurrencies(bool gameplay) => gameplay
                ? new List<CurrencySave> { Gameplay } : new List<CurrencySave> { Meta, Gems };
        }
    }
}
