using System;
using System.Collections.Generic;
using System.Reflection;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Save;
using MrX.UI;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class ForgeVerification
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        [MenuItem("Tools/MrX Studio/Forge/Run Level Upgrade Checks")]
        private static void RunFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Run);
        public static void Run() { Debug.Log(Verify()); }
        public static string Verify()
        {
            int checks = 0;
            void Check(bool ok, string reason)
            {
                if (!ok) throw new Exception("Forge check: " + reason);
                checks++;
            }

            var achievements = typeof(GameController).GetProperty("AchievementsManager");
            var originalAchievements = achievements.GetValue(null);
            var database = ScriptableObject.CreateInstance<ArmoryDatabase>();
            var highTier = ScriptableObject.CreateInstance<EquipmentSetData>();
            var armor = CreateItem("forge-armor", ItemType.Armor, 6);
            var weapon = CreateItem("forge-weapon", ItemType.Weapon, 14);
            try
            {
                achievements.SetValue(null, null);
                JsonUtility.FromJsonOverwrite("{\"tier\":7}", highTier);
                typeof(ItemData).GetField("equipmentSet", Fields).SetValue(weapon, highTier);
                typeof(ArmoryDatabase).GetField("items", Fields).SetValue(database, new List<ItemData> { armor, weapon });
                VerifyArmor(database, armor, Check);
                VerifyWeapon(database, weapon, Check);
                VerifyThrowingObservers(database, armor, Check);
                var pageData = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath);
                Check(pageData != null && pageData.slotSprite != null && pageData.slotSprite.border.sqrMagnitude > 0 &&
                    pageData.slotMaterial != null && pageData.font != null, "real page references sliced background and font");
                return "Stage/Armory upgrades: " + checks + " isolated logic checks passed. Player save, wallet and achievements untouched.";
            }
            finally
            {
                achievements.SetValue(null, originalAchievements);
                UnityEngine.Object.DestroyImmediate(armor);
                UnityEngine.Object.DestroyImmediate(weapon);
                UnityEngine.Object.DestroyImmediate(highTier);
                UnityEngine.Object.DestroyImmediate(database);
            }
        }

        private static ItemData CreateItem(string id, ItemType itemType, int levels)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            var entries = new string[levels];
            for (int level = 0; level < entries.Length; level++)
                entries[level] = "{\"price\":{\"currencyId\":\"gold\",\"amount\":999},\"stats\":[{\"statType\":0,\"value\":" +
                    (10 + level * 5) + ",\"isVisibleOnUI\":true}]}";
            JsonUtility.FromJsonOverwrite("{\"guid\":\"" + id + "\",\"itemType\":" + (int)itemType +
                ",\"itemLevels\":[" + string.Join(",", entries) + "]}", item);
            return item;
        }

        private static void VerifyArmor(ArmoryDatabase database, ItemData item, Action<bool, string> check)
        {
            int roll = 28;
            var fixture = new ForgeFixture(database, () => roll);
            var service = fixture.Forge;
            var id = item.Id;
            var normal = Stones(0);
            var bound = Stones(12);
            check(service.GetQuote(null).result == ForgeResult.InvalidData &&
                service.GetQuote("unknown").result == ForgeResult.InvalidData, "null and unknown identities");
            check(service.TryUpgrade(id, 0, normal) == ForgeResult.Locked, "unowned equipment cannot be enhanced");
            var owned = fixture.Armory.AddItem(id);
            owned.IsEquipped = true;
            check(service.GetQuote(id).next != null && service.TryUpgrade(id, 0) == ForgeResult.InsufficientStones &&
                service.TryUpgrade(id, 0, normal) == ForgeResult.InsufficientStones, "preview needs no selection, attempt needs owned stones");
            check(Key(0) == "material:refinement_essence", "old stones remain available as ordinary grade 1");
            fixture.Inventory.Add(Key(0), 2);
            fixture.Inventory.Add(Key(1), 1);
            fixture.Inventory.Add(Key(12), 2);
            check(service.TryUpgrade(id, 0, normal) == ForgeResult.InsufficientFunds && fixture.Saves.SaveCalls == 0 &&
                service.GetStoneCount(0) == 2, "insufficient funds do not consume stones");

            fixture.Wallets.Meta.Deposit(80);
            fixture.Wallets.Gameplay.Deposit(7);
            var quote = service.GetQuote(id, normal);
            check(quote.result == ForgeResult.Ready && quote.successChance == 27 && quote.rawChance == 27 &&
                quote.requiredStoneValue == 360 && quote.price.Amount == 40 && quote.price.CurrencyId == "gold" &&
                quote.current.GetStatValue(StatType.Damage) == 10 && quote.next.GetStatValue(StatType.Damage) == 15,
                "armor grade 1 reference case, computed fee and authored stat preview");
            quote = service.GetQuote(id, Stones(1));
            check(quote.result == ForgeResult.Ready && quote.successChance == 100 && quote.rawChance == 100,
                "armor grade 2 reference case");
            var invalid = Stones(0);
            invalid[0] = -1;
            check(service.TryUpgrade(id, 0, invalid) == ForgeResult.InvalidData &&
                service.TryUpgrade(id, 0, new[] { 1 }) == ForgeResult.InvalidData &&
                fixture.Wallets.Meta.Amount == 80 && service.GetStoneCount(0) == 2 && fixture.Saves.SaveCalls == 0,
                "malformed selections are side-effect free");

            int levelNotifications = 0;
            owned.OnItemLevelChanged += (_, __) => levelNotifications++;
            ForgeResult reentrant = ForgeResult.Success;
            bool consistent = false;
            bool savedMaterialsChanged = false;
            fixture.Crafting.Changed += saved =>
                savedMaterialsChanged = saved && service.GetStoneCount(12) == 1 && fixture.Saves.SaveCalls == 1;
            fixture.Wallets.Meta.OnAmountChanged += currency =>
            {
                consistent = owned.Level == 0 && currency.Amount == 40 && service.GetStoneCount(12) == 1;
                reentrant = service.TryUpgrade(id, 0, bound);
            };
            check(service.TryUpgrade(id, 0, bound) == ForgeResult.RollFailed && owned.Level == 0 && !owned.IsBound &&
                owned.IsEquipped && levelNotifications == 0, "roll 28 at 27% keeps the level and leaves the armor unbound");
            check(fixture.Wallets.Meta.Amount == 40 && fixture.Wallets.Gameplay.Amount == 7 && service.GetStoneCount(12) == 1 &&
                fixture.Saves.SaveCalls == 1 && savedMaterialsChanged && consistent && reentrant == ForgeResult.Busy,
                "failed attempts spend both resources, persist, notify and guard reentry");

            roll = 27;
            check(service.TryUpgrade(id, 0, bound) == ForgeResult.Success && owned.Level == 1 && owned.IsBound &&
                levelNotifications == 1 && fixture.Wallets.Meta.Amount == 0 && service.GetStoneCount(12) == 0 &&
                fixture.Saves.SaveCalls == 2, "roll 27 at 27% gains exactly one level and binds the armor");
            check(service.TryUpgrade(id, 0, normal) == ForgeResult.StaleLevel && service.GetStoneCount(0) == 2 &&
                fixture.Saves.SaveCalls == 2, "stale level cannot pay or consume the next selection");

            fixture.Armory.Flush();
            var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(fixture.Armory));
            restored.Init();
            check(restored.GetItem(id).Level == 1 && restored.GetItem(id).IsEquipped && restored.GetItem(id).IsBound,
                "upgrade, equipped state and new bind flag survive Armory serialization");

            SetLevel(owned, 4);
            check(service.GetQuote(id, normal).next == null && service.TryUpgrade(id, 4, normal) == ForgeResult.MaxLevel,
                "tier 1 caps at +4 even with extra authored levels");
            SetLevel(owned, -1);
            check(service.GetQuote(id).result == ForgeResult.InvalidData, "negative legacy index guarded");
            SetLevel(owned, 9999);
            check(service.GetQuote(id).result == ForgeResult.InvalidData, "out-of-range legacy index guarded");
            SetLevel(owned, 0);
            fixture.Wallets.HasCurrency = false;
            check(service.TryUpgrade(id, 0, normal) == ForgeResult.InvalidData && fixture.Saves.SaveCalls == 2,
                "missing wallet guarded");
        }

        private static void VerifyWeapon(ArmoryDatabase database, ItemData item, Action<bool, string> check)
        {
            var fixture = new ForgeFixture(database, () => 100);
            var owned = fixture.Armory.AddItem(item.Id);
            var service = fixture.Forge;
            fixture.Inventory.Add(Key(0), 1);
            fixture.Inventory.Add(Key(8), 1);
            fixture.Inventory.Add(Key(9), 1);
            fixture.Inventory.Add(Key(10), 1);
            const int fee = 1280000;
            fixture.Wallets.Meta.Deposit(fee);
            check(service.TryUpgrade(item.Id, 0, Stones(0)) == ForgeResult.BelowMinimumChance &&
                service.GetStoneCount(0) == 1, "attempt below 10% is rejected before consuming");
            SetLevel(owned, 11);
            var grade10 = Stones(9);
            var grades9And10 = Stones(8, 9);
            var grade11 = Stones(10);
            var quote = service.GetQuote(item.Id, grade10);
            check(quote.requiredStoneValue == 11520000 && quote.price.Amount == fee && quote.successChance == 88 &&
                service.TryUpgrade(item.Id, 11, grade10) == ForgeResult.GuaranteedChanceRequired,
                "weapon +12 with grade 10 matches reference and requires 100%");
            quote = service.GetQuote(item.Id, grade11);
            check(quote.rawChance == 317 && service.TryUpgrade(item.Id, 11, grade11) == ForgeResult.ExcessStones &&
                fixture.Wallets.Meta.Amount == fee && service.GetStoneCount(10) == 1 && service.GetStoneCount(9) == 1 &&
                fixture.Saves.SaveCalls == 0 && owned.Level == 11, "excess stone and other rejected attempts are free");
            quote = service.GetQuote(item.Id, grades9And10);
            check(quote.result == ForgeResult.Ready && quote.rawChance == 112 && quote.successChance == 100,
                "weapon +12 with grades 9 and 10 matches reference");
            check(service.TryUpgrade(item.Id, 11, grades9And10) == ForgeResult.Success && owned.Level == 12 && !owned.IsBound &&
                service.GetStoneCount(8) == 0 && service.GetStoneCount(9) == 0 && service.GetStoneCount(10) == 1 &&
                fixture.Wallets.Meta.Amount == 0 && fixture.Saves.SaveCalls == 1, "roll 100 succeeds at 100% and spends only selected stones");
            check(service.GetQuote(item.Id).result == ForgeResult.MaxLevel, "tier 7 caps at +12 despite authored +13");
        }

        private static void VerifyThrowingObservers(ArmoryDatabase database, ItemData item, Action<bool, string> check)
        {
            for (int listener = 0; listener < 2; listener++)
            {
                var fixture = new ForgeFixture(database, () => 1);
                var owned = fixture.Armory.AddItem(item.Id);
                fixture.Wallets.Meta.Deposit(40);
                fixture.Inventory.Add(Key(0), 1);
                var expected = new InvalidOperationException("test forge observer");
                if (listener == 0) fixture.Wallets.Meta.OnAmountChanged += _ => throw expected;
                else owned.OnItemLevelChanged += (_, __) => throw expected;
                bool threw = false;
                try { fixture.Forge.TryUpgrade(item.Id, 0, Stones(0)); }
                catch (InvalidOperationException exception) when (exception == expected) { threw = true; }
                check(threw && owned.Level == 1 && fixture.Wallets.Meta.Amount == 0 && fixture.Forge.GetStoneCount(0) == 0 &&
                    fixture.Saves.SaveCalls == 1, "throwing observers cannot prevent committing a valid attempt");
            }
            bool negativeCommit = false;
            var wallet = new CurrencySave();
            check(!wallet.TryWithdrawAndCommit(-1, () => negativeCommit = true) && !negativeCommit && wallet.Amount == 0,
                "transaction rejects negative withdrawals before commit");
        }

        private static void SetLevel(ItemSaveData item, int level) =>
            JsonUtility.FromJsonOverwrite("{\"level\":" + level + "}", item);

        private static int[] Stones(params int[] indexes)
        {
            var amounts = new int[EquipmentEnhancementRules.Stones.Count];
            foreach (int index in indexes) amounts[index]++;
            return amounts;
        }

        private static string Key(int index) =>
            CraftingInventorySave.MaterialKey(EquipmentEnhancementRules.Stones[index].Material);

        public static string VerifyLiveButtons()
        {
            return CraftingVerification.VerifyLiveButtons();
        }
        private sealed class ForgeFixture
        {
            private static readonly ConstructorInfo Constructor = typeof(EquipmentForge).GetConstructor(Fields, null,
                new[] { typeof(ArmoryDatabase), typeof(ArmorySave), typeof(ICurrenciesManager), typeof(ISaveManager),
                    typeof(EquipmentCrafting), typeof(Func<int>) }, null);
            public readonly MemorySaves Saves = new MemorySaves();
            public readonly MemoryCurrencies Wallets = new MemoryCurrencies();
            public readonly ArmorySave Armory;
            public readonly CraftingInventorySave Inventory;
            public readonly EquipmentCrafting Crafting;
            public readonly EquipmentForge Forge;

            public ForgeFixture(ArmoryDatabase database, Func<int> roll)
            {
                Armory = Saves.GetSave<ArmorySave>("Armory");
                Armory.Init();
                Inventory = Saves.GetSave<CraftingInventorySave>("Crafting Inventory");
                Crafting = new EquipmentCrafting(database, Armory, Inventory, Saves);
                Forge = (EquipmentForge)Constructor.Invoke(new object[] { database, Armory, Wallets, Saves, Crafting, roll });
            }
        }
        private class MemorySaves : ISaveManager
        {
            private readonly Dictionary<int, ISave> entries = new Dictionary<int, ISave>();
            public int SaveCalls;
            public T GetSave<T>(int id) where T : ISave, new() { if (!entries.ContainsKey(id)) entries[id] = new T(); return (T)entries[id]; }
            public T GetSave<T>(string id) where T : ISave, new() => GetSave<T>(id.GetHashCode());
            public void Save(bool multithreading = false) { SaveCalls++; }
        }
        private class MemoryCurrencies : ICurrenciesManager
        {
            public readonly CurrencySave Meta = new CurrencySave(); public readonly CurrencySave Gameplay = new CurrencySave(); public bool HasCurrency = true;
            public CurrencySave GetCurrency(string id, bool gameplay) => HasCurrency && id == "gold" ? (gameplay ? Gameplay : Meta) : null;
            public CurrencySave GetDefaultCurrency(bool gameplay) => GetCurrency("gold", gameplay);
            public void ApplyGameplayAmounts() { Meta.Deposit(Gameplay.Amount); Gameplay.Clear(); }
            public void EraseGameplayAmounts() { Gameplay.Clear(); }
            public List<CurrencySave> GetAllCurrencies(bool gameplay) => new List<CurrencySave> { gameplay ? Gameplay : Meta };
        }
    }
}
