using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Crafting;
using MrX.Development;
using MrX.Save;
using UnityEngine;

namespace MrX.Rewards
{
    [Serializable] public sealed class BossChestReceipt
    {
        public string key, runToken;
        public LuckyGrant grant;
        public List<BossChestBonusReceipt> bonuses;
        public bool missedDrop;
        // claimed is the old persisted grant flag. Never re-grant legacy receipts.
        public bool claimed, collected;
        public bool settlementRequested;
        public bool hasDropPosition;
        public Vector3 dropPosition;

        internal bool HasPendingGrants => (!claimed && grant != null) ||
            bonuses?.Exists(bonus => bonus != null && !bonus.claimed && bonus.grant != null) == true;
    }
    [Serializable] public sealed class BossChestBonusReceipt
    {
        public LuckyGrant grant;
        public bool claimed;
    }
    [Serializable] public sealed class BossChestSave : ISave
    {
        public string runToken;
        public List<BossChestReceipt> receipts = new List<BossChestReceipt>();
        public void Flush() { }
    }
    public sealed class BossChestService
    {
        private const string HeroShardKeyPrefix = "hero-shard:";

        private readonly ILuckyRewardDelivery delivery;
        private readonly ArmoryManager armory;
        private readonly BossChestSave save;
        private readonly ISaveManager saves;
        private bool busy;
        public BossChestService(ArmoryManager armory, ILuckyRewardDelivery delivery, ISaveManager saves)
        {
            this.armory = armory; this.delivery = delivery; this.saves = saves; save = saves.GetSave<BossChestSave>("Boss Chests");
            if (save.receipts == null) save.receipts = new List<BossChestReceipt>();
            foreach (var receipt in save.receipts) if (receipt != null && string.IsNullOrEmpty(receipt.runToken)) receipt.runToken = save.runToken;
        }
        public BossChestReceipt Prepare(string runToken, string key, BossChestRewards table, double roll, double quantity,
            bool includeBonuses = true, StageDifficulty difficulty = StageDifficulty.Basic, BossStoneReward? stoneOverride = null,
            int campaignNumber = 0)
        {
            if (!CanPrepare(runToken, key, roll, quantity)) return null;
            var previous = FindReceipt(runToken, key);
            if (previous != null) return previous.missedDrop ? null : previous;
            bool hasTable = table != null && table.IsValid(difficulty, out _);
            if (!hasTable && (!stoneOverride.HasValue || stoneOverride.Value.ChancePercent == 0)) return null;

            var stone = stoneOverride ?? table.GetStoneReward(difficulty);
            bool hasEquipment = hasTable && table.IsValid(difficulty, out _, IsRegisteredEquipment);
            bool independentStone = hasTable && table.rollStoneIndependently;
            double equipmentPercent = hasEquipment
                ? Math.Min(table.dropChance, independentStone ? 100d : 100d - stone.ChancePercent)
                : 0;
            if (equipmentPercent == 0 && stone.ChancePercent == 0 && table?.useDifficultyPools != true) return null;

            // The independent roll also supplies a uniform quantity roll within its winning interval.
            bool dropsStone = independentStone
                ? IsStoneRoll(quantity, 0d, stone)
                : IsStoneRoll(roll, equipmentPercent, stone);
            double stoneQuantity = independentStone && dropsStone ? quantity / (stone.ChancePercent / 100d) : quantity;
            double chestChance = equipmentPercent / 100d;
            if (chestChance == 1 || roll < chestChance)
            {
                var stoneBonus = independentStone && dropsStone ? CreateStoneGrant(stone, stoneQuantity) : null;
                return PreparePrize(runToken, key, table.Pick(roll / chestChance, difficulty, IsRegisteredEquipment), quantity,
                    includeBonuses ? table : null, difficulty, stoneBonus, campaignNumber);
            }

            if (dropsStone)
                return PrepareStone(runToken, key, stone, stoneQuantity, includeBonuses && hasTable ? table : null, difficulty, campaignNumber);

            if (includeBonuses && hasTable && table.useDifficultyPools)
            {
                var bonuses = CreateBonuses(table, difficulty, campaignNumber);
                if (bonuses != null)
                {
                    // Supplies-only chests preserve the result under the same boss key.
                    var supplies = new BossChestReceipt { key = key, runToken = runToken, grant = bonuses[0].grant };
                    bonuses.RemoveAt(0);
                    if (bonuses.Count > 0) supplies.bonuses = bonuses;
                    AddReceipt(supplies);
                    return supplies;
                }
            }
            RecordMiss(runToken, key);
            return null;
        }

