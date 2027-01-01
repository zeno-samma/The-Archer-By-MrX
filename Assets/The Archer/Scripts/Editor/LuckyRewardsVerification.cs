using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Rewards;
using MrX.Save;
using MrX.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    public static class LuckyRewardsVerification
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static Func<string> finishAnimation;
        [MenuItem("Tools/MrX Studio/Lucky Rewards/Run Isolated Checks")]
        private static void RunFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Run);
        public static void Run() { Debug.Log(Verify()); }
        public static string Verify()
        {
            if (Application.isPlaying) throw new Exception("Run isolated delivery checks in Edit Mode; use live button checks in Play Mode.");
            int checks = 0; Action<bool, string> check = (ok, message) => { if (!ok) throw new Exception(message); checks++; };
            var table = ScriptableObject.CreateInstance<LuckyRewardTable>(); table.id = "test"; table.price = new Price("gem", 10);
            var first = new LuckyPrize { id = "a", weight = 1, minimumAmount = 2, maximumAmount = 4 };
            var second = new LuckyPrize { id = "b", weight = 3 };
            table.prizes.Add(first); table.prizes.Add(second);
            try
            {
                var empty = JsonUtility.FromJson<LuckyRewardsSave>(JsonUtility.ToJson(new LuckyRewardsSave()));
                check(!empty.HasUnseen, "Empty inline receipt roundtrip cannot create a phantom reward");
                empty.lastReceipt = new LuckyReceipt { grant = new LuckyGrant() };
                check(!empty.HasUnseen, "Legacy empty receipt does not block purchases or show zero reward");
                check(table.Pick(0) == 0 && table.Pick(.249999) == 0 && table.Pick(.25) == 1 && table.Pick(1) == 1, "Weighted boundaries incl Unity endpoint");
                check(table.Pick(double.NaN) == -1 && table.Pick(-.01) == -1 && table.Pick(1.1) == -1, "Invalid random input rejected");
                second.weight = 0; check(table.Pick(1) == 0, "Zero weight excluded"); second.weight = 3;
                second.enabled = false; check(table.Pick(.99) == 0, "Disabled prize excluded"); second.enabled = true;
                second.id = "a"; check(!table.IsValid(out _), "Duplicate active IDs rejected"); second.id = "b";
                second.weight = float.NaN; check(!table.IsValid(out _), "NaN weights rejected"); second.weight = -1; check(!table.IsValid(out _), "Negative weights rejected"); second.weight = 3;
                first.maximumAmount = 0; check(!table.IsValid(out _), "Invalid amount range rejected"); first.maximumAmount = 4;
                var wallets = new Wallets(); var saves = new MemorySaves(); var delivery = new Delivery();
                var service = new LuckyRewardsService(wallets, saves, delivery);
                wallets.Gold.Deposit(10000);
                check(service.TryPurchase(table, 0, 0, out _) == LuckyPurchaseResult.InsufficientGems && wallets.Gold.Amount == 10000 && saves.Calls == 0, "Gold cannot fund a gem purchase");
                wallets.Gems.Deposit(100); LuckyPurchaseResult nested = LuckyPurchaseResult.Success;
                UnityEngine.Events.UnityAction<CurrencySave> observer = currency => { nested = service.TryPurchase(table, 0, 0, out _); };
                wallets.Gems.OnAmountChanged += observer;
                check(service.TryPurchase(table, 0, 0, out var receipt) == LuckyPurchaseResult.Success && receipt.grant.amount == 2 && delivery.Total == 2 && wallets.Gems.Amount == 90 && saves.Calls == 1 && nested == LuckyPurchaseResult.Busy, "One charge and grant committed before wallet observers");
                wallets.Gems.OnAmountChanged -= observer;
                check(service.TryPurchase(table, .9, 1, out _) == LuckyPurchaseResult.PendingReward && delivery.Total == 2, "Unseen receipt blocks another purchase");
                check(!service.Acknowledge(receipt.sequence + 1) && service.Acknowledge(receipt.sequence) && !service.Acknowledge(receipt.sequence), "Continue acknowledges only exact receipt once");
                check(service.TryPurchase(table, 0, 1, out receipt) == LuckyPurchaseResult.Success && receipt.grant.amount == 4 && delivery.Total == 6, "Inclusive amount maximum");
                var restored = JsonUtility.FromJson<LuckyRewardsSave>(JsonUtility.ToJson(service.Save)); saves.entries["Lucky Rewards"] = restored;
                var reopened = new LuckyRewardsService(wallets, saves, delivery);
                check(reopened.Save.HasUnseen && reopened.Save.lastReceipt.grant.amount == 4 && delivery.Total == 6 && reopened.State(table) == LuckyPurchaseResult.PendingReward, "Reload restores result without granting again");
                reopened.Acknowledge(receipt.sequence);
                int balance = wallets.Gems.Amount;
                check(reopened.TryPurchase(table, 0, double.NaN, out _) == LuckyPurchaseResult.InvalidConfiguration && wallets.Gems.Amount == balance, "Invalid quantity roll cannot charge");
                table.price = new Price("gold", 10); check(reopened.State(table) == LuckyPurchaseResult.InvalidConfiguration, "Payment restricted to gem");
                table.price = new Price("gem", 0); check(reopened.State(table) == LuckyPurchaseResult.InvalidConfiguration, "Zero or negative price invalid"); table.price = new Price("gem", 10);
                var errorWallets = new Wallets(); errorWallets.Gems.Deposit(20); var errorSaves = new MemorySaves(); var errorDelivery = new Delivery();
                var errorService = new LuckyRewardsService(errorWallets, errorSaves, errorDelivery);
                errorWallets.Gems.OnAmountChanged += _ => { throw new InvalidOperationException("test observer"); };
                try { errorService.TryPurchase(table, 0, 0, out _); } catch (InvalidOperationException) { }
                check(errorWallets.Gems.Amount == 10 && errorDelivery.Total == 2 && errorSaves.Calls == 1 && errorService.Save.HasUnseen, "Throwing notification preserves complete purchase and recovery receipt");
                delivery.Valid = false; check(reopened.State(table) == LuckyPurchaseResult.RewardUnavailable && wallets.Gems.Amount == balance, "Invalid delivery blocks before payment");
                return "Lucky Rewards: " + checks + " transaction/selection checks + " + VerifyDelivery() +
                    " real delivery checks + " + VerifyWheelEvent() + " wheel event checks + " +
                    VerifyChestRunes() + " chest rune checks passed. Player save untouched.";
            }
            finally { UnityEngine.Object.DestroyImmediate(table); }
        }
        public static int VerifyWheelEvent()
        {
            int checks = 0;
            void Check(bool condition, string description)
            {
                if (!condition) throw new InvalidOperationException("Lucky Wheel: " + description);
                checks++;
            }

            var path = LuckyRewardsAuthoring.DataFolder + "/Lucky Wheel.asset";
            var table = AssetDatabase.LoadAssetAtPath<LuckyRewardTable>(path);
            Check(table != null && table.IsValid(out var weight) && weight == 100 && table.wheelEvent.enabled, "production event has 100% weight");
            double goldSelection = 0;
            foreach (var prize in table.prizes.Where(prize => prize != null && prize.enabled && prize.weight > 0))
            {
                if (prize.id == "gold")
                {
                    goldSelection += prize.weight * .5;
                    break;
                }
                goldSelection += prize.weight;
            }
            goldSelection /= 100;
            Check(table.prizes[table.Pick(goldSelection)].id == "gold", "deterministic test draw selects large gold prize");
            var initialTime = new DateTime(2026, 12, 1, 23, 55, 0, DateTimeKind.Utc);
            var nextDay = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc);
            var nextSeason = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
            var now = initialTime;
            Func<DateTime> clock = () => now;
            var wallets = new Wallets();
            wallets.Gems.Deposit(300);
            var saves = new MemorySaves();
            var delivery = new Delivery();
            var constructor = typeof(LuckyRewardsService).GetConstructor(Flags, null,
                new[] { typeof(ICurrenciesManager), typeof(ISaveManager), typeof(ILuckyRewardDelivery), typeof(Func<DateTime>) }, null);
            var adMethod = typeof(LuckyRewardsService).GetMethod("TryAdSpin", Flags);

            LuckyRewardsService CreateService() =>
                (LuckyRewardsService)constructor.Invoke(new object[] { wallets, saves, delivery, clock });
            var service = CreateService();

            LuckyPurchaseResult EarnAd(out LuckyReceipt result)
            {
                var args = new object[] { table, goldSelection, 0d, null };
                var state = (LuckyPurchaseResult)adMethod.Invoke(service, args);
                result = (LuckyReceipt)args[3];
                return state;
            }

            var progress = service.WheelProgress(table);
            Check(progress.Spins == 0 && progress.AdSpinsRemaining == 3 && progress.SeasonEndsAtUtc == nextSeason, "fresh event countdown and quota");
            Check(saves.Calls == 0 && service.AdSpinState(table) == LuckyPurchaseResult.Ready &&
                saves.Calls == 0 && service.WheelProgress(table).AdSpinsRemaining == 3,
                "checking ad availability changes neither quota nor save");
            LuckyReceipt receipt = null;
            for (int spin = 1; spin <= 3; spin++)
            {
                Check(EarnAd(out receipt) == LuckyPurchaseResult.Success &&
                    service.WheelProgress(table).AdSpinsRemaining == 3 - spin && service.WheelProgress(table).Spins == spin,
                    "verified ad advances both counters");
                if (spin < 3) Check(service.Acknowledge(receipt.sequence), "acknowledge ad receipt");
            }
            Check(receipt.milestoneSpins == 3 && receipt.milestoneGrant.amount == 800 &&
                wallets.Gems.Amount == 300 && delivery.Total == 2300, "third verified ad grants the milestone without charging gems");
            Check(EarnAd(out _) == LuckyPurchaseResult.PendingReward && delivery.Total == 2300, "duplicate completion cannot grant an unseen spin");
            saves.entries["Lucky Rewards"] = JsonUtility.FromJson<LuckyRewardsSave>(JsonUtility.ToJson(service.Save));
            service = CreateService();
            Check(service.Save.HasUnseen && service.Save.lastReceipt.milestoneGrant.amount == 800 &&
                service.WheelProgress(table).IsEarned(3) && service.WheelProgress(table).AdSpinsRemaining == 0 &&
                service.Acknowledge(receipt.sequence), "receipt and progress survive a save reload");
            now = initialTime.AddDays(-1);
            Check(EarnAd(out _) == LuckyPurchaseResult.NoAdSpinsRemaining, "clock rollback cannot restore consumed ad spins");
            Check(service.TryPurchase(table, goldSelection, 0, out receipt) == LuckyPurchaseResult.AdRequired &&
                service.WheelProgress(table).Spins == 3 && wallets.Gems.Amount == 300,
                "the wheel refuses a paid spin without charging the wallet");
            now = TrustedClock.Unconfirmed;
            Check(EarnAd(out _) == LuckyPurchaseResult.TimeUnconfirmed && service.WheelProgress(table).Spins == 3 &&
                service.WheelProgress(table).AdSpinsRemaining == 0, "an unconfirmed date keeps the stored wheel progress and quota");
            now = initialTime;
            var wheel = service.Save.GetWheel(table.id);
            wheel.adDay += 30;
            Check(service.WheelProgress(table).AdSpinsRemaining == 0 && service.WheelProgress(table).Spins == 3,
                "a quota saved 30 days ahead counts as today's quota");
            now = nextDay;
            Check(service.WheelProgress(table).AdSpinsRemaining == 3 && service.WheelProgress(table).Spins == 3,
                "midnight UTC refreshes ads while preserving season progress");

            for (int spin = 4; spin <= 18; spin++)
            {
                now = nextDay.AddDays((spin - 4) / 3);
                if (EarnAd(out receipt) != LuckyPurchaseResult.Success)
                    throw new InvalidOperationException("Failed to earn ad wheel spin " + spin);
                int expectedMilestone = spin == 7 || spin == 12 || spin == 18 ? spin : 0;
                Check(receipt.milestoneSpins == expectedMilestone && service.Acknowledge(receipt.sequence), "ad spin issues only its exact milestone");
                if (spin == 7)
                    Check(receipt.milestoneGrant.kind == LuckyRewardKind.RandomHeroShard && receipt.milestoneGrant.amount == 5, "7 spins award hero shards");
                if (spin == 12)
                    Check(receipt.milestoneGrant.currencyId == "gem" && receipt.milestoneGrant.amount == 70, "12 spins award 70 gems");
                if (spin == 18)
                    Check(receipt.milestoneGrant.currencyId == "gold_chest_key" && receipt.milestoneGrant.amount == 5, "18 spins award five Glory Chest keys");
            }
            Check(wallets.Gems.Amount == 300, "no wheel spin spends gems");
            now = nextSeason;
            progress = service.WheelProgress(table);
            Check(progress.Spins == 0 && progress.AdSpinsRemaining == 3 && !progress.IsEarned(3) &&
                progress.SeasonEndsAtUtc == nextSeason.AddDays(7), "start of a new week resets all milestones");

            for (int spin = 0; spin < 2; spin++)
                Check(EarnAd(out receipt) == LuckyPurchaseResult.Success && service.Acknowledge(receipt.sequence),
                    "new season permits earning milestones again");
            wallets.Gold.Deposit(int.MaxValue - 1250);
            int savesBefore = saves.Calls;
            Check(EarnAd(out _) == LuckyPurchaseResult.RewardUnavailable && service.WheelProgress(table).Spins == 2 &&
                service.WheelProgress(table).AdSpinsRemaining == 1 && saves.Calls == savesBefore,
                "combined reward overflow changes neither quota, milestones nor save");
            wallets.Gold.Withdraw(100);
            Check(EarnAd(out receipt) == LuckyPurchaseResult.Success && receipt.milestoneSpins == 3,
                "milestone can be earned once again after a new season starts");
            return checks;
        }

        private static int VerifyDelivery()
        {
            int checks = 0; Action<bool, string> check = (ok, message) => { if (!ok) throw new Exception(message); checks++; };
            var achievements = typeof(GameController).GetProperty("AchievementsManager"); var previous = achievements.GetValue(null); achievements.SetValue(null, null);
            var data = ScriptableObject.CreateInstance<ArmoryDatabase>();
            var a = ScriptableObject.CreateInstance<ItemData>();
            var b = ScriptableObject.CreateInstance<ItemData>();
            var root = new GameObject("Isolated Reward Delivery");
            var config = ScriptableObject.CreateInstance<ArmoryDashboardDatabase>();
            try
            {
                const string equipment = "{\"itemType\":1,\"itemLevels\":[{\"stats\":[{\"statType\":1,\"hasRollRange\":true,\"minValue\":10,\"maxValue\":20}]},{\"stats\":[{\"statType\":1,\"value\":22}]}]}";
                JsonUtility.FromJsonOverwrite(equipment, a);
                JsonUtility.FromJsonOverwrite(equipment, b);
                a.Crafting.enabled = true;
                b.Crafting.enabled = true;
                JsonUtility.FromJsonOverwrite("{\"guid\":\"reward-test-a\"}", a);
                JsonUtility.FromJsonOverwrite("{\"guid\":\"reward-test-b\"}", b);
                typeof(ArmoryDatabase).GetField("items", Flags).SetValue(data, new List<ItemData> { a, b });
                var armory = root.AddComponent<ArmoryManager>(); var save = new ArmorySave(); save.Init();
                typeof(ArmoryManager).GetField("database", Flags).SetValue(armory, data); typeof(ArmoryManager).GetField("save", Flags).SetValue(armory, save);
                var wallets = new Wallets(); var saves = new MemorySaves();
                typeof(ArmoryManager).GetProperty("Bag").SetValue(armory, new InventoryBagService(save, config, wallets, saves));
                var crafting = root.AddComponent<CraftingManager>(); crafting.Initialize(Resources.Load<CraftingDatabase>(CraftingDatabase.ResourcePath), data, save, saves, armory.UnlockItem);
                typeof(ArmoryManager).GetProperty("Crafting").SetValue(armory, crafting);
                var delivery = new LuckyRewardDelivery(armory, wallets);
                VerifyMaxedHeroWheel(check, armory, data);
                var prize = new LuckyPrize { kind = LuckyRewardKind.Currency, currencyId = "gold" };
                check(delivery.Resolve(prize, 50, 10, out var grant), "Gold resolves"); delivery.Grant(grant); check(wallets.Gold.Amount == 50 && wallets.Gems.Amount == 0, "Gold delivery uses permanent correct wallet");
                prize.currencyId = "missing"; check(!delivery.Resolve(prize, 1, 10, out _), "Unknown wallet rejected");
                prize.currencyId = "gem"; wallets.Gems.Deposit(int.MaxValue);
                check(delivery.Resolve(prize, 5, 10, out _) && !delivery.Resolve(prize, 11, 10, out _), "Same-wallet overflow accounts for gem payment");
                prize.kind = LuckyRewardKind.Equipment; prize.item = a;
                check(delivery.Resolve(prize, 1, 10, out grant), "Registered equipment resolves"); delivery.Grant(grant);
                check(save.GetItem(a.Id) != null && save.GetItem(a.Id).Level == 0 && !save.GetItem(a.Id).IsEquipped, "Equipment unlocks level one without auto-equip");
                var original = save.GetItem(a.Id);
                delivery.Resolve(prize, 1, 10, out grant);
                delivery.Grant(grant);
                check(save.GetItems().Count(item => item.Id == a.Id && item.Level == 0) == 2,
                    "Duplicate reward creates a separate bag item without leveling the original");
                original.Level = a.ItemLevelCount - 1;
                check(delivery.Resolve(prize, 1, 10, out grant) && grant.kind == LuckyRewardKind.Equipment,
                    "Max-level duplicates resolve as equipment");
                delivery.Grant(grant);
                check(save.GetItems().Count(item => item.Id == a.Id && item.Level == 0) == 2 &&
                    original.Level == a.ItemLevelCount - 1 && wallets.Gold.Amount == 50,
                    "Max-level duplicates add a new item and preserve equipment level and gold");
                prize.kind = LuckyRewardKind.Fragments; check(delivery.Resolve(prize, 8, 10, out grant), "Item-specific fragments resolve"); delivery.Grant(grant);
                check(crafting.Service.Inventory.Count(CraftingInventorySave.FragmentKey(a.Id)) == 8, "Fragments stored under equipment ID");
                prize.kind = LuckyRewardKind.Material; prize.material = CraftingMaterial.Wood; check(delivery.Resolve(prize, 7, 10, out grant), "Material resolves"); delivery.Grant(grant);
                check(crafting.Service.Inventory.Count(CraftingInventorySave.MaterialKey(CraftingMaterial.Wood)) == 7, "Crafting material uses existing storage");
                for (int i = save.UsedSlots; i < 40; i++) save.AddItem("full-" + i);
                prize.kind = LuckyRewardKind.Equipment; prize.item = b;
                check(delivery.Resolve(prize, 1, 10, out grant) && grant.queuedEquipment, "Full bag resolves equipment as pending"); delivery.Grant(grant);
                check(save.UsedSlots == 40 && save.GetItem(b.Id) == null && save.PendingEquipment.Count == 1 && save.PendingEquipment[0].id == b.Id, "Full bag never discards purchased equipment");
                prize.item = a;
                check(delivery.Resolve(prize, 1, 10, out grant) && grant.queuedEquipment &&
                    grant.kind == LuckyRewardKind.Equipment, "Full bag queues existing equipment even at max level");
                grant.equipmentRollSeed = 1234;
                delivery.Grant(grant);
                check(save.PendingEquipment.Count == 2 && save.PendingEquipment[1].rollSeed == 1234 &&
                    save.GetItems().Count(item => item.Id == a.Id) == 3, "Duplicate loot keeps its individual pending roll seed");
                int pendingSeed = save.PendingEquipment[0].rollSeed;
                var firstStat = b.ItemLevels[0].Stats[0];
                var expected = EquipmentStatData.FromWholeUnits(firstStat.StatType, EquipmentStatData.WholeUnits(firstStat.StatType,
                    firstStat.GetRolledValue((float)new System.Random(pendingSeed).NextDouble())));
                save.RemoveItem("full-39");
                armory.ClaimPendingEquipment();
                check(pendingSeed > 0 && save.PendingEquipment.Count == 1 && save.GetItem(b.Id) != null &&
                    armory.GetResolvedItemLevel(b, 0).GetStatValue(firstStat.StatType) == expected,
                    "Claim uses the original pending roll when a bag slot opens");
                save.RemoveItem("full-38");
                armory.ClaimPendingEquipment();
                check(save.PendingEquipment.Count == 0 && save.GetItems().Count(item => item.Id == a.Id) == 4 &&
                    original.Level == a.ItemLevelCount - 1, "Pending duplicate uses the next slot as a separate copy");
                save.Flush();
                var reloaded = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(save));
                reloaded.Init();
                check(reloaded.GetItems().Count(item => item.Id == a.Id) == 4 &&
                    reloaded.GetItems().Count(item => item.Id == a.Id && item.Level == 0) == 3,
                    "Save round-trip preserves each copy and its enhancement level");
                return checks;
            }
            finally { achievements.SetValue(null, previous); UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); UnityEngine.Object.DestroyImmediate(data); UnityEngine.Object.DestroyImmediate(config); }
        }

        private static void VerifyMaxedHeroWheel(Action<bool, string> check, ArmoryManager armory, ArmoryDatabase data)
        {
            var ranger = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory.GetDefaultHero();
            typeof(ArmoryDatabase).GetField("heroes", Flags).SetValue(data, new List<HeroData> { ranger });
            var owned = armory.GetHeroSave(ranger.Id);
            owned.Level = ranger.HeroLevelCount - 1;
            owned.IsUnlocked = true;
            var wallets = new Wallets();
            var service = new LuckyRewardsService(wallets, new MemorySaves(), new LuckyRewardDelivery(armory, wallets), () => DateTime.UtcNow);
            var table = ScriptableObject.CreateInstance<LuckyRewardTable>();
            try
            {
                table.id = "maxed-hero";
                table.wheelEvent.enabled = true;
                var cards = new LuckyPrize { id = "cards", kind = LuckyRewardKind.RandomHeroShard };
                table.prizes.Add(cards);
                check(service.AdSpinState(table) == LuckyPurchaseResult.RewardUnavailable &&
                    service.WheelProgress(table).Spins == 0, "Do not consume a spin when only maxed cards remain");
                table.prizes.Add(new LuckyPrize { id = "gold", kind = LuckyRewardKind.Currency, currencyId = "gold" });
                table.wheelEvent.milestones.Add(new LuckyWheelMilestone { spins = 1, prize = cards });
                var args = new object[] { table, 0d, 0d, null };
                var result = (LuckyPurchaseResult)typeof(LuckyRewardsService).GetMethod("TryAdSpin", Flags).Invoke(service, args);
                var receipt = args[3] as LuckyReceipt;
                check(result == LuckyPurchaseResult.Success && receipt?.prizeIndex == 1 && receipt.milestoneGrant == null &&
                    service.WheelProgress(table).Spins == 1 && wallets.Gold.Amount == 1 && owned.Shards == 0,
                    "Excluded cards leave the gold sector, original index and spin count intact");
            }
            finally { UnityEngine.Object.DestroyImmediate(table); }
        }

        public static int VerifyChestRunes()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run chest checks in Edit Mode.");
            int checks = 0;
            void Check(bool condition, string diagnosis)
            {
                if (!condition) throw new InvalidOperationException("Equipment chest: " + diagnosis);
                checks++;
            }

            var warrior = AssetDatabase.LoadAssetAtPath<EquipmentChestData>(LuckyRewardsAuthoring.DataFolder + "/Warrior Chest.asset");
            var glory = AssetDatabase.LoadAssetAtPath<EquipmentChestData>(LuckyRewardsAuthoring.DataFolder + "/Glory Chest.asset");
            var root = new GameObject("Isolated rune chest test");
            root.SetActive(false);
            var config = ScriptableObject.CreateInstance<ArmoryDashboardDatabase>();
            try
            {
                Check(warrior != null && glory != null &&
                    warrior.GetRuneQuality(ItemRarityType.Common) == RuneQuality.Standard &&
                    glory.GetRuneQuality(ItemRarityType.Mystic) == RuneQuality.Good, "both chest assets configure rune tiers");
                var armory = root.AddComponent<ArmoryManager>();
                var bag = new ArmorySave();
                bag.Init();
                var wallets = new Wallets();
                var saves = new MemorySaves();
                wallets.Gems.Deposit(warrior.SinglePrice + glory.TenPrice);
                wallets.GoldKeys.Deposit(5);
                typeof(ArmoryManager).GetField("save", Flags).SetValue(armory, bag);
                typeof(ArmoryManager).GetProperty("Bag").SetValue(armory, new InventoryBagService(bag, config, wallets, saves));
                var factory = typeof(EquipmentChestService).GetConstructor(Flags, null,
                    new[] { typeof(ICurrenciesManager), typeof(ISaveManager), typeof(ArmoryManager), typeof(Func<int, int>) }, null);
                var service = (EquipmentChestService)factory.Invoke(new object[] { wallets, saves, armory, (Func<int, int>)(_ => 0) });

                bool committedBeforeNotification = false;
                int inventoryChanges = 0;
                armory.OnInventoryChanged += () => inventoryChanges++;
                UnityEngine.Events.UnityAction<CurrencySave> walletObserver = _ =>
                {
                    var pending = service.UnseenReceipt;
                    committedBeforeNotification = pending != null && pending.Rewards[0].IsRune &&
                        bag.AvailableRuneAmount(pending.Rewards[0].RuneId) == pending.Rewards[0].RuneAmount;
                };
                wallets.Gems.OnAmountChanged += walletObserver;
                Check(service.TryPurchase(warrior, 1, out var single) == EquipmentChestPurchaseResult.Success &&
                    single.Rewards.Count == 1 && single.Rewards[0].IsRune && single.BonusRunes.Count == 0 &&
                    committedBeforeNotification && saves.Calls == 1 && inventoryChanges == 1,
                    "single purchase grants only a rune before notifying the wallet and inventory");
                wallets.Gems.OnAmountChanged -= walletObserver;
                Check(single.Rewards[0].RuneQuality == RuneQuality.Standard && single.Rewards[0].RuneAmount == 1 &&
                    service.Icon(single.Rewards[0]) != null &&
                    service.RemainingUntilGuarantee(warrior) == 9, "Warrior uses the authored first tier and advances pity");
                Check(service.Acknowledge(single.Sequence) && service.GetPayment(glory, 10) == (5, 1250),
                    "five Glory Chest keys pay for five of ten draws");
                Check(service.TryPurchase(glory, 10, out var batch) == EquipmentChestPurchaseResult.Success &&
                    batch.Rewards.Count == 10 && batch.Rewards.All(reward => reward.IsRune && reward.RuneAmount == 1) &&
                    batch.Rewards[9].IsRune && batch.Rewards[9].RuneQuality == RuneQuality.Good &&
                    wallets.GoldKeys.Amount == 0 && wallets.Gems.Amount == 1250 && bag.GetItems().Count == 0,
                    "a batch produces only runes, spends the intended currency and keys, and reaches the guarantee");
                Check(bag.AvailableRuneAmount(batch.Rewards[0].RuneId) == 10 &&
                    bag.AvailableRuneAmount(batch.Rewards[9].RuneId) == 1 &&
                    service.RemainingUntilGuarantee(warrior) == 9 && service.RemainingUntilGuarantee(glory) == 10,
                    "rune stacks add all copies and each chest maintains its own pity");
                saves.entries["Equipment Chests"] = JsonUtility.FromJson<EquipmentChestSave>(
                    JsonUtility.ToJson(saves.entries["Equipment Chests"]));
                var reopened = new EquipmentChestService(wallets, saves, armory);
                Check(reopened.UnseenReceipt?.Rewards.Count == 10 &&
                    bag.AvailableRuneAmount(batch.Rewards[9].RuneId) == 1, "receipt reload never grants the runes again");
                Check(reopened.Acknowledge(batch.Sequence), "batch receipt can be acknowledged");
                var highestTier = (EquipmentChestService)factory.Invoke(
                    new object[] { wallets, saves, armory, (Func<int, int>)(maximum => maximum - 1) });
                Check(highestTier.TryPurchase(glory, 1, out var mythic) == EquipmentChestPurchaseResult.Success &&
                    mythic.Rewards.Count == 1 && mythic.Rewards[0].Rarity == ItemRarityType.Mythic &&
                    mythic.Rewards[0].RuneAmount == 1, "a Mythic draw also awards exactly one rune");
                saves.entries["Equipment Chests"] = JsonUtility.FromJson<EquipmentChestSave>(
                    "{\"sequence\":1,\"latestReceipt\":{\"sequence\":1,\"tableId\":\"legacy\",\"rewards\":[{\"itemId\":\"old-item\"}]}}");
                var legacy = new EquipmentChestService(wallets, saves, armory);
                Check(legacy.UnseenReceipt != null && !legacy.UnseenReceipt.Rewards[0].IsRune,
                    "legacy equipment receipt remains viewable");
                return checks;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        public static string VerifyLiveButton(bool wheel)
        {
            if (!wheel) return VerifyChestDetails();
            var hub = UnityEngine.Object.FindAnyObjectByType<StageLuckyRewards>(); var original = hub.Service;
            var wallets = new Wallets(); wallets.Gems.Deposit(1000); var saves = new MemorySaves(); var delivery = new Delivery();
            var service = new LuckyRewardsService(wallets, saves, delivery); typeof(StageLuckyRewards).GetProperty("Service").SetValue(hub, service);
            LuckyRewardsPopup popup = null;
            try
            {
                var button = (Button)typeof(StageLuckyRewards).GetField("wheelButton", Flags).GetValue(hub); button.onClick.Invoke();
                popup = (LuckyRewardsPopup)typeof(StageLuckyRewards).GetField("wheelPopup", Flags).GetValue(hub);
                var buy = (Button)typeof(LuckyRewardsPopup).GetField("purchaseButton", Flags).GetValue(popup);
                if (buy != null && buy.gameObject.activeSelf) throw new Exception("Paid spin button is visible.");
                var table = (LuckyRewardTable)typeof(LuckyRewardsPopup).GetField("table", Flags).GetValue(popup);
                if (service.TryPurchase(table, 0, 0, out _) != LuckyPurchaseResult.AdRequired) throw new Exception("Paid spin was not blocked.");
                typeof(LuckyRewardsPopup).GetMethod("Reveal", Flags).Invoke(popup, new object[] { service, true });
                if (wallets.Gems.Amount != 1000 || saves.Calls != 1 || delivery.Total < 1 || !service.Save.HasUnseen) throw new Exception("Verified ad completion did not commit exactly once.");
                popup.Hide(); popup.Show(service);
                var result = (GameObject)typeof(LuckyRewardsPopup).GetField("resultPanel", Flags).GetValue(popup);
                if (!result.activeSelf) throw new Exception("Closing during animation lost visual result");
                var next = (Button)typeof(LuckyRewardsPopup).GetField("continueButton", Flags).GetValue(popup); int granted = delivery.Total; next.onClick.Invoke(); next.onClick.Invoke();
                if (service.Save.HasUnseen || delivery.Total != granted) throw new Exception("Continue duplicated reward");
                return "Wheel: live prefab button, double click, close/reopen animation recovery and Continue passed with isolated wallet/save.";
            }
            finally { if (popup != null) popup.Hide(); typeof(StageLuckyRewards).GetProperty("Service").SetValue(hub, original); }
        }

        private static string VerifyChestDetails()
        {
            var hub = UnityEngine.Object.FindAnyObjectByType<StageLuckyRewards>();
            var popup = (EquipmentChestPopup)typeof(StageLuckyRewards).GetField("chestPopup", Flags).GetValue(hub);
            var shortcut = (Button)typeof(StageLuckyRewards).GetField("chestButton", Flags).GetValue(hub);
            shortcut.onClick.Invoke();
            try
            {
                if (!popup || !popup.gameObject.activeInHierarchy) throw new Exception("Equipment Chest shortcut did not open.");
                if (hub.ChestService.UnseenReceipt != null) throw new Exception("An equipment chest receipt is waiting for acknowledgement.");
                var data = new SerializedObject(popup);
                var cards = data.FindProperty("cards");
                var rows = data.FindProperty("oddsRows");
                if (cards.arraySize != 2 || rows.arraySize != 6) throw new Exception("Equipment Chest panel has incorrect prefab wiring.");
                var close = (Button)data.FindProperty("closeOdds").objectReferenceValue;
                var panel = (GameObject)data.FindProperty("oddsPanel").objectReferenceValue;
                for (int i = 0; i < cards.arraySize; i++)
                {
                    var card = cards.GetArrayElementAtIndex(i);
                    var info = (Button)card.FindPropertyRelative("details").objectReferenceValue;
                    info.onClick.Invoke();
                    if (!panel.activeInHierarchy) throw new Exception("A chest's info button did not open the odds panel.");
                    close.onClick.Invoke();
                    if (panel.activeInHierarchy) throw new Exception("The odds panel did not close.");
                }
                return "Equipment chests: shortcut, two cards, six odds rows, and both info button paths passed.";
            }
            finally { if (popup) popup.Hide(); }
        }
        public static string BeginAnimationCheck()
        {
            var hub = UnityEngine.Object.FindAnyObjectByType<StageLuckyRewards>(); var original = hub.Service;
            var popup = (LuckyRewardsPopup)typeof(StageLuckyRewards).GetField("wheelPopup", Flags).GetValue(hub);
            var tableField = typeof(LuckyRewardsPopup).GetField("table", Flags); var originalTable = (LuckyRewardTable)tableField.GetValue(popup);
            var table = UnityEngine.Object.Instantiate(originalTable); table.animationSeconds = .7f;
            table.prizes.Add(new LuckyPrize { id = "extra-test-a", title = "Extra prefab view A", weight = 5 });
            table.prizes.Add(new LuckyPrize { id = "extra-test-b", title = "Extra prefab view B", weight = 5 });
            var wallets = new Wallets(); wallets.Gems.Deposit(1000); var saves = new MemorySaves(); var service = new LuckyRewardsService(wallets, saves, new Delivery());
            float timeScale = Time.timeScale;
            tableField.SetValue(popup, table); typeof(StageLuckyRewards).GetProperty("Service").SetValue(hub, service);
            ((Button)typeof(StageLuckyRewards).GetField("wheelButton", Flags).GetValue(hub)).onClick.Invoke();
            Time.timeScale = 0;
            typeof(LuckyRewardsPopup).GetMethod("Reveal", Flags).Invoke(popup, new object[] { service, true });
            finishAnimation = () =>
            {
                try
                {
                    if ((bool)typeof(LuckyRewardsPopup).GetField("animating", Flags).GetValue(popup)) throw new Exception("Unscaled animation has not finished");
                    var result = (GameObject)typeof(LuckyRewardsPopup).GetField("resultPanel", Flags).GetValue(popup);
                    if (!result.activeSelf) throw new Exception("Animation did not reveal saved result");
                    var angles = (Dictionary<int, float>)typeof(LuckyRewardsPopup).GetField("winningAngles", Flags).GetValue(popup);
                    var disc = (RectTransform)typeof(LuckyRewardsPopup).GetField("wheelDisc", Flags).GetValue(popup);
                    if (Mathf.Abs(Mathf.DeltaAngle(disc.localEulerAngles.z, angles[service.Save.lastReceipt.prizeIndex])) > .02f) throw new Exception("Wheel pointer does not match actual reward");
                    int expected = table.prizes.FindAll(p => p != null && p.enabled && p.weight > 0).Count;
                    var slices = popup.GetComponentsInChildren<LuckyWheelSlice>(true).Where(slice => slice.gameObject.activeSelf).ToArray();
                    if (slices.Length != expected) throw new Exception("Additional configured rewards did not reuse slice prefab");
                    for (int i = 0; i < slices.Length; i++)
                    {
                        if (Mathf.Abs(slices[i].sector.fillAmount - 1f / slices.Length) > .00001f || slices[i].label.gameObject.activeSelf)
                            throw new Exception("Visual sectors must be equal and percentages hidden");
                        float midpoint = (i + .5f) * 360 / slices.Length * Mathf.Deg2Rad;
                        using var spec = new SerializedObject(slices[i]);
                        float radius = spec.FindProperty("prizeRadius").floatValue;
                        var rect = slices[i].icon.rectTransform;
                        // The icon may span multiple anchors. Its pivot marks the centre of the prize.
                        var pivotAnchor = rect.anchorMin + Vector2.Scale(rect.anchorMax - rect.anchorMin, rect.pivot);
                        var expectedPivot = Vector2.one * .5f + new Vector2(Mathf.Sin(midpoint), Mathf.Cos(midpoint)) * radius;
                        if (!(radius > 0 && radius <= .5f) || Vector2.Distance(pivotAnchor, expectedPivot) > .0001f)
                            throw new Exception("Reward icon pivot must match the sector midpoint and configured radius");
                    }
                    if (Mathf.Abs(disc.rect.width - disc.rect.height) > 1) throw new Exception("Wheel must remain circular");
                    return "Wheel animation: exact winning angle, unscaled time at timeScale=0, " + slices.Length + " configured prefab slices, circular layout and saved result passed.";
                }
                finally { Time.timeScale = timeScale; popup.Hide(); tableField.SetValue(popup, originalTable); typeof(StageLuckyRewards).GetProperty("Service").SetValue(hub, original); UnityEngine.Object.DestroyImmediate(table); }
            };
            return "Started isolated unscaled wheel animation with two extra configured rewards.";
        }
        public static string FinishAnimationCheck()
        { if (finishAnimation == null) throw new Exception("Begin animation check first"); var finish = finishAnimation; finishAnimation = null; return finish(); }
        private sealed class Delivery : ILuckyRewardDelivery
        {
            public int Total; public bool Valid = true;
            public bool Resolve(LuckyPrize prize, int amount, int gemCost, out LuckyGrant grant)
            {
                grant = new LuckyGrant { kind = prize.kind, currencyId = prize.currencyId, material = prize.material,
                    amount = amount, title = "Isolated test reward" };
                return Valid;
            }
            public void Grant(LuckyGrant grant) { Total += grant.amount; }
            public Sprite Icon(LuckyGrant grant) => null;
        }
        private sealed class MemorySaves : ISaveManager
        {
            public readonly Dictionary<string, ISave> entries = new Dictionary<string, ISave>(); public int Calls;
            public T GetSave<T>(string id) where T : ISave, new() { if (!entries.ContainsKey(id)) entries[id] = new T(); return (T)entries[id]; }
            public T GetSave<T>(int id) where T : ISave, new() => GetSave<T>(id.ToString());
            public void Save(bool multithreading = false) { Calls++; }
        }
        private sealed class Wallets : ICurrenciesManager
        {
            public readonly CurrencySave Gold = new CurrencySave(), Gems = new CurrencySave(), Gameplay = new CurrencySave();
            public readonly CurrencySave GoldKeys = new CurrencySave();
            public Wallets() { Gold.Init(JsonUtility.FromJson<CurrencyData>("{\"id\":\"gold\",\"name\":\"Gold\"}")); Gems.Init(JsonUtility.FromJson<CurrencyData>("{\"id\":\"gem\",\"name\":\"Gem\"}")); GoldKeys.Init(JsonUtility.FromJson<CurrencyData>("{\"id\":\"gold_chest_key\",\"name\":\"Gold Chest Key\"}")); }
            public CurrencySave GetCurrency(string id, bool gameplay) => gameplay ? Gameplay : id == "gold" ? Gold : id == "gem" ? Gems : id == "gold_chest_key" ? GoldKeys : null;
            public CurrencySave GetDefaultCurrency(bool gameplay) => gameplay ? Gameplay : Gold;
            public List<CurrencySave> GetAllCurrencies(bool gameplay) => new List<CurrencySave> { Gold, Gems };
            public void ApplyGameplayAmounts() { } public void EraseGameplayAmounts() { Gameplay.Clear(); }
        }
    }
}
