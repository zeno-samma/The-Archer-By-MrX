using MrX.Abilities;
using MrX.Armory;
using MrX.Crafting;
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
        private bool salvaging;
        internal ArmorySave EquipmentSlotsSave => save;
        public EquipmentForge Forge { get; private set; }
        public MrX.Crafting.CraftingManager Crafting { get; private set; }
        public InventoryBagService Bag { get; private set; }
        public Rewards.BossChestService BossChests { get; private set; }
        public event UnityAction OnInventoryChanged;

        protected Dictionary<EquipmentSlot, ItemSaveData> EquippedItems { get; set; }
        public HeroData EquippedHero { get; protected set; }
        public bool HasEquippedWeapon => GetEquippedItemData(EquipmentSlot.Weapon) is WeaponData weapon &&
            CanHeroUseItem(weapon, EquippedHero);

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
            save.SetEquipmentCatalog(database);
            if (!save.IsInitialized)
            {
                save.Init();
            }

            InitHeroes();
            InitItems();
            var dashboard = Resources.Load<UI.ArmoryDashboardDatabase>(UI.ArmoryDashboardDatabase.ResourcePath);
            Bag = new InventoryBagService(save, dashboard, GameController.CurrenciesManager, GameController.SaveManager, ClaimPendingEquipment);
            var craftingDatabase = Resources.Load<MrX.Crafting.CraftingDatabase>(MrX.Crafting.CraftingDatabase.ResourcePath);
            if (craftingDatabase != null)
            {
                Crafting = gameObject.AddComponent<MrX.Crafting.CraftingManager>();
                Crafting.Initialize(craftingDatabase, database, save, GameController.SaveManager, UnlockItem);
            }
            Forge = new EquipmentForge(database, save, GameController.CurrenciesManager, GameController.SaveManager, Crafting?.Service);
            BossChests = new Rewards.BossChestService(this, new Rewards.LuckyRewardDelivery(this, GameController.CurrenciesManager), GameController.SaveManager);
            BossChests.RecoverPending();
            PlayerProgression.Changed += RevalidateEquippedItems;
        }

        protected virtual void OnDestroy() => PlayerProgression.Changed -= RevalidateEquippedItems;

        protected virtual void InitItems()
        {
            save.MigrateEquipmentSlotRunes(database);
            EquippedItems = new Dictionary<EquipmentSlot, ItemSaveData>();
            int playerLevel = PlayerProgression.Current.Level;
            bool weaponWasLocked = false;

            var itemSaves = save.GetItems();

            for (int i = 0; i < itemSaves.Count; i++)
            {
                var itemSave = itemSaves[i];

                var data = database.GetItem(itemSave.Id);
                if (data == null)
                {
                    // Keep ownership and rolls for equipment outside the active catalog.
                    if (itemSave.IsEquipped)
                    {
                        weaponWasLocked = true;
                        itemSave.SetUnequippedWithoutEvent();
                    }
                    continue;
                }

                if (data.EquipmentSet != null || data is WeaponData { UsesBaseStats: true })
                    itemSave.ExtendEquipmentSetRolls(data);
                itemSave.InitializeFixedStatRolls(data);
                if (itemSave.Level >= data.ItemLevelCount)
                {
                    itemSave.Level = data.ItemLevelCount - 1;
                }

                if (itemSave.IsEquipped && !MeetsEquipmentRequirements(data, EquippedHero, playerLevel))
                {
                    weaponWasLocked |= data is WeaponData;
                    itemSave.SetUnequippedWithoutEvent();
                }

                if (itemSave.IsEquipped)
                {
                    var slot = data.RuneTargetSlot;
                    var previous = GetEquippedItemSave(slot);
                    // If the old loadout wore both rings, keep the one from the lower left slot.
                    if (previous == null || (slot == EquipmentSlot.Ring && itemSave.IsSecondRingSlot && !previous.IsSecondRingSlot))
                    {
                        previous?.SetUnequippedWithoutEvent();
                        EquippedItems[slot] = itemSave;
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
                        itemSave = save.AddItem(itemData);

                        itemSave.IsEquipped = false;
                        itemSave.Level = 0;

                        var slot = itemData.RuneTargetSlot;
                        if (itemData.IsDefaultItem && !EquippedItems.ContainsKey(slot) &&
                            MeetsEquipmentRequirements(itemData, EquippedHero, playerLevel))
                        {
                            EquippedItems[slot] = itemSave;
                            itemSave.IsEquipped = true;
                        }

                        BindItemEquipment(itemSave);
                    }
                }
            }
            if (weaponWasLocked) EquipEligibleFallbackWeapon(playerLevel);
            save.SetBagCapacity(save.UsedSlots);
        }

        private void RevalidateEquippedItems()
        {
            int level = PlayerProgression.Current.Level;
            foreach (var hero in database.Heroes)
                save.GetHeroSave(hero.Id).RefreshAccess(hero, level);

            // Developer XP reset can put the selected hero below its unlock level.
            bool changedHero = EquippedHero != null && !save.GetHeroSave(EquippedHero.Id).IsUnlocked;
            if (changedHero) InitHeroes();
            bool changedGear = RemoveIneligibleEquipment(level, equipFallback: changedHero);
            if (!changedHero && !changedGear) return;
            save.SetBagCapacity(save.UsedSlots);
            GameController.SaveManager.Save(false);
            if (changedHero) OnSelectedHeroChanged?.Invoke();
            if (!changedGear) return;
            OnItemEquipmentChanged?.Invoke();
            OnInventoryChanged?.Invoke();
        }

        private List<EquipmentSlot> GetIneligibleSlots(HeroData hero, int playerLevel)
        {
            var slots = new List<EquipmentSlot>();
            if (EquippedItems != null)
                foreach (var equipped in EquippedItems)
                    if (!MeetsEquipmentRequirements(database.GetItem(equipped.Value.Id), hero, playerLevel)) slots.Add(equipped.Key);
            return slots;
        }

        private bool RemoveIneligibleEquipment(int playerLevel, bool equipFallback = false)
        {
            var slots = GetIneligibleSlots(EquippedHero, playerLevel);
            foreach (var slot in slots)
            {
                GetEquippedItemSave(slot)?.SetUnequippedWithoutEvent();
                EquippedItems.Remove(slot);
            }
            bool changed = slots.Count > 0;
            if ((equipFallback || slots.Contains(EquipmentSlot.Weapon)) && EquipEligibleFallbackWeapon(playerLevel))
                changed = true;
            return changed;
        }

        private bool EquipEligibleFallbackWeapon(int playerLevel)
        {
            if (EquippedItems == null || HasEquippedWeapon) return false;
            var fallback = FindEligibleWeapon(EquippedHero, playerLevel) ?? GrantStarterWeapon(EquippedHero, playerLevel);
            if (fallback == null) return false;
            fallback.SetEquippedWithoutEvent();
            EquippedItems[EquipmentSlot.Weapon] = fallback;
            return true;
        }

        /// <summary>Marks the weapon in hand, so the hero gets the same one back on return.</summary>
        private void ReserveWeapon(HeroData hero)
        {
            // Heroes load before the equipment does.
            if (hero == null || EquippedItems == null ||
                !EquippedItems.TryGetValue(EquipmentSlot.Weapon, out var inHand)) return;
            foreach (var owned in save.GetItems())
                if (owned.ReservedHeroId == hero.Id) owned.ReservedHeroId = null;
            inHand.ReservedHeroId = hero.Id;
        }

        // A hero with its own weapon type would otherwise have nothing to fight with.
        private ItemSaveData GrantStarterWeapon(HeroData hero, int playerLevel)
        {
            var weapon = hero != null ? hero.StarterWeapon : null;
            if (weapon == null || database.GetItem(weapon.Id) != weapon ||
                !MeetsEquipmentRequirements(weapon, hero, playerLevel)) return null;
            var item = save.AddItem(weapon);
            item.Level = 0;
            BindItemEquipment(item);
            return item;
        }

        private ItemSaveData FindEligibleWeapon(HeroData hero, int playerLevel)
        {
            ItemSaveData fallback = null;
            foreach (var owned in save.GetItems())
            {
                if (database.GetItem(owned.Id) is not WeaponData weapon || weapon.ItemLevelCount == 0 ||
                    !MeetsEquipmentRequirements(weapon, hero, playerLevel)) continue;
                if (owned.ReservedHeroId == hero.Id) return owned;
                if (fallback == null || weapon.IsDefaultItem && !database.GetItem(fallback.Id).IsDefaultItem) fallback = owned;
            }
            return fallback;
        }

        private void BindItemEquipment(ItemSaveData item)
        {
            item.CanChangeEquipment = CanChangeItemEquipment;
            item.OnItemEquipped -= OnItemEquippedEventFired;
            item.OnItemEquipped += OnItemEquippedEventFired;
        }

        private bool CanChangeItemEquipment(ItemSaveData item, bool equipped) =>
            (equipped ? GetItemEquipBlockReason(item) : GetItemUnequipBlockReason(item)) == null;

        public string GetItemEquipBlockReason(string id) => GetItemEquipBlockReason(save.GetItem(id));

        internal string GetItemEquipBlockReason(ItemSaveData item)
        {
            if (item == null || !save.GetItems().Contains(item)) return "Item unavailable";
            var data = database.GetItem(item.Id);
            if (data == null) return "Item unavailable";
            if (!CanHeroUseItem(data, EquippedHero)) return "This hero cannot equip this item";
            return data.MeetsPlayerLevelRequirement(PlayerProgression.Current.Level)
                ? null : $"Account Lv. {(long)data.PlayerLevelThreshold + 1} required";
        }

        public string GetItemUnequipBlockReason(string id) => GetItemUnequipBlockReason(FindEquippedCopy(id) ?? save.GetItem(id));

        internal string GetItemUnequipBlockReason(ItemSaveData item)
        {
            if (item == null || !save.GetItems().Contains(item) || database.GetItem(item.Id) == null) return "Item unavailable";
            return item.IsEquipped && !save.HasBagSpace ? "Bag is full" : null;
        }

        public bool TrySetItemEquipped(string id, bool equipped) =>
            TrySetItemEquipped(equipped ? save.GetItem(id) : FindEquippedCopy(id) ?? save.GetItem(id), equipped);

        private ItemSaveData FindEquippedCopy(string id)
        {
            var data = database.GetItem(id);
            var item = data != null ? GetEquippedItemSave(data.RuneTargetSlot) : null;
            return item?.Id == id ? item : null;
        }

        internal bool TrySetItemEquipped(ItemSaveData item, bool equipped)
        {
            if (item == null || item.IsEquipped == equipped || !CanChangeItemEquipment(item, equipped))
                return false;

            item.IsEquipped = equipped;
            GameController.SaveManager.Save(false);
            return true;
        }

        public virtual List<AbilityType> GetEquippedItemAndHeroAbilities()
        {
            var abilities = new List<AbilityType>();
            foreach (var entry in GetEquippedItemAndHeroAbilityLevels())
                abilities.Add(entry.Ability);
            return abilities;
        }

        public virtual List<EquipmentAttachedAbility> GetEquippedItemAndHeroAbilityLevels()
        {
            var abilities = new List<EquipmentAttachedAbility>();
            foreach (var itemLevel in GetEquippedItemLevels())
                foreach (var ability in itemLevel.GetAttachedAbilityLevels())
                    ability.IncludeStrongest(abilities);

            var heroAbilities = GetEquippedHeroLevel()?.AttachedAbilities;
            if (heroAbilities != null)
                foreach (var ability in heroAbilities)
                    new EquipmentAttachedAbility(ability, 1).IncludeStrongest(abilities);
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
                if (EquippedItems.TryGetValue(slot, out var oldItem))
                {
                    if (oldItem == itemSaveData) return;
                    oldItem.SetUnequippedWithoutEvent();
                }

                itemSaveData.IsSecondRingSlot = false;
                EquippedItems[slot] = itemSaveData;
            }
            else
            {
                if (EquippedItems.TryGetValue(slot, out var current) && current == itemSaveData)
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
            var item = GetEquippedItemSave(slot);
            return item != null ? database.GetItem(item.Id) : null;
        }

        public List<ItemLevel> GetEquippedItemLevels()
        {
            var levels = new List<ItemLevel>(EquippedItems.Count);
            foreach (var gear in EquippedItems.Values)
            {
                var data = database.GetItem(gear.Id);
                if (data == null || gear.Level < 0 || gear.Level >= data.ItemLevelCount) continue;
                var level = gear.ResolveLevel(data, gear.Level);
                if (level != null) levels.Add(level);
            }
            return levels;
        }

        public int GetEquippedSetPieceCount(EquipmentSetData set)
        {
            if (set == null || EquippedItems == null) return 0;
            int count = 0;
            foreach (var piece in set.Pieces)
                if (IsSetPieceEquipped(set, piece)) count++;
            return count;
        }

        /// <summary>Every hero's own weapon of a set fills the set's weapon place.</summary>
        internal bool IsSetPieceEquipped(EquipmentSetData set, ItemData piece)
        {
            if (piece == null) return false;
            var worn = GetEquippedItemData(piece.RuneTargetSlot);
            return worn != null && (worn == piece || worn.EquipmentSet == set);
        }

        /// <summary>
        /// Reward tables and set lists name the bow of each set. Returns the weapon of that set for the hero in use.
        /// </summary>
        internal ItemData ForEquippedHero(ItemData item)
        {
            if (item is not WeaponData || item.EquipmentSet == null || EquippedHero == null || CanHeroUseItem(item, EquippedHero))
                return item;
            foreach (var other in database.Items)
                if (other is WeaponData && other.EquipmentSet == item.EquipmentSet && CanHeroUseItem(other, EquippedHero)) return other;
            return item;
        }

        internal IEnumerable<EquipmentBonusMilestone> GetActiveEquipmentBonuses()
        {
            var seenSets = new HashSet<EquipmentSetData>();
            foreach (var owned in EquippedItems.Values)
            {
                var piece = database.GetItem(owned.Id);
                if (piece == null) continue;
                var set = piece.EquipmentSet;

                if (IsElementActivationActive(piece))
                    foreach (var bonus in owned.ResolveElementActivationBonuses(piece))
                        yield return new EquipmentBonusMilestone(bonus.StatType, bonus.Value, bonus.RecoveryIntervalSeconds);

                if (set == null) continue;

                foreach (var bonus in set.EnhancementBonuses)
                    if (bonus.IsActive(owned.Level)) yield return bonus;

                if (!seenSets.Add(set)) continue;
                int equippedCount = GetEquippedSetPieceCount(set);
                foreach (var bonus in set.SetBonuses)
                    if (bonus.IsActive(equippedCount)) yield return bonus;
            }
        }

        internal (WuxingElement First, WuxingElement Second, WuxingElement Seal, bool IsActive) GetElementActivationState(ItemData item)
        {
            var activation = item?.ElementActivation;
            if (activation == null) return default;

            var slot = item.RuneTargetSlot;
            var first = GetSourceElement(activation.FirstSlot);
            var second = GetSourceElement(activation.SecondSlot);

            var playerElement = WuxingEncounter.CombatElement;
            if (!WuxingEncounter.IsElement(playerElement) && GameController.SaveManager != null)
                playerElement = WuxingLoadoutSave.Load().Element;

            var required = activation.RequiredElement;
            bool firstMatches = first == required;
            bool secondMatches = second == required;
            bool sealMatches = playerElement == required;
            bool hasTwoSources = (firstMatches && secondMatches) || ((firstMatches || secondMatches) && sealMatches);
            bool isActive = hasTwoSources && GetEquippedItemData(slot) == item &&
                slot != activation.FirstSlot && slot != activation.SecondSlot;
            return (first, second, playerElement, isActive);

            WuxingElement GetSourceElement(EquipmentSlot source) => source != slot
                ? GetEquippedItemData(source)?.EquipmentElement ?? WuxingElement.None : WuxingElement.None;
        }

        internal bool IsElementActivationActive(ItemData item) => GetElementActivationState(item).IsActive;

        internal void OnWuxingSealChanged()
        {
            if (EquippedItems != null) OnItemEquipmentChanged?.Invoke();
        }

        public IEnumerable<HeroData> GetCompatibleWeaponHeroes(ItemData weapon)
            => weapon != null && weapon.ItemType == ItemType.Weapon
                ? GetCompatibleItemHeroes(weapon) : System.Array.Empty<HeroData>();

        public IEnumerable<HeroData> GetCompatibleItemHeroes(ItemData item)
        {
            if (item == null) yield break;
            foreach (var hero in database.Heroes)
                if (hero != null && CanHeroUseItem(item, hero)) yield return hero;
        }

        private bool CanHeroUseItem(ItemData item, HeroData hero) => item.AllowsHero(hero) &&
            (item.ItemType != ItemType.Weapon || hero == null || database.HasWeaponAnimations(hero.Id, item.Id));

        private bool MeetsEquipmentRequirements(ItemData item, HeroData hero, int playerLevel) =>
            item.MeetsPlayerLevelRequirement(playerLevel) && CanHeroUseItem(item, hero);

        public IEnumerable<RuneData> GetEquippedRunes()
        {
            if (!RuneBalanceSettings.CanSocketAtLevel(PlayerProgression.Current.Level)) yield break;
            foreach (var equipped in EquippedItems)
            {
                var slot = equipped.Key;
                var owned = equipped.Value;
                var item = database.GetItem(owned.Id);
                if (item == null || !owned.IsEquipped || owned.Level < 0 || owned.Level >= item.ItemLevelCount) continue;

                int unlocked = Mathf.Min(save.GetUnlockedRuneSocketCount(slot), RuneBalanceSettings.MaxSocketsPerSlot);
                for (int index = 0; index < unlocked; index++)
                {
                    var rune = RuneInventory.Find(save.GetSocketedRuneId(slot, index));
                    if (EquipmentRuneSockets.IsCompatible(slot, rune) && !RuneAvailabilitySettings.IsBanned(rune)) yield return rune;
                }
            }
        }


        protected virtual void InitHeroes()
        {
            var heroSaves = save.GetHeroes();
            EquippedHero = null;
            int accountLevel = PlayerProgression.Current.Level;

            for (int i = 0; i < database.HeroesCount; i++)
            {
                var hero = database.Heroes[i];
                var heroSaveData = save.GetHeroSave(hero.Id);

                if (hero != null && heroSaveData.Level >= hero.HeroLevelCount)
                {
                    heroSaveData.Level = hero.HeroLevelCount - 1;
                }

                heroSaveData.RefreshAccess(hero, accountLevel);

                if (EquippedHero == null && heroSaveData.IsUnlocked && heroSaveData.IsEquipped)
                    EquippedHero = hero;
            }
            MatchTestHeroLevels();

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

        /// <summary>Heroes opened for testing in the Editor start at the best owned hero's level, so they can be compared.</summary>
        private void MatchTestHeroLevels()
        {
            int best = 0;
            foreach (var hero in database.Heroes)
                if (!hero.IsOpenForTesting && save.GetHeroSave(hero.Id).IsUnlocked) best = Mathf.Max(best, save.GetHeroSave(hero.Id).Level);
            foreach (var hero in database.Heroes)
                if (hero.IsOpenForTesting) save.GetHeroSave(hero.Id).RaiseStartingLevel(Mathf.Min(best, hero.HeroLevelCount - 1));
        }

        public string GetHeroSelectionBlockReason(string id)
        {
            var hero = database.GetHero(id);
            if (hero == null || !save.GetHeroSave(id).IsUnlocked) return "Unavailable";
            if (hero == EquippedHero) return null;

            int playerLevel = PlayerProgression.Current.Level;
            var slots = GetIneligibleSlots(hero, playerLevel);
            if (slots.Count == 0) return null;
            int returnedItems = slots.Count;
            if ((!HasEquippedWeapon || slots.Contains(EquipmentSlot.Weapon)) && FindEligibleWeapon(hero, playerLevel) != null)
                returnedItems--;
            return save.UsedSlots + returnedItems > save.BagCapacity ? "Bag is full" : null;
        }

        protected virtual void OnHeroSelectedEventFired(HeroSaveData selectedHero)
        {
            if (!selectedHero.IsEquipped) return;
            if (GetHeroSelectionBlockReason(selectedHero.Id) != null)
            {
                selectedHero.IsEquipped = false;
                return;
            }

            ReserveWeapon(EquippedHero);
            EquippedHero = database.GetHero(selectedHero.Id);
            var heroSaves = save.GetHeroes();
            for (int i = 0; i < heroSaves.Count; i++)
            {
                var hero = heroSaves[i];
                if (selectedHero != hero && hero.IsEquipped) hero.IsEquipped = false;
            }

            bool equipmentChanged = RemoveIneligibleEquipment(PlayerProgression.Current.Level, equipFallback: true);
            OnSelectedHeroChanged?.Invoke();
            if (equipmentChanged)
            {
                OnItemEquipmentChanged?.Invoke();
                OnInventoryChanged?.Invoke();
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
            if (itemData != null)
            {
                UnlockItem(itemData.Id);
            }
        }

        public virtual void UnlockItem(string id) => UnlockItem(id, 0);

        internal void UnlockItem(string id, int rollSeed)
        {
            var data = database.GetItem(id);
            if (data == null) return;
            bool isNew = save.GetItem(id) == null;
            if (isNew && !save.HasBagSpace)
            {
                save.QueueEquipment(id, rollSeed);
                save.MarkNewEquipment();
                OnInventoryChanged?.Invoke();
                return;
            }
            var itemSave = save.AddItem(data, rollSeed);
            if (isNew) save.MarkNewEquipment();
            BindItemEquipment(itemSave);
            PublishItemUnlocked(id);
            OnInventoryChanged?.Invoke();
        }

        internal bool AddEquipmentLootToBag(ItemData item, int rollSeed = 0)
        {
            bool added = save.HasBagSpace;
            if (added)
            {
                BindItemEquipment(save.AddEquipmentCopy(item, rollSeed));
            }
            else
            {
                save.QueueEquipment(item.Id, rollSeed);
            }

            save.MarkNewEquipment();
            if (added) PublishItemUnlocked(item.Id);
            OnInventoryChanged?.Invoke();
            return added;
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
                    var itemSave = save.AddItem(item);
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

        public string GetItemDeletionBlockReason(string id) =>
            GetItemDeletionBlockReason(save?.IsInitialized == true ? save.GetItem(id) : null);

        internal string GetItemDeletionBlockReason(ItemSaveData owned)
        {
            var item = owned != null ? database?.GetItem(owned.Id) : null;
            var reason = GetEquipmentRemovalBlockReason(item, owned);
            if (reason != null) return reason;
            if (item.ItemType == ItemType.Weapon)
            {
                int playerLevel = PlayerProgression.Current.Level;
                if (OwnedWeaponCount() <= 1 ||
                    (item.MeetsPlayerLevelRequirement(playerLevel) && OwnedWeaponCount(playerLevel) <= 1))
                    return "Last weapon protected";
            }
            return null;
        }

        public int GetItemSalvageYield(string id) =>
            GetItemSalvageYield(save?.IsInitialized == true ? save.GetItem(id) : null);

        internal int GetItemSalvageYield(ItemSaveData item) =>
            GetItemDeletionBlockReason(item) == null ? GetSalvageYield(database.GetItem(item.Id), item) : 0;

        internal EquipmentSalvageRewards GetItemSalvageRewards(ItemSaveData item)
        {
            int amount = GetItemSalvageYield(item);
            return amount > 0 ? GetSalvageRewards(item, amount) : null;
        }

        public long GetSalvageMaterialAmount() => Crafting?.Service?.Inventory.Count(
            CraftingInventorySave.MaterialKey(CraftingMaterial.RefinementEssence)) ?? 0;

        public Sprite GetSalvageMaterialIcon() =>
            Crafting?.Database?.Material(CraftingMaterial.RefinementEssence)?.icon;

        public string GetSalvageBlockReason(IReadOnlyCollection<string> ids) =>
            GetSalvageBlockReason(ResolveSalvageIds(ids));

        internal string GetSalvageBlockReason(IReadOnlyCollection<ItemSaveData> items) =>
            GetSalvageBlockReason(items, out _);

        internal string GetSalvageBlockReason(IReadOnlyCollection<ItemSaveData> items, out EquipmentSalvageRewards rewards) =>
            EvaluateSalvage(items, null, out rewards);

        public bool TrySalvageItems(IReadOnlyCollection<string> ids, out int materialAmount) =>
            TrySalvageItems(ResolveSalvageIds(ids), out materialAmount);

        private IReadOnlyCollection<ItemSaveData> ResolveSalvageIds(IReadOnlyCollection<string> ids)
        {
            if (ids == null || save?.IsInitialized != true) return null;
            var items = new List<ItemSaveData>(ids.Count);
            foreach (var id in ids) items.Add(save.GetItem(id));
            return items;
        }

        internal bool TrySalvageItems(IReadOnlyCollection<ItemSaveData> items, out int materialAmount)
        {
            bool salvaged = TrySalvageItemsWithRewards(items, out var rewards);
            materialAmount = salvaged ? rewards.MaterialAmount : 0;
            return salvaged;
        }

        internal bool TrySalvageItemsWithRewards(IReadOnlyCollection<ItemSaveData> items, out EquipmentSalvageRewards rewards)
        {
            rewards = null;
            var selected = new List<(ItemData Item, ItemSaveData Owned)>();
            if (EvaluateSalvage(items, selected, out var total) != null) return false;

            var crafting = Crafting.Service;
            var persistence = GameController.SaveManager;
            var wallets = new Dictionary<CurrencySave, int>();
            if (total.Gold > 0)
            {
                var wallet = GameController.CurrenciesManager?.GetCurrency(EquipmentEnhancementSettings.CurrencyId, false);
                if (wallet == null) return false;
                wallets.Add(wallet, (int)total.Gold);
            }

            salvaging = true;
            bool committed = false;
            try
            {
                // Commit the stone rewards and remove the selection before publishing the gold refund.
                if (!CurrencySave.TryDepositRewards(wallets, () =>
                {
                    if (!crafting.Inventory.Add(CraftingInventorySave.MaterialKey(CraftingMaterial.RefinementEssence), total.StoneAmount))
                        return false;
                    foreach (var entry in selected) RemoveEquipmentFromBag(entry.Item, entry.Owned);
                    committed = true;
                    return true;
                })) return false;

                rewards = total;
                ClaimPendingEquipment();
                return true;
            }
            finally
            {
                try
                {
                    if (committed)
                    {
                        try { persistence.Save(false); }
                        finally { crafting.OnItemsSalvaged(selected.ConvertAll(entry => entry.Item.Id)); }
                    }
                }
                finally { salvaging = false; }
            }
        }

        private string EvaluateSalvage(IReadOnlyCollection<ItemSaveData> items,
            List<(ItemData Item, ItemSaveData Owned)> selected, out EquipmentSalvageRewards rewards)
        {
            rewards = null;
            var persistence = GameController.SaveManager;
            if (salvaging || save?.IsInitialized != true || database == null || Crafting?.Service?.Inventory == null ||
                Crafting.Database?.Material(CraftingMaterial.RefinementEssence) == null ||
                persistence == null || (persistence as Save.SaveManager)?.IsGameplayWriteDeferred == true)
                return "Salvage unavailable";
            if (items == null || items.Count == 0) return "Select equipment to salvage";

            int selectedWeapons = 0;
            int selectedEligibleWeapons = 0;
            int playerLevel = PlayerProgression.Current.Level;
            var unique = new HashSet<ItemSaveData>();
            var total = new EquipmentSalvageRewards();
            foreach (var owned in items)
            {
                if (owned == null || !unique.Add(owned)) return "Invalid equipment selection";
                var item = database.GetItem(owned.Id);
                var reason = GetEquipmentRemovalBlockReason(item, owned);
                if (reason != null) return reason;

                int amount = GetSalvageYield(item, owned);
                if (amount == 0) return "Item unavailable";
                if (!total.TryAdd(GetSalvageRewards(owned, amount))) return "Salvage reward storage full";
                if (item.ItemType == ItemType.Weapon)
                {
                    selectedWeapons++;
                    if (item.MeetsPlayerLevelRequirement(playerLevel)) selectedEligibleWeapons++;
                }
                selected?.Add((item, owned));
            }

            rewards = total;
            if ((selectedWeapons > 0 && selectedWeapons >= OwnedWeaponCount()) ||
                (selectedEligibleWeapons > 0 && selectedEligibleWeapons >= OwnedWeaponCount(playerLevel)))
                return "Last weapon protected";

            if (total.Gold > 0)
            {
                var wallet = GameController.CurrenciesManager?.GetCurrency(EquipmentEnhancementSettings.CurrencyId, false);
                if (wallet == null) return "Salvage unavailable";
                if (total.Gold > int.MaxValue || wallet.Amount > int.MaxValue - total.Gold) return "Gold storage full";
            }

            var inventory = Crafting.Service.Inventory;
            if (inventory.Count(CraftingInventorySave.MaterialKey(CraftingMaterial.RefinementEssence)) > long.MaxValue - total.StoneAmount)
                return "Enhancement Stone storage full";
            return null;
        }

        private static EquipmentSalvageRewards GetSalvageRewards(ItemSaveData item, int materialAmount)
        {
            if (item.Level <= 0) return new EquipmentSalvageRewards(materialAmount);

            // Return half the actual stone count per item, all in ordinary grade 1.
            decimal spentStones = 0;
            foreach (var stone in EquipmentEnhancementRules.Stones)
                spentStones += item.GetEnhancementStoneSpent(stone.Material);
            decimal refundedStones = decimal.Floor(spentStones / 2);
            if (refundedStones > long.MaxValue - materialAmount) return null;
            return new EquipmentSalvageRewards(materialAmount, item.EnhancementGoldSpent / 2, (long)refundedStones);
        }

        private static int GetSalvageYield(ItemData item, ItemSaveData owned)
        {
            var rarity = GetSalvageRarity(item, owned.Level);
            return rarity.HasValue ? 1 << (int)rarity.Value : 0;
        }

        internal static ItemRarityType? GetSalvageRarity(ItemData item, int enhancementLevel)
        {
            if (item == null || enhancementLevel < 0) return null;
            // Older inventories can retain enhancement levels beyond the current authored tiers.
            for (int i = Mathf.Min(enhancementLevel, item.ItemLevelCount - 1); i >= 0; i--)
            {
                var level = item.ItemLevels[i];
                if (level == null) continue;
                var rarity = level.ItemRarity;
                return rarity >= ItemRarityType.Common && rarity <= ItemRarityType.Mythic ? rarity : null;
            }
            return null;
        }

        private int OwnedWeaponCount(int? playerLevel = null)
        {
            int count = 0;
            foreach (var owned in save.GetItems())
                if (owned != null && database.GetItem(owned.Id) is WeaponData weapon &&
                    (!playerLevel.HasValue || weapon.MeetsPlayerLevelRequirement(playerLevel.Value)))
                    count++;
            return count;
        }

        private string GetEquipmentRemovalBlockReason(ItemData item, ItemSaveData owned)
        {
            if (item == null || owned == null || !save.GetItems().Contains(owned)) return "Item unavailable";
            return owned.IsEquipped || GetEquippedItemSave(item.RuneTargetSlot) == owned ? "Unequip first" : null;
        }

        public bool TryDeleteItem(string id) => TryDeleteItem(save?.IsInitialized == true ? save.GetItem(id) : null);

        internal bool TryDeleteItem(ItemSaveData item)
        {
            if (salvaging || GetItemDeletionBlockReason(item) != null) return false;

            RemoveEquipmentFromBag(database.GetItem(item.Id), item);
            ClaimPendingEquipment();
            GameController.SaveManager.Save(false);
            return true;
        }

        private void RemoveEquipmentFromBag(ItemData item, ItemSaveData owned)
        {
            owned.CanChangeEquipment = null;
            owned.OnItemEquipped -= OnItemEquippedEventFired;
            if (item.IsDefaultItem || item.IsUnlockedByDefault) save.MarkStarterItemDeleted(item.Id);
            save.RemoveItem(owned);
        }

        public void ClaimPendingEquipment()
        {
            var pending = save.PendingEquipment;
            for (int i = 0; i < pending.Count && save.HasBagSpace;)
            {
                var entry = pending[i];
                var data = database.GetItem(entry.id);
                if (data == null) { i++; continue; }

                BindItemEquipment(save.AddEquipmentCopy(data, entry.rollSeed));
                // Old saves may have grouped several copies into one pending entry.
                if (--entry.amount <= 0) pending.RemoveAt(i);
                else entry.rollSeed = ItemSaveData.NewRollSeed();

                PublishItemUnlocked(entry.id);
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

        internal bool CanDropHeroCards(HeroData hero, int amount = 1)
        {
            if (!hero || amount <= 0 || GetHeroData(hero.Id) != hero) return false;
            var owned = GetHeroSave(hero.Id);
            return owned != null && owned.CanReceiveCardDrop(hero) && owned.Shards <= int.MaxValue - amount;
        }

        /// <summary>For cards of one chosen hero, which may still be locked. Random cards use <see cref="CanDropHeroCards"/>.</summary>
        internal bool CanGrantHeroCards(HeroData hero, int amount = 1)
        {
            if (CanDropHeroCards(hero, amount)) return true;
            if (!hero || amount <= 0 || GetHeroData(hero.Id) != hero) return false;
            var owned = GetHeroSave(hero.Id);
            return owned != null && owned.CanCollectUnlockCards(hero) && owned.Shards <= int.MaxValue - amount;
        }

        public bool TryUnlockHeroWithCards(HeroData hero)
        {
            if (!hero || GetHeroData(hero.Id) != hero || GetHeroSave(hero.Id)?.TryUnlockWithCards(hero) != true) return false;
            GameController.SaveManager.Save(false);
            return true;
        }

        internal List<HeroData> GetHeroCardTargets(HeroData preferred, int amount)
        {
            var targets = new List<HeroData>();
            if (CanGrantHeroCards(preferred, amount))
            {
                targets.Add(preferred);
                return targets;
            }
            foreach (var hero in GetAllHeroDataList())
                if (hero && hero.Shard && hero.Shard.Hero == hero && CanDropHeroCards(hero, amount) && !targets.Contains(hero))
                    targets.Add(hero);
            return targets;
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
            return GetResolvedItemLevel(itemData, level);
        }

        public virtual ItemLevel GetNextItemLevel(string id)
        {
            var itemSave = save.GetItem(id);
            var itemData = database.GetItem(id);

            var nextLevel = itemSave != null ? itemSave.Level + 1 : 0;
            return GetResolvedItemLevel(itemData, nextLevel);
        }

        public ItemLevel GetResolvedItemLevel(ItemData item, int level)
        {
            if (item == null) return null;
            var owned = save?.IsInitialized == true ? save.GetItem(item.Id) : null;
            return owned != null ? owned.ResolveLevel(item, level) : item.GetItemLevel(level);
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
            return EquippedItems != null && EquippedItems.TryGetValue(slot, out var item) ? item : null;
        }

        /// <summary>True when any hero has enough cards for an upgrade or an unlock.</summary>
        internal bool HasHeroUpgradeCards()
        {
            if (save?.IsInitialized != true) return false;
            foreach (var hero in database.Heroes)
            {
                if (!hero) continue;
                var owned = save.GetHeroSave(hero.Id);
                if (owned.CanUpgradeWithShards(hero.HeroLevelCount) || owned.CanUnlockWithCards(hero)) return true;
            }
            return false;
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