        // Stage Creator Chance is absolute until the equipment pool runs out of room in the shared roll.
        public BossChestReceipt PrepareFromDrops(string token, string key, List<EnemyDropData> drops, float hp, double roll,
            double quantity, BossStoneReward stone = default)
        {
            if (!CanPrepare(token, key, roll, quantity)) return null;
            var previous = FindReceipt(token, key);
            if (previous != null) return previous.missedDrop ? null : previous;
            double total = 0;
            EnemyDropData last = null;
            if (drops != null)
            {
                foreach (var drop in drops)
                {
                    float chance = GetEquipmentChance(drop, hp);
                    if (chance <= 0) continue;
                    total += chance;
                    last = drop;
                }
            }
            if (last == null && stone.ChancePercent == 0) return null;

            double equipmentPercent = Math.Min(total, 100d - stone.ChancePercent);
            if (equipmentPercent < 100 && roll >= equipmentPercent / 100d)
            {
                if (IsStoneRoll(roll, equipmentPercent, stone)) return PrepareStone(token, key, stone, quantity);
                // The same boss can be fought again when resuming an unfinished wave.
                // Store its miss so reloading cannot turn it into a new loot roll.
                RecordMiss(token, key);
                return null;
            }

            double target = roll * (total > equipmentPercent ? total * 100d / equipmentPercent : 100d);
            double sum = 0;
            var selected = last;
            foreach (var drop in drops)
            {
                float chance = GetEquipmentChance(drop, hp);
                if (chance <= 0) continue;
                sum += chance;
                if (target < sum)
                {
                    selected = drop;
                    break;
                }
            }
            return PreparePrize(token, key, new LuckyPrize { kind = LuckyRewardKind.Equipment, item = selected.ItemData }, quantity);
        }

        // Record each kill now so a defeat before the room clears still pays at settlement.
        public LuckyGrant CollectNightmareBossStone(string token, string key, BossStoneReward stone, double roll, double quantity)
        {
            var receipt = PrepareFromDrops(token, key, null, 0, roll, quantity, stone);
            return Claim(receipt) ? receipt.grant : null;
        }

        private static bool IsStoneRoll(double roll, double equipmentPercent, BossStoneReward stone)
        {
            double limit = equipmentPercent + stone.ChancePercent;
            return stone.ChancePercent > 0 && (limit == 100 || roll < limit / 100d);
        }

        private BossChestReceipt PrepareStone(string token, string key, BossStoneReward stone, double quantity,
            BossChestRewards table = null, StageDifficulty difficulty = StageDifficulty.Basic, int campaignNumber = 0)
        {
            var receipt = new BossChestReceipt
            {
                key = key,
                runToken = token,
                grant = CreateStoneGrant(stone, quantity),
                bonuses = CreateBonuses(table, difficulty, campaignNumber)
            };
            AddReceipt(receipt);
            return receipt;
        }

        private static LuckyGrant CreateStoneGrant(BossStoneReward stone, double quantity) =>
            CreateStoneGrant(stone.Quantity.Roll(quantity));

        private static LuckyGrant CreateStoneGrant(int amount) => new LuckyGrant
        {
            kind = LuckyRewardKind.Material,
            material = CraftingMaterial.RefinementEssence,
            title = "Enhancement Stone",
            amount = amount
        };

        public BossChestReceipt PrepareHeroShard(string token, string key, HeroShardDefinition shard, int amount)
        {
            if (!CanPrepare(token, key, 0, 0)) return null;
            var shardKey = HeroShardKeyPrefix + key;
            var previous = FindReceipt(token, shardKey);
            if (previous != null) return previous.missedDrop ? null : previous;

            var hero = shard != null ? shard.Hero : null;
            if (hero == null || string.IsNullOrEmpty(hero.Id) || hero.Shard != shard || amount < 1 || amount > 1000000) return null;
            if (armory != null && armory.GetHeroData(hero.Id) != hero) return null;
            if (armory != null)
            {
                var targets = armory.GetHeroCardTargets(hero, amount);
                if (targets.Count == 0)
                {
                    RecordMiss(token, shardKey);
                    return null;
                }
                hero = targets.Count == 1 ? targets[0] : targets[UnityEngine.Random.Range(0, targets.Count)];
            }

            var grant = new LuckyGrant { kind = LuckyRewardKind.HeroShard, heroId = hero.Id, amount = amount, title = hero.Name + " Hero Cards" };
            var receipt = new BossChestReceipt { key = shardKey, runToken = token, grant = grant };
            AddReceipt(receipt);
            return receipt;
        }

