using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Currency;
using MrX.Development;
using MrX.Rewards;
using MrX.Save;
using MrX.UI;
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
                VerifyHammersAndRunes(config, check);
                return "Developer tools: " + checks + " policy, wallet, overflow, equipment and rune checks passed; real player save untouched.";
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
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
            var serviceField = typeof(DeveloperToolsPanel).GetField("service", Flags); var original = serviceField.GetValue(panel);
            var settingsField = typeof(DeveloperToolsPanel).GetField("settings", Flags); var originalSettings = (DeveloperToolsSettings)settingsField.GetValue(panel);
            var config = UnityEngine.Object.Instantiate(originalSettings); config.toolsEnabled = true;
            var saves = new Saves(); var delivery = new Delivery(); var service = new DeveloperGrantService(config, delivery, saves, true, false);
            var mode = typeof(DeveloperToolsPanel).GetField("category", Flags);
            var entry = typeof(DeveloperToolsPanel).GetField("itemIndex", Flags);
            var amount = typeof(DeveloperToolsPanel).GetField("amountIndex", Flags);
            var originalMode = mode.GetValue(panel);
            var originalEntry = entry.GetValue(panel);
            var originalAmount = amount.GetValue(panel);
            try
            {
                settingsField.SetValue(panel, config); serviceField.SetValue(panel, service);
                mode.SetValue(panel, Enum.ToObject(mode.FieldType, 0));
                entry.SetValue(panel, 0);
                amount.SetValue(panel, 1);
                Click(panel, "openButton"); var body = (GameObject)typeof(DeveloperToolsPanel).GetField("panel", Flags).GetValue(panel);
                if (!body.activeSelf || GameController.MainMenuScreenBehavior.IsDockEnabled) throw new Exception("DEV modal/focus lock failed");
                Click(panel, "amountButton"); Click(panel, "goldButton");
                int selectedAmount = config.currencyAmounts[2];
                if (delivery.Last.currencyId != "gold" || delivery.Last.amount != selectedAmount) throw new Exception("Amount selection/gold button failed");
                Click(panel, "gemButton"); if (delivery.Last.currencyId != "gem") throw new Exception("Gem button failed");
                Click(panel, "hammerButton");
                if (delivery.Last.currencyId != EquipmentRuneSockets.HammerCurrencyId || delivery.Last.amount != selectedAmount)
                    throw new Exception("Hammer button did not use the selected amount");
                Click(panel, "nextItem"); Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.Equipment || delivery.Last.itemId != config.armory.Items[1].Id ||
                    delivery.Last.amount != 1 || saves.Calls != 4) throw new Exception("Item selector/grant button failed");
                Click(panel, "categoryButton"); Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.HeroShard || string.IsNullOrEmpty(delivery.Last.heroId) ||
                    delivery.Last.amount != selectedAmount || saves.Calls != 5) throw new Exception("Hero card category/grant button failed");
                Click(panel, "categoryButton"); Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.Rune || RuneInventory.Find(delivery.Last.runeId) == null ||
                    delivery.Last.amount != selectedAmount || saves.Calls != 6) throw new Exception("Rune category/grant button failed");
                string previousRune = delivery.Last.runeId;
                Click(panel, "nextItem"); Click(panel, "grantItem");
                if (delivery.Last.kind != LuckyRewardKind.Rune || delivery.Last.runeId == previousRune ||
                    RuneInventory.Find(delivery.Last.runeId) == null || delivery.Last.amount != selectedAmount || saves.Calls != 7)
                    throw new Exception("Rune selector did not grant the newly selected rune and amount");
                config.toolsEnabled = false; typeof(DeveloperToolsPanel).GetMethod("Availability", Flags).Invoke(panel, null);
                var shortcut = (GameObject)typeof(DeveloperToolsPanel).GetField("shortcut", Flags).GetValue(panel);
                if (body.activeSelf || shortcut.activeSelf || !GameController.MainMenuScreenBehavior.IsDockEnabled || service.GrantCurrency("gold", 1, out _)) throw new Exception("Disable must hide tools, close modal and prevent grant");
                return "DEV live prefab: amount, equipment, hero cards, hammers, rune selection, dock lock and disable passed with isolated delivery.";
            }
            finally
            {
                panel.Close(); settingsField.SetValue(panel, originalSettings); serviceField.SetValue(panel, original);
                mode.SetValue(panel, originalMode);
                entry.SetValue(panel, originalEntry);
                amount.SetValue(panel, originalAmount);
                typeof(DeveloperToolsPanel).GetMethod("Availability", Flags).Invoke(panel, null);
                typeof(DeveloperToolsPanel).GetMethod("Refresh", Flags).Invoke(panel, null);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }
        private static void Click(DeveloperToolsPanel panel, string name) => ((Button)typeof(DeveloperToolsPanel).GetField(name, Flags).GetValue(panel)).onClick.Invoke();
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
            public T GetSave<T>(string key) where T : ISave, new() => new T();
            public T GetSave<T>(int key) where T : ISave, new() => new T();
            public void Save(bool multithreading = false) { Calls++; }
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
