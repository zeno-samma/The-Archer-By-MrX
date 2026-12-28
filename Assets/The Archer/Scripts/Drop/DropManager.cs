using MrX.Armory;
using MrX.Crafting;
using MrX.Enemy;
using MrX.Extensions;
using MrX.Localization;
using MrX.Pool;
using MrX.UI;
using MrX.Rewards;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static MrX.StageSave;

namespace MrX.Drop
{
    public class DropManager : MonoBehaviour
    {
        [SerializeField] protected DropDatabase database;

        protected Dictionary<DropType, PoolComponent<DropBehavior>> dropPools = new Dictionary<DropType, PoolComponent<DropBehavior>>();

        protected List<DropBehavior> dropList = new List<DropBehavior>();

        protected Queue<LuckyGrant> itemsQueue = new Queue<LuckyGrant>();
        public List<LuckyGrant> ResultItems { get; } = new List<LuckyGrant>();
        public Dictionary<string, int> ResultCurrencies { get; } = new Dictionary<string, int>();
        private bool itemsGranted;
        private bool clearRewardGranted;
        protected List<TextIndicatorBehavior> aliveItemIndicators = new List<TextIndicatorBehavior>();

        public List<ItemDropSaveData> PickedUpItems { get; protected set; } = new List<ItemDropSaveData>();

        [SerializeField] protected AnimationCurve pickUpEasingCurve;

        protected int startIndex;

        protected StageSave StageSave { get; set; }
        protected ContinuePlayingSave ContinuePlayingSave { get; set; }
        private DropData craftingDropData;
        private DropData bossChestData;

        public bool HasAliveIndicators => aliveItemIndicators.Count > 0;

        public virtual void Awake()
        {
            for (int i = 0; i < database.GemsCount; i++)
            {
                var data = database.GetGemData(i);
                if (data.DropType == DropType.Item || data.DropType == DropType.CraftingResource || data.DropType == DropType.BossChest) continue;

                var pool = new PoolComponent<DropBehavior>($"Drop_{data.DropType}", data.Prefab, data.InitialPoolSize);

                dropPools.Add(data.DropType, pool);
            }
            var crafting = Resources.Load<Crafting.CraftingDatabase>(Crafting.CraftingDatabase.ResourcePath);
            if (crafting != null && crafting.bossChestPrefab != null)
            {
                bossChestData = new DropData(DropType.BossChest, crafting.bossChestPrefab, 2);
                dropPools[DropType.BossChest] = new PoolComponent<DropBehavior>("Boss Chest", crafting.bossChestPrefab, 2);
            }

            StageSave = GameController.SaveManager.GetSave<StageSave>("Stage");
            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");

            if (ContinuePlayingSave.HasUnfinishedStageData)
            {
                if (ContinuePlayingSave.PickedUpItems != null) PickedUpItems.AddRange(ContinuePlayingSave.PickedUpItems);
            }
            else ContinuePlayingSave.SavePickedUpItems(System.Array.Empty<ItemDropSaveData>());
        }

        protected virtual void Start()
        {
            StageController.RegisterDropManager(this);
        }

        public virtual void GrantPickedUpItems()
        {
            if (itemsGranted) return;
            itemsGranted = true;
            foreach (var currency in GameController.CurrenciesManager.GetAllCurrencies(true)) ResultCurrencies[currency.Data.ID] = currency.Amount;
            for (int i = 0; i < PickedUpItems.Count; i++)
            {
                var itemData = PickedUpItems[i];
                var item = GameController.ArmoryManager.GetItemData(itemData.ItemId);
                if (item == null) continue;
                bool queued = !GameController.ArmoryManager.AddEquipmentLootToBag(item, itemData.EquipmentRollSeed);
                AddResult(new LuckyGrant
                {
                    kind = LuckyRewardKind.Equipment, itemId = item.Id, title = item.ItemName,
                    amount = 1, queuedEquipment = queued
                });
            }

            StageSave.AddDropData(PickedUpItems);
            var token = ContinuePlayingSave.RunToken;
            GameController.ArmoryManager.BossChests.CommitRun(token);
            foreach (var grant in GameController.ArmoryManager.BossChests.GetCollected(token)) AddResult(grant);
        }

        internal void GrantClearReward(StageClearReward reward)
        {
            if (clearRewardGranted || reward == null) return;
            clearRewardGranted = true;
            if (!reward.TryGrant(GameController.ArmoryManager, GameController.CurrenciesManager, out var rewards))
            {
                clearRewardGranted = false;
                Debug.LogWarning("The stage clear reward could not be granted. Check the hero, hammer, and rune inventories.");
                return;
            }

            foreach (var grant in rewards) AddResult(grant);
        }