        private bool CanPrepare(string token, string key, double roll, double quantity) =>
            !busy && !string.IsNullOrEmpty(token) && !string.IsNullOrEmpty(key) &&
            roll >= 0 && roll <= 1 && quantity >= 0 && quantity <= 1;

        private BossChestReceipt FindReceipt(string token, string key)
        {
            var receipt = save.receipts.Find(entry => entry != null && entry.runToken == token && entry.key == key);
            if (receipt != null) return receipt;

            // A checkpoint is matched by stage content ID. If the stage moved to
            // another slot since the drop, recognize its original receipt.
            int tokenStart = key.StartsWith(HeroShardKeyPrefix, StringComparison.Ordinal) ? HeroShardKeyPrefix.Length : 0;
            if (!key.AsSpan(tokenStart).StartsWith(token.AsSpan(), StringComparison.Ordinal)) return null;
            int stageStart = tokenStart + token.Length + 1;
            int stageEnd = GetStageSlotEnd(key, stageStart);
            if (stageEnd < 0) return null;

            foreach (var entry in save.receipts)
            {
                if (entry == null || entry.runToken != token || string.IsNullOrEmpty(entry.key) ||
                    !entry.key.AsSpan().StartsWith(key.AsSpan(0, stageStart), StringComparison.Ordinal)) continue;

                var previousStageEnd = GetStageSlotEnd(entry.key, stageStart);
                if (previousStageEnd >= 0 && entry.key.AsSpan(previousStageEnd).SequenceEqual(key.AsSpan(stageEnd)))
                    return entry;
            }

            return null;
        }

        private static int GetStageSlotEnd(string key, int start)
        {
            if (start >= key.Length || key[start - 1] != ':') return -1;
            int end = key.IndexOf(':', start);
            return end > start && int.TryParse(key.AsSpan(start, end - start), out _) ? end : -1;
        }

        private void RecordMiss(string token, string key) =>
            AddReceipt(new BossChestReceipt { key = key, runToken = token, missedDrop = true });

        private bool IsRegisteredEquipment(ItemData item) =>
            item != null && (armory == null || armory.GetItemData(item.Id) == item);

        private float GetEquipmentChance(EnemyDropData drop, float hp)
        {
            if (drop == null || drop.DropType != Drop.DropType.Item || !IsRegisteredEquipment(drop.ItemData)) return 0;
            float chance = drop.GetChance(hp);
            return chance > 0 && !float.IsInfinity(chance) ? chance : 0;
        }

        private BossChestReceipt PreparePrize(string token, string key, LuckyPrize prize, double quantity,
            BossChestRewards table = null, StageDifficulty difficulty = StageDifficulty.Basic, LuckyGrant stoneBonus = null,
            int campaignNumber = 0)
        {
            if (prize == null || prize.item == null || prize.minimumAmount < 1 || prize.maximumAmount < prize.minimumAmount || prize.maximumAmount > 1000000) return null;
            if (prize.kind != LuckyRewardKind.Equipment && prize.kind != LuckyRewardKind.Fragments) return null;
            if (!IsRegisteredEquipment(prize.item)) return null;
            if (prize.kind == LuckyRewardKind.Equipment && (prize.minimumAmount != 1 || prize.maximumAmount != 1)) return null;
            var item = armory != null ? armory.ForEquippedHero(prize.item) : prize.item;
            int amount = prize.minimumAmount + Math.Min(prize.maximumAmount - prize.minimumAmount, (int)(quantity * ((long)prize.maximumAmount - prize.minimumAmount + 1)));
            // Selection and the roll seed are fixed when the chest drops.
            // Bag space is checked when the collected reward is settled.
            var grant = new LuckyGrant
            {
                kind = prize.kind,
                itemId = item.Id,
                amount = amount,
                title = item.ItemName + (prize.kind == LuckyRewardKind.Fragments ? " fragments" : ""),
                equipmentRollSeed = prize.kind == LuckyRewardKind.Equipment ? ItemSaveData.NewRollSeed() : 0
            };
            var bonuses = CreateBonuses(table, difficulty, campaignNumber);
            if (stoneBonus != null)
            {
                bonuses ??= new List<BossChestBonusReceipt>();
                bonuses.Add(new BossChestBonusReceipt { grant = stoneBonus });
            }

            var receipt = new BossChestReceipt
            {
                key = key,
                runToken = token,
                grant = grant,
                bonuses = bonuses
            };
            AddReceipt(receipt);
            return receipt;
        }

