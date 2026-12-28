using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Drop;
using MrX.Rewards;
using MrX.Save;
using MrX.UI;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class RunSettlementVerification
    {
        private static string path, before, itemId;
        private static long fragments;
        private static int gold, gameplayGold;
        public static string Verify()
        {
            int n=0; Action<bool,string> check=(ok,s)=>{if(!ok)throw new Exception(s);n++;};
            var item=Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory.Items[0];
            var table=ScriptableObject.CreateInstance<BossChestRewards>();
            try
            {
                table.prizes.Add(new LuckyPrize { id="a",kind=LuckyRewardKind.Equipment,item=item,weight=1 });
                table.prizes.Add(new LuckyPrize { id="b",kind=LuckyRewardKind.Fragments,item=item,weight=3,minimumAmount=2,maximumAmount=4 });
                check(table.Pick(0)==table.prizes[0]&&table.Pick(.25)==table.prizes[1]&&table.Pick(1)==table.prizes[1],"Weighted boundaries");
                check(table.Pick(double.NaN)==null&&table.Pick(-1)==null&&table.Pick(double.PositiveInfinity)==null,"Invalid rolls");
                var saves=new Saves();var delivery=new Delivery();var service=new BossChestService(null,delivery,saves);
                var a=service.Prepare("run","a",table,0,0);var ground=service.Prepare("run","ground",table,1,1);
                check(a!=null&&ground!=null&&saves.Calls==0&&delivery.Total==0,"Prepare must not write or grant");
                check(ReferenceEquals(a,service.Prepare("run","a",table,1,1)),"Kill key stable");
                check(service.Claim(a)&&!service.Claim(a)&&delivery.Total==0&&saves.Calls==0,"Pickup queues once without grant/save");
                check(!service.Claim(new BossChestReceipt{grant=a.grant}),"Foreign receipt rejected");
                check(service.GetCollected("run").Count==1&&service.GetCollected("other").Count==0,"Only collected run loot listed");
                var json=JsonUtility.ToJson(saves.GetSave<BossChestSave>("Boss Chests"));
                var restored=new Saves();restored.entries["Boss Chests"]=JsonUtility.FromJson<BossChestSave>(json);
                var restoredDelivery=new Delivery();var loaded=new BossChestService(null,restoredDelivery,restored);
                loaded.RecoverPending();check(restoredDelivery.Total==0,"Reload cannot pay unfinished run or ground loot");
                loaded.CommitRun("run");loaded.CommitRun("run");
                check(restoredDelivery.Total==1&&restored.Calls==0,"Settlement pays picked loot once; owner controls save");
                check(a.grant.equipmentRollSeed > 0 &&
                    restored.GetSave<BossChestSave>("Boss Chests").receipts[0].grant.equipmentRollSeed == a.grant.equipmentRollSeed,
                    "Boss loot keeps its stat seed from spawn through checkpoint reload and settlement");
                check(!restored.GetSave<BossChestSave>("Boss Chests").receipts[1].claimed,"Ground chest never awarded");
                var old=restored.GetSave<BossChestSave>("Boss Chests").receipts[0];
                old.collected=false;old.claimed=true;loaded.CommitRun("run");check(restoredDelivery.Total==1,"Legacy claimed flag never regrants");
                var other=Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory.Items[1];
                var d1=Drop(item,20);var d2=Drop(other,30);var d3=Drop(item,50);var drops=new List<EnemyDropData>{d1,d2,d3};
                var rateSaves=new Saves();var rate=new BossChestService(null,new Delivery(),rateSaves);
                var r0=rate.PrepareFromDrops("rates","r0",drops,1,0,0);var r1=rate.PrepareFromDrops("rates","r1",drops,1,1,0);
                check(r0!=null&&r1!=null&&r0.grant.kind==LuckyRewardKind.Equipment&&rateSaves.Calls==0,"Stage pool read directly, no 70/30 conversion");
                check(rate.PrepareFromDrops("rates","boundary",drops,1,.2,0).grant.itemId==other.Id&&rate.PrepareFromDrops("rates","repeat-item",drops,1,.5,0).grant.itemId==item.Id,"Exact stage weight boundaries and repeated item rows preserved");
                check(rate.PrepareFromDrops("rates","miss",new List<EnemyDropData>{Drop(item,20)},1,.9,0)==null,"Single-entry chance gate preserved");
                check(rate.PrepareFromDrops("rates","off",new List<EnemyDropData>{Drop(item,0)},1,0,0)==null,"Disabled pool gives no reward");
                var scaledDrops = new List<EnemyDropData> { Drop(item, 15), Drop(other, 20), Drop(item, 0) };
                var first = rate.PrepareFromDrops("rates", "scaled-first", scaledDrops, 1, .1499, 0);
                var second = rate.PrepareFromDrops("rates", "scaled-second", scaledDrops, 1, .15, 0);
                check(first != null && first.grant.itemId == item.Id && second != null && second.grant.itemId == other.Id,
                    "Multiple rows below 100 retain their absolute chances");
                check(rate.PrepareFromDrops("rates", "scaled-first", scaledDrops, 1, .9, 0) == first,
                    "A saved winning roll survives a later miss");
                check(rate.PrepareFromDrops("rates", "scaled-miss", scaledDrops, 1, .35, 0) == null &&
                    rate.PrepareFromDrops("rates", "scaled-endpoint", scaledDrops, 1, 1, 0) == null,
                    "Unused chance and the sub-100 endpoint give no reward");

                var cappedDrops = new List<EnemyDropData> { Drop(item, 60), Drop(other, 60) };
                var cappedBoundary = rate.PrepareFromDrops("rates", "capped-boundary", cappedDrops, 1, .5, 0);
                var cappedEnd = rate.PrepareFromDrops("rates", "capped-endpoint", cappedDrops, 1, 1, 0);
                check(cappedBoundary != null && cappedBoundary.grant.itemId == other.Id &&
                    cappedEnd != null && cappedEnd.grant.itemId == other.Id,
                    "Totals above 100 cap the drop rate and retain the final positive row at the endpoint");

                var hpDrops = new List<EnemyDropData> { Drop(item, 30, 2), Drop(other, 5) };
                check(rate.PrepareFromDrops("rates", "low-health", hpDrops, .25f, .20, 0)?.grant.itemId == item.Id &&
                    rate.PrepareFromDrops("rates", "high-health", hpDrops, .75f, .20, 0) == null,
                    "Each item's currently active player HP zone determines its chance");

                var rateSave = rateSaves.GetSave<BossChestSave>("Boss Chests");
                check(!rateSave.receipts.Exists(receipt => receipt.key == "off"), "An entirely disabled pool records no attempt");
                var reloadedRates = new Saves();
                reloadedRates.entries["Boss Chests"] = JsonUtility.FromJson<BossChestSave>(JsonUtility.ToJson(rateSave));
                var reloadedRateService = new BossChestService(null, new Delivery(), reloadedRates);
                var miss = reloadedRates.GetSave<BossChestSave>("Boss Chests").receipts.Find(receipt => receipt.key == "scaled-miss");
                check(miss != null && miss.missedDrop && !reloadedRateService.Claim(miss) &&
                    reloadedRateService.GetCollected("rates").Count == 0,
                    "Serialized misses cannot be claimed or shown as loot");
                check(reloadedRateService.PrepareFromDrops("rates", "scaled-miss", scaledDrops, 1, 0, 0) == null &&
                    reloadedRateService.Prepare("rates", "scaled-miss", table, 0, 0) == null,
                    "Resuming the same boss cannot reroll a stored miss through either table");
                check(reloadedRateService.PrepareFromDrops("different-run", "scaled-first", scaledDrops, 1, 0, 0)?.runToken == "different-run",
                    "A new run receives its own result for the same spawn key");

                table.dropChance = 40;
                var tableFirst = rate.Prepare("rates", "table-first", table, .099, 0);
                var tableSecond = rate.Prepare("rates", "table-second", table, .10, 0);
                check(table.Pick(.25) == table.prizes[1] && tableFirst != null && tableFirst.grant.kind == LuckyRewardKind.Equipment &&
                    tableSecond != null && tableSecond.grant.kind == LuckyRewardKind.Fragments,
                    "Fallback chest chance scales weighted selection without changing Pick");
                check(rate.Prepare("rates", "table-miss", table, .40, 0) == null &&
                    rate.Prepare("rates", "table-miss", table, 0, 0) == null,
                    "Fallback chest miss is sticky at the configured probability boundary");
                table.dropChance = 0;
                check(rate.Prepare("rates", "table-off", table, 0, 0) == null &&
                    !rateSave.receipts.Exists(receipt => receipt.key == "table-off"),
                    "Fallback table at zero grants no chest and records no attempt");
                table.dropChance = 100;
                var delayed=service.Prepare("run","delayed",table,0,0);service.Claim(delayed);delivery.Valid=false;service.CommitRun("run");
                check(!delayed.claimed&&delayed.grant.pendingDelivery&&saves.Calls==0,"Unresolvable settlement retained pending without extra writes");
                delivery.Valid=true;service.RecoverPending();int totalAwarded=delivery.Total;service.RecoverPending();
                check(delayed.claimed&&delivery.Total==totalAwarded&&saves.Calls==1,"Only finalized pending delivery recovers and saves once");
                foreach(var guid in AssetDatabase.FindAssets("t:BossChestRewards"))check(AssetDatabase.LoadAssetAtPath<BossChestRewards>(AssetDatabase.GUIDToAssetPath(guid)).IsValid(out _),"Fallback table valid");
                VerifyHeroShards(check, item);
                VerifyPendingBossDrops(check, table);
                VerifyEnhancementStoneRoll(check, item);
                VerifyCampaignBossPool(check);
                VerifyStageClearRewards(check);
                return "Run settlement: "+n+" isolated selection, no-save pickup, stage-rate, migration, hero cards, resume and settlement checks passed.";
            }
            finally { UnityEngine.Object.DestroyImmediate(table); }
        }

        private static void VerifyCampaignBossPool(Action<bool, string> check)
        {
            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            var armory = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var campaign = database.Stages.Where(stage => stage != null && stage.CampaignNumber > 0).ToArray();
            check(campaign.Select(stage => stage.CampaignNumber).SequenceEqual(Enumerable.Range(1, 10)),
                "The campaign has ten reward tiers");

            var service = new BossChestService(null, new Delivery(), new Saves());
            foreach (var stage in campaign)
            {
                var table = AssetDatabase.LoadAssetAtPath<BossChestRewards>(
                    $"Assets/The Archer/Scriptables/Stages/ArcBorn Campaign/Stage {stage.CampaignNumber:00} Boss Rewards.asset");
                check(table != null && table.overrideLegacyItemDrops && table.rollStoneIndependently && table.dropChance == 100f,
                    "Each campaign stage has a guaranteed equipment table");
                var stageItems = new HashSet<string>(StringComparer.Ordinal);
                var pools = new[] { StageDifficulty.Basic, StageDifficulty.Intermediate, StageDifficulty.Hard };
                foreach (var difficulty in pools)
                {
                    var pool = table.GetPrizes(difficulty);
                    var rarity = difficulty switch
                    {
                        StageDifficulty.Basic => ItemRarityType.Common,
                        StageDifficulty.Intermediate => ItemRarityType.Uncommon,
                        _ => ItemRarityType.Rare
                    };
                    check(table.IsValid(difficulty, out var total) && total == 100d && pool.Count == 10 &&
                        pool.All(prize => prize.enabled && prize.kind == LuckyRewardKind.Equipment && armory.GetItem(prize.item.Id) == prize.item &&
                            stageItems.Add(prize.item.Id) && prize.item.ItemLevels[0].ItemRarity == rarity) &&
                        pool.Select(prize => prize.item.ItemType).Distinct().Count() == 10,
                        "Each difficulty has ten registered slots at the correct rarity");
                    var weapon = pool.Single(prize => prize.item.ItemType == ItemType.Weapon).item;
                    check(armory.GetWeaponAnimationsSet(armory.GetDefaultHero().Id, weapon.Id) != null,
                        "The campaign weapon can use the default hero's animations");

                    double cumulative = 0d;
                    foreach (var prize in pool)
                    {
                        float chance = prize.item.ItemType switch
                        {
                            ItemType.Weapon => 5f,
                            ItemType.Necklace or ItemType.Ring or ItemType.Charm or ItemType.Talisman => 7.5f,
                            _ => 13f
                        };
                        double roll = (cumulative + chance * .5d) / 100d;
                        check(prize.weight == chance && table.Pick(roll, difficulty) == prize, "Each slot has its requested probability");
                        cumulative += chance;
                    }

                    string token = stage.GetCampaignCode(difficulty);
                    var stone = new BossStoneReward(25, new BossStoneQuantity(1, 4));
                    var withStone = service.Prepare(token, "with-stone", table, 1, .2499, false, difficulty, stone);
                    var withoutStone = service.Prepare(token, "without-stone", table, 0, .25, false, difficulty, stone);
                    check(withStone?.grant.kind == LuckyRewardKind.Equipment && withStone.grant.amount == 1 &&
                        withStone.bonuses?.Single().grant is { kind: LuckyRewardKind.Material, amount: 4 } &&
                        withoutStone?.grant.kind == LuckyRewardKind.Equipment && withoutStone.grant.amount == 1 &&
                        withoutStone.bonuses == null,
                        "Guaranteed equipment survives both stone outcomes and both equipment roll endpoints");
                    check(service.Prepare(token, "with-stone", table, 0, .8, false, difficulty, stone) == withStone,
                        "Retrying a boss receipt preserves its equipment and stone");
                }

                var nightmare = stage.NightmareBossStoneReward;
                check(nightmare.ChancePercent == 100 && nightmare.Quantity.Min == 4 && nightmare.Quantity.Max == 8 &&
                    table.GetPrizes(StageDifficulty.Nightmare).Count == 0,
                    "Every campaign Nightmare boss guarantees 4-8 stones without equipment");
                var nightmareToken = stage.GetCampaignCode(StageDifficulty.Nightmare);
                var first = service.CollectNightmareBossStone(nightmareToken, "boss", nightmare, 1, 0);
                check(first?.kind == LuckyRewardKind.Material && first.material == CraftingMaterial.RefinementEssence &&
                    first.amount == 4 && service.GetCollected(nightmareToken).Single() == first,
                    "A single kill counts before the rest of the room is cleared, even at roll 1");
                var partner = service.CollectNightmareBossStone(nightmareToken, "partner", nightmare, 0, 1);
                check(partner?.kind == LuckyRewardKind.Material && partner.material == CraftingMaterial.RefinementEssence &&
                    partner.amount == 8 && service.CollectNightmareBossStone(nightmareToken, "boss", nightmare, 0, 1) == null &&
                    service.GetCollected(nightmareToken).Sum(grant => grant.amount) == 12,
                    "The partner rolls independently and replaying a kill cannot grant stones twice");
            }
        }

        private static void VerifyEnhancementStoneRoll(Action<bool, string> check, ItemData item)
        {
            var table = ScriptableObject.CreateInstance<BossChestRewards>();
            var root = new GameObject("Isolated boss Enhancement Stone delivery");
            root.SetActive(false);
            var previousRandom = UnityEngine.Random.state;
            try
            {
                table.dropChance = 1;
                table.enhancementStoneDropChance = 25;
                table.bonusHammers = 1;
                table.randomBonusRuneByDifficulty = true;
                table.useDifficultyPools = true;
                var prize = new LuckyPrize { id = "equipment", kind = LuckyRewardKind.Equipment, item = item, weight = 1 };
                table.basicPrizes.Add(prize);

                var saves = new Saves();
                var armory = root.AddComponent<ArmoryManager>();
                var armoryDatabase = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
                typeof(ArmoryManager).GetField("database", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(armory, armoryDatabase);
                var inventory = new ArmorySave();
                inventory.Init();
                var wallets = new ClearRewardWallets();
                typeof(ArmoryManager).GetProperty(nameof(ArmoryManager.Bag)).SetValue(armory, new InventoryBagService(inventory, null, wallets, null));
                var craftingManager = root.AddComponent<CraftingManager>();
                var craftingDatabase = Resources.Load<CraftingDatabase>(CraftingDatabase.ResourcePath);
                craftingManager.Initialize(craftingDatabase, armoryDatabase, inventory, saves, null);
                typeof(ArmoryManager).GetProperty(nameof(ArmoryManager.Crafting)).SetValue(armory, craftingManager);
                var delivery = new LuckyRewardDelivery(armory, wallets);
                var service = new BossChestService(armory, delivery, saves);

                var equipment = service.Prepare("stone-test", "equipment", table, .009999, 0);
                var stone = service.Prepare("stone-test", "stone", table, .01, 0);
                var lastStone = service.Prepare("stone-test", "last-stone", table, .259999, 0);
                var supplies = service.Prepare("stone-test", "supplies", table, .26, 0);
                check(equipment?.grant.kind == LuckyRewardKind.Equipment && stone?.grant.kind == LuckyRewardKind.Material &&
                    lastStone?.grant.kind == LuckyRewardKind.Material && supplies?.grant.currencyId == EquipmentRuneSockets.HammerCurrencyId,
                    "A shared roll gives 1% equipment, 25% stone and 74% supplies-only");
                check(stone.grant.material == CraftingMaterial.RefinementEssence && stone.grant.amount == 1 &&
                    stone.bonuses.Any(bonus => bonus.grant.currencyId == EquipmentRuneSockets.HammerCurrencyId) &&
                    stone.bonuses.Any(bonus => bonus.grant.kind == LuckyRewardKind.Rune) && delivery.Icon(stone.grant) != null,
                    "The grade-1 stone uses its crafting icon and retains guaranteed hammer and rune");
                check(service.Claim(stone), "The stone is collected through the boss chest receipt");
                var stored = saves.GetSave<BossChestSave>("Boss Chests");
                saves.entries["Boss Chests"] = JsonUtility.FromJson<BossChestSave>(JsonUtility.ToJson(stored));
                var restored = new BossChestService(armory, delivery, saves);
                check(restored.Prepare("stone-test", "stone", table, 0, 0)?.grant.kind == LuckyRewardKind.Material,
                    "A collected stone keeps its result after reload");
                restored.CommitRun("stone-test");
                restored.CommitRun("stone-test");
                var materialInventory = craftingManager.Service.Inventory;
                check(materialInventory.Count(CraftingInventorySave.MaterialKey(CraftingMaterial.RefinementEssence)) == 1 &&
                    materialInventory.Count(CraftingInventorySave.MaterialKey(CraftingMaterial.Iron)) == 0 &&
                    wallets.Hammers.Amount == 1 &&
                    inventory.AvailableRuneAmount(stone.bonuses.Find(bonus => bonus.grant.kind == LuckyRewardKind.Rune).grant.runeId) == 1,
                    "Settlement deposits the stone, hammer and rune exactly once");

                var nightmareStone = new BossStoneReward(25, new BossStoneQuantity(3, 4));
                var legacy = new List<EnemyDropData> { Drop(item, 100) };
                check(service.PrepareFromDrops("nightmare", "equipment", legacy, 1, .749999, 0, nightmareStone)?.grant.kind == LuckyRewardKind.Equipment &&
                    service.PrepareFromDrops("nightmare", "stone-min", legacy, 1, .75, 0, nightmareStone)?.grant.amount == 3 &&
                    service.PrepareFromDrops("nightmare", "stone-max", legacy, 1, 1, 1, nightmareStone)?.grant.amount == 4,
                    "Nightmare reserves its stone chance in a full legacy pool and includes both quantity endpoints");
                var partner = service.PrepareFromDrops("nightmare", "partner", null, 0, .249999, 1, nightmareStone);
                check(partner?.grant.kind == LuckyRewardKind.Material && partner.grant.amount == 4 &&
                    service.PrepareFromDrops("nightmare", "partner-miss", null, 0, .25, 0, nightmareStone) == null &&
                    service.PrepareFromDrops("nightmare", "partner-miss", null, 0, 0, 0, nightmareStone) == null,
                    "A Nightmare partner has one stable stone-only result with the same drop chance");

                check(service.Claim(partner), "A second stone chest is collected for the result list");
                service.CommitRun("nightmare");
                var results = root.AddComponent<DropManager>();
                var addResult = typeof(DropManager).GetMethod("AddResult", BindingFlags.Instance | BindingFlags.NonPublic);
                var collected = restored.GetCollected("stone-test");
                foreach (var bonus in collected.Where(grant => grant.kind != LuckyRewardKind.Material))
                    addResult.Invoke(results, new object[] { bonus });
                var firstStone = collected.Single(grant => grant.kind == LuckyRewardKind.Material);
                var laterStone = service.GetCollected("nightmare").Single();
                laterStone.currencyId = string.Empty;
                addResult.Invoke(results, new object[] { firstStone });
                addResult.Invoke(results, new object[] { laterStone });
                check(results.ResultItems.Count == collected.Count && results.ResultItems[0].material == CraftingMaterial.RefinementEssence &&
                    results.ResultItems[0].amount == 5 && firstStone.amount == 1 && laterStone.amount == 4,
                    "Both results show one combined stone card before other loot while the receipts retain their amounts");

                table.dropChance = 90;
                check(!table.IsValid(StageDifficulty.Basic, out _), "Total equipment and stone chances over 100% are invalid");
            }
            finally
            {
                UnityEngine.Random.state = previousRandom;
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(table);
            }
        }

        private static void VerifyHeroShards(Action<bool, string> check, ItemData item)
        {
            var database = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var ranger = database.Heroes.Find(hero => hero.Name == "Ranger");
            var mage = database.Heroes.Find(hero => hero.Name == "Mage");
            check(ranger?.Shard != null && ranger.Shard.Hero == ranger && ranger.Shard.Icon != null &&
                mage?.Shard != null && mage.Shard.Hero == mage && mage.Shard.Icon != null,
                "Registered Ranger and Mage shard assets reference their own hero and artwork");

            var root = new GameObject("Isolated Hero Shard Settlement");
            root.SetActive(false);
            try
            {
                var armory = root.AddComponent<ArmoryManager>();
                var inventory = new ArmorySave();
                inventory.Init();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(ArmoryManager).GetField("database", flags).SetValue(armory, database);
                typeof(ArmoryManager).GetField("save", flags).SetValue(armory, inventory);

                var saves = new Saves();
                var delivery = new LuckyRewardDelivery(armory, null);
                var service = new BossChestService(armory, delivery, saves);
                var rangerSave = armory.GetHeroSave(ranger.Id);
                var mageSave = armory.GetHeroSave(mage.Id);
                rangerSave.IsUnlocked = true;
                mageSave.IsUnlocked = true;
                var equipment = service.PrepareFromDrops("run", "boss", new List<EnemyDropData> { Drop(item, 100) }, 1, 0, 0);
                var rangerDrop = service.PrepareHeroShard("run", "boss", ranger.Shard, 2);
                check(equipment != null && rangerDrop != null && rangerDrop != equipment &&
                    rangerDrop.grant.heroId == ranger.Id && delivery.Icon(rangerDrop.grant) == ranger.Shard.Icon,
                    "The same boss can produce independent equipment and hero shard receipts");
                check(service.PrepareHeroShard("run", "boss", ranger.Shard, 3) == rangerDrop &&
                    service.PrepareHeroShard("run", "invalid", ranger.Shard, 0) == null,
                    "A duplicate shard roll retains its original amount and a zero amount creates no receipt");
                var mageDrop = service.PrepareHeroShard("run", "mage", mage.Shard, 1);
                check(mageDrop != null && service.Claim(rangerDrop) && service.Claim(mageDrop) &&
                    !service.Claim(rangerDrop) && rangerSave.Shards == 0 && mageSave.Shards == 0 && saves.Calls == 0,
                    "Pickup queues both heroes' shards without paying or writing");

                var restored = new Saves();
                var json = JsonUtility.ToJson(saves.GetSave<BossChestSave>("Boss Chests"));
                restored.entries["Boss Chests"] = JsonUtility.FromJson<BossChestSave>(json);
                var reloaded = new BossChestService(armory, delivery, restored);
                reloaded.RecoverPending();
                check(rangerSave.Shards == 0 && mageSave.Shards == 0,
                    "Loading an unfinished run keeps shard receipts pending");
                reloaded.CommitRun("run");
                reloaded.CommitRun("run");
                var results = reloaded.GetCollected("run");
                check(rangerSave.Shards == 2 && mageSave.Shards == 1 && results.Count == 2 &&
                    results.Exists(grant => grant.heroId == ranger.Id && grant.amount == 2) &&
                    results.Exists(grant => grant.heroId == mage.Id && grant.amount == 1) && restored.Calls == 0,
                    "Settlement pays each hero once, leaves ground equipment unpaid, and keeps the result identities");
                inventory.Flush();
                var reloadedInventory = JsonUtility.FromJson<ArmorySave>(JsonUtility.ToJson(inventory));
                reloadedInventory.Init();
                check(reloadedInventory.GetHeroSave(ranger.Id).Shards == 2 &&
                    reloadedInventory.GetHeroSave(mage.Id).Shards == 1,
                    "The permanent Armory save persists the awarded shards by hero ID");
                rangerSave.IsUnlocked = false;
                rangerSave.Level = ranger.HeroLevelCount - 1;
                rangerSave.IsUnlocked = true;
                var replacement = service.PrepareHeroShard("max", "boss", ranger.Shard, 5);
                check(replacement?.grant.heroId == mage.Id && service.Claim(replacement) &&
                    service.PrepareHeroShard("max", "boss", ranger.Shard, 9) == replacement,
                    "A maxed hero's boss cards redirect once to a non-equipped eligible hero");
                service.CommitRun("max");
                service.CommitRun("max");
                check(mageSave.Shards == 6 && rangerSave.Shards == 2, "The replacement preserves quantity and only pays once");
                var randomCards = new LuckyPrize { kind = LuckyRewardKind.RandomHeroShard };
                check(delivery.Resolve(randomCards, 5, 0, out var lucky) && lucky.heroId == mage.Id,
                    "A wheel roll skips a maxed hero");
                mageSave.IsUnlocked = false;
                check(service.PrepareHeroShard("none", "boss", ranger.Shard, 3) == null &&
                    !delivery.Resolve(randomCards, 5, 0, out _), "No cards for a locked or maxed roster");
                mageSave.IsUnlocked = true;
                check(service.PrepareHeroShard("none", "boss", ranger.Shard, 3) == null,
                    "Resuming a missed drop never rerolls the receipt");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void VerifyPendingBossDrops(Action<bool, string> check, BossChestRewards table)
        {
            var database = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory;
            var ranger = database.Heroes.Find(hero => hero.Name == "Ranger");
            var run = new ContinuePlayingSave { ActiveRoomId = 2, ActiveWaveId = 4, KilledAllEnemies = true };
            run.Enable();
            string token = run.RunToken;
            string key = token + ":0:2:4:CactusBoss:0:-2000:0:3100";
            var saves = new Saves();
            var service = new BossChestService(null, new Delivery(), saves);
            var gear = service.Prepare(token, key, table, 0, 0);
            var shard = service.PrepareHeroShard(token, key, ranger.Shard, 2);
            gear.hasDropPosition = true;
            gear.dropPosition = new Vector3(1, 0, 2);
            service.Prepare(token, token + ":0:1:4:CactusBoss:0:0:0:0", table, 0, 0);
            service.Prepare(token, token + ":0:2:3:CactusBoss:0:0:0:0", table, 0, 0);
            service.Prepare(token, token + ":0:2:4:CactusBoss:0:0:0:0:endless:0", table, 0, 0);
            service.Prepare(token, token + ":0:2:4:CactusBoss:0", table, 0, 0);
            service.Claim(service.Prepare(token, token + ":0:2:4:CactusBoss:1:0:0:0", table, 0, 0));
            service.Prepare(token, token + ":0:2:4:CactusBoss:2:0:0:0", table, 0, 0).claimed = true;
            table.dropChance = 40;
            try
            {
                service.Prepare(token, token + ":0:2:4:CactusBoss:3:0:0:0", table, 1, 0);
            }
            finally { table.dropChance = 100; }

            var restoredSaves = new Saves();
            var state = JsonUtility.ToJson(saves.GetSave<BossChestSave>("Boss Chests"));
            restoredSaves.entries["Boss Chests"] = JsonUtility.FromJson<BossChestSave>(state);
            var delivery = new Delivery();
            var restored = new BossChestService(null, delivery, restoredSaves);
            var restoredRun = JsonUtility.FromJson<ContinuePlayingSave>(JsonUtility.ToJson(run));
            var pending = restored.GetPendingDrops(restoredRun).ToArray();
            check(pending.Length == 2 && pending.Any(drop => drop.Receipt.key == gear.key) &&
                pending.Any(drop => drop.Receipt.key == shard.key),
                "Resume restores only uncollected gear and shard receipts for the saved wave");
            check(pending.Any(drop => drop.Receipt.key == gear.key && drop.Position == gear.dropPosition) &&
                pending.Any(drop => drop.Receipt.key == shard.key && drop.Position == new Vector3(-2, 0, 3.1f)),
                "Persisted drop positions round-trip; old receipts fall back to the original boss spawn");
            check(delivery.Total == 0 && restoredSaves.Calls == 0,
                "Restoring ground drops does not grant inventory or write a save");
            string movedStageKey = token + ":1:2:4:CactusBoss:0:-2000:0:3100";
            check(restored.Prepare(token, movedStageKey, table, 1, 1)?.key == gear.key &&
                restored.PrepareHeroShard(token, movedStageKey, ranger.Shard, 5)?.key == shard.key &&
                restored.Prepare(token, token + ":1:2:4:CactusBoss:3:0:0:0", table, 0, 0) == null,
                "Reordering stages preserves both original rewards and the original roll that missed");
            check(restored.Claim(pending[0].Receipt) && restored.Claim(pending[1].Receipt) &&
                !restored.GetPendingDrops(restoredRun).Any(),
                "Restored boss drops are collectable once and stay collected");
            run.KilledAllEnemies = false;
            check(!service.GetPendingDrops(run).Any(),
                "Replaying unfinished combat leaves the associated receipt attached to its original boss");

            var endless = JsonUtility.FromJson<ContinuePlayingSave>(
                "{\"endlessRun\":true,\"endlessCycle\":2,\"activeRoomId\":2,\"activeWaveId\":4,\"killedAllEnemies\":true,\"hasUnfinishedStageData\":true}");
            string endlessToken = endless.RunToken;
            string endlessKey = endlessToken + ":0:2:4:CactusBoss:0:0:0:0:endless:";
            var currentCycle = service.Prepare(endlessToken, endlessKey + "2", table, 0, 0);
            service.Prepare(endlessToken, endlessKey + "1", table, 0, 0);
            service.Prepare(endlessToken, endlessToken + ":0:2:4:CactusBoss:0:0:0:0", table, 0, 0);
            var endlessPending = service.GetPendingDrops(endless).ToArray();
            check(endlessPending.Length == 1 && endlessPending[0].Receipt == currentCycle,
                "Nightmare restores loot from the current cycle only");
        }

        private static void VerifyStageClearRewards(Action<bool, string> check)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var stages = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            var database = UnityEngine.Object.Instantiate(Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory);
            var locked = AssetDatabase.LoadAssetAtPath<HeroData>("Assets/The Archer/Scriptables/Armory/Heroes/Hero Data 002.asset");
            if (!database.Heroes.Contains(locked)) database.Heroes.Add(locked);
            var root = new GameObject("Isolated stage clear rewards");
            root.SetActive(false);
            var previousArmory = GameController.ArmoryManager;
            var previousWallets = GameController.CurrenciesManager;
            var previousRandom = UnityEngine.Random.state;
            try
            {
                var wallets = new ClearRewardWallets();
                var armory = root.AddComponent<ArmoryManager>();
                var inventory = new ArmorySave();
                inventory.Init();
                typeof(ArmoryManager).GetField("database", flags).SetValue(armory, database);
                typeof(ArmoryManager).GetField("save", flags).SetValue(armory, inventory);
                typeof(ArmoryManager).GetProperty(nameof(ArmoryManager.Bag)).SetValue(armory, new InventoryBagService(inventory, null, wallets, null));
                typeof(GameController).GetProperty(nameof(GameController.ArmoryManager)).SetValue(null, armory);
                typeof(GameController).GetProperty(nameof(GameController.CurrenciesManager)).SetValue(null, wallets);
                UnityEngine.Random.InitState(1729);

                var ranger = armory.GetHeroSave(database.Heroes.Find(hero => hero.Name == "Ranger").Id);
                var mage = armory.GetHeroSave(database.Heroes.Find(hero => hero.Name == "Mage").Id);
                var lockedHero = armory.GetHeroSave(locked.Id);
                ranger.IsUnlocked = true;
                ranger.IsEquipped = true;
                mage.IsUnlocked = true;
                var grantClear = typeof(DropManager).GetMethod("GrantClearReward", flags);
                var tryGrant = typeof(StageClearReward).GetMethod("TryGrant", flags);

                check(stages.GetClearReward(StageDifficulty.Nightmare) == null, "Nightmare has no successful clear reward");
                var basicReward = stages.GetClearReward(StageDifficulty.Basic);
                var missingWallet = new object[] { armory, null, null };
                check(!(bool)tryGrant.Invoke(basicReward, missingWallet) &&
                    ((List<LuckyGrant>)missingWallet[2]).Count == 0 && ranger.Shards == 0 && mage.Shards == 0,
                    "Missing hammer wallet leaves an ungrantable clear reward without partial card payout");

                foreach (var scenario in new[]
                {
                    (Difficulty: StageDifficulty.Basic, Cards: 40, Hammers: 3, Runes: 1),
                    (Difficulty: StageDifficulty.Intermediate, Cards: 60, Hammers: 5, Runes: 2),
                    (Difficulty: StageDifficulty.Hard, Cards: 80, Hammers: 7, Runes: 3)
                })
                {
                    var manager = root.AddComponent<DropManager>();
                    grantClear.Invoke(manager, new object[] { null });
                    check(manager.ResultItems.Count == 0, "Missing clear reward leaves result rows empty");
                    var runeAmounts = RuneInventory.Available.ToDictionary(rune => rune.Id, rune => inventory.AvailableRuneAmount(rune.Id));
                    int rangerBefore = ranger.Shards;
                    int mageBefore = mage.Shards;
                    int hammersBefore = wallets.Hammers.Amount;
                    if (scenario.Difficulty == StageDifficulty.Hard) mage.IsUnlocked = false;
                    int first = RuneBalanceSettings.FirstBossRuneStage;
                    if (first > 1)
                    {
                        var early = stages.GetClearReward(scenario.Difficulty, first - 1);
                        check(early.CommonRunes == 0 && early.HeroCards == scenario.Cards && early.Hammers == scenario.Hammers,
                            "Before the campaign rune threshold, keep only the other clear rewards");
                    }
                    var reward = stages.GetClearReward(scenario.Difficulty, first);
                    check(reward.CommonRunes == scenario.Runes, "Unlock clear runes without modifying the shared reward");
                    grantClear.Invoke(manager, new object[] { reward });
                    int rangerGained = ranger.Shards - rangerBefore;
                    int mageGained = mage.Shards - mageBefore;
                    var runeGrants = manager.ResultItems.Where(grant => grant.kind == LuckyRewardKind.Rune).ToArray();
                    check(rangerGained + mageGained == scenario.Cards && rangerGained > 0 &&
                        (scenario.Difficulty == StageDifficulty.Hard ? mageGained == 0 : mageGained > 0) && lockedHero.Shards == 0 &&
                        manager.ResultItems.Where(grant => grant.kind == LuckyRewardKind.HeroShard).Sum(grant => grant.amount) == scenario.Cards &&
                        manager.ResultItems.Where(grant => grant.kind == LuckyRewardKind.HeroShard && grant.heroId == ranger.Id).Sum(grant => grant.amount) == rangerGained &&
                        manager.ResultItems.Where(grant => grant.kind == LuckyRewardKind.HeroShard && grant.heroId == mage.Id).Sum(grant => grant.amount) == mageGained,
                        $"{scenario.Difficulty} clear grants its exact cards only to unlocked registered heroes and preserves the result identities");
                    check(wallets.Hammers.Amount - hammersBefore == scenario.Hammers &&
                        manager.ResultItems.Find(grant => grant.currencyId == EquipmentRuneSockets.HammerCurrencyId)?.amount == scenario.Hammers,
                        $"{scenario.Difficulty} clear delivers and shows its exact hammer count");
                    check(runeGrants.Sum(grant => grant.amount) == scenario.Runes &&
                        RuneInventory.Available.Sum(rune => inventory.AvailableRuneAmount(rune.Id) - runeAmounts[rune.Id]) == scenario.Runes &&
                        runeGrants.All(grant => RuneInventory.Find(grant.runeId)?.Quality == RuneQuality.Standard &&
                            inventory.AvailableRuneAmount(grant.runeId) - runeAmounts[grant.runeId] == grant.amount),
                        $"{scenario.Difficulty} clear delivers and shows only its exact random Common runes");
                    grantClear.Invoke(manager, new object[] { reward });
                    check(ranger.Shards - rangerBefore == rangerGained && mage.Shards - mageBefore == mageGained &&
                        wallets.Hammers.Amount - hammersBefore == scenario.Hammers &&
                        RuneInventory.Available.Sum(rune => inventory.AvailableRuneAmount(rune.Id) - runeAmounts[rune.Id]) == scenario.Runes,
                        $"{scenario.Difficulty} clear cannot pay twice for the same run");
                }
                ranger.IsUnlocked = false;
                ranger.Level = HeroData.MaxLevel - 1;
                ranger.IsUnlocked = true;
                int originalCards = ranger.Shards + mage.Shards;
                int originalHammers = wallets.Hammers.Amount;
                var noTarget = new object[] { armory, wallets, null };
                check((bool)tryGrant.Invoke(basicReward, noTarget) &&
                    ranger.Shards + mage.Shards == originalCards && wallets.Hammers.Amount == originalHammers + basicReward.Hammers &&
                    ((List<LuckyGrant>)noTarget[2]).All(g => g.kind != LuckyRewardKind.HeroShard),
                    "A maxed Ranger and locked Mage leave all other clear rewards available");
                mage.IsUnlocked = true;
                var onlyMage = new object[] { armory, wallets, null };
                int mageCards = mage.Shards;
                check((bool)tryGrant.Invoke(basicReward, onlyMage) && mage.Shards == mageCards + basicReward.HeroCards &&
                    ((List<LuckyGrant>)onlyMage[2]).Single(g => g.kind == LuckyRewardKind.HeroShard).heroId == mage.Id,
                    "The only eligible hero gets the entire clear card reward");
            }
            finally
            {
                typeof(GameController).GetProperty(nameof(GameController.ArmoryManager)).SetValue(null, previousArmory);
                typeof(GameController).GetProperty(nameof(GameController.CurrenciesManager)).SetValue(null, previousWallets);
                UnityEngine.Random.state = previousRandom;
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(database);
            }
        }

        private static EnemyDropData Drop(ItemData item, float chance, float? highHpChance = null)
        {
            var format = System.Globalization.CultureInfo.InvariantCulture;
            var zones = highHpChance.HasValue
                ? "{\"hp\":0.5,\"chance\":" + chance.ToString(format) + "},{\"hp\":0.5,\"chance\":" + highHpChance.Value.ToString(format) + "}"
                : "{\"hp\":1,\"chance\":" + chance.ToString(format) + "}";
            var drop = JsonUtility.FromJson<EnemyDropData>("{\"dropType\":4,\"hpZones\":[" + zones + "]}");
            typeof(EnemyDropData).GetField("itemData", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(drop, item);
            return drop;
        }
        public static string BeginLive()
        {
            if(!Application.isPlaying||!StageController.IsLoaded||string.IsNullOrEmpty(SessionState.GetString(SerializationHelper.VerificationDirectoryKey,"")))throw new Exception("Isolated gameplay required");
            Time.timeScale=0;
            path=SerializationHelper.GetPersistentFilePath(SaveManager.SAVE_FILE_NAME_EDITOR); before=File.ReadAllText(path);
            var armory=GameController.ArmoryManager;var item=Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath).armory.Items.Find(i=>!armory.IsItemUnlocked(i.Id));
            if(item==null)throw new Exception("Use fresh isolated save");itemId=item.Id;
            fragments=armory.Crafting.Service.Inventory.Count(CraftingInventorySave.FragmentKey(itemId));
            gold=GameController.CurrenciesManager.GetCurrency("gold",false).Amount;
            var temp=GameController.CurrenciesManager.GetCurrency("gold",true);temp.Deposit(123);gameplayGold=temp.Amount;
            var table=ScriptableObject.CreateInstance<BossChestRewards>();
            try
            {
                table.prizes.Add(new LuckyPrize{id="equipment",kind=LuckyRewardKind.Equipment,item=item});
                var token=GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing").RunToken;
                var a=armory.BossChests.Prepare(token,"verify-equipment",table,0,0);var drop=StageController.DropManager.DropBossChest(a,StageController.Player.transform.position);
                drop.OnPickedUp();drop.OnPickedUp();
                table.prizes[0].kind=LuckyRewardKind.Fragments;table.prizes[0].minimumAmount=table.prizes[0].maximumAmount=4;
                for(int i=0;i<2;i++){var r=armory.BossChests.Prepare(token,"verify-fragments-"+i,table,0,0);StageController.DropManager.DropBossChest(r,StageController.Player.transform.position).OnPickedUp();}
                if(!StageController.DropManager.HasAliveIndicators)throw new Exception("Pickup notification not spawned");
            }
            finally { UnityEngine.Object.DestroyImmediate(table); }
            GameController.DailyQuestsManager.Record(Quests.DailyQuestType.DefeatEnemies,3);
            GameController.AchievementsManager.Record(Achievements.AchievementMetric.EnemiesDefeated,3);
            GameController.SaveManager.Save(false);GameController.SaveManager.Save(true);
            return "Queued equipment and two fragment chests with real pickup notification; kill progress recorded. Wait frames, then VerifyNoWrites.";
        }
        public static string VerifyNoWrites()
        {
            if(File.ReadAllText(path)!=before)throw new Exception("Run wrote file before result");
            if(GameController.ArmoryManager.IsItemUnlocked(itemId)||GameController.ArmoryManager.Crafting.Service.Inventory.Count(CraftingInventorySave.FragmentKey(itemId))!=fragments)throw new Exception("Loot granted before result");
            if(!((SaveManager)GameController.SaveManager).IsGameplayWriteDeferred)throw new Exception("Run write batch not active");
            return "No file writes after kills/pickups and delayed progress updates; permanent item/fragment inventory unchanged.";
        }
        public static string FinishLive(bool victory)
        {
            VerifyNoWrites();
            var armory=GameController.ArmoryManager;
            var stage = UnityEngine.Object.FindAnyObjectByType<StageController>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var testingData = typeof(StageController).GetProperty("TestingData", flags).GetValue(stage);
            var clearReward = victory && !StageController.IsEndlessRun && testingData == null && !StageDifficultyTrial.IsActive
                ? stage.StageDatabase.GetClearReward(StageController.CurrentDifficulty,
                    stage.StageDatabase.GetStageData(StageController.StageIndex).CampaignNumber)
                : null;
            var heroAmounts = armory.GetAllHeroDataList().ToDictionary(hero => hero.Id, hero => armory.GetHeroSave(hero.Id).Shards);
            var hammers = GameController.CurrenciesManager.GetCurrency(EquipmentRuneSockets.HammerCurrencyId, false);
            int hammerAmount = hammers.Amount;
            var runeAmounts = RuneInventory.Available.ToDictionary(rune => rune.Id, rune => armory.Bag.Save.AvailableRuneAmount(rune.Id));
            if(victory){StageController.CurrentRoomIndex=StageController.StageData.RoomsCount-1;StageController.OnExitReached(null);}else StageController.ForceFail();
            int heroCardsGained = heroAmounts.Sum(entry => armory.GetHeroSave(entry.Key).Shards - entry.Value);
            int commonRunesGained = RuneInventory.Available.Where(rune => rune.Quality == RuneQuality.Standard)
                .Sum(rune => armory.Bag.Save.AvailableRuneAmount(rune.Id) - runeAmounts[rune.Id]);
            if (heroCardsGained != (clearReward?.HeroCards ?? 0) || hammers.Amount - hammerAmount != (clearReward?.Hammers ?? 0)
                || commonRunesGained != (clearReward?.CommonRunes ?? 0) ||
                RuneInventory.Available.Any(rune => rune.Quality != RuneQuality.Standard && armory.Bag.Save.AvailableRuneAmount(rune.Id) != runeAmounts[rune.Id]))
                throw new Exception("Run settlement awarded an unexpected clear bonus");
            if(!armory.IsItemUnlocked(itemId)||armory.Crafting.Service.Inventory.Count(CraftingInventorySave.FragmentKey(itemId))!=fragments+8)throw new Exception("Settlement missing rewards");
            if(GameController.CurrenciesManager.GetCurrency("gold",false).Amount!=gold+gameplayGold||GameController.CurrenciesManager.GetCurrency("gold",true).Amount!=0)throw new Exception("Gold settlement incorrect");
            var resultItems = StageController.DropManager.ResultItems;
            if(resultItems.Count(g => g.kind == LuckyRewardKind.Equipment || g.kind == LuckyRewardKind.Fragments) != 2 ||
                resultItems.Find(g=>g.kind==LuckyRewardKind.Fragments)?.amount!=8)throw new Exception("Result loot not aggregated");
            if (resultItems.Where(grant => grant.kind == LuckyRewardKind.HeroShard).Sum(grant => grant.amount) != heroCardsGained ||
                resultItems.Where(grant => grant.kind == LuckyRewardKind.Rune).Sum(grant => grant.amount) != commonRunesGained ||
                resultItems.Where(grant => grant.currencyId == EquipmentRuneSockets.HammerCurrencyId).Sum(grant => grant.amount) != hammers.Amount - hammerAmount)
                throw new Exception("Result rows do not match the clear bonus credited to inventory");
            if(StageController.DropManager.ResultCurrencies["gold"]!=gameplayGold)throw new Exception("Result currency snapshot missing");
            var after=File.ReadAllText(path);if(after==before)throw new Exception("Final result not persisted");
            StageController.FinalizeRunRewards();StageController.ForceFail();
            if(File.ReadAllText(path)!=after||armory.Crafting.Service.Inventory.Count(CraftingInventorySave.FragmentKey(itemId))!=fragments+8)throw new Exception("Repeated result grants/writes twice");
            if(victory&&!StageController.GameScreen.StageCompleteScreen.IsOpen||!victory&&!StageController.GameScreen.StageFailedScreen.IsOpen)throw new Exception("Result screen missing");
            return (victory?"Victory":"Defeat")+": run loot and applicable clear bonus granted/saved once; result screen populated; repeated finalization ignored.";
        }
        private sealed class Delivery:ILuckyRewardDelivery
        {
            public int Total; public bool Valid=true;
            public bool Resolve(LuckyPrize p,int amount,int cost,out LuckyGrant g){g=new LuckyGrant{kind=p.kind,amount=amount};return Valid;}
            public void Grant(LuckyGrant g){Total+=g.amount;}public Sprite Icon(LuckyGrant g)=>null;
        }
        private sealed class ClearRewardWallets : ICurrenciesManager
        {
            public CurrencySave Hammers { get; } = new CurrencySave();
            public CurrencySave GetCurrency(string id, bool gameplay) => !gameplay && id == EquipmentRuneSockets.HammerCurrencyId ? Hammers : null;
            public CurrencySave GetDefaultCurrency(bool gameplay) => GetCurrency(EquipmentRuneSockets.HammerCurrencyId, gameplay);
            public List<CurrencySave> GetAllCurrencies(bool gameplay) => gameplay ? new List<CurrencySave>() : new List<CurrencySave> { Hammers };
            public void ApplyGameplayAmounts() { }
            public void EraseGameplayAmounts() { }
        }
        private sealed class Saves:ISaveManager
        {
            public Dictionary<string,ISave> entries=new Dictionary<string,ISave>();public int Calls;
            public T GetSave<T>(string key)where T:ISave,new(){if(!entries.ContainsKey(key))entries[key]=new T();return (T)entries[key];}
            public T GetSave<T>(int key)where T:ISave,new()=>GetSave<T>(key.ToString());public void Save(bool multithreading=false){Calls++;}
        }
    }
}