        private void AddResult(LuckyGrant grant) => AddToSummary(ResultItems, grant);

        // Pause and victory must show the same stacks without mutating the saved receipts.
        internal static void AddToSummary(List<LuckyGrant> summary, LuckyGrant grant)
        {
            var row = summary.Find(g => g.kind == grant.kind && (grant.kind switch
            {
                LuckyRewardKind.Equipment => g.itemId == grant.itemId &&
                    g.queuedEquipment == grant.queuedEquipment && g.pendingDelivery == grant.pendingDelivery,
                LuckyRewardKind.HeroShard => g.heroId == grant.heroId,
                LuckyRewardKind.Material => g.material == grant.material,
                _ => g.itemId == grant.itemId && g.currencyId == grant.currencyId &&
                    g.runeId == grant.runeId && g.material == grant.material
            }));
            if (row != null)
            {
                row.amount = (int)System.Math.Min(int.MaxValue, (long)row.amount + grant.amount);
                row.pendingDelivery |= grant.pendingDelivery;
                row.queuedEquipment |= grant.queuedEquipment;
                return;
            }

            var result = new LuckyGrant
            {
                kind = grant.kind,
                itemId = grant.itemId,
                heroId = grant.heroId,
                runeId = grant.runeId,
                currencyId = grant.currencyId,
                material = grant.material,
                amount = grant.amount,
                title = grant.title,
                queuedEquipment = grant.queuedEquipment,
                pendingDelivery = grant.pendingDelivery
            };

            // Keep the stone card in the first visible row after XP and gold.
            if (result.kind == LuckyRewardKind.Material && result.material == CraftingMaterial.RefinementEssence)
                summary.Insert(0, result);
            else
                summary.Add(result);
        }

        public virtual void PickUpAllEndWaveDrop()
        {
            StartCoroutine(PickUpAllDropCoroutine(true));
        }

        public virtual void PickUpAllEndRoomDrop()
        {
            StartCoroutine(PickUpAllDropCoroutine(false));
        }

        protected virtual IEnumerator PickUpAllDropCoroutine(bool endWave)
        {
            yield return new WaitUntil(() => !HasSpawningDrop());

            yield return new WaitForSeconds(0.5f);

            var magnetizedDropList = new List<DropBehavior>();

            for (int i = 0; i < dropList.Count; i++)
            {
                var drop = dropList[i];

                if (drop.IsFlyingToPlayer) continue;

                if (drop.DropData.WaveEndAutomaticPickUp && endWave ||
                    drop.DropData.RoomEndAutomaticPickUp && !endWave)
                {
                    magnetizedDropList.Add(dropList[i]);
                }
            }

            float delay = 0.3f / magnetizedDropList.Count;

            for (int i = 0; i < magnetizedDropList.Count; i++)
            {
                var drop = magnetizedDropList[i];
                drop.FlyToPlayer(StageController.Player.transform, pickUpEasingCurve);

                yield return new WaitForSeconds(delay);
            }

            magnetizedDropList.Clear();
        }

        protected virtual bool HasSpawningDrop()
        {
            for (int i = 0; i < dropList.Count; i++)
            {
                if (dropList[i].IsSpawning) return true;
            }

            return false;
        }

        protected virtual void OnDropPickedUp(DropBehavior drop)
        {
            drop.onPickedUp -= OnDropPickedUp;
            dropList.Remove(drop);

            if (drop is ItemDropBehavior itemDrop)
            {
                if (HasAliveIndicators)
                {
                    itemsQueue.Enqueue(new LuckyGrant { kind = LuckyRewardKind.Equipment, itemId = itemDrop.ItemData.Id, title = itemDrop.ItemData.ItemName, amount = 1 });
                }
                else
                {
                    SpawnItemIndicator(itemDrop.ItemData);
                }

                var itemDropSave = CreateItemDropSaveData(itemDrop.ItemData);
                PickedUpItems.Add(itemDropSave);
            }

            if (drop is ItemDropBehavior pickedUpItem)
            {
                ContinuePlayingSave.SavePickedUpItems(PickedUpItems.ToArray());
                GameController.DailyQuestsManager?.Record(Quests.DailyQuestType.CollectItems);
                GameController.AchievementsManager?.Record(Achievements.AchievementMetric.ItemsCollected,
                    countForDay: StageController.CanRecordDailyStageProgress);
                if (StageController.CanRecordDailyStageProgress)
                    GameController.AchievementsManager?.RecordEquipmentCollected(pickedUpItem.ItemData.Id);
            }
            if (drop is BossChestDropBehavior chest && chest.Reward != null)
            {
                ShowRewardIndicator(chest.Reward);
                if (chest.Reward.kind is LuckyRewardKind.Equipment or LuckyRewardKind.Fragments)
                {
                    GameController.DailyQuestsManager?.Record(Quests.DailyQuestType.CollectItems);
                    GameController.AchievementsManager?.Record(Achievements.AchievementMetric.ItemsCollected,
                        countForDay: StageController.CanRecordDailyStageProgress);
                    if (StageController.CanRecordDailyStageProgress && chest.Reward.kind == LuckyRewardKind.Equipment)
                        GameController.AchievementsManager?.RecordEquipmentCollected(chest.Reward.itemId);
                }
            }
        }