        private static List<BossChestBonusReceipt> CreateBonuses(BossChestRewards table, StageDifficulty difficulty, int campaignNumber)
        {
            if (table == null) return null;
            var rune = RollBonusRune(table, difficulty, campaignNumber);
            if (table.bonusHammers <= 0 && rune == null) return null;

            var bonuses = new List<BossChestBonusReceipt>(2);
            if (table.bonusHammers > 0)
            {
                bonuses.Add(new BossChestBonusReceipt
                {
                    grant = new LuckyGrant
                    {
                        kind = LuckyRewardKind.Currency,
                        currencyId = EquipmentRuneSockets.HammerCurrencyId,
                        title = "Socket Hammer",
                        amount = table.bonusHammers
                    }
                });
            }
            if (rune != null)
            {
                bonuses.Add(new BossChestBonusReceipt
                {
                    grant = new LuckyGrant
                    {
                        kind = LuckyRewardKind.Rune,
                        runeId = rune.Id,
                        title = rune.Name,
                        amount = 1
                    }
                });
            }
            return bonuses;
        }

        private static RuneData RollBonusRune(BossChestRewards table, StageDifficulty difficulty, int campaignNumber)
        {
            if (table.GetRandomBonusRuneQuality(difficulty, campaignNumber) is not RuneQuality quality)
                return table.GetFixedBonusRune(difficulty, campaignNumber);
            return RuneInventory.Roll(BossChestRewards.GetRandomBonusRunes(quality), max => UnityEngine.Random.Range(0, max));
        }

        private void AddReceipt(BossChestReceipt receipt)
        {
            if (save.runToken != receipt.runToken)
            {
                save.receipts.RemoveAll(r => r == null || r.runToken != receipt.runToken && (!r.collected || !r.HasPendingGrants));
                save.runToken = receipt.runToken;
            }
            save.receipts.Add(receipt);
        }
        public bool Claim(BossChestReceipt receipt)
        {
            if (busy || receipt == null || receipt.missedDrop || receipt.claimed || receipt.collected || receipt.grant == null || !save.receipts.Contains(receipt)) return false;
            receipt.collected = true; return true;
        }
        public List<LuckyGrant> GetCollected(string token)
        {
            var result = new List<LuckyGrant>();
            foreach (var receipt in save.receipts)
            {
                if (receipt == null || receipt.missedDrop || receipt.runToken != token || !receipt.collected) continue;
                if (CanDisplay(receipt.grant)) result.Add(receipt.grant);
                if (receipt.bonuses == null) continue;
                foreach (var bonus in receipt.bonuses)
                    if (CanDisplay(bonus?.grant)) result.Add(bonus.grant);
            }
            return result;

            // Old pending chests may contain a rune disabled since that run was saved.
            static bool CanDisplay(LuckyGrant grant) => grant != null && (grant.kind != LuckyRewardKind.Rune ||
                RuneInventory.Find(grant.runeId) is RuneData rune && !RuneAvailabilitySettings.IsBanned(rune));
        }

        public IEnumerable<(BossChestReceipt Receipt, Vector3 Position)> GetPendingDrops(ContinuePlayingSave run)
        {
            if (!run.HasUnfinishedStageData || !run.KilledAllEnemies) yield break;

            string token = run.RunToken;
            foreach (var receipt in save.receipts)
            {
                if (receipt == null || receipt.runToken != token || receipt.missedDrop || receipt.collected ||
                    receipt.claimed || receipt.grant == null || string.IsNullOrEmpty(receipt.key)) continue;

                if (TryGetSpawnPosition(receipt.key, token, run, out var spawnPosition))
                {
                    yield return (receipt, receipt.hasDropPosition ? receipt.dropPosition : spawnPosition);
                }
            }
        }

