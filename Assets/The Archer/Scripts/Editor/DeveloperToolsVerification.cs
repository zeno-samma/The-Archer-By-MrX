using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Currency;
using MrX.Development;
using MrX.Localization;
using MrX.Rewards;
using MrX.Save;
using MrX.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    public static class DeveloperToolsVerification
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        public static string Verify()
        {
            int checks = 0; Action<bool, string> check = (ok, name) => { if (!ok) throw new Exception(name); checks++; };
            var config = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<DeveloperToolsSettings>(StagePresentationAuthoring.SettingsPath));
            try
            {
                config.alphaTest = false;
                config.toolsEnabled = true; config.allowInDevelopmentBuilds = true; config.allowInReleaseBuilds = false;
                check(config.Allows(true, false) && config.Allows(false, true) && !config.Allows(false, false), "Editor/dev allowed; release hidden");
                var wallets = new Wallets(); var saves = new Saves(); var delivery = new LuckyRewardDelivery(null, wallets);
                var service = new DeveloperGrantService(config, delivery, saves, true, false);
                check(service.GrantCurrency("gold", 1000, out _) && wallets.Gold.Amount == 1000 && wallets.Gems.Amount == 0 && saves.Calls == 1, "Gold saved to permanent wallet");
                check(service.GrantCurrency("gem", 50, out _) && wallets.Gems.Amount == 50 && wallets.Gameplay.Amount == 0 && saves.Calls == 2, "Gem grant independent of gold/gameplay");
                check(!service.GrantCurrency("gold", 0, out _) && !service.GrantCurrency("gold", -1, out _) && !service.GrantCurrency("unknown", 100, out _) && saves.Calls == 2, "Bad amounts/currency rejected");
                check(!service.GrantCurrency("gold", int.MaxValue, out _) && wallets.Gold.Amount == 1000 && saves.Calls == 2, "Overflow rejected");
                var release = new DeveloperGrantService(config, delivery, saves, false, false);
                check(!release.GrantCurrency("gold", 1, out _) && saves.Calls == 2, "Hidden release tools cannot grant");
                config.toolsEnabled = false;
                check(!config.Allows(true, true) && !service.GrantCurrency("gem", 1, out _) && saves.Calls == 2, "Master switch disables even an existing service");
                config.toolsEnabled = true; config.allowInDevelopmentBuilds = false;
                check(!config.Allows(false, true), "Development build switch works");
                var fake = new Delivery(); var items = new DeveloperGrantService(config, fake, saves, true, false);
                check(!items.GrantItem(null, out _) && fake.Grants == 0, "Missing item rejected");
                check(items.GrantItem(config.armory.Items[0], out _) && fake.Grants == 1 && fake.Last.kind == LuckyRewardKind.Equipment && fake.Last.amount == 1 && saves.Calls == 3, "Registered item uses shared delivery and saves once");
                VerifyAlphaTestPolicy(config, check);
                VerifyStageUnlocks(config, check);
                VerifyNightmareRecords(config, check);
                VerifyAlphaStageProgress(config, check);
                VerifyHammersAndRunes(config, check);
                return "Developer tools: " + checks + " policy, wallet, overflow, equipment, rune and stage checks passed; real player save untouched.";
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }

        private static void VerifyAlphaTestPolicy(DeveloperToolsSettings config, Action<bool, string> check)
        {
            var wallets = new Wallets();
            var saves = new Saves();
            var delivery = new LuckyRewardDelivery(null, wallets);
            var development = new DeveloperGrantService(config, delivery, saves, false, true);
            var standard = new DeveloperGrantService(config, delivery, saves, false, false);

            config.allowInDevelopmentBuilds = false;
            config.allowInReleaseBuilds = false;
            check(config.Allows(true, false) && !config.Allows(false, true) && !config.Allows(false, false),
                "With both build switches off, tools are available in Editor only");

            config.alphaTest = true;
            check(config.Allows(false, true) && config.Allows(false, false),
                "Alpha Test shows tools in Development and standard builds with both build switches off");
            check(development.GrantCurrency("gold", 100, out _) && standard.GrantCurrency("gem", 10, out _) &&
                wallets.Gold.Amount == 100 && wallets.Gems.Amount == 10 && saves.Calls == 2,
                "Both Alpha Test builds can grant and save currency");

            config.toolsEnabled = false;
            check(!config.Allows(true, false) && !config.Allows(false, true) && !config.Allows(false, false) &&
                !development.GrantCurrency("gold", 1, out _) && !standard.GrantCurrency("gold", 1, out _) && saves.Calls == 2,
                "The master switch hides Alpha Test tools and blocks grants");

            config.toolsEnabled = true;
            config.alphaTest = false;
            check(!config.Allows(false, true) && !config.Allows(false, false) &&
                !development.GrantCurrency("gold", 1, out _) && !standard.GrantCurrency("gold", 1, out _) &&
                wallets.Gold.Amount == 100 && wallets.Gems.Amount == 10 && saves.Calls == 2,
                "Turning off Alpha Test restores visibility and grant restrictions for the existing services");

            config.allowInReleaseBuilds = true;
            check(config.Allows(false, false) && !config.Allows(false, true),
                "Release builds can still be enabled with their own switch");
            config.allowInReleaseBuilds = false;
        }

        private static void VerifyStageUnlocks(DeveloperToolsSettings config, Action<bool, string> check)
        {
            var database = ScriptableObject.CreateInstance<StageDatabase>();
            var campaignStage = ScriptableObject.CreateInstance<StageData>();
            var nightmareStage = ScriptableObject.CreateInstance<StageData>();
            var omittedStage = ScriptableObject.CreateInstance<StageData>();
            try
            {
                var idField = typeof(StageData).GetField("stageId", Flags);
                idField.SetValue(campaignStage, "dev-test-campaign");
                idField.SetValue(nightmareStage, "dev-test-nightmare");
                idField.SetValue(omittedStage, "dev-test-omitted");
                typeof(StageData).GetField("enableDifficulties", Flags).SetValue(nightmareStage, true);
                typeof(StageDatabase).GetField("stages", Flags).SetValue(database,
                    new[] { campaignStage, nightmareStage, null, campaignStage });
                var saves = new Saves();
                saves.Progress.Init();
                typeof(StageSave).GetMethod("SetDeveloperToolsSettings", Flags).Invoke(saves.Progress, new object[] { config });
                saves.Progress.UnlockStage(campaignStage);
                saves.Progress.CompleteDifficulty(campaignStage, StageDifficulty.Basic);
                typeof(StageSave).GetMethod("SetDeveloperStageUnlocked", Flags).Invoke(saves.Progress, new object[] { omittedStage, true });
                var editor = new DeveloperGrantService(config, null, saves, true, false);
                var standard = new DeveloperGrantService(config, null, saves, false, false);

                check(!ChangeAllStageUnlocks(standard, database, true) && saves.Calls == 0,
                    "Bulk stage access follows the Alpha Test policy");
                saves.Run.Enable();
                check(!ChangeAllStageUnlocks(editor, database, true) && !ChangeAllStageUnlocks(editor, database, false) && saves.Calls == 0,
                    "An unfinished run blocks both bulk stage actions");
                saves.Run.Disable();
                bool observedWholeBatch = false;
                bool reentered = false;
                saves.OnSave = () =>
                {
                    observedWholeBatch = HasStageOverride(saves.Progress, campaignStage) && HasStageOverride(saves.Progress, nightmareStage);
                    reentered = ChangeAllStageUnlocks(standard, database, false);
                };
                config.alphaTest = true;
                check(ChangeAllStageUnlocks(standard, database, true) && saves.Calls == 1 && observedWholeBatch && !reentered &&
                    saves.Progress.CanPlayDifficulty(nightmareStage, StageDifficulty.Nightmare),
                    "Bulk unlock saves the complete group once and blocks reentry");
                saves.OnSave = null;
                check(!ChangeAllStageUnlocks(standard, database, true) && saves.Calls == 1,
                    "Repeating a bulk unlock is a no-op");
                check(ChangeAllStageUnlocks(standard, database, false) && saves.Calls == 2 &&
                    !HasStageOverride(saves.Progress, campaignStage) && !HasStageOverride(saves.Progress, nightmareStage) &&
                    HasStageOverride(saves.Progress, omittedStage) &&
                    saves.Progress.IsDifficultyCompleted(campaignStage, StageDifficulty.Basic) &&
                    !saves.Progress.CanPlayDifficulty(nightmareStage, StageDifficulty.Nightmare),
                    "Bulk clearing affects registered test overrides only and keeps campaign completion");
                check(!ChangeAllStageUnlocks(standard, database, false) && saves.Calls == 2,
                    "Repeating a bulk clear is a no-op");
            }
            finally
            {
                config.alphaTest = false;
                UnityEngine.Object.DestroyImmediate(database);
                UnityEngine.Object.DestroyImmediate(campaignStage);
                UnityEngine.Object.DestroyImmediate(nightmareStage);
                UnityEngine.Object.DestroyImmediate(omittedStage);
            }
        }

        private static bool ChangeAllStageUnlocks(DeveloperGrantService service, StageDatabase database, bool enabled) =>
            (bool)typeof(DeveloperGrantService).GetMethod("SetAllStagesUnlockedForTesting", Flags)
                .Invoke(service, new object[] { database, enabled, null });

        private static bool HasStageOverride(StageSave progress, StageData stage) =>
            (bool)typeof(StageSave).GetMethod("IsDeveloperStageUnlocked", Flags).Invoke(progress, new object[] { stage });

        private static void VerifyNightmareRecords(DeveloperToolsSettings config, Action<bool, string> check)
        {
            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            var stages = database.Stages.Take(3).ToArray();
            var progress = JsonUtility.FromJson<StageSave>(
                $"{{\"stages\":[{{\"stageId\":\"{stages[0].StageId}\",\"nightmareBestWave\":6," +
                "\"nightmareRecordKills\":100,\"hasNightmareRecordKills\":true}]}");
            progress.Init();
            typeof(StageSave).GetMethod("SetDeveloperToolsSettings", Flags).Invoke(progress, new object[] { config });
            var stageOverride = typeof(StageSave).GetMethod("SetDeveloperStageUnlocked", Flags);
            var isDeveloperRun = typeof(StageSave).GetMethod("IsDeveloperStageRun", Flags);

            check(progress.GetNightmareBestWave(stages[0]) == 6 && progress.GetNightmareRecordKills(stages[0]) == 100 &&
                progress.GetNightmareBestWave(stages[0], true) == 0 && progress.GetNightmareRecordKills(stages[0], true) == null,
                "Old campaign records persist with an empty DEV record");

            progress.UnlockStage(stages[0]);
            progress.CompleteDifficulty(stages[0], StageDifficulty.Basic);
            stageOverride.Invoke(progress, new object[] { stages[1], true });
            check((bool)isDeveloperRun.Invoke(progress, new object[] { stages[0], StageDifficulty.Nightmare, database }) &&
                !(bool)isDeveloperRun.Invoke(progress, new object[] { stages[0], StageDifficulty.Basic, database }) &&
                progress.IsDifficultyCompleted(stages[0], StageDifficulty.Basic) && progress.GetStageAttempts(stages[0]) == 0,
                "A DEV-only source affects mixed Nightmare classification without changing ordinary campaign progress");
            progress.UnlockStage(stages[1]);
            check(!(bool)isDeveloperRun.Invoke(progress, new object[] { stages[0], StageDifficulty.Nightmare, database }) &&
                (bool)isDeveloperRun.Invoke(progress, new object[] { stages[1], StageDifficulty.Nightmare, database }),
                "A redundant override on another stage keeps the official record; direct DEV selections stay in DEV");

            progress.RecordNightmareResult(stages[0], 7, 110);
            progress.RecordNightmareResult(stages[1], 9, 180, true);
            progress.RecordNightmareResult(stages[1], 8, 240, true);
            progress.RecordNightmareResult(stages[1], 9, 175, true);
            check(progress.GetNightmareBestWave(stages[1], true) == 9 && progress.GetNightmareRecordKills(stages[1], true) == 180,
                "DEV record prioritizes higher waves, then higher kills");
            progress.RecordNightmareResult(stages[1], 9, 190, true);
            progress.RecordNightmareResult(stages[2], 5, 120, true);
            progress.RecordNightmareResult(stages[2], 1, 20);
            progress.Flush();

            var restored = JsonUtility.FromJson<StageSave>(JsonUtility.ToJson(progress));
            restored.Init();
            check(restored.GetNightmareBestWave(stages[0]) == 7 && restored.GetNightmareRecordKills(stages[0]) == 110 &&
                restored.GetNightmareBestWave(stages[1]) == 0 && restored.GetNightmareRecordKills(stages[1]) == null &&
                restored.GetNightmareBestWave(stages[2]) == 1 && restored.GetNightmareRecordKills(stages[2]) == 20,
                "Each campaign record round-trips without incorporating DEV results");
            check(restored.GetNightmareBestWave(stages[0], true) == 0 &&
                restored.GetNightmareBestWave(stages[1], true) == 9 && restored.GetNightmareRecordKills(stages[1], true) == 190 &&
                restored.GetNightmareBestWave(stages[2], true) == 5 && restored.GetNightmareRecordKills(stages[2], true) == 120,
                "Each stage keeps its own DEV record after saving and loading");
        }

        private static void VerifyAlphaStageProgress(DeveloperToolsSettings config, Action<bool, string> check)
        {
            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            var campaignStage = database.Stages[0];
            var skippedStage = database.Stages[2];
            var progress = new StageSave();
            progress.Init();
            typeof(StageSave).GetMethod("SetDeveloperToolsSettings", Flags).Invoke(progress, new object[] { config });
            typeof(StageSave).GetMethod("SetDeveloperStageUnlocked", Flags).Invoke(progress, new object[] { skippedStage, true });

            var isDeveloperRun = typeof(StageSave).GetMethod("IsDeveloperStageRun", Flags);
            var alphaRun = typeof(ContinuePlayingSave).GetProperty("IsAlphaProgressRun", Flags);
            var alphaProgress = typeof(StageSave).GetProperty("RecordsAlphaProgress", Flags);
            var complete = typeof(StageSave).GetMethod("CompleteRunDifficulty", Flags);
            config.alphaTest = true;
            try
            {
                check((bool)alphaProgress.GetValue(progress) && progress.CanPlayDifficulty(skippedStage, StageDifficulty.Hard) &&
                    !(bool)isDeveloperRun.Invoke(progress, new object[] { skippedStage, StageDifficulty.Hard, database }) &&
                    !(bool)isDeveloperRun.Invoke(progress, new object[] { campaignStage, StageDifficulty.Nightmare, database }),
                    "Alpha records official progress for directly opened stages and mixed Nightmare sources");

                var run = new ContinuePlayingSave();
                run.RememberRun(skippedStage, StageDifficulty.Hard);
                alphaRun.SetValue(run, true);
                var checkpoint = JsonUtility.FromJson<ContinuePlayingSave>(JsonUtility.ToJson(run));
                check((bool)alphaRun.GetValue(checkpoint) && checkpoint.Difficulty == StageDifficulty.Hard &&
                    checkpoint.StageContentId == skippedStage.StageId, "Alpha progress provenance survives a run checkpoint");

                config.alphaTest = false;
                complete.Invoke(progress, new object[] { skippedStage, StageDifficulty.Hard, checkpoint });
                typeof(StageSave).GetMethod("RecordStarClear", Flags).Invoke(progress, new object[] { skippedStage, StageDifficulty.Hard, 100f, 100f });
                progress.Flush();
                var restored = JsonUtility.FromJson<StageSave>(JsonUtility.ToJson(progress));
                restored.Init();
                check(restored.IsStageUnlocked(skippedStage) && restored.IsDifficultyCompleted(skippedStage, StageDifficulty.Hard) &&
                    restored.GetBestStars(skippedStage, StageDifficulty.Hard) == 3 &&
                    !restored.IsDifficultyCompleted(skippedStage, StageDifficulty.Basic) &&
                    !restored.IsDifficultyCompleted(skippedStage, StageDifficulty.Intermediate),
                    "An Alpha win persists its actual difficulty and stars without crediting unplayed difficulties");

                checkpoint.Disable();
                check(!(bool)alphaRun.GetValue(checkpoint) &&
                    (bool)isDeveloperRun.Invoke(progress, new object[] { skippedStage, StageDifficulty.Hard, database }),
                    "Starting over clears Alpha provenance and ordinary DEV remains isolated when Alpha is disabled");
            }
            finally { config.alphaTest = false; }
        }

        private static void VerifyHammersAndRunes(DeveloperToolsSettings config, Action<bool, string> check)
        {
            config.allowInDevelopmentBuilds = true;
            var wallets = new Wallets();
            var saves = new Saves();
            var inventory = new ArmorySave();
            inventory.Init();
            var common = RuneInventory.Available.First(rune => rune.Quality == RuneQuality.Standard);
            var good = RuneInventory.Available.First(rune => rune.Quality == RuneQuality.Good);
            var unregistered = UnityEngine.Object.Instantiate(common);
            var root = new GameObject("Isolated DEV rune grants");
            root.SetActive(false);
            try
            {
                var armory = root.AddComponent<ArmoryManager>();
                typeof(ArmoryManager).GetField("save", Flags).SetValue(armory, inventory);
                typeof(ArmoryManager).GetField("database", Flags).SetValue(armory, config.armory);
                typeof(ArmoryManager).GetProperty(nameof(ArmoryManager.Bag)).SetValue(armory,
                    new InventoryBagService(inventory, null, wallets, saves));
                var delivery = new LuckyRewardDelivery(armory, wallets);
                var service = new DeveloperGrantService(config, delivery, saves, true, false);
                var development = new DeveloperGrantService(config, delivery, saves, false, true);
                var release = new DeveloperGrantService(config, delivery, saves, false, false);
                int commonBefore = inventory.AvailableRuneAmount(common.Id);
                int goodBefore = inventory.AvailableRuneAmount(good.Id);

                int hammerChanges = 0;
                wallets.Hammers.OnAmountChanged += _ => hammerChanges++;
                check(service.GrantCurrency(EquipmentRuneSockets.HammerCurrencyId, 1_000, out _) &&
                    wallets.Hammers.Amount == 1_000 && hammerChanges == 1 && saves.Calls == 1 &&
                    wallets.Gold.Amount == 0 && wallets.Gems.Amount == 0 && wallets.Gameplay.Amount == 0,
                    "The selected hammer amount changes only the permanent hammer wallet and saves once");

                int notifications = 0;
                int observedCommon = commonBefore;
                bool reentered = false;
                var activeService = service;
                armory.OnInventoryChanged += () =>
                {
                    notifications++;
                    observedCommon = inventory.AvailableRuneAmount(common.Id);
                    reentered |= activeService.GrantRune(common, 1, out _);
                };
                check(service.GrantRune(common, 100, out _) && observedCommon == commonBefore + 100 &&
                    inventory.AvailableRuneAmount(common.Id) == commonBefore + 100 &&
                    inventory.AvailableRuneAmount(good.Id) == goodBefore && notifications == 1 && !reentered && saves.Calls == 2,
                    "The selected Common rune and amount reach ownership before inventory notification, with one save and no reentry");
                activeService = development;
                check(development.GrantRune(good, 1_000, out _) &&
                    inventory.AvailableRuneAmount(good.Id) == goodBefore + 1_000 &&
                    inventory.AvailableRuneAmount(common.Id) == commonBefore + 100 && notifications == 2 && !reentered && saves.Calls == 3,
                    "The selected Good rune and amount are supported in a Development Build");

                check(!service.GrantRune(null, 1, out _) && !service.GrantRune(unregistered, 1, out _) &&
                    !service.GrantRune(good, 0, out _) && !service.GrantRune(good, -1, out _) &&
                    !service.GrantRune(good, int.MaxValue, out _) &&
                    !service.GrantCurrency(EquipmentRuneSockets.HammerCurrencyId, int.MaxValue, out _) &&
                    notifications == 2 && hammerChanges == 1 && saves.Calls == 3,
                    "Missing or unregistered rune definitions, invalid amounts and overflow make no changes");
                check(!release.GrantCurrency(EquipmentRuneSockets.HammerCurrencyId, 5, out _) &&
                    !release.GrantRune(common, 5, out _) && saves.Calls == 3,
                    "Release builds cannot use the hammer or rune tools by default");
                config.allowInDevelopmentBuilds = false;
                check(!development.GrantCurrency(EquipmentRuneSockets.HammerCurrencyId, 5, out _) &&
                    !development.GrantRune(good, 5, out _) && saves.Calls == 3,
                    "Disabling Development Builds blocks new grants on existing services");

                var heroCards = config.armory.Heroes.First(hero => hero.Shard != null).Shard;
                var heroSave = inventory.GetHeroSave(heroCards.Hero.Id);
                check(service.GrantHeroCards(heroCards, 25, out _) && heroSave.Shards == 25 &&
                    !release.GrantHeroCards(heroCards, 25, out _) && heroSave.Shards == 25 && saves.Calls == 4,
                    "The selected hero receives exactly the requested cards and release remains blocked");

                config.toolsEnabled = false;
                check(!service.GrantCurrency(EquipmentRuneSockets.HammerCurrencyId, 5, out _) &&
                    !service.GrantRune(common, 5, out _) && !service.GrantHeroCards(heroCards, 25, out _) &&
                    heroSave.Shards == 25 && notifications == 2 && hammerChanges == 1 && saves.Calls == 4,
                    "The master switch immediately blocks hammer, rune and hero card grants");

                inventory.Flush();
                var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(inventory));
                restored.Init();
                check(restored.AvailableRuneAmount(common.Id) == commonBefore + 100 &&
                    restored.AvailableRuneAmount(good.Id) == goodBefore + 1_000,
                    "Both DEV rune grants retain their IDs and amounts after inventory serialization");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(unregistered);
            }
        }

        public static string VerifyLiveButtons()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<DeveloperToolsPanel>();
            if (!Application.isPlaying || !panel ||
                GameController.MainMenuScreenBehavior?.CurrentPage is not MainMenuStagesPageBehavior stagePage)
                throw new Exception("Open Journey in Play Mode before verifying Developer Tools.");

            var state = new[] { "service", "settings", "stageProgress", "currentRun", "category", "itemIndex", "amountIndex", "currentTab" }
                .Select(name => typeof(DeveloperToolsPanel).GetField(name, Flags))
                .Where(field => field != null).ToDictionary(field => field.Name, field => field.GetValue(panel));
            var config = UnityEngine.Object.Instantiate((DeveloperToolsSettings)state["settings"]);
            config.toolsEnabled = true;
            var saves = new Saves();
            saves.Progress.Init();
            typeof(StageSave).GetMethod("SetDeveloperToolsSettings", Flags).Invoke(saves.Progress, new object[] { config });
            var delivery = new Delivery();
            var service = new DeveloperGrantService(config, delivery, saves, true, false);
            var search = PanelField<TMP_InputField>(panel, "itemSearch");
            string originalSearch = search ? search.text : null;
            try
            {
                SetPanelField(panel, "settings", config);
                SetPanelField(panel, "service", service);
                SetPanelField(panel, "stageProgress", saves.Progress);
                SetPanelField(panel, "currentRun", saves.Run);
                SetPanelField(panel, "category", Enum.ToObject(state["category"].GetType(), 0));
                SetPanelField(panel, "itemIndex", 0);
                SetPanelField(panel, "amountIndex", 0);
                if (search) search.text = "";

                Click(panel, "openButton");
                var body = PanelField<GameObject>(panel, "panel");
                if (!body.activeSelf || GameController.MainMenuScreenBehavior.IsDockEnabled)
                    throw new Exception("DEV modal/focus lock failed");
                if (PanelField<Button>(panel, "grantsTabButton")) Click(panel, "grantsTabButton");

                var quickAmounts = PanelField<Button[]>(panel, "quickAmountButtons");
                int selectedAmount = VerifyLiveAmounts(panel, config, delivery, saves, quickAmounts);
                Click(panel, "gemButton");
                if (delivery.Last.currencyId != "gem" || delivery.Last.amount != selectedAmount)
                    throw new Exception("Gem button failed");
                Click(panel, "hammerButton");
                if (delivery.Last.currencyId != EquipmentRuneSockets.HammerCurrencyId || delivery.Last.amount != selectedAmount)
                    throw new Exception("Hammer button did not use the selected amount");

                if (PanelField<Button>(panel, "itemsTabButton"))
                {
                    Click(panel, "itemsTabButton");
                    if (!PanelField<GameObject>(panel, "itemsView").activeInHierarchy ||
                        !PanelField<GameObject>(panel, "amountView").activeInHierarchy)
                        throw new Exception("Items tab must show the browser and its shared quantity controls");
                }
                var categories = PanelField<Button[]>(panel, "categoryButtons");
                SelectCategory(panel, categories, 0);
                int calls = saves.Calls;
                Click(panel, "nextItem"); Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.Equipment || delivery.Last.itemId != config.armory.Items[1].Id ||
                    delivery.Last.amount != 1 || saves.Calls != calls + 1) throw new Exception("Item selector/grant button failed");
                SelectCategory(panel, categories, 1);
                Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.HeroShard || string.IsNullOrEmpty(delivery.Last.heroId) ||
                    delivery.Last.amount != selectedAmount || saves.Calls != calls + 2) throw new Exception("Hero card category/grant button failed");
                SelectCategory(panel, categories, 2);
                Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.Rune || RuneInventory.Find(delivery.Last.runeId) == null ||
                    delivery.Last.amount != selectedAmount || saves.Calls != calls + 3) throw new Exception("Rune category/grant button failed");
                string previousRune = delivery.Last.runeId;
                Click(panel, "nextItem"); Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.Rune || delivery.Last.runeId == previousRune ||
                    RuneInventory.Find(delivery.Last.runeId) == null || delivery.Last.amount != selectedAmount || saves.Calls != calls + 4)
                    throw new Exception("Rune selector did not grant the newly selected rune and amount");
                if (search) VerifyLiveSearch(panel, search, previousRune, selectedAmount, delivery, saves);
                if (PanelField<Button>(panel, "unlockAllStagesButton")) VerifyLiveStageButtons(panel, stagePage.StageDatabase, saves);

                config.toolsEnabled = false; typeof(DeveloperToolsPanel).GetMethod("Availability", Flags).Invoke(panel, null);
                if (body.activeSelf || PanelField<GameObject>(panel, "shortcut").activeSelf ||
                    !GameController.MainMenuScreenBehavior.IsDockEnabled || service.GrantCurrency("gold", 1, out _))
                    throw new Exception("Disable must hide tools, close modal and prevent grant");
                return "DEV live prefab: amounts, resource grants, item search, bulk stage actions, dock lock and disable passed with isolated delivery.";
            }
            finally
            {
                panel.Close();
                if (search) search.SetTextWithoutNotify(originalSearch);
                foreach (var field in state) SetPanelField(panel, field.Key, field.Value);
                if (search)
                {
                    typeof(DeveloperToolsPanel).GetMethod("RebuildItemMatches", Flags)?.Invoke(panel, null);
                    SetPanelField(panel, "itemIndex", state["itemIndex"]);
                }
                typeof(DeveloperToolsPanel).GetMethod("Availability", Flags).Invoke(panel, null);
                typeof(DeveloperToolsPanel).GetMethod("Refresh", Flags).Invoke(panel, null);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static int VerifyLiveAmounts(DeveloperToolsPanel panel, DeveloperToolsSettings config,
            Delivery delivery, Saves saves, Button[] quickAmounts)
        {
            int selectedAmount = 0;
            int[] presets = { 100, 1_000, 10_000 };
            for (int i = 0; quickAmounts != null && i < quickAmounts.Length && i < presets.Length; i++)
            {
                if (!quickAmounts[i] || Array.IndexOf(config.currencyAmounts, presets[i]) < 0) continue;
                int calls = saves.Calls;
                quickAmounts[i].onClick.Invoke();
                Click(panel, "goldButton");
                if (delivery.Last.currencyId != "gold" || delivery.Last.amount != presets[i] || saves.Calls != calls + 1)
                    throw new Exception("Quick amount button did not select " + presets[i]);
                selectedAmount = presets[i];
            }

            if (selectedAmount > 0) return selectedAmount;
            Click(panel, "amountButton");
            Click(panel, "goldButton");
            var expected = config.currencyAmounts[1 % config.currencyAmounts.Length];
            if (delivery.Last.currencyId != "gold" || delivery.Last.amount != expected)
                throw new Exception("Amount selection/gold button failed");
            return expected;
        }

        private static void VerifyLiveSearch(DeveloperToolsPanel panel, TMP_InputField search, string knownRuneId,
            int selectedAmount, Delivery delivery, Saves saves)
        {
            int calls = saves.Calls;
            search.text = "dev-verification-unmatched-item-7319";
            var selection = typeof(DeveloperToolsPanel).GetProperty("SelectedEntry", Flags);
            if (PanelField<Button>(panel, "grantItem").interactable || (selection != null && (int)selection.GetValue(panel) >= 0))
                throw new Exception("Search without results must clear the selected item and disable granting");
            Click(panel, "grantItem");
            if (saves.Calls != calls) throw new Exception("Search without results granted an item");

            search.text = MenuLanguage.Text(RuneInventory.Find(knownRuneId).Name);
            if (!PanelField<Button>(panel, "grantItem").interactable)
                throw new Exception("A known rune name must be searchable");
            Click(panel, "grantItem");
            if (delivery.Last.runeId != knownRuneId || delivery.Last.amount != selectedAmount || saves.Calls != calls + 1)
                throw new Exception("Granting from search did not use the matching rune and shared amount");
        }

        private static void VerifyLiveStageButtons(DeveloperToolsPanel panel, StageDatabase database, Saves saves)
        {
            Click(panel, "stagesTabButton");
            if (!PanelField<GameObject>(panel, "stagesView").activeInHierarchy ||
                PanelField<GameObject>(panel, "itemsView").activeInHierarchy ||
                PanelField<GameObject>(panel, "amountView").activeInHierarchy)
                throw new Exception("Stages tab must show its list without the grant controls");
            var stages = database.Stages.Where(stage => stage && !string.IsNullOrEmpty(stage.StageId)).ToArray();
            int calls = saves.Calls;
            Click(panel, "unlockAllStagesButton");
            if (stages.Length == 0 || stages.Any(stage => !HasStageOverride(saves.Progress, stage)) || saves.Calls != calls + 1)
                throw new Exception("Unlock all stages button failed");
            Click(panel, "clearStageOverridesButton");
            if (stages.Any(stage => HasStageOverride(saves.Progress, stage)) || saves.Calls != calls + 2)
                throw new Exception("Clear stage overrides button failed");

            saves.Run.Enable();
            Click(panel, "stagesTabButton");
            if (PanelField<Button>(panel, "unlockAllStagesButton").interactable ||
                PanelField<Button>(panel, "clearStageOverridesButton").interactable)
                throw new Exception("An unfinished run must disable both bulk actions");
            saves.Run.Disable();
        }

        private static void SelectCategory(DeveloperToolsPanel panel, Button[] categories, int index)
        {
            if (categories != null && index < categories.Length && categories[index]) categories[index].onClick.Invoke();
            else if (index > 0) Click(panel, "categoryButton");
        }

        private static T PanelField<T>(DeveloperToolsPanel panel, string name) where T : class =>
            typeof(DeveloperToolsPanel).GetField(name, Flags)?.GetValue(panel) as T;

        private static void SetPanelField(DeveloperToolsPanel panel, string name, object value) =>
            typeof(DeveloperToolsPanel).GetField(name, Flags).SetValue(panel, value);

        private static void Click(DeveloperToolsPanel panel, string name) => PanelField<Button>(panel, name).onClick.Invoke();
        private sealed class Delivery : ILuckyRewardDelivery
        {
            public int Grants; public LuckyGrant Last;
            public bool Resolve(LuckyPrize prize, int amount, int cost, out LuckyGrant grant)
            {
                grant = new LuckyGrant
                {
                    kind = prize.kind,
                    currencyId = prize.currencyId,
                    itemId = prize.item ? prize.item.Id : null,
                    heroId = prize.heroShard?.Hero?.Id,
                    runeId = prize.rune?.Id,
                    amount = amount,
                    title = "Isolated grant"
                };
                return true;
            }
            public void Grant(LuckyGrant grant) { Grants++; Last = grant; }
            public Sprite Icon(LuckyGrant grant) => null;
        }
        private sealed class Saves : ISaveManager
        {
            public int Calls;
            public Action OnSave;
            public readonly StageSave Progress = new StageSave();
            public readonly ContinuePlayingSave Run = new ContinuePlayingSave();
            public T GetSave<T>(string key) where T : ISave, new() => key switch
            {
                "Stage" when Progress is T progress => progress,
                "Continue Playing" when Run is T run => run,
                _ => new T()
            };
            public T GetSave<T>(int key) where T : ISave, new() => new T();
            public void Save(bool multithreading = false) { Calls++; OnSave?.Invoke(); }
        }
        private sealed class Wallets : ICurrenciesManager
        {
            public readonly CurrencySave Gold = new CurrencySave(), Gems = new CurrencySave(), Hammers = new CurrencySave(), Gameplay = new CurrencySave();
            public Wallets()
            {
                Gold.Init(JsonUtility.FromJson<CurrencyData>("{\"id\":\"gold\",\"name\":\"Gold\"}"));
                Gems.Init(JsonUtility.FromJson<CurrencyData>("{\"id\":\"gem\",\"name\":\"Gem\"}"));
                Hammers.Init(JsonUtility.FromJson<CurrencyData>("{\"id\":\"socket_hammer\",\"name\":\"Socket Hammer\"}"));
            }
            public CurrencySave GetCurrency(string id, bool gameplay) => gameplay ? Gameplay : id switch
            {
                "gold" => Gold,
                "gem" => Gems,
                EquipmentRuneSockets.HammerCurrencyId => Hammers,
                _ => null
            };
            public CurrencySave GetDefaultCurrency(bool gameplay) => gameplay ? Gameplay : Gold;
            public List<CurrencySave> GetAllCurrencies(bool gameplay) => gameplay
                ? new List<CurrencySave> { Gameplay }
                : new List<CurrencySave> { Gold, Gems, Hammers };
            public void ApplyGameplayAmounts() { } public void EraseGameplayAmounts() { }
        }
    }
}
