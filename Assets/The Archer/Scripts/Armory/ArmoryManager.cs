using MrX.Abilities;
using MrX.Armory;
using MrX.Player;
using MrX.Progression;
using MrX.Weapon;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MrX
{
    public class ArmoryManager : MonoBehaviour
    {
        [SerializeField] protected ArmoryDatabase database;
        protected ArmorySave save;
        internal ArmorySave EquipmentSlotsSave => save;
        public EquipmentForge Forge { get; private set; }
        public MrX.Crafting.CraftingManager Crafting { get; private set; }
        public InventoryBagService Bag { get; private set; }
        public Rewards.BossChestService BossChests { get; private set; }
        public event UnityAction OnInventoryChanged;

        protected Dictionary<EquipmentSlot, ItemData> EquippedItems { get; set; }
        public HeroData EquippedHero { get; protected set; }
        public bool HasEquippedWeapon => GetEquippedItemData(EquipmentSlot.Weapon) is WeaponData;

        public event UnityAction OnItemEquipmentChanged;
        public event UnityAction OnSelectedHeroChanged;

        protected virtual void Awake()
        {
            if (!GameController.RegisterArmoryManager(this))
            {
                Destroy(gameObject);
                return;
            }
        }

        protected virtual void Start()
        {
            save = GameController.SaveManager.GetSave<ArmorySave>("Armory");
            if (!save.IsInitialized)
            {
                save.Init();
            }

            InitItems();
            InitHeroes();
            var dashboard = Resources.Load<UI.ArmoryDashboardDatabase>(UI.ArmoryDashboardDatabase.ResourcePath);
            Bag = new InventoryBagService(save, dashboard, GameController.CurrenciesManager, GameController.SaveManager, ClaimPendingEquipment);
            Forge = new EquipmentForge(database, save, GameController.CurrenciesManager, GameController.SaveManager);
            var craftingDatabase = Resources.Load<MrX.Crafting.CraftingDatabase>(MrX.Crafting.CraftingDatabase.ResourcePath);
            if (craftingDatabase != null)
            {
                Crafting = gameObject.AddComponent<MrX.Crafting.CraftingManager>();
                Crafting.Initialize(craftingDatabase, database, save, GameController.SaveManager, UnlockItem);
            }
            BossChests = new Rewards.BossChestService(this, new Rewards.LuckyRewardDelivery(this, GameController.CurrenciesManager), GameController.SaveManager);
            BossChests.RecoverPending();
        }

        protected virtual void InitItems()
        {
            save.MigrateEquipmentSlotRunes(database);
            EquippedItems = new Dictionary<EquipmentSlot, ItemData>();

            var itemSaves = save.GetItems();

            for (int i = 0; i < itemSaves.Count; i++)
            {
                var itemSave = itemSaves[i];

                var data = database.GetItem(itemSave.Id);
                if (data != null && itemSave.Level >= data.ItemLevelCount)
                {
                    itemSave.Level = data.ItemLevelCount - 1;
                }

                if (itemSave.IsEquipped)
                {
                    if (data == null)
                    {
                        save.RemoveItem(itemSave.Id);

                        i--;
                        continue;
                    }

                    var slot = data.RuneTargetSlot;
                    var previous = GetEquippedItemSave(slot);
                    // If the old loadout wore both rings, keep the one from the lower left slot.
                    if (previous == null || (slot == EquipmentSlot.Ring && itemSave.IsSecondRingSlot && !previous.IsSecondRingSlot))
                    {
                        previous?.SetUnequippedWithoutEvent();
                        EquippedItems[slot] = data;
                    }
                    else
                    {
                        itemSave.SetUnequippedWithoutEvent();
                    }
                }

                BindItemEquipment(itemSave);
            }

            var equippedRing = GetEquippedItemSave(EquipmentSlot.Ring);
            if (equippedRing != null) equippedRing.IsSecondRingSlot = false;

            for (int i = 0; i < database.ItemsCount; i++)
            {
                var itemData = database.Items[i];
                if (itemData.IsDefaultItem || itemData.IsUnlockedByDefault)
                {
                    var itemSave = save.GetItem(itemData.Id);
                    if (itemSave == null && !save.WasStarterItemDeleted(itemData.Id))
                    {
                        itemSave = save.AddItem(itemData.Id);

                        itemSave.IsEquipped = false;
                        itemSave.Level = 0;

                        var slot = itemData.RuneTargetSlot;
                        if (itemData.IsDefaultItem && !EquippedItems.ContainsKey(slot))
                        {
                            EquippedItems[slot] = itemData;
                            itemSave.IsEquipped = true;
                        }

                        BindItemEquipment(itemSave);
                    }
                }
            }
            save.SetBagCapacity(save.UsedSlots);
        }

        private void BindItemEquipment(ItemSaveData item)
        {
            item.CanChangeEquipment = CanChangeItemEquipment;
            item.OnItemEquipped -= OnItemEquippedEventFired;
            item.OnItemEquipped += OnItemEquippedEventFired;
        }

        private bool CanChangeItemEquipment(ItemSaveData item, bool equipped) =>
            save.GetItem(item.Id) == item && database.GetItem(item.Id) != null &&
            (equipped || save.HasBagSpace);

        public string GetItemUnequipBlockReason(string id)
        {
            var item = save.GetItem(id);
            if (item == null || database.GetItem(id) == null) return "Item unavailable";
            return item.IsEquipped && !save.HasBagSpace ? "Bag is full" : null;
        }

        public bool TrySetItemEquipped(string id, bool equipped)
        {
            var item = save.GetItem(id);
            if (item == null || item.IsEquipped == equipped || !CanChangeItemEquipment(item, equipped))
                return false;

            item.IsEquipped = equipped;
            GameController.SaveManager.Save(false);
            return true;
        }

        public virtual List<AbilityType> GetEquippedItemAndHeroAbilities()
        {
            var abilities = new List<AbilityType>();

            foreach (var itemLevel in GetEquippedItemLevels())
            {
                if (itemLevel.AttachedAbilities == null) continue;
                for (int j = 0; j < itemLevel.AttachedAbilities.Count; j++)
                {
                    var ability = itemLevel.AttachedAbilities[j];
                    if (!abilities.Contains(ability))
                    {
                        abilities.Add(ability);
                    }
                }
            }

            var heroAbilities = GetEquippedHeroLevel().AttachedAbilities;
            if (heroAbilities == null)
                return abilities;

            foreach (var ability in heroAbilities)
            {
                if (!abilities.Contains(ability))
                {
                    abilities.Add(ability);
                }
            }

            return abilities;
        }

        protected virtual void OnItemEquippedEventFired(ItemSaveData itemSaveData, bool isEquipped)
        {
            // ==================Debug=========================
            // Debug.Log(
            //     $"[MANAGER EQUIP] Frame: {Time.frameCount}" +
            //     $" | Subscribers: {OnItemEquipmentChanged?.GetInvocationList().Length ?? 0}");
            // var handlers = OnItemEquipmentChanged?.GetInvocationList();
            // if (handlers != null)
            // {
            //     foreach (var handler in handlers)
            //     {
            //         string status = "MANAGED";

            //         if (handler.Target is UnityEngine.Object obj)
            //         {
            //             status = obj == null ? "DESTROYED" : "ALIVE";
            //         }

            //         Debug.Log(
            //             $"[SUBSCRIBER] " +
            //             $"{handler.Method.DeclaringType?.Name}." +
            //             $"{handler.Method.Name} | {status}"
            //         );
            //     }
            // }
            // ============================
            var itemData = database.GetItem(itemSaveData.Id);
            if (itemData == null) return;
            var slot = itemData.RuneTargetSlot;
            if (isEquipped)
            {
                if (EquippedItems.TryGetValue(slot, out var current) && current == itemData) return;

                if (EquippedItems.TryGetValue(slot, out var oldItem))
                    save.GetItem(oldItem.Id)?.SetUnequippedWithoutEvent();

                itemSaveData.IsSecondRingSlot = false;
                EquippedItems[slot] = itemData;
            }
            else
            {
                if (EquippedItems.TryGetValue(slot, out var current) && current == itemData)
                    EquippedItems.Remove(slot);
            }

            OnItemEquipmentChanged?.Invoke();
            if (isEquipped && save.HasBagSpace && save.PendingEquipment.Count > 0)
                ClaimPendingEquipment();
        }

        public virtual ItemData GetEquippedItemData(ItemType itemType) =>
            GetEquippedItemData(itemType.ToEquipmentSlot());

        public virtual ItemData GetEquippedItemData(EquipmentSlot slot)
        {
            if (EquippedItems == null) return null;
            EquippedItems.TryGetValue(slot, out ItemData itemData);

            return itemData;
        }

        public List<ItemLevel> GetEquippedItemLevels()
        {
            var levels = new List<ItemLevel>(EquippedItems.Count);
            foreach (var data in EquippedItems.Values)
            {
                var gear = save.GetItem(data.Id);
                if (gear == null || gear.Level < 0 || gear.Level >= data.ItemLevelCount) continue;
                var level = data.GetItemLevel(gear.Level);
                if (level != null) levels.Add(level);
            }
            return levels;
        }

        public IEnumerable<RuneData> GetEquippedRunes()
        {
            foreach (var equipped in EquippedItems)
            {
                var slot = equipped.Key;
                var item = equipped.Value;
                var owned = save.GetItem(item.Id);
                if (owned == null || !owned.IsEquipped || owned.Level < 0 || owned.Level >= item.ItemLevelCount) continue;

                int unlocked = save.GetUnlockedRuneSocketCount(slot);
                for (int index = 0; index < unlocked; index++)
                {
                    var rune = RuneInventory.Find(save.GetSocketedRuneId(slot, index));
                    if (EquipmentRuneSockets.IsCompatible(slot, rune)) yield return rune;
                }
            }
        }


        protected virtual void InitHeroes()
        {
            var heroSaves = save.GetHeroes();
            EquippedHero = null;

            for (int i = 0; i < database.HeroesCount; i++)
            {
                var hero = database.Heroes[i];
                var heroSaveData = save.GetHeroSave(hero.Id);

                if (hero != null && heroSaveData.Level >= hero.HeroLevelCount)
                {
                    heroSaveData.Level = hero.HeroLevelCount - 1;
                }

                if (hero.IsDefaultHero || hero.IsUnlockedByDefault)
                    heroSaveData.IsUnlocked = true;

                if (EquippedHero == null && heroSaveData.IsUnlocked && heroSaveData.IsEquipped)
                    EquippedHero = hero;
            }

            if (EquippedHero == null && database.HeroesCount > 0)
                EquippedHero = database.GetDefaultHero();

            foreach (var heroSave in heroSaves)
            {
                heroSave.OnHeroSelected -= OnHeroSelectedEventFired;
                bool selected = EquippedHero != null && heroSave.Id == EquippedHero.Id;
                if (selected) heroSave.IsUnlocked = true;
                if (heroSave.IsEquipped != selected) heroSave.IsEquipped = selected;
                if (database.GetHero(heroSave.Id) != null)
                    heroSave.OnHeroSelected += OnHeroSelectedEventFired;
            }
        }

        protected virtual void OnHeroSelectedEventFired(HeroSaveData selectedHero)
        {
            if (selectedHero.IsEquipped)
            {
                EquippedHero = database.GetHero(selectedHero.Id);

                var saveHeroes = save.GetHeroes();

                for (int i = 0; i < saveHeroes.Count; i++)
                {
                    var hero = saveHeroes[i];
                    if (selectedHero != hero && hero.IsEquipped)
                    {
                        hero.IsEquipped = false;
                    }
                }

                OnSelectedHeroChanged?.Invoke();
            }
        }

        public virtual bool IsItemUnlocked(ItemData itemData)
        {
            var saveData = save.GetItem(itemData.Id);
            return saveData != null;
        }

        public virtual bool IsItemUnlocked(string id)
        {
            var saveData = save.GetItem(id);
            return saveData != null;
        }

        public virtual void UnlockItem(ItemData itemData)
        {
            // save.AddItem(itemData.Id);
            if (itemData != null)
            {
                UnlockItem(itemData.Id);
            }
        }

        public virtual void UnlockItem(string id)
        {
            if (database.GetItem(id) == null) return;
            if (save.GetItem(id) == null && !save.HasBagSpace)
            { save.QueueEquipment(id); OnInventoryChanged?.Invoke(); return; }
            // save.AddItem(id);
            var itemSave = save.AddItem(id);
            BindItemEquipment(itemSave);
            PublishItemUnlocked(id);
            OnInventoryChanged?.Invoke();
        }

        internal void NotifyRuneInventoryChanged() => OnInventoryChanged?.Invoke();

        internal void GrantEquipmentLoot(IReadOnlyList<ItemData> items, System.Action commitRewards)
        {
            var unlocked = new List<ItemSaveData>();
            var upgrades = new Dictionary<ItemSaveData, int>();
            foreach (var item in items)
            {
                var owned = save.GetItem(item.Id);
                if (owned != null)
                {
                    if (owned.Level >= item.ItemLevelCount - 1) continue;
                    int gained = owned.SetLevelWithoutNotification(owned.Level + 1);
                    upgrades.TryGetValue(owned, out int previous);
                    upgrades[owned] = gained + previous;
                }
                else if (save.HasBagSpace)
                {
                    var itemSave = save.AddItem(item.Id);
                    BindItemEquipment(itemSave);
                    unlocked.Add(itemSave);
                }
                else
                {
                    save.QueueEquipment(item.Id);
                }
            }

            // Commit the receipt and any compensation before equipment listeners can save.
            try { commitRewards(); }
            finally
            {
                foreach (var item in unlocked)
                    PublishItemUnlocked(item.Id);
                foreach (var upgrade in upgrades)
                    upgrade.Key.PublishLevelChanged(upgrade.Value);
                if (items.Count > 0) OnInventoryChanged?.Invoke();
            }
        }

        private void PublishItemUnlocked(string id)
        {
            GameController.AchievementsManager?.RecordItemOwned(id);
            Crafting?.Service.OnItemUnlocked(id);
        }

        public string GetItemDeletionBlockReason(string id)
        {
            var item = database.GetItem(id);
            var owned = save.GetItem(id);
            if (item == null || owned == null) return "Item unavailable";
            if (owned.IsEquipped || GetEquippedItemData(item.RuneTargetSlot) == item) return "Unequip first";
            if (item.ItemType == ItemType.Weapon &&
                !save.GetItems().Exists(other => other.Id != id && database.GetItem(other.Id)?.ItemType == ItemType.Weapon))
                return "Last weapon protected";
            return null;
        }

        public bool TryDeleteItem(string id)
        {
            if (GetItemDeletionBlockReason(id) != null) return false;

            var item = database.GetItem(id);
            var owned = save.GetItem(id);
            owned.CanChangeEquipment = null;
            owned.OnItemEquipped -= OnItemEquippedEventFired;
            if (item.IsDefaultItem || item.IsUnlockedByDefault) save.MarkStarterItemDeleted(id);
            save.RemoveItem(id);
            ClaimPendingEquipment();
            GameController.SaveManager.Save(false);
            return true;
        }

        public void ClaimPendingEquipment()
        {
            var pending = save.PendingEquipment;
            for (var i = 0; i < pending.Count;)
            {
                var entry = pending[i]; var data = database.GetItem(entry.id);
                if (data == null) { i++; continue; }
                var item = save.GetItem(entry.id);
                if (item == null && !save.HasBagSpace) break;
                var isNew = item == null; if (isNew) item = save.AddItem(entry.id);
                // Remove the pending unit before publishing item events.
                entry.amount--; if (entry.amount <= 0) pending.RemoveAt(i);
                if (isNew) UnlockItem(entry.id); else IncreaseItemLevel(data);
            }
            OnInventoryChanged?.Invoke();
        }

        public virtual HeroSaveData GetHeroSave(string id)
        {
            return save.GetHeroSave(id);
        }

        public virtual HeroData GetHeroData(string id)
        {
            return database.GetHero(id);
        }

        public virtual HeroLevel GetEquippedHeroLevel()
        {
            var equippedHero = EquippedHero;
            var heroSave = GetHeroSave(equippedHero.Id);
            int levelIndex = HeroProgression.GetEffectiveLevelIndex(equippedHero, heroSave);
            return equippedHero.GetHeroLevel(levelIndex);
        }

        public virtual ItemData GetItemData(string id)
        {
            return database.GetItem(id);
        }

        public virtual List<ItemSaveData> GetItemSaveList()
        {
            return save.GetItems();
        }

        public virtual ItemLevel GetItemLevel(string id)
        {
            var itemSave = save.GetItem(id);
            var itemData = database.GetItem(id);

            var level = itemSave != null ? itemSave.Level : 0;
            var itemLevel = itemData.GetItemLevel(level);

            return itemLevel;
        }

        public virtual ItemLevel GetNextItemLevel(string id)
        {
            var itemSave = save.GetItem(id);
            var itemData = database.GetItem(id);

            var nextLevel = itemSave != null ? itemSave.Level + 1 : 0;
            var itemLevel = itemData.GetItemLevel(nextLevel);

            return itemLevel;
        }

        public virtual bool IncreaseItemLevel(string id)
        {
            var itemData = database.GetItem(id);

            return IncreaseItemLevel(itemData);
        }

        public virtual bool IncreaseItemLevel(ItemData itemData)
        {
            var itemSave = save.GetItem(itemData.Id);

            if (itemSave == null) return false;
            if (itemSave.Level >= itemData.ItemLevelCount - 1) return false;
            itemSave.Level++;

            return true;
        }

        public virtual ItemSaveData GetEquippedItemSave(ItemType itemType) =>
            GetEquippedItemSave(itemType.ToEquipmentSlot());

        public virtual ItemSaveData GetEquippedItemSave(EquipmentSlot slot)
        {
            var itemData = GetEquippedItemData(slot);
            if (itemData == null)
            {
                return null;
            }

            return save.GetItem(itemData.Id);
        }

        public virtual List<HeroData> GetAllHeroDataList()
        {
            return database.Heroes;
        }

        public virtual IHeroBehavior SpawnHero()
        {
            if (EquippedHero == null)
            {
                EquippedHero = database.GetDefaultHero();
            }

            var hero = Instantiate(EquippedHero.Prefab).GetComponent<IHeroBehavior>();
            hero.Init(EquippedHero);

            return hero;
        }

        public virtual AbstractWeaponBehavior SpawnWeapon()
        {
            var weaponSave = GetEquippedItemData(ItemType.Weapon);
            var data = database.GetItem(weaponSave.Id) as WeaponData;

            var weapon = Instantiate(data.WeaponPrefab).GetComponent<AbstractWeaponBehavior>();
            weapon.Init(data);

            return weapon;
        }

        public virtual WeaponAnimationsSet GetWeaponAnimationSet(IHeroBehavior hero, AbstractWeaponBehavior weapon)
        {
            return database.GetWeaponAnimationsSet(hero.HeroData.Id, weapon.WeaponData.Id);
        }

        public virtual WeaponAnimationsSet GetWeaponAnimationsSet(string heroId, string weaponId)
        {
            return database.GetWeaponAnimationsSet(heroId, weaponId);
        }

        public virtual ItemTypeData GetItemTypeData(ItemType itemType)
        {
            return database.GetItemTypeData(itemType);
        }

        public virtual ItemRarityData GetItemRarityData(ItemRarityType itemRarity)
        {
            // Debug.Log($"Lấy dữ liệu độ hiếm của vật phẩm ở manager: {itemRarity}");
            return database.GetItemRarityData(itemRarity);
        }
    }
}