        public virtual bool CanDropItem(EnemyDropData itemDropData)// Nếu muốn cho Boss rớt đồ farm nhiều lần thì bỏ qua check Save của template cũ
        {
            // Bỏ qua check Save của template cũ để Boss có thể rớt đồ farm được nhiều lần
            // var testSave = CreateItemDropSaveData(itemDropData.ItemData);
            // return !StageSave.HasDroppedBefore(testSave);
            ///Mới================================
            return true;
        }

        public virtual ItemDropSaveData CreateItemDropSaveData(ItemData itemData)
        {
            if (StageController.TryGetNightmareRoomOrigin(out int sourceStage, out int sourceRoom, out int sourceWave))
                return new ItemDropSaveData(sourceStage, sourceRoom, sourceWave, itemData.Id, ItemSaveData.NewRollSeed());

            var roomsShuffler = StageController.RoomsShuffler;
            var roomData = roomsShuffler.GetActiveRoomData();
            var realRoomIndex = StageController.StageData.Rooms.IndexOf(roomData);

            var waveData = roomsShuffler.GetActiveWaveData();
            var realWaveIndex = roomData.Waves.IndexOf(waveData);

            var stageIndex = StageSave.SelectedStageId;
            var itemId = itemData.Id;

            return new ItemDropSaveData(stageIndex, realRoomIndex, realWaveIndex, itemId, ItemSaveData.NewRollSeed());
        }

        protected virtual void SpawnItemIndicator(ItemData itemData) //sinh ra thông báo khi nhặt được item
        {
            var indicator = StageController.GameScreen.WorldSpaceTextManager.SpawnText(StageController.Player.transform, Vector2.zero, itemData.ItemName, WorldSpaceTextType.ItemPickUp);

            if (indicator is ItemTextIndicatorBehavior itemText)
            {
                itemText.SetItem(itemData);
                aliveItemIndicators.Add(itemText);

                itemText.onIndicatorHidden += OnItemTextIndicatorHidden;
            }
        }

        private void ShowRewardIndicator(LuckyGrant grant)
        {
            if (HasAliveIndicators) itemsQueue.Enqueue(grant);
            else SpawnRewardIndicator(grant);
        }

        private void SpawnRewardIndicator(LuckyGrant grant)
        {
            if (!StageController.IsLoaded || StageController.Player == null) return;
            var armory = GameController.ArmoryManager;
            bool isHeroShard = grant.kind == LuckyRewardKind.HeroShard;
            var item = string.IsNullOrEmpty(grant.itemId) ? null : armory.GetItemData(grant.itemId);
            var rewardIcon = grant.kind == LuckyRewardKind.Material
                ? armory.Crafting?.Database.Material(grant.material)?.icon
                : isHeroShard && !string.IsNullOrEmpty(grant.heroId) ? armory.GetHeroData(grant.heroId)?.Shard?.Icon : null;
            if (item == null && rewardIcon == null) return;

            var label = MenuLanguage.Text(grant.DisplayTitle) + " x" + grant.amount;
            var indicator = StageController.GameScreen.WorldSpaceTextManager.SpawnText(StageController.Player.transform, Vector2.zero, label, WorldSpaceTextType.ItemPickUp);
            if (indicator is ItemTextIndicatorBehavior view)
            {
                if (item != null) view.SetReward(item, label);
                else view.SetReward(rewardIcon, label);

                aliveItemIndicators.Add(view);
                view.onIndicatorHidden += OnItemTextIndicatorHidden;
            }
        }

