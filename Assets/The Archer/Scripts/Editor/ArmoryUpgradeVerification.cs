using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Crafting;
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
        private static void RunFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Run);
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
                var rolls = save.PendingEquipment.Select(entry => entry.rollSeed).ToArray();
                var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(save)); restored.Init();
                check(restored.BagCapacity == 50 && restored.UsedSlots == 40 && rolls.Length == 2 &&
                    restored.PendingEquipment.Select(entry => entry.rollSeed).SequenceEqual(rolls),
                    "Bag and each pending roll survive save roundtrip");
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
                    VerifyEquipmentStatRanges(check);
                    VerifyPlayerLevelRequirement(check);
                    VerifyEquipmentSets(check);
                    VerifySunwoodBaseStats(check);
                }
                return "Armory / Upgrades: " + checks + " isolated checks passed. Player data untouched.";
            }
            finally { UnityEngine.Object.DestroyImmediate(config); upgrades.Dispose(); }
        }

        private static void VerifyEquipmentStatRanges(Action<bool, string> check)
        {
            const BindingFlags nonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
            var add = typeof(ArmorySave).GetMethod("AddItem", nonPublic, null, new[] { typeof(ItemData), typeof(int) }, null);
            var resolve = typeof(ItemSaveData).GetMethod("ResolveLevel", nonPublic);
            var bow = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/The Archer/Scriptables/Armory/Items/Bow.asset");
            var baseStat = bow.GetItemLevel(0).Stats.Find(stat => stat.StatType == StatType.Damage);
            var upgradeStat = bow.GetItemLevel(1).Stats.Find(stat => stat.StatType == StatType.Damage);
            check(baseStat.MinValue < baseStat.MaxValue && baseStat.GetRolledValue(0) == baseStat.MinValue &&
                baseStat.GetRolledValue(1) == baseStat.MaxValue, "Unity imports both Inspector endpoints and includes the range boundaries");

            var save = new ArmorySave();
            save.Init();
            var seeded = (ItemSaveData)add.Invoke(save, new object[] { bow, 123 });
            float Damage(ItemSaveData item, int level) => ((ItemLevel)resolve.Invoke(item, new object[] { bow, level })).GetStatValue(StatType.Damage);
            float damage = Damage(seeded, 0);
            float next = Damage(seeded, 1);
            check(damage >= baseStat.MinValue && damage <= baseStat.MaxValue && next >= upgradeStat.MinValue && next <= upgradeStat.MaxValue,
                "New equipment and its next level are within their own configured ranges");
            if (upgradeStat.MinValue < upgradeStat.MaxValue)
            {
                float roll = (float)new System.Random(123).NextDouble();
                check(damage == RoundedRoll(0) && next == RoundedRoll(1),
                    "Upgrades retain the seeded roll percentile before rounding each level to whole points");

                float RoundedRoll(int level) => EquipmentStatData.WholeUnits(StatType.Damage,
                    bow.ItemLevels[level].Stats.Find(stat => stat.StatType == StatType.Damage).GetRolledValue(roll));
            }

            check(ReferenceEquals(seeded, add.Invoke(save, new object[] { bow, 456 })) && Damage(seeded, 0) == damage,
                "Receiving a duplicate does not overwrite an owned item's stats");
            seeded.Level = 1;
            save.Flush();
            var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(save));
            restored.Init();
            check(restored.GetItem(bow.Id).Level == 1 && Damage(restored.GetItem(bow.Id), 1) == next,
                "Save roundtrip retains the rolled next-level value after an upgrade");

            var legacy = JsonUtility.FromJson<ItemSaveData>($"{{\"id\":\"{bow.Id}\",\"level\":1}}");
            check(Damage(legacy, 1) == upgradeStat.Value, "Existing inventory still uses its original stats");
            var pending = new ArmorySave(); pending.Init(); pending.QueueEquipment(bow.Id); pending.Flush();
            var loadedPending = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(pending)); loadedPending.Init();
            int rollSeed = pending.PendingEquipment[0].rollSeed;
            check(rollSeed > 0 && loadedPending.PendingEquipment[0].rollSeed == rollSeed,
                "Equipment awaiting a bag slot retains its roll seed after loading");
        }

        private static void VerifyPlayerLevelRequirement(Action<bool, string> check)
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var stock = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var database = UnityEngine.Object.Instantiate(stock);
            var starter = UnityEngine.Object.Instantiate(stock.Items.OfType<WeaponData>().First(weapon => weapon.IsDefaultItem));
            var gated = UnityEngine.Object.Instantiate(stock.Items.OfType<WeaponData>().First(weapon => !weapon.IsDefaultItem));
            var root = new GameObject("Isolated equipment level requirements");
            root.SetActive(false);
            var manager = root.AddComponent<ArmoryManager>();
            var saveManager = typeof(GameController).GetProperty(nameof(GameController.SaveManager));
            var previous = GameController.SaveManager;
            var threshold = typeof(ItemData).GetField("playerLevelThreshold", fields);
            int levelTwoXp = PlayerXpCurve.Evaluate(0).XpToNextLevel;
            int levelThreeXp = levelTwoXp + PlayerXpCurve.Evaluate(levelTwoXp).XpToNextLevel;
            var persistence = new MemorySaves();

            try
            {
                typeof(ArmoryDatabase).GetField("items", fields).SetValue(database, new List<ItemData> { starter, gated });
                typeof(ArmoryManager).GetField("database", fields).SetValue(manager, database);
                JsonUtility.FromJsonOverwrite("{\"isDefaultItem\":false,\"isUnlockedByDefault\":false}", gated);
                threshold.SetValue(starter, 0);
                threshold.SetValue(gated, 2);
                saveManager.SetValue(null, persistence);

                var inventory = new ArmorySave(); inventory.Init();
                var candidate = inventory.AddItem(gated.Id);
                SetAccountLevel(levelTwoXp);
                Load(inventory);
                check(PlayerProgression.Current.Level == 2 && manager.GetEquippedItemData(EquipmentSlot.Weapon) == starter &&
                    manager.GetItemEquipBlockReason(gated.Id) == "Account Lv. 3 required", "At the configured threshold, equipment requests the following account level");
                var translations = Resources.Load<MrX.Localization.MenuTranslations>("Menu Translations");
                check(translations.Translate(manager.GetItemEquipBlockReason(gated.Id), "vi") == "Cần cấp tài khoản 3",
                    "The player sees the actual required account level in Vietnamese");
                candidate.IsEquipped = true;
                check(!manager.TrySetItemEquipped(gated.Id, true) && !candidate.IsEquipped && persistence.Calls == 0 &&
                    manager.GetEquippedItemData(EquipmentSlot.Weapon) == starter, "A rejected replacement leaves the loadout and save unchanged");

                SetAccountLevel(levelThreeXp);
                check(manager.GetItemEquipBlockReason(gated.Id) == null && manager.TrySetItemEquipped(gated.Id, true) &&
                    manager.GetEquippedItemData(EquipmentSlot.Weapon) == gated, "One level above the threshold permits replacing a weapon");

                inventory.Flush();
                var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(inventory)); restored.Init();
                SetAccountLevel(levelTwoXp);
                typeof(ArmoryManager).GetMethod("RevalidateEquippedItems", fields).Invoke(manager, null);
                check(!candidate.IsEquipped && manager.GetEquippedItemData(EquipmentSlot.Weapon) == starter,
                    "Dropping below the requirement returns equipment to the bag and equips an eligible weapon");
                Load(restored);
                check(restored.GetItem(gated.Id) is { IsEquipped: false } && manager.GetEquippedItemData(EquipmentSlot.Weapon) == starter,
                    "Loading an ineligible saved weapon retains ownership and replaces it with the eligible starter");
                manager.TrySetItemEquipped(starter.Id, false);
                check(manager.GetItemDeletionBlockReason(starter.Id) == "Last weapon protected", "The only eligible weapon is protected from deletion");

                threshold.SetValue(starter, 2);
                var fresh = new ArmorySave(); fresh.Init();
                Load(fresh);
                check(fresh.GetItem(starter.Id) is { IsEquipped: false } && !manager.HasEquippedWeapon,
                    "A level-locked starter may be received but never auto-equips");
            }
            finally
            {
                saveManager.SetValue(null, previous);
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(database);
                UnityEngine.Object.DestroyImmediate(starter);
                UnityEngine.Object.DestroyImmediate(gated);
            }

            void SetAccountLevel(int xp) => persistence.Profile = JsonUtility.FromJson<PlayerProgressionSave>($"{{\"totalXp\":{xp}}}");
            void Load(ArmorySave inventory)
            {
                typeof(ArmoryManager).GetField("save", fields).SetValue(manager, inventory);
                typeof(ArmoryManager).GetMethod("InitHeroes", fields).Invoke(manager, null);
                typeof(ArmoryManager).GetMethod("InitItems", fields).Invoke(manager, null);
            }
        }

        private static void VerifyEquipmentSets(Action<bool, string> check)
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var catalog = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            // Every set holds ten pieces, plus the weapons of the three heroes who do not use its bow.
            var campaign = catalog.Items.ToArray();
            check(campaign.Length == 390 && campaign.All(piece => piece != null && piece.EquipmentSet != null &&
                piece.Icon != null && !string.IsNullOrWhiteSpace(piece.Id) && piece.ItemLevelCount > 0) &&
                catalog.Items.Select(piece => piece.Id).Distinct().Count() == catalog.ItemsCount,
                "The campaign registers 390 distinct equipment pieces with icons and levels");

            var sets = campaign.Select(piece => piece.EquipmentSet).Distinct().ToArray();
            var rarities = new[] { ItemRarityType.Common, ItemRarityType.Uncommon, ItemRarityType.Rare };
            check(sets.Length == 30 && sets.All(group => group.Pieces.Count == 10 &&
                group.Pieces.All(piece => piece != null && piece.EquipmentSet == group && catalog.GetItem(piece.Id) == piece) &&
                group.Pieces.Select(piece => piece.RuneTargetSlot).Distinct().Count() == 10),
                "Every set has one registered piece for each of the ten active slots");
            var weapons = campaign.OfType<WeaponData>().ToArray();
            foreach (var hero in catalog.Heroes)
                check(sets.All(group =>
                    {
                        var own = weapons.Where(weapon => weapon.EquipmentSet == group && weapon.AllowsHero(hero)).ToArray();
                        var bow = group.Pieces.Single(piece => piece.RuneTargetSlot == EquipmentSlot.Weapon);
                        return own.Length == 1 && own[0].WeaponPrefab != null && catalog.GetWeaponAnimationsSet(hero.Id, own[0].Id) != null &&
                            own[0].PlayerLevelThreshold == bow.PlayerLevelThreshold && own[0].ItemLevelCount == bow.ItemLevelCount &&
                            own[0].ItemLevels.All(level => level.ItemRarity == bow.ItemLevels[0].ItemRarity);
                    }), $"{hero.Name} has one usable weapon in each set, with the level and rarity of its bow");
            foreach (var group in sets)
            {
                var rarity = group.Pieces[0].ItemLevels[0].ItemRarity;
                check(group.Pieces.All(piece => piece.ItemLevels.All(level => level.ItemRarity == rarity)) &&
                    group.Pieces.Select(piece => piece.PlayerLevelThreshold).OrderBy(level => level)
                        .SequenceEqual(group.Tier == 1 ? Enumerable.Repeat(0, 10) : Enumerable.Range((group.Tier - 1) * 10, 10)),
                    $"{group.name} matches the rarity and level requirements of its tier");
            }
            check(Enumerable.Range(1, 10).All(tier => sets.Where(group => group.Tier == tier)
                .Select(group => group.Pieces[0].ItemLevels[0].ItemRarity).OrderBy(rarity => rarity).SequenceEqual(rarities)),
                "Each campaign tier includes Common, Uncommon and Rare sets");

            // Exercise the optional milestones on copies. The live starter set has no set bonuses.
            var starter = catalog.Items.OfType<WeaponData>().Single(item => item.IsDefaultItem).EquipmentSet;
            check(starter.Tier == 1 && starter.Pieces.All(item => item.ItemLevelCount == 5) &&
                starter.SetBonuses.Count == 0 && starter.EnhancementBonuses.Count == 0,
                "Starter pieces support +0 through +4 without extra set milestones");
            var database = UnityEngine.Object.Instantiate(catalog);
            var set = UnityEngine.Object.Instantiate(starter);
            var pieces = starter.Pieces.Select(piece => UnityEngine.Object.Instantiate(piece)).ToArray();
            var root = new GameObject("Isolated equipment set verification");
            root.SetActive(false);
            var manager = root.AddComponent<ArmoryManager>();
            var saveManager = typeof(GameController).GetProperty(nameof(GameController.SaveManager));
            var previous = GameController.SaveManager;
            var inventory = new ArmorySave(); inventory.Init();
            var persistence = new MemorySaves { Profile = JsonUtility.FromJson<PlayerProgressionSave>($"{{\"totalXp\":{PlayerXpCurve.MaxTotalXp}}}") };

            try
            {
                EquipmentBonusMilestone Bonus(int count, StatType type, int amount) =>
                    JsonUtility.FromJson<EquipmentBonusMilestone>($"{{\"requiredCount\":{count},\"statType\":{(int)type},\"amount\":{amount}}}");
                typeof(EquipmentSetData).GetField("pieces", fields).SetValue(set, pieces);
                typeof(EquipmentSetData).GetField("setBonuses", fields).SetValue(set,
                    new[] { Bonus(2, StatType.HP, 120), Bonus(4, StatType.Damage, 24) });
                typeof(EquipmentSetData).GetField("enhancementBonuses", fields).SetValue(set,
                    new[] { Bonus(2, StatType.LifeRegeneration, 1), Bonus(4, StatType.CriticalChance, 2) });
                database.Items.Clear();
                foreach (var piece in pieces)
                {
                    typeof(ItemData).GetField("equipmentSet", fields).SetValue(piece, set);
                    database.Items.Add(piece);
                }
                saveManager.SetValue(null, persistence);
                typeof(ArmoryManager).GetField("database", fields).SetValue(manager, database);
                typeof(ArmoryManager).GetField("save", fields).SetValue(manager, inventory);
                var add = typeof(ArmorySave).GetMethod("AddItem", fields, null, new[] { typeof(ItemData), typeof(int) }, null);
                foreach (var piece in pieces) add.Invoke(inventory, new object[] { piece, 179 });
                typeof(ArmoryManager).GetMethod("InitHeroes", fields).Invoke(manager, null);
                typeof(ArmoryManager).GetMethod("InitItems", fields).Invoke(manager, null);

                var activeBonuses = typeof(ArmoryManager).GetMethod("GetActiveEquipmentBonuses", fields);
                IEnumerable<EquipmentBonusMilestone> Bonuses() => (IEnumerable<EquipmentBonusMilestone>)activeBonuses.Invoke(manager, null);
                check(manager.GetEquippedSetPieceCount(set) == 0 && !Bonuses().Any(), "Pieces in the bag do not activate set bonuses");
                var sample = pieces.Where(piece => piece.RuneTargetSlot != EquipmentSlot.Weapon).Take(4).ToArray();
                foreach (var piece in sample.Take(2)) manager.TrySetItemEquipped(piece.Id, true);
                check(manager.GetEquippedSetPieceCount(set) == 2 && Bonuses().Count() == 1 && Bonuses().Single().StatType == StatType.HP,
                    "Equipping two matching pieces unlocks the HP bonus once");

                foreach (var piece in sample.Skip(2)) manager.TrySetItemEquipped(piece.Id, true);
                inventory.GetItem(sample[0].Id).Level = 2;
                inventory.GetItem(sample[1].Id).Level = 4;
                var hero = database.GetDefaultHero().GetHeroLevel(0);
                var baseline = ArmoryStatsSnapshot.Calculate(hero, manager.GetEquippedItemLevels(), null).Total;
                var stats = ArmoryStatsSnapshot.Calculate(hero, manager.GetEquippedItemLevels(), null).Total;
                typeof(Player.PlayerStatsHandler).GetMethod("ApplyEquipmentBonuses", fields).Invoke(stats, new object[] { Bonuses() });
                check(manager.GetEquippedSetPieceCount(set) == 4 &&
                    Mathf.Approximately(stats.MaxHPStat.InitialValue - baseline.MaxHPStat.InitialValue, 120) &&
                    Mathf.Approximately(stats.AttackDamageStat.InitialValue - baseline.AttackDamageStat.InitialValue, 24) &&
                    Mathf.Approximately(stats.CriticalChance - baseline.CriticalChance, 2) &&
                    Mathf.Approximately(stats.LifeRegeneration - baseline.LifeRegeneration, 2),
                    "Combat receives both set milestones and each eligible piece's enhancement bonuses");

                check(manager.TrySetItemEquipped(sample[1].Id, false) && manager.GetEquippedSetPieceCount(set) == 3 &&
                    Bonuses().Select(bonus => bonus.StatType).OrderBy(type => type)
                        .SequenceEqual(new[] { StatType.HP, StatType.LifeRegeneration }.OrderBy(type => type)),
                    "Removing a piece disables the four-piece bonus and its own enhancement bonuses");
            }
            finally
            {
                saveManager.SetValue(null, previous);
                UnityEngine.Object.DestroyImmediate(root);
                foreach (var piece in pieces) UnityEngine.Object.DestroyImmediate(piece);
                UnityEngine.Object.DestroyImmediate(set);
                UnityEngine.Object.DestroyImmediate(database);
            }
        }

        private static void VerifySunwoodBaseStats(Action<bool, string> check)
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var database = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var bow = database.Items.OfType<WeaponData>().Single(item => item.IsDefaultItem);
            var types = new[] { StatType.PhysicalAttackPercent, StatType.MaxMana };
            check(bow.UsesBaseStats && bow.EquipmentSet.Tier == 1 &&
                bow.GetItemLevel(0).ItemRarity == ItemRarityType.Common,
                "The equipped starter bow uses the tier-one Common base table");
            var expectedFixed = new[] { 5f, 10f, 5f, 10f };
            check(bow.FixedStats.Select(stat => stat.StatType).SequenceEqual(new[]
                {
                    StatType.BasePhysicalAttackMin, StatType.BasePhysicalAttackMax,
                    StatType.BaseMagicAttackMin, StatType.BaseMagicAttackMax
                }) && bow.FixedStats.Select(stat => stat.Value).SequenceEqual(expectedFixed),
                "The bow has fixed endpoints for physical and magic attack");

            int cap = bow.ItemLevelCount - 1;
            var authored = bow.GetItemLevel(0).Stats;
            check(cap == 4 && bow.UsesPerLevelEnhancementStats && bow.BaseStats.PhysicalAttackIsPercent &&
                Enumerable.Range(0, cap).All(index => bow.GetItemLevel(index).Stats.Select(stat => stat.StatType).SequenceEqual(types)) &&
                bow.GetItemLevel(cap).Stats.Select(stat => stat.StatType).SequenceEqual(types.Append(StatType.StaminaRecoveryPerFiveSeconds)) &&
                bow.GetItemLevel(cap).Price == bow.ItemLevels[cap].Price && bow.GetItemLevel(cap).AttachedAbilities == bow.ItemLevels[cap].AttachedAbilities,
                "Sunwood Bow keeps the base stat types and level metadata and unlocks stamina recovery at +4");

            float[] ApplyGrowth(float[] original, int level) => new[]
            {
                original[0] + 10 * level,
                original[1]
            };

            var add = typeof(ArmorySave).GetMethod("AddItem", fields, null, new[] { typeof(ItemData), typeof(int) }, null);
            var resolve = typeof(ItemSaveData).GetMethod("ResolveLevel", fields);
            var fixedStats = typeof(ItemLevel).GetProperty("FixedStats", fields);
            ItemLevel Resolve(ItemSaveData save, int level) => (ItemLevel)resolve.Invoke(save, new object[] { bow, level });
            float[] FixedValues(ItemLevel level) => ((IReadOnlyList<FixedEquipmentStat>)fixedStats.GetValue(level))
                .Select(stat => stat.Value).ToArray();
            var inventory = new ArmorySave(); inventory.Init();
            const int seed = 231;
            var candidate = (ItemSaveData)add.Invoke(inventory, new object[] { bow, seed });
            var picked = Resolve(candidate, 0).Stats.Select(stat => stat.Value).ToArray();
            var fixedRolls = FixedValues(Resolve(candidate, 0));
            check(fixedRolls.SequenceEqual(expectedFixed), "Acquisition preserves the fixed attack endpoints");
            var random = new System.Random(seed);
            var ranges = bow.BaseStats.GetStatsForAuthoring();
            check(ranges.Select(stat => stat.MinValue).SequenceEqual(new[] { 5f, 1f }) &&
                ranges.Select(stat => stat.MaxValue).SequenceEqual(new[] { 10f, 5f }),
                "Attack percentage and mana rolls retain their authored ranges");
            check(picked.SequenceEqual(ranges.Select(stat => EquipmentStatData.WholeUnits(stat.StatType,
                    stat.GetRolledValue((float)random.NextDouble())))) &&
                picked.Zip(authored, (value, stat) => value >= stat.MinValue && value <= stat.MaxValue).All(valid => valid),
                "Acquisition independently rolls each enhanceable base stat");
            check(ReferenceEquals(candidate, add.Invoke(inventory, new object[] { bow, 501 })) &&
                Resolve(candidate, 0).Stats.Select(stat => stat.Value).SequenceEqual(picked) &&
                Enumerable.Range(1, cap).All(level => Resolve(candidate, level).Stats.Take(types.Length)
                    .Select(stat => stat.Value).SequenceEqual(ApplyGrowth(picked, level))),
                "Every enhancement level applies predictable growth to the same base roll");
            check(Enumerable.Range(0, cap + 1).All(level => FixedValues(Resolve(candidate, level)).SequenceEqual(fixedRolls)),
                "Duplicate grants and enhancement keep all four attack endpoints");

            candidate.Level = cap;
            inventory.Flush();
            var reloaded = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(inventory)); reloaded.Init();
            var resolvedCap = Resolve(reloaded.GetItem(bow.Id), cap);
            check(reloaded.GetItem(bow.Id).Level == cap && resolvedCap.Stats.Take(types.Length).Select(stat => stat.Value)
                .SequenceEqual(ApplyGrowth(picked, cap)) && resolvedCap.GetStatValue(StatType.StaminaRecoveryPerFiveSeconds) == 50,
                "Reloading preserves rolled percentage and flat values, level growth, and the +4 reward");
            check(FixedValues(resolvedCap).SequenceEqual(fixedRolls), "Reloading preserves all four attack endpoints");

            var legacy = JsonUtility.FromJson<ItemSaveData>(
                $"{{\"id\":\"{bow.Id}\",\"level\":3,\"rolledLevels\":[{{\"stats\":[{{\"type\":0,\"value\":7}},{{\"type\":7,\"value\":21.5}}]}},{{\"stats\":[{{\"type\":0,\"value\":27}},{{\"type\":1,\"value\":4.1}}]}}]}}");
            float[] migrated = Resolve(legacy, legacy.Level).Stats.Select(stat => stat.Value).ToArray();
            var expected = ApplyGrowth(new[] { 7f, 3f }, legacy.Level);
            check(legacy.Level == 3 && migrated.SequenceEqual(expected) &&
                JsonUtility.ToJson(legacy).Contains("\"value\":27"), "Old per-level rolls migrate by their first saved value and remain stored for future enhancement work");
            var migratedFixed = FixedValues(Resolve(legacy, 0));
            var reloadedLegacy = JsonUtility.FromJson<ItemSaveData>(JsonUtility.ToJson(legacy));
            check(migratedFixed.SequenceEqual(expectedFixed) &&
                FixedValues(Resolve(reloadedLegacy, cap)).SequenceEqual(migratedFixed),
                "Old equipment receives stable attack endpoints during migration");

            var previousWeaponSave = JsonUtility.FromJson<ItemSaveData>(
                $"{{\"id\":\"{bow.Id}\",\"level\":1,\"weaponBaseRolls\":[{{\"type\":0,\"value\":29}},{{\"type\":7,\"value\":20}},{{\"type\":1,\"value\":4}}]}}");
            var migratedWeapon = Resolve(previousWeaponSave, 1);
            check(migratedWeapon.GetStatValue(StatType.PhysicalAttackPercent) == 20 &&
                migratedWeapon.GetStatValue(StatType.MaxMana) == 3 && !migratedWeapon.HasStat(StatType.Accuracy) &&
                !migratedWeapon.HasStat(StatType.HP) && !migratedWeapon.HasStat(StatType.Damage),
                "Legacy attack is clamped to 10 before +1 growth and missing mana uses the default");

            var materials = new CraftingInventorySave();
            var craftInventory = new ArmorySave(); craftInventory.Init();
            var crafting = new EquipmentCrafting(database, craftInventory, materials, new MemorySaves());
            if (bow.Crafting.requiredFragments > 0)
                materials.Add(CraftingInventorySave.FragmentKey(bow.Id), bow.Crafting.requiredFragments);
            foreach (var entry in bow.Crafting.materials)
                materials.Add(CraftingInventorySave.MaterialKey(entry.material), entry.amount);
            check(crafting.GetQuote(bow.Id).output.Stats.Select(stat => stat.StatType).SequenceEqual(types) &&
                crafting.TryCraft(bow.Id) == CraftResult.Success && Resolve(craftInventory.GetItem(bow.Id), 0).Stats.Count == types.Length,
                "Crafting preview and actual crafting both use the enhanceable base stat profile");

            var hero = database.GetDefaultHero().GetHeroLevel(0);
            var combat = ArmoryStatsSnapshot.Calculate(hero, new[] { Resolve(candidate, cap) }, null);
            var enhanced = ApplyGrowth(picked, cap);
            check(Mathf.Approximately(combat.Total.AttackDamageStat.Value,
                    (combat.HeroOnly.AttackDamageStat.Value + (fixedRolls[0] + fixedRolls[1]) * .5f) * (1f + enhanced[0] / 100f)) &&
                Mathf.Approximately(combat.Total.MaxMana, combat.HeroOnly.MaxMana + enhanced[1]) &&
                Mathf.Approximately(combat.Total.MaxHPStat.Value, combat.HeroOnly.MaxHPStat.Value) &&
                Mathf.Approximately(combat.Total.AttackSpeedStat.Value, combat.HeroOnly.AttackSpeedStat.Value) &&
                combat.Total.StaminaRecoveryPerFiveSeconds == 50,
                "Combat resolves physical damage, mana and the recovery reward");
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
            VerifyHeroCardUnlock(check, hero);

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

        private static void VerifyHeroCardUnlock(Action<bool, string> check, HeroData source)
        {
            var hero = UnityEngine.Object.Instantiate(source);
            try
            {
                var data = new SerializedObject(hero);
                void Configure(int accountLevel, int cards)
                {
                    data.FindProperty("isDefaultHero").boolValue = false;
                    data.FindProperty("isUnlockedByDefault").boolValue = false;
                    data.FindProperty("openInEditor").boolValue = false;
                    data.FindProperty("unlockAccountLevel").intValue = accountLevel;
                    data.FindProperty("unlockCards").intValue = cards;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }

                // Old saves already carry the plain unlock flag, from Editor testing or an earlier account level rule.
                Configure(-1, 10);
                var save = new HeroSaveData(hero.Id) { IsUnlocked = true };
                save.RefreshAccess(hero, 99);
                save.TryAddShards(9);
                check(!save.IsUnlocked && save.CanCollectUnlockCards(hero) && !save.CanReceiveCardDrop(hero) &&
                    !save.TryUnlockWithCards(hero) && save.Shards == 9,
                    "A locked hero stays out of random card drops and does not open with 9 of 10 cards");

                save.TryAddShards(3);
                check(save.TryUnlockWithCards(hero) && save.IsUnlocked && save.Shards == 2 && save.CanReceiveCardDrop(hero) &&
                    !save.TryUnlockWithCards(hero) && save.Shards == 2,
                    "Ten cards open the hero once and leave the extra cards");

                var restored = JsonUtility.FromJson<HeroSaveData>(JsonUtility.ToJson(save));
                restored.RefreshAccess(hero, 1);
                check(restored.IsUnlocked && restored.Shards == 2, "A hero opened with cards stays open after loading");

                Configure(-1, 0);
                restored.RefreshAccess(hero, 99);
                check(!restored.IsUnlocked && !restored.CanCollectUnlockCards(hero), "Setting the card count to 0 locks the hero again");
            }
            finally { UnityEngine.Object.DestroyImmediate(hero); }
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
            var alternates = database.Heroes.FindAll(hero => hero != starter);
            check(alternates.Count > 0, "Armory has an alternate hero for loadout verification");
            // Every hero counts: some are open to players and some are still locked.
            foreach (var alternate in alternates) VerifySavedLoadout(check, database, starter, alternate);
        }

        private static void VerifySavedLoadout(Action<bool, string> check, ArmoryDatabase database, HeroData starter, HeroData alternate)
        {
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

                var other = save.GetHeroSave(alternate.Id);
                other.IsUnlocked = true;
                other.TryAddShards(120);
                other.IsEquipped = true;
                bool locked = alternate.IsLockedForAccount(PlayerProgression.Current.Level);
                if (locked)
                {
                    check(!other.IsUnlocked && !other.IsEquipped && manager.EquippedHero == starter &&
                        !other.TryUpgradeWithShards(alternate.HeroLevelCount), "Restricted hero cannot be selected or upgraded");
                    // Simulate a previously equipped hero in a legacy save.
                    other = new HeroSaveData(alternate.Id) { IsUnlocked = true, IsEquipped = true };
                    other.TryAddShards(120);
                    save.GetHeroes()[save.GetHeroes().FindIndex(h => h.Id == alternate.Id)] = other;
                    save.GetHeroSave(starter.Id).IsEquipped = false;
                }
                save.Flush();
                var restored = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(save));
                restored.Init();
                saveField.SetValue(manager, restored);
                initHeroes.Invoke(manager, null);
                var loaded = restored.GetHeroSave(alternate.Id);
                check(manager.EquippedHero == (locked ? starter : alternate) && loaded.IsEquipped == !locked &&
                    restored.GetHeroSave(starter.Id).IsEquipped == locked && loaded.Shards == 120 &&
                    loaded.IsUnlocked == !locked, "Reload respects hero availability and preserves cards");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void VerifySlotRunes(Action<bool, string> check, IUpgradesManager upgrades)
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var database = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var armorItems = database.Items.Where(item => item.RuneTargetSlot == EquipmentSlot.Armor &&
                !item.IsDefaultItem && !item.IsUnlockedByDefault && item.ItemLevelCount > 0 && item.MeetsPlayerLevelRequirement(1)).Take(2).ToArray();
            var helmet = database.Items.Find(item => item.RuneTargetSlot == EquipmentSlot.Helmet &&
                !item.IsDefaultItem && !item.IsUnlockedByDefault && item.ItemLevelCount > 0);
            var defaultWeapon = database.Items.Find(item => item.RuneTargetSlot == EquipmentSlot.Weapon && item.IsDefaultItem);
            var backupWeapon = database.Items.Find(item => item is WeaponData && !item.IsDefaultItem && item.ItemLevelCount > 0 && item.MeetsPlayerLevelRequirement(1));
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
            var persistence = new MemorySaves { Profile = JsonUtility.FromJson<PlayerProgressionSave>($"{{\"totalXp\":{PlayerXpCurve.MaxTotalXp}}}") };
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
                var firstArmor = manager.GetEquippedItemSave(slot);
                var addCopy = typeof(ArmoryManager).GetMethod("AddEquipmentLootToBag", fields);
                var equipCopy = typeof(ArmoryManager).GetMethod("TrySetItemEquipped", fields);
                var deleteCopy = typeof(ArmoryManager).GetMethod("TryDeleteItem", fields);
                check((bool)addCopy.Invoke(manager, new object[] { armorItems[0], 321 }), "Duplicate armor fits in the bag");
                var duplicate = save.GetItems().Last(item => item.Id == bagArmor.Id);
                firstArmor.Level = Math.Min(1, armorItems[0].ItemLevelCount - 1);
                check(duplicate != firstArmor && !duplicate.IsEquipped && duplicate.Level == 0 &&
                    (bool)equipCopy.Invoke(manager, new object[] { duplicate, true }) && manager.GetEquippedItemSave(slot) == duplicate &&
                    !firstArmor.IsEquipped && manager.GetEquippedRunes().Contains(damageRune),
                    "Equipping a copy of the same armor updates the selected instance and retains the slot rune");
                Load(RoundTrip(save));
                var equippedCopy = manager.GetEquippedItemSave(slot);
                var olderCopy = save.GetItems().First(item => item.Id == bagArmor.Id);
                check(equippedCopy != olderCopy && equippedCopy.Level == 0 && (bool)deleteCopy.Invoke(manager, new object[] { olderCopy }) &&
                    manager.IsItemUnlocked(bagArmor.Id) && manager.GetEquippedItemSave(slot) == equippedCopy,
                    "Reload and deletion preserve the intended equipped copy");

                int[] hammerCosts = { 10, 20, 40, 80 };
                check(hammerCosts.Length == capacity - 1 && EquipmentRuneSockets.GetUnlockHammerCost(0) == 0 &&
                    EquipmentRuneSockets.GetUnlockHammerCost(-1) == 0 && EquipmentRuneSockets.GetUnlockHammerCost(capacity) == 0,
                    "The initial socket is free and out-of-range indices have no unlock cost");
                for (int index = 1; index < capacity; index++)
                {
                    int cost = hammerCosts[index - 1];
                    check(EquipmentRuneSockets.GetUnlockHammerCost(index) == cost,
                        $"Socket {index + 1} costs {cost} hammers");

                    wallets.Hammers.Deposit(cost - 1);
                    int beforePurchase = persistence.Calls;
                    check(!EquipmentRuneSockets.CanUnlockNext(EquipmentSlot.Boots) &&
                        !EquipmentRuneSockets.TryUnlockNext(EquipmentSlot.Boots, index) &&
                        wallets.Hammers.Amount == cost - 1 && persistence.Calls == beforePurchase &&
                        EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Boots) == index,
                        $"Socket {index + 1} cannot open when one hammer short");

                    wallets.Hammers.Deposit(1);
                    check(EquipmentRuneSockets.CanUnlockNext(EquipmentSlot.Boots) &&
                        EquipmentRuneSockets.TryUnlockNext(EquipmentSlot.Boots, index) &&
                        EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Boots) == index + 1 &&
                        wallets.Hammers.Amount == 0 && persistence.Calls == beforePurchase + 1,
                        $"Socket {index + 1} consumes exactly {cost} hammers and persists once");
                }

                check(EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Helmet) == 3,
                    "Drilling the boots leaves the helmet's previous openings intact");
                wallets.Hammers.Deposit(40);
                int before = persistence.Calls;
                check(EquipmentRuneSockets.TryUnlockNext(EquipmentSlot.Helmet, 3) &&
                    EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Helmet) == 4 &&
                    wallets.Hammers.Amount == 0 && persistence.Calls == before + 1,
                    "A migrated empty helmet slot can open its fourth socket for forty hammers");
                wallets.Hammers.Deposit(80);
                check(EquipmentRuneSockets.CanUnlockNext(EquipmentSlot.Helmet) &&
                    !EquipmentRuneSockets.TryUnlockNext(EquipmentSlot.Helmet, 3) &&
                    wallets.Hammers.Amount == 80 && persistence.Calls == before + 1 &&
                    EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Helmet) == 4,
                    "A stale drilling confirmation spends nothing even when there are enough hammers");
                check(!EquipmentRuneSockets.CanUnlockNext(EquipmentSlot.Boots) &&
                    !EquipmentRuneSockets.TryUnlockNext(EquipmentSlot.Boots, capacity) &&
                    wallets.Hammers.Amount == 80 && persistence.Calls == before + 1,
                    "A fully opened slot rejects extra drilling without payment or persistence");
                check(manager.TrySetItemEquipped(backupWeapon.Id, true) && manager.IsItemUnlocked(defaultWeapon.Id) &&
                    manager.TryDeleteItem(defaultWeapon.Id), "An unequipped starter weapon can be deleted from the bag");
                Load(RoundTrip(save));
                check(EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Helmet) == 4 &&
                    EquipmentRuneSockets.GetUnlockedCount(EquipmentSlot.Boots) == capacity &&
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
