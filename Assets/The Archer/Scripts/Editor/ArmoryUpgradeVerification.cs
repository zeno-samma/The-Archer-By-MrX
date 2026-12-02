using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Currency;
using MrX.Progression;
using MrX.Save;
using MrX.UI;
using MrX.Upgrades;
using MrX.Weapon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    public static class ArmoryUpgradeVerification
    {
        [MenuItem("Tools/MrX Studio/UI/Verify Bag Stats and Upgrades")]
        public static void Run() { Debug.Log(Verify()); }
        public static string Verify()
        {
            int checks = 0; Action<bool, string> check = (ok, reason) => { if (!ok) throw new Exception(reason); checks++; };
            var config = ScriptableObject.CreateInstance<ArmoryDashboardDatabase>();
            var upgrades = new MemoryUpgrades();
            try
            {
                var save = JsonUtility.FromJson<ArmorySave>("{\"items\":[],\"heroes\":[]}"); save.Init();
                check(save.BagCapacity == 40 && save.UsedSlots == 0, "Old save defaults to forty slots");
                for (int i = 0; i < 40; i++) save.AddItem("item" + i);
                check(!save.HasBagSpace, "Forty unique equipment entries fill bag");
                save.AddItem("item0"); check(save.UsedSlots == 40, "Existing equipment never consumes another slot");
                var wallets = new MemoryCurrencies(); var persistence = new MemorySaves(); int pendingClaims = 0;
                var bag = new InventoryBagService(save, config, wallets, persistence, () => pendingClaims++);
                check(bag.TryExpand(40) == BagExpansionResult.InsufficientFunds && save.BagCapacity == 40, "Insufficient gold changes nothing");
                wallets.Meta.Deposit(100); BagExpansionResult nested = BagExpansionResult.Success; bool coherent = false;
                wallets.Meta.OnAmountChanged += w => { coherent = save.BagCapacity == 50 && pendingClaims == 1; nested = bag.TryExpand(50); };
                check(bag.TryExpand(40) == BagExpansionResult.Success && coherent && nested == BagExpansionResult.Busy, "Payment capacity and pending delivery commit before observers; no reentry");
                check(wallets.Meta.Amount == 0 && save.BagCapacity == 50 && persistence.Calls == 1 && wallets.Gameplay.Amount == 0, "Exactly ten slots purchased once using permanent wallet");
                check(bag.TryExpand(40) == BagExpansionResult.Stale, "Old confirmation cannot buy another tier");
                save.QueueEquipment("overflow"); save.QueueEquipment("overflow"); save.Flush();
                var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(save)); restored.Init();
                check(restored.BagCapacity == 50 && restored.UsedSlots == 40 && restored.PendingEquipment[0].amount == 2, "Bag and pending rewards survive save roundtrip");
                config.maximumCapacity = 50; check(bag.GetState() == BagExpansionResult.Maximum, "Maximum capacity is enforced without payment");
                var old = new ArmorySave(); old.Init(); for (int i = 0; i < 47; i++) old.AddItem("old" + i); old.Flush();
                var migrated = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(old)); migrated.Init();
                check(migrated.BagCapacity == 47 && migrated.UsedSlots == 47, "Legacy saves over forty keep every item");
                var throwingWallets = new MemoryCurrencies(); throwingWallets.Meta.Deposit(100); config.maximumCapacity = 200;
                var failureSave = new ArmorySave(); failureSave.Init(); var failureSaves = new MemorySaves();
                var failure = new InventoryBagService(failureSave, config, throwingWallets, failureSaves);
                throwingWallets.Meta.OnAmountChanged += w => { throw new InvalidOperationException("observer"); };
                try { failure.TryExpand(40); } catch (InvalidOperationException) { }
                check(failureSave.BagCapacity == 50 && throwingWallets.Meta.Amount == 0 && failureSaves.Calls == 1, "Throwing observer cannot leave gold charged without capacity");

                var hero = JsonUtility.FromJson<HeroLevel>("{\"stats\":[{\"statType\":0,\"value\":40},{\"statType\":1,\"value\":100},{\"statType\":2,\"value\":1},{\"statType\":3,\"value\":5},{\"statType\":4,\"value\":1},{\"statType\":5,\"value\":10},{\"statType\":6,\"value\":1}]}");
                var item = JsonUtility.FromJson<ItemLevel>("{\"stats\":[{\"statType\":0,\"value\":5},{\"statType\":1,\"value\":20},{\"statType\":2,\"value\":1.5},{\"statType\":3,\"value\":1.2},{\"statType\":4,\"value\":2},{\"statType\":5,\"value\":2}]}");
                var gear = new[] { item }; var basic = ArmoryStatsSnapshot.Calculate(hero, gear, null);
                check(basic.Total.AttackDamageStat.Value == 45 && basic.Total.MaxHPStat.Value == 120 && basic.Total.CritChanceStat.Value == 12 && Mathf.Approximately(basic.Total.MovementSpeedStat.Value, 6), "Shared player formula includes equipped gear in correct units");
                upgrades.Add(UpgradeType.MorePower, 1.2f); upgrades.Add(UpgradeType.BaseHp, 1.5f); upgrades.Add(UpgradeType.MoveSpeed, 1.1f); upgrades.Add(UpgradeType.AttackSpeed, 1.2f);
                upgrades.Add(UpgradeType.Shield, 25); upgrades.Add(UpgradeType.CritChance, 5); upgrades.Add(UpgradeType.DodgeChance, 7); upgrades.Add(UpgradeType.Revive, 2); upgrades.Add(UpgradeType.HPRecovery, 10);
                var snapshot = ArmoryStatsSnapshot.Calculate(hero, gear, upgrades);
                check(Mathf.Approximately(snapshot.Total.AttackDamageStat.Value, 54) && Mathf.Approximately(snapshot.Total.MaxHPStat.Value, 180), "Permanent damage and HP multipliers match gameplay");
                check(Mathf.Approximately(snapshot.Total.MovementSpeedStat.Value, 6.6f) && Mathf.Approximately(snapshot.Total.AttackSpeedStat.Value, 1.8f), "Movement and attack speed preview use multiplicative effects");
                check(snapshot.Total.CritChanceStat.Value == 17 && snapshot.Total.DodgeChanceStat.Value == 7, "Crit and dodge use additive effects");
                check(Mathf.Approximately(snapshot.Total.DamageReduction.Value, .75f), "Shield keeps gameplay units");
                check(snapshot.Total.HPRecoveryStat.Value == 3 && snapshot.Total.RevivesStat.Value == 0,
                    "Hero and gear recovery remain after retiring permanent wave healing and revival");
                check(Mathf.Approximately(snapshot.Total.FrontArrowDamageStat.Value, 54), "Linked projectile damage reflects permanent upgrade");
                check(ArmoryStatsSnapshot.Calculate(hero, gear, upgrades).Total.CritChanceStat.Value == 17 && basic.Total.CritChanceStat.Value == 12, "Repeated previews never modify or accumulate player stats");
                string details = snapshot.Details();
                check(details.Contains("Dodge Chance: <b>7%</b>") && details.Contains("Crit Chance: <b>17%</b>"),
                    "Details shows additional displayed stats in percentage units");
                check(details.Contains("HP Recovery: <b>3</b>") && !details.Contains("Base wave healing") && !details.Contains("Revives"),
                    "Details only show available sources");

                var money = new MemoryCurrencies(); var saves = new MemorySaves(); var type = UpgradeType.MorePower; upgrades.levels[type] = -1;
                var purchase = new PermanentUpgradeService(upgrades, money, saves);
                check(purchase.TryBuy(type, -1) == UpgradePurchaseResult.InsufficientFunds && upgrades.levels[type] == -1, "Upgrade rejects insufficient funds");
                money.Meta.Deposit(100); UpgradePurchaseResult reentry = UpgradePurchaseResult.Success;
                UnityEngine.Events.UnityAction<CurrencySave> reentryListener = w => reentry = purchase.TryBuy(type, 0);
                money.Meta.OnAmountChanged += reentryListener;
                check(purchase.TryBuy(type, -1) == UpgradePurchaseResult.Success && reentry == UpgradePurchaseResult.Busy && upgrades.levels[type] == 0 && money.Meta.Amount == 0 && saves.Calls == 1, "Real next-tier price is paid and saved exactly once");
                money.Meta.OnAmountChanged -= reentryListener;
                check(purchase.TryBuy(type, -1) == UpgradePurchaseResult.Stale, "Stale upgrade display cannot purchase a second tier");
                money.Meta.Deposit(200); check(purchase.TryBuy(type, 0) == UpgradePurchaseResult.Success && upgrades.levels[type] == 1 && money.Meta.Amount == 0, "Next Inspector price applied");
                check(purchase.TryBuy(type, 1) == UpgradePurchaseResult.Maximum && saves.Calls == 2, "Maximum upgrade cannot consume further gold");
                money.Meta.Deposit(200);
                check(purchase.TryBuy(UpgradeType.HPRecovery, 0) == UpgradePurchaseResult.Invalid &&
                    purchase.TryBuy(UpgradeType.Revive, 0) == UpgradePurchaseResult.Invalid &&
                    money.Meta.Amount == 200 && saves.Calls == 2 &&
                    upgrades.levels[UpgradeType.HPRecovery] == 0 && upgrades.levels[UpgradeType.Revive] == 0,
                    "Retired upgrades reject purchases without spending gold or changing saved levels");
                VerifyRetiredUpgrades(check);
                VerifySavedLoadout(check);
                if (!Application.isPlaying)
                {
                    VerifyHeroProgression(check);
                    VerifySlotRunes(check, upgrades);
                }
                return "Armory / Upgrades: " + checks + " isolated checks passed. Player data untouched.";
            }
            finally { UnityEngine.Object.DestroyImmediate(config); upgrades.Dispose(); }
        }

        private static void VerifyHeroProgression(Action<bool, string> check)
        {
            var database = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var hero = database.GetDefaultHero();
            check(hero.HeroLevelCount == 60 && HeroSaveData.GetUpgradeCardCost(0) == 75 &&
                HeroSaveData.GetUpgradeCardCost(1) == 150 && HeroSaveData.GetUpgradeCardCost(2) == 225 &&
                HeroSaveData.GetUpgradeCardCost(58) == 4425,
                "Card cost grows by 75 per hero level through level 60");

            var save = new HeroSaveData(hero.Id) { IsUnlocked = true };
            save.TryAddShards(74);
            check(!save.TryUpgradeWithShards(hero.HeroLevelCount) && save.Level == 0 && save.Shards == 74,
                "Insufficient hero cards leave the existing level and balance intact");
            save.TryAddShards(132750 - save.Shards);
            for (int index = 0; index < hero.HeroLevelCount - 1; index++)
                if (!save.TryUpgradeWithShards(hero.HeroLevelCount))
                    throw new InvalidOperationException($"Could not upgrade hero at level {index + 1}");
            check(save.Level == 59 && save.Shards == 0 && !save.TryUpgradeWithShards(hero.HeroLevelCount),
                "Exactly 132,750 cards pay for level 60, with no further upgrade");
            var restored = JsonUtility.FromJson<HeroSaveData>(JsonUtility.ToJson(save));
            check(restored.Level == 59 && restored.Shards == 0 && restored.IsUnlocked,
                "The existing save fields retain level 60 and the card balance");

            foreach (var registered in database.Heroes)
            {
                if (!registered || registered.AuthoredLevelCount == 0 || registered.AuthoredLevelCount == registered.HeroLevelCount) continue;

                int authoredIndex = registered.AuthoredLevelCount - 1;
                var authored = registered.GetHeroLevel(authoredIndex);
                var upgraded = registered.GetHeroLevel(59);
                float expectedMultiplier = 1f + (59 - authoredIndex) * .01f;
                check(upgraded.Price.Amount == 0 &&
                    Mathf.Approximately(upgraded.GetStatValue(StatType.HP), authored.GetStatValue(StatType.HP) * expectedMultiplier) &&
                    Mathf.Approximately(upgraded.GetStatValue(StatType.Damage), authored.GetStatValue(StatType.Damage) * expectedMultiplier) &&
                    upgraded.GetStatValue(StatType.HPRecovery) == authored.GetStatValue(StatType.HPRecovery) &&
                    upgraded.AttachedAbilities == authored.AttachedAbilities,
                    $"{registered.Name} keeps authored skills and advances only HP and damage in generated levels");
            }

            var saveManager = typeof(GameController).GetProperty(nameof(GameController.SaveManager));
            var previous = GameController.SaveManager;
            var progression = JsonUtility.FromJson<PlayerProgressionSave>($"{{\"totalXp\":{PlayerXpCurve.MaxTotalXp}}}");
            try
            {
                saveManager.SetValue(null, new MemorySaves { Profile = progression });
                check(PlayerProgression.Current.Level > 5 &&
                    HeroProgression.GetEffectiveLevelIndex(hero, new HeroSaveData(hero.Id) { IsUnlocked = true }) ==
                        Mathf.Min(4, hero.AuthoredLevelCount - 1) &&
                    HeroProgression.GetEffectiveLevelIndex(hero, restored) == 59,
                    "Account level grants up to level-five stats, while purchased level 60 applies its own stats");
            }
            finally { saveManager.SetValue(null, previous); }
        }

        private static void VerifyRetiredUpgrades(Action<bool, string> check)
        {
            var database = AssetDatabase.LoadAssetAtPath<UpgradesDatabase>("Assets/The Archer/Scriptables/Upgrades/Upgrades Database.asset");
            var root = new GameObject("Isolated permanent upgrades");
            root.SetActive(false);
            try
            {
                var manager = root.AddComponent<UpgradesManager>();
                var save = new UpgradesSave();
                save.Init();
                save.SetUpgradeLevel(UpgradeType.HPRecovery, 4);
                save.SetUpgradeLevel(UpgradeType.Revive, 1);
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(UpgradesManager).GetField("database", fields).SetValue(manager, database);
                typeof(UpgradesManager).GetField("save", fields).SetValue(manager, save);

                manager.OnStageLoaded();
                var applied = (List<UpgradeBehavior>)typeof(UpgradesManager).GetField("acquiredUpgrades", fields).GetValue(manager);
                var available = manager.GetAllUpgrades();
                check(applied.Count == 0 && available.Exists(upgrade => upgrade.UpgradeType == UpgradeType.BaseHp) &&
                    available.TrueForAll(upgrade => UpgradesDatabase.IsAvailable(upgrade.UpgradeType)),
                    "Purchased retired upgrades are excluded from play and the upgrade list");
                manager.IncrementUpgradeLevel(UpgradeType.HPRecovery);
                manager.IncrementUpgradeLevel(UpgradeType.Revive);
                check(save.GetUpgradeLevel(UpgradeType.HPRecovery) == 4 && save.GetUpgradeLevel(UpgradeType.Revive) == 1 &&
                    database.GetUpgrade(UpgradeType.HPRecovery) != null && database.GetUpgrade(UpgradeType.Revive) != null,
                    "Historical purchased levels and registered definitions remain available for achievements");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void VerifySavedLoadout(Action<bool, string> check)
        {
            var database = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var starter = database.GetDefaultHero();
            var alternate = database.Heroes.Find(hero => hero != starter && hero.IsUnlockedByDefault);
            check(alternate != null, "Armory has an unlocked alternate hero for loadout verification");

            var root = new GameObject("Isolated saved loadout");
            root.SetActive(false);
            try
            {
                var manager = root.AddComponent<ArmoryManager>();
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                var saveField = typeof(ArmoryManager).GetField("save", fields);
                var initHeroes = typeof(ArmoryManager).GetMethod("InitHeroes", fields);
                typeof(ArmoryManager).GetField("database", fields).SetValue(manager, database);

                var save = new ArmorySave();
                save.Init();
                saveField.SetValue(manager, save);
                initHeroes.Invoke(manager, null);
                check(manager.EquippedHero == starter && save.GetHeroSave(starter.Id).IsEquipped,
                    "A new save equips the default hero");

                save.GetHeroSave(alternate.Id).IsEquipped = true;
                save.Flush();
                var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(save));
                restored.Init();
                saveField.SetValue(manager, restored);
                initHeroes.Invoke(manager, null);
                check(manager.EquippedHero == alternate && restored.GetHeroSave(alternate.Id).IsEquipped &&
                    !restored.GetHeroSave(starter.Id).IsEquipped, "Reload retains the player's alternate hero");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void VerifySlotRunes(Action<bool, string> check, IUpgradesManager upgrades)
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var database = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var armorItems = database.Items.Where(item => item.RuneTargetSlot == EquipmentSlot.Armor &&
                !item.IsDefaultItem && !item.IsUnlockedByDefault && item.ItemLevelCount > 0).Take(2).ToArray();
            var helmet = database.Items.Find(item => item.RuneTargetSlot == EquipmentSlot.Helmet &&
                !item.IsDefaultItem && !item.IsUnlockedByDefault && item.ItemLevelCount > 0);
            var defaultWeapon = database.Items.Find(item => item.RuneTargetSlot == EquipmentSlot.Weapon && item.IsDefaultItem);
            var backupWeapon = database.Items.Find(item => item is WeaponData && !item.IsDefaultItem && item.ItemLevelCount > 0);
            var damageRune = RuneInventory.Available.First(rune => rune.TargetSlot == EquipmentSlot.Armor &&
                rune.BonusType == RuneBonusType.AttackDamage && rune.BonusAmount > 0);
            var otherRunes = RuneInventory.Available.Where(rune => rune.TargetSlot == EquipmentSlot.Armor &&
                rune.BonusType != RuneBonusType.AttackDamage).Take(5).ToArray();
            var legacyStandard = otherRunes.First(rune => rune.Quality == RuneQuality.Standard && !rune.IsUnlockedByDefault);
            check(armorItems.Length == 2 && helmet != null && defaultWeapon != null && backupWeapon != null && otherRunes.Length == 5,
                "The production catalogue provides equipment and runes for verifying slot migration");

            var root = new GameObject("Isolated equipment slot runes");
            root.SetActive(false);
            var manager = root.AddComponent<ArmoryManager>();
            var previousArmory = GameController.ArmoryManager;
            var previousSaves = GameController.SaveManager;
            var previousWallets = GameController.CurrenciesManager;
            var wallets = new MemoryCurrencies();
            var persistence = new MemorySaves();
            var save = new ArmorySave();
            save.Init();
            var bagArmor = save.AddItem(armorItems[0].Id);
            var equippedArmor = save.AddItem(armorItems[1].Id);
            equippedArmor.IsEquipped = true;
            var bagHelmet = save.AddItem(helmet.Id);
            save.AddItem(backupWeapon.Id);
            typeof(ItemSaveData).GetMethod("SetLevelWithoutNotification", fields)
                .Invoke(bagHelmet, new object[] { helmet.ItemLevelCount - 1 });
            var legacySockets = typeof(ItemSaveData).GetField("socketedRuneIds", fields);
            var legacyCount = typeof(ItemSaveData).GetField("openedRuneSocketCount", fields);
            var legacyRunes = otherRunes.Append(damageRune).ToArray();
            foreach (var rune in legacyRunes)
                if (rune != legacyStandard && save.AvailableRuneAmount(rune.Id) == 0)
                    save.TryReceiveRune(rune, 1);
            legacySockets.SetValue(bagArmor, otherRunes.Take(4).Select(rune => rune.Id).ToArray());
            legacySockets.SetValue(equippedArmor, new[] { damageRune.Id, null, null, null, otherRunes[4].Id });
            legacyCount.SetValue(bagHelmet, 3);
            typeof(ArmorySave).GetField("migratedStandardRuneOwnership", fields).SetValue(save, false);
            typeof(ArmoryManager).GetField("database", fields).SetValue(manager, database);
            try
            {
                typeof(GameController).GetProperty(nameof(GameController.ArmoryManager)).SetValue(null, manager);
                typeof(GameController).GetProperty(nameof(GameController.SaveManager)).SetValue(null, persistence);
                typeof(GameController).GetProperty(nameof(GameController.CurrenciesManager)).SetValue(null, wallets);
                Load(RoundTrip(save));

                const EquipmentSlot slot = EquipmentSlot.Armor;
                int capacity = EquipmentRuneSockets.MaxSockets;
                check(EquipmentRuneSockets.GetUnlockedCount(slot) == capacity &&
                    EquipmentRuneSockets.GetRuneId(slot, 0) == damageRune.Id &&
                    EquipmentRuneSockets.GetRuneId(slot, 4) == otherRunes[4].Id,
                    "Migration preserves the equipped armor's exact rune positions before processing the bag armor");
                var migratedSlots = Enumerable.Range(0, capacity).Select(index => EquipmentRuneSockets.GetRuneId(slot, index)).ToArray();
                check(migratedSlots.All(id => !string.IsNullOrEmpty(id)) &&
                    legacyRunes.Sum(rune => save.AvailableRuneAmount(rune.Id)) == 1 &&
                    legacyRunes.All(rune => save.AvailableRuneAmount(rune.Id) + migratedSlots.Count(id => id == rune.Id) == 1),
                    "Migration fills spare open indices and returns the one surplus rune without losing or duplicating copies");
                check(EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Helmet) == 3 &&
                    EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Boots) == 1,
                    "Already drilled empty slots persist and a fresh slot has exactly one opening");

                var loaded = RoundTrip(save);
                Load(loaded);
                check(migratedSlots.SequenceEqual(Enumerable.Range(0, capacity).Select(index => EquipmentRuneSockets.GetRuneId(slot, index))) &&
                    legacyRunes.Sum(rune => save.AvailableRuneAmount(rune.Id)) == 1,
                    "Repeating initialization after saving does not re-migrate runes or duplicate the refund");

                float Baseline() => ArmoryStatsSnapshot.Calculate(manager.GetEquippedHeroLevel(), manager.GetEquippedItemLevels(), upgrades)
                    .Total.AttackDamageStat.Value;
                float Damage() => ArmoryStatsSnapshot.Current(upgrades).Total.AttackDamageStat.Value;
                float runeMultiplier = 1 + damageRune.BonusAmount / 100f;
                check(manager.GetEquippedRunes().Contains(damageRune) && Mathf.Approximately(Damage(), Baseline() * runeMultiplier),
                    "An occupied armor slot contributes its rune to total Attack Damage");
                check(!manager.TryDeleteItem(equippedArmor.Id) && manager.TrySetItemEquipped(bagArmor.Id, true) &&
                    EquipmentRuneSockets.GetRuneId(slot, 0) == damageRune.Id &&
                    manager.GetEquippedRunes().Contains(damageRune) && Mathf.Approximately(Damage(), Baseline() * runeMultiplier),
                    "Equipped armor cannot be deleted and a replacement inherits the slot rune and its bonus");
                check(manager.TryDeleteItem(equippedArmor.Id) && !manager.IsItemUnlocked(equippedArmor.Id) &&
                    EquipmentRuneSockets.GetRuneId(slot, 0) == damageRune.Id,
                    "Deleting the old armor from the bag leaves the rune on the central slot");
                check(manager.TrySetItemEquipped(bagArmor.Id, false) && manager.GetEquippedItemData(slot) == null &&
                    EquipmentRuneSockets.GetRuneId(slot, 0) == damageRune.Id &&
                    !manager.GetEquippedRunes().Contains(damageRune) && Mathf.Approximately(Damage(), Baseline()) &&
                    save.AvailableRuneAmount(damageRune.Id) == 0,
                    "An empty slot retains the rune reservation and exposes no combat bonus");
                check(!EquipmentRuneSockets.TryRemove(slot, 0, otherRunes[0]) &&
                    EquipmentRuneSockets.TryRemove(slot, 0, damageRune) && save.AvailableRuneAmount(damageRune.Id) == 1 &&
                    !EquipmentRuneSockets.TrySocket(EquipmentSlot.Helmet, 0, damageRune) &&
                    EquipmentRuneSockets.TrySocket(slot, 0, damageRune) && save.AvailableRuneAmount(damageRune.Id) == 0,
                    "Rune actions validate the expected rune and its target slot, and support empty equipment slots");
                check(manager.TrySetItemEquipped(bagArmor.Id, true) && Mathf.Approximately(Damage(), Baseline() * runeMultiplier),
                    "Re-equipping restores the retained rune bonus");

                wallets.Hammers.Deposit(EquipmentRuneSockets.HammerCost);
                int before = persistence.Calls;
                check(EquipmentRuneSockets.TryUnlockNext(EquipmentSlot.Helmet, 3) &&
                    EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Helmet) == 4 &&
                    wallets.Hammers.Amount == 0 && persistence.Calls == before + 1,
                    "Drilling an empty slot consumes the hammer cost and persists immediately");
                wallets.Hammers.Deposit(EquipmentRuneSockets.HammerCost);
                check(!EquipmentRuneSockets.TryUnlockNext(EquipmentSlot.Helmet, 3) &&
                    wallets.Hammers.Amount == EquipmentRuneSockets.HammerCost && persistence.Calls == before + 1,
                    "A stale drilling confirmation spends nothing even when there are enough hammers");
                check(manager.TrySetItemEquipped(backupWeapon.Id, true) && manager.IsItemUnlocked(defaultWeapon.Id) &&
                    manager.TryDeleteItem(defaultWeapon.Id), "An unequipped starter weapon can be deleted from the bag");
                Load(RoundTrip(save));
                check(EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Helmet) == 4 &&
                    EquipmentRuneSockets.GetRuneId(slot, 0) == damageRune.Id &&
                    manager.GetEquippedRunes().Contains(damageRune),
                    "Round-trip keeps drilled openings, rune assignments, and the occupied slot's bonus");
                check(!manager.IsItemUnlocked(defaultWeapon.Id) && manager.HasEquippedWeapon,
                    "Reload preserves deletion of a starter weapon while retaining the equipped replacement");
            }
            finally
            {
                typeof(GameController).GetProperty(nameof(GameController.ArmoryManager)).SetValue(null, previousArmory);
                typeof(GameController).GetProperty(nameof(GameController.SaveManager)).SetValue(null, previousSaves);
                typeof(GameController).GetProperty(nameof(GameController.CurrenciesManager)).SetValue(null, previousWallets);
                UnityEngine.Object.DestroyImmediate(root);
            }

            static ArmorySave RoundTrip(ArmorySave source)
            {
                source.Flush();
                var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(source));
                restored.Init();
                return restored;
            }

            void Load(ArmorySave inventory)
            {
                save = inventory;
                typeof(ArmoryManager).GetField("save", fields).SetValue(manager, inventory);
                typeof(ArmoryManager).GetProperty(nameof(ArmoryManager.Bag)).SetValue(manager,
                    new InventoryBagService(inventory, null, wallets, persistence));
                typeof(ArmoryManager).GetMethod("InitItems", fields).Invoke(manager, null);
                typeof(ArmoryManager).GetMethod("InitHeroes", fields).Invoke(manager, null);
            }
        }

        public static string VerifyLiveBagButton()
        {
            var page = GameController.MainMenuScreenBehavior.CurrentPage as MainMenuArmoryPageBehavior;
            if (page == null) throw new Exception("Open Armory first");
            var manager = GameController.ArmoryManager; var prop = typeof(ArmoryManager).GetProperty("Bag"); var original = prop.GetValue(manager);
            var save = new ArmorySave(); save.Init(); var money = new MemoryCurrencies(); money.Meta.Deposit(100); var saves = new MemorySaves();
            var bag = new InventoryBagService(save, Resources.Load<ArmoryDashboardDatabase>(ArmoryDashboardDatabase.ResourcePath), money, saves);
            var dashboard = page.GetComponent<ArmoryDashboard>();
            try
            {
                prop.SetValue(manager, bag);
                page.transform.Find("Armory Panel/Expand Bag").GetComponent<Button>().onClick.Invoke();
                var modal = page.transform.Find("Armory Modal");
                if (!modal.gameObject.activeSelf || GameController.MainMenuScreenBehavior.IsDockEnabled) throw new Exception("Expansion modal must lock dock");
                modal.Find("Panel/Confirm").GetComponent<Button>().onClick.Invoke();
                if (save.BagCapacity != 50 || money.Meta.Amount != 0 || saves.Calls != 1 || !GameController.MainMenuScreenBehavior.IsDockEnabled) throw new Exception("Live purchase did not commit once");
                return "Live authored bag button: modal, dock lock, +10 slots, one payment and persistence passed using isolated data.";
            }
            finally { dashboard.CloseModal(); prop.SetValue(manager, original); dashboard.MarkDirty(); }
        }
        public static string VerifyLiveUpgradeButton()
        {
            var page = GameController.MainMenuScreenBehavior.CurrentPage as UpgradeDashboardPage;
            if (page == null) throw new Exception("Open Upgrades first");
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var rows = (List<UpgradeDashboardPage.Row>)typeof(UpgradeDashboardPage).GetField("rows", flags).GetValue(page);
            var row = rows.Find(r => r.data.UpgradeType == UpgradeType.CritChance);
            var actualLevel = GameController.UpgradesManager.GetUpgradeLevel(row.data.UpgradeType);
            var actualGold = GameController.CurrenciesManager.GetCurrency("gold", false).Amount;
            var upgrades = new MemoryUpgrades(); upgrades.AddExisting(row.data, actualLevel);
            var wallets = new MemoryCurrencies(); wallets.Meta.Deposit(row.data.GetLevel(actualLevel + 1).Price.Amount);
            var saves = new MemorySaves(); var purchases = new PermanentUpgradeService(upgrades, wallets, saves);
            var field = typeof(UpgradeDashboardPage).GetField("purchases", flags); var original = field.GetValue(page);
            try
            {
                field.SetValue(page, purchases); row.select.onClick.Invoke(); row.buy.onClick.Invoke();
                if (upgrades.GetUpgradeLevel(row.data.UpgradeType) != actualLevel + 1 || wallets.Meta.Amount != 0 || saves.Calls != 1) throw new Exception("Live upgrade button failed");
                if (GameController.UpgradesManager.GetUpgradeLevel(row.data.UpgradeType) != actualLevel || GameController.CurrenciesManager.GetCurrency("gold", false).Amount != actualGold) throw new Exception("Player data changed during isolated UI verification");
                return "Live authored upgrade button: selection, purchase, single payment and save passed; real level and gold unchanged.";
            }
            finally { field.SetValue(page, original); typeof(UpgradeDashboardPage).GetMethod("Refresh", flags).Invoke(page, null); upgrades.Dispose(); }
        }
        private sealed class MemoryUpgrades : IUpgradesManager, IDisposable
        {
            public readonly Dictionary<UpgradeType, int> levels = new Dictionary<UpgradeType, int>();
            private readonly Dictionary<UpgradeType, UpgradeData> data = new Dictionary<UpgradeType, UpgradeData>();
            public void AddExisting(UpgradeData entry, int level) { data[entry.UpgradeType] = UnityEngine.Object.Instantiate(entry); levels[entry.UpgradeType] = level; }
            public void Add(UpgradeType type, float value)
            {
                var entry = ScriptableObject.CreateInstance<UpgradeData>();
                JsonUtility.FromJsonOverwrite("{\"upgradeType\":" + (int)type + ",\"levels\":[{\"value\":" + value.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"price\":{\"currencyId\":\"gold\",\"amount\":100}},{\"value\":2,\"price\":{\"currencyId\":\"gold\",\"amount\":200}}]}", entry);
                data[type] = entry; levels[type] = 0;
            }
            public int GetUpgradeLevel(UpgradeType type) => levels.TryGetValue(type, out var level) ? level : -1;
            public bool IsUpgradeAquired(UpgradeType type) => GetUpgradeLevel(type) >= 0;
            public UpgradeData GetUpgradeData(UpgradeType type) => data.TryGetValue(type, out var entry) ? entry : null;
            public List<UpgradeData> GetAllUpgrades() => new List<UpgradeData>(data.Values);
            public void IncrementUpgradeLevel(UpgradeType type) { levels[type]++; data[type].SetLevel(levels[type]); }
            public void OnStageLoaded() { } public void OnStageUnloaded() { }
            public void Dispose() { foreach (var entry in data.Values) UnityEngine.Object.DestroyImmediate(entry); }
        }
        private sealed class MemorySaves : ISaveManager
        {
            public int Calls;
            public PlayerProgressionSave Profile;
            public T GetSave<T>(int id) where T : ISave, new() => new T();
            public T GetSave<T>(string id) where T : ISave, new() => Profile is T profile ? profile : new T();
            public void Save(bool multithreading = false) { Calls++; }
        }
        private sealed class MemoryCurrencies : ICurrenciesManager
        {
            public readonly CurrencySave Meta = new CurrencySave(), Gameplay = new CurrencySave(), Hammers = new CurrencySave();
            public CurrencySave GetCurrency(string id, bool gameplay) => id == "gold" ? gameplay ? Gameplay : Meta :
                !gameplay && id == EquipmentRuneSockets.HammerCurrencyId ? Hammers : null;
            public CurrencySave GetDefaultCurrency(bool gameplay) => gameplay ? Gameplay : Meta;
            public List<CurrencySave> GetAllCurrencies(bool gameplay) => new List<CurrencySave> { GetDefaultCurrency(gameplay) };
            public void ApplyGameplayAmounts() { Meta.Deposit(Gameplay.Amount); Gameplay.Clear(); }
            public void EraseGameplayAmounts() { Gameplay.Clear(); }
        }
    }
}