        protected virtual void OnItemTextIndicatorHidden(TextIndicatorBehavior indicator) //on khi thông báo nhặt item biến mất
        {
            indicator.onIndicatorHidden -= OnItemTextIndicatorHidden;

            if (itemsQueue.Count > 0)
            {
                SpawnRewardIndicator(itemsQueue.Dequeue());
            }

            aliveItemIndicators.Remove(indicator);
        }

        public virtual DropBehavior Drop(DropType dropType, Vector3 position, float delay)
        {
            if (dropType == DropType.Item || dropType == DropType.BossChest) return null;
            if (dropType == DropType.CraftingResource)
            {
                Debug.LogWarning("Crafting resources require a payload: use crafting loot profiles/DropCrafting, not EnemyData.Drops.");
                return null;
            }
            var drop = dropPools[dropType].GetEntity();
            var dropData = database.GetGemData(dropType);

            drop.transform.position = position;
            drop.onPickedUp += OnDropPickedUp;

            drop.Init(dropData, delay);

            dropList.Add(drop);

            return drop;
        }

        internal void RestorePendingBossChests()
        {
            foreach (var pending in GameController.ArmoryManager.BossChests.GetPendingDrops(ContinuePlayingSave))
            {
                DropBossChest(pending.Receipt, pending.Position);
            }
        }

        internal static string GetBossLootKey(ContinuePlayingSave run, EnemyType enemyType, int spawnIndex, Vector3 position)
        {
            string key = $"{run.RunToken}:{StageController.StageIndex}:{run.ActiveRoomId}:{run.ActiveWaveId}:{enemyType}:{spawnIndex}:" +
                $"{Mathf.RoundToInt(position.x * 1000)}:{Mathf.RoundToInt(position.y * 1000)}:{Mathf.RoundToInt(position.z * 1000)}";
            return run.IsEndlessRun ? $"{key}:endless:{run.EndlessCycle}" : key;
        }

        internal void CollectNightmareBossStone(EnemyType enemyType, int spawnIndex, Vector3 spawnPosition)
        {
            var key = GetBossLootKey(ContinuePlayingSave, enemyType, spawnIndex, spawnPosition);
            var reward = GameController.ArmoryManager.BossChests.CollectNightmareBossStone(
                ContinuePlayingSave.RunToken, key, StageController.NightmareBossStoneReward, Random.value, Random.value);
            if (reward != null) ShowRewardIndicator(reward);
        }

        public BossChestDropBehavior DropBossChest(BossChestReceipt receipt, Vector3 position)
        {
            if (receipt == null || receipt.missedDrop || receipt.claimed || receipt.collected || receipt.grant == null ||
                bossChestData == null || !dropPools.TryGetValue(DropType.BossChest, out var pool)) return null;

            foreach (var activeDrop in dropList)
            {
                if (activeDrop is BossChestDropBehavior chest && chest.IsFor(receipt)) return chest;
            }

            var drop = pool.GetEntity() as BossChestDropBehavior;
            if (drop == null) return null;

            receipt.hasDropPosition = true;
            receipt.dropPosition = position;
            drop.transform.position = position;
            drop.onPickedUp += OnDropPickedUp;
            drop.Configure(GameController.ArmoryManager.BossChests, receipt, bossChestData);
            dropList.Add(drop);
            return drop;
        }

        public CraftingDropBehavior DropCrafting(Crafting.CraftingLoot loot, Crafting.CraftingManager owner, Vector3 position)
        {
            if (craftingDropData == null || !dropPools.TryGetValue(DropType.CraftingResource, out var pool)) return null;
            var drop = pool.GetEntity() as CraftingDropBehavior;
            if (drop == null) return null;
            drop.transform.position = position;
            drop.onPickedUp += OnDropPickedUp;
            drop.Configure(loot, owner, craftingDropData); dropList.Add(drop);
            return drop;
        }

        public virtual void HideAllDrop()
        {
            for (int i = dropList.Count - 1; i >= 0; i--)
            {
                var drop = dropList[i];
                HideDrop(drop);
            }

            dropList.Clear();
        }

        public virtual void HideDrop(DropBehavior drop)
        {
            dropList.Remove(drop);
            drop.onPickedUp -= OnDropPickedUp;
            drop.gameObject.SetActive(false);
        }

        public bool AllRoomDropPickedUp()
        {
            for (int i = 0; i < dropList.Count; i++)
            {
                if (dropList[i].DropData.RoomEndAutomaticPickUp) return false;
            }

            return true;
        }

        public bool AllWaveDropPickedUp()
        {
            for (int i = 0; i < dropList.Count; i++)
            {
                if (dropList[i].DropData.WaveEndAutomaticPickUp) return false;
            }

            return true;
        }
    }
}