        private static bool TryGetSpawnPosition(string key, string token, ContinuePlayingSave run, out Vector3 position)
        {
            position = Vector3.zero;
            if (key.StartsWith(HeroShardKeyPrefix, StringComparison.Ordinal))
                key = key.Substring(HeroShardKeyPrefix.Length);

            // The key contains the exact shuffled room/wave and the original spawn
            // position. The stage index may have moved since this run was started.
            var parts = key.Split(':');
            if (parts.Length != (run.IsEndlessRun ? 11 : 9) || parts[0] != token ||
                !int.TryParse(parts[1], out _) ||
                !int.TryParse(parts[2], out int room) || room != run.ActiveRoomId ||
                !int.TryParse(parts[3], out int wave) || wave != run.ActiveWaveId ||
                !int.TryParse(parts[6], out int x) || !int.TryParse(parts[7], out int y) ||
                !int.TryParse(parts[8], out int z)) return false;

            if (run.IsEndlessRun && (parts[9] != "endless" ||
                !int.TryParse(parts[10], out int cycle) || cycle != run.EndlessCycle)) return false;

            position = new Vector3(x * .001f, y * .001f, z * .001f);
            return true;
        }

        // A floor pays out once. Only the equipment roll comes from the campaign table.
        internal void GrantTowerFloor(string token, int index, TowerRunProfile tower)
        {
            string key = token + ":tower:" + index;
            var receipt = FindReceipt(token, key);
            if (receipt == null)
            {
                var prize = tower.Equipment.Pick(UnityEngine.Random.value, (StageDifficulty)index, IsRegisteredEquipment);
                int stones = tower[index].EnhancementStones;
                var stoneBonus = stones > 0 ? CreateStoneGrant(stones) : null;
                if (prize?.kind != LuckyRewardKind.Equipment ||
                    (receipt = PreparePrize(token, key, prize, 0d, stoneBonus: stoneBonus)) == null)
                {
                    Debug.LogError($"Không thể cấp trang bị Tháp tầng {index + 1}.");
                    return;
                }
            }
            if (!receipt.collected) Claim(receipt);
            CommitRun(token);
        }

        public void CommitRun(string token) => SettleRun(token);

        private bool SettleRun(string token)
        {
            if (busy) return false;
            busy = true;
            bool changed = false;
            try
            {
                foreach (var receipt in save.receipts)
                {
                    if (receipt == null || receipt.missedDrop || receipt.runToken != token || !receipt.collected || !receipt.HasPendingGrants) continue;
                    receipt.settlementRequested = true;
                    changed |= SettleGrant(ref receipt.grant, ref receipt.claimed);
                    if (receipt.bonuses == null) continue;
                    foreach (var bonus in receipt.bonuses)
                        if (bonus != null) changed |= SettleGrant(ref bonus.grant, ref bonus.claimed);
                }
            }
            finally { busy = false; }
            return changed;
        }

        private bool SettleGrant(ref LuckyGrant grant, ref bool claimed)
        {
            if (claimed || grant == null) return false;
            var prize = new LuckyPrize
            {
                kind = grant.kind,
                material = grant.material,
                currencyId = grant.currencyId ?? "gold",
                item = !string.IsNullOrEmpty(grant.itemId) ? armory?.GetItemData(grant.itemId) : null,
                heroShard = grant.kind == LuckyRewardKind.HeroShard && !string.IsNullOrEmpty(grant.heroId)
                    ? armory?.GetHeroData(grant.heroId)?.Shard
                    : null,
                rune = grant.kind == LuckyRewardKind.Rune ? RuneInventory.Find(grant.runeId) : null
            };
            if (!delivery.Resolve(prize, grant.amount, 0, out var actual))
            {
                grant.pendingDelivery = true;
                return false;
            }
            if (actual.kind == LuckyRewardKind.Equipment) actual.equipmentRollSeed = grant.equipmentRollSeed;
            claimed = true;
            grant = actual;
            delivery.Grant(actual);
            return true;
        }

        // Only retry rewards from an already finalized run (e.g. a capped wallet).
        // Ground loot and unfinished runs are never awarded on loading the menu.
        public void RecoverPending()
        {
            var tokens = new HashSet<string>();
            foreach (var receipt in save.receipts)
                if (receipt != null && receipt.collected && receipt.settlementRequested && receipt.HasPendingGrants)
                    tokens.Add(receipt.runToken);
            bool changed = false;
            foreach (var token in tokens) changed |= SettleRun(token);
            if (changed) saves.Save(false);
        }
    }
}
