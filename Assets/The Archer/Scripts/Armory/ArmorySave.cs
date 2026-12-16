using MrX.Armory;
using MrX.Save;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class ArmorySave : ISave
    {
        internal const int DefaultBagCapacity = 40;

        [SerializeField] protected ItemSaveData[] items;
        protected List<ItemSaveData> Items { get; set; }

        [SerializeField] protected HeroSaveData[] heroes;
        protected List<HeroSaveData> Heroes { get; set; }

        [SerializeField] private int bagCapacity = DefaultBagCapacity;
        [SerializeField] private List<PendingEquipmentEntry> pendingEquipment = new List<PendingEquipmentEntry>();
        [SerializeField] private List<RuneStack> awardedRunes = new List<RuneStack>();
        [SerializeField] private bool migratedStandardRuneOwnership;
        [SerializeField] private List<EquipmentSlotRunes> equipmentSlotRunes = new List<EquipmentSlotRunes>();
        [SerializeField] private bool migratedEquipmentSlotRunes;
        [SerializeField] private List<string> deletedStarterItems = new List<string>();
        [SerializeField] private bool alphaStarterProfileApplied;
        [SerializeField] private bool openStarterProfileApplied;
        // Old saves start with both tabs seen. Only new grants set these flags.
        [SerializeField] private bool hasNewEquipment;
        [SerializeField] private bool hasNewRunes;
        internal bool HasNewEquipment => hasNewEquipment;
        internal bool HasNewRunes => hasNewRunes;
        internal void MarkNewEquipment() => hasNewEquipment = true;

        internal bool MarkInventorySeen(bool runes)
        {
            if (!(runes ? hasNewRunes : hasNewEquipment)) return false;
            if (runes) hasNewRunes = false;
            else hasNewEquipment = false;
            return true;
        }

        private ArmoryDatabase equipmentCatalog;
        internal bool AlphaStarterProfileApplied
        {
            get => alphaStarterProfileApplied;
            set => alphaStarterProfileApplied = value;
        }
        internal bool OpenStarterProfileApplied
        {
            get => openStarterProfileApplied;
            set => openStarterProfileApplied = value;
        }
        internal long RuneInventoryRevision { get; private set; }
        public int BagCapacity => System.Math.Max(DefaultBagCapacity, bagCapacity);
        public int UsedSlots
        {
            get
            {
                IReadOnlyList<ItemSaveData> owned = Items;
                owned ??= items;
                if (owned == null) return 0;

                int used = 0;
                for (int i = 0; i < owned.Count; i++)
                    if (owned[i] != null && !owned[i].IsEquipped &&
                        (equipmentCatalog == null || equipmentCatalog.GetItem(owned[i].Id) != null)) used++;
                return used;
            }
        }
        public bool HasBagSpace => UsedSlots < BagCapacity;
        public List<PendingEquipmentEntry> PendingEquipment => pendingEquipment;
        internal void SetEquipmentCatalog(ArmoryDatabase catalog) => equipmentCatalog = catalog;
        public void SetBagCapacity(int capacity) { bagCapacity = System.Math.Max(BagCapacity, capacity); }
        public void QueueEquipment(string id) => QueueEquipment(id, 0);

        internal void QueueEquipment(string id, int rollSeed)
        {
            pendingEquipment.Add(new PendingEquipmentEntry
            {
                id = id,
                amount = 1,
                rollSeed = rollSeed == 0 ? ItemSaveData.NewRollSeed() : rollSeed
            });
        }

        public bool IsInitialized { get; protected set; }

        public virtual void Init()
        {
            IsInitialized = true;

            if (items == null)
            {
                Items = new List<ItemSaveData>();
            }
            else
            {
                Items = new List<ItemSaveData>(items);
            }

            if (heroes == null)
            {
                Heroes = new List<HeroSaveData>();
            }
            else
            {
                Heroes = new List<HeroSaveData>(heroes);
            }
            if (pendingEquipment == null) pendingEquipment = new List<PendingEquipmentEntry>();
            pendingEquipment.RemoveAll(entry => entry == null || string.IsNullOrEmpty(entry.id) || entry.amount <= 0);
            MigrateStandardRuneOwnership();
            if (migratedEquipmentSlotRunes) RevalidateRuneSockets();
            foreach (var rune in RuneInventory.Available)
                if (rune.IsUnlockedByDefault && FindRuneStack(rune.Id) == null)
                    TryReceiveRune(rune, 1, notify: false);
            RuneInventoryRevision++;
            // Keep all items in bags from old saves, even if their count exceeds 40.
            bagCapacity = System.Math.Max(BagCapacity, UsedSlots);
        }

        #region Items

        [Serializable]
        public class PendingEquipmentEntry
        {
            public string id;
            public int amount;
            public int rollSeed;
        }

        [System.Serializable]
        private sealed class RuneStack
        {
            public string id;
            public int amount;
        }

        [Serializable]
        private sealed class EquipmentSlotRunes
        {
            public EquipmentSlot slot;
            public int openedSockets = 1;
            public string[] runeIds = new string[EquipmentRuneSockets.MaxSockets];

            public int OpenedCount => Mathf.Clamp(openedSockets, 1, EquipmentRuneSockets.MaxSockets);
            public string GetRuneId(int index) => runeIds != null && index < runeIds.Length &&
                !string.IsNullOrEmpty(runeIds[index]) ? runeIds[index] : null;

            public void SetRuneId(int index, string runeId)
            {
                if (runeIds == null || runeIds.Length != EquipmentRuneSockets.MaxSockets)
                    Array.Resize(ref runeIds, EquipmentRuneSockets.MaxSockets);
                runeIds[index] = runeId;
            }
        }

        private EquipmentSlotRunes FindEquipmentSlotRunes(EquipmentSlot slot) =>
            equipmentSlotRunes?.Find(state => state != null && state.slot == slot);

        private EquipmentSlotRunes GetOrCreateEquipmentSlotRunes(EquipmentSlot slot)
        {
            var state = FindEquipmentSlotRunes(slot);
            if (state != null) return state;

            state = new EquipmentSlotRunes { slot = slot };
            equipmentSlotRunes ??= new List<EquipmentSlotRunes>();
            equipmentSlotRunes.Add(state);
            return state;
        }

        internal int GetUnlockedRuneSocketCount(EquipmentSlot slot) => EquipmentRuneSockets.IsValidSlot(slot)
            ? FindEquipmentSlotRunes(slot)?.OpenedCount ?? 1
            : 0;

        internal string GetSocketedRuneId(EquipmentSlot slot, int index) =>
            index >= 0 && index < GetUnlockedRuneSocketCount(slot)
                ? FindEquipmentSlotRunes(slot)?.GetRuneId(index) : null;

        internal void OpenNextRuneSocket(EquipmentSlot slot)
        {
            var state = GetOrCreateEquipmentSlotRunes(slot);
            state.openedSockets = Mathf.Min(state.OpenedCount + 1, EquipmentRuneSockets.MaxSockets);
        }

        internal void SetSocketedRuneId(EquipmentSlot slot, int index, string runeId)
        {
            var state = GetOrCreateEquipmentSlotRunes(slot);
            if (state.GetRuneId(index) == runeId) return;
            state.SetRuneId(index, runeId);
            RuneInventoryRevision++;
        }

        // Compare the effect across qualities and legacy IDs. A replacement frees its own socket.
        internal bool HasRuneCapacity(EquipmentSlot slot, int exceptIndex, RuneBonusType bonus)
        {
            int local = RuneBalanceSettings.MaxPerSlot(bonus);
            int total = RuneBalanceSettings.MaxCopies(bonus);
            if (local <= 0 || total <= 0) return false;
            if (equipmentSlotRunes == null) return true;

            foreach (var state in equipmentSlotRunes)
            {
                if (state == null) continue;
                for (int i = 0; i < state.OpenedCount; i++)
                {
                    if (state.slot == slot && i == exceptIndex) continue;
                    var rune = RuneInventory.Find(state.GetRuneId(i));
                    if (rune == null || rune.BonusType != bonus || RuneAvailabilitySettings.IsBanned(rune)) continue;
                    if (--total == 0 || (state.slot == slot && --local == 0)) return false;
                }
            }
            return true;
        }

        // Owned stacks already include socketed copies. Only clear the assignment, never grant a second copy.
        private void RevalidateRuneSockets()
        {
            if (equipmentSlotRunes == null || equipmentSlotRunes.Count == 0) return;
            var assigned = new List<(EquipmentSlotRunes State, int Index, RuneData Rune)>();
            foreach (var state in equipmentSlotRunes)
            {
                if (state == null) continue;
                for (int i = 0; i < state.OpenedCount; i++)
                {
                    var rune = RuneInventory.Find(state.GetRuneId(i));
                    if (rune == null) continue;
                    if (rune.BonusType == RuneBonusType.ExtraFrontArrow ||
                        (RuneBalanceSettings.Enabled && (i >= RuneBalanceSettings.MaxSocketsPerSlot ||
                            !EquipmentRuneSockets.IsCompatible(state.slot, rune) || RuneAvailabilitySettings.IsBanned(rune))))
                        SetSocketedRuneId(state.slot, i, null);
                    else if (RuneBalanceSettings.Enabled)
                        assigned.Add((state, i, rune));
                }
            }

            // Keep the strongest valid copies first, breaking ties by socket and equipment order.
            assigned.Sort((a, b) =>
            {
                int order = b.Rune.Quality.CompareTo(a.Rune.Quality);
                if (order != 0) return order;
                return a.Index != b.Index ? a.Index.CompareTo(b.Index) : a.State.slot.CompareTo(b.State.slot);
            });
            var local = new Dictionary<(EquipmentSlot, RuneBonusType), int>();
            var total = new Dictionary<RuneBonusType, int>();
            foreach (var entry in assigned)
            {
                var bonus = entry.Rune.BonusType;
                var key = (entry.State.slot, bonus);
                local.TryGetValue(key, out int perSlot);
                total.TryGetValue(bonus, out int perHero);
                if (perSlot >= RuneBalanceSettings.MaxPerSlot(bonus) || perHero >= RuneBalanceSettings.MaxCopies(bonus))
                {
                    SetSocketedRuneId(entry.State.slot, entry.Index, null);
                    continue;
                }
                local[key] = perSlot + 1;
                total[bonus] = perHero + 1;
            }
        }

        internal bool WasStarterItemDeleted(string id) => deletedStarterItems?.Contains(id) == true;

        internal void MarkStarterItemDeleted(string id)
        {
            if (WasStarterItemDeleted(id)) return;
            deletedStarterItems ??= new List<string>();
            deletedStarterItems.Add(id);
        }

        public bool CanReceiveRune(RuneData rune, int amount)
        {
            return rune != null && amount > 0 &&
                RuneInventory.Find(rune.Id) == rune && !RuneAvailabilitySettings.IsBanned(rune) &&
                RuneAmount(rune.Id) <= int.MaxValue - amount;
        }

        internal int RuneFusionCreditCapacity(RuneData rune, int consumed) => int.MaxValue - (RuneAmount(rune.Id) - consumed);

        public bool TryReceiveRune(RuneData rune, int amount) => TryReceiveRune(rune, amount, notify: true);

        internal bool TryReceiveRune(RuneData rune, int amount, bool notify)
        {
            if (!CanReceiveRune(rune, amount)) return false;
            CreditRune(rune.Id, amount);
            if (notify) hasNewRunes = true;
            RuneInventoryRevision++;
            return true;
        }

        internal bool TryApplyRuneFusion(long expectedRevision, IReadOnlyDictionary<RuneData, int> consumed,
            IReadOnlyDictionary<RuneData, int> rewards)
        {
            if (RuneInventoryRevision != expectedRevision) return false;
            foreach (var entry in consumed)
                if (entry.Value <= 0 || RuneAvailabilitySettings.IsBanned(entry.Key) ||
                    AvailableRuneAmount(entry.Key.Id) < entry.Value) return false;
            foreach (var entry in rewards)
            {
                consumed.TryGetValue(entry.Key, out int outgoing);
                if (entry.Value <= 0 || RuneAvailabilitySettings.IsBanned(entry.Key) ||
                    RuneAmount(entry.Key.Id) - outgoing > int.MaxValue - entry.Value) return false;
            }

            foreach (var entry in consumed) FindRuneStack(entry.Key.Id).amount -= entry.Value;
            foreach (var entry in rewards) CreditRune(entry.Key.Id, entry.Value);
            if (rewards.Count > 0) hasNewRunes = true;
            RuneInventoryRevision++;
            return true;
        }

        private void CreditRune(string id, int amount)
        {
            awardedRunes ??= new List<RuneStack>();
            var stack = FindRuneStack(id);
            if (stack == null)
            {
                stack = new RuneStack { id = id };
                awardedRunes.Add(stack);
            }
            stack.amount = System.Math.Max(0, stack.amount) + amount;
        }

        public int AvailableRuneAmount(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int amount = RuneAmount(id);
            if (amount == 0) return 0;
            IReadOnlyList<ItemSaveData> owned = Items;
            owned ??= items;
            // All socketed copies still belong to the player. Removing a rune makes it available again.
            if (equipmentSlotRunes != null)
            {
                foreach (var state in equipmentSlotRunes)
                {
                    if (state == null || !EquipmentRuneSockets.IsValidSlot(state.slot)) continue;
                    for (int index = 0; index < state.OpenedCount; index++)
                        if (state.GetRuneId(index) == id && --amount == 0) return 0;
                }
            }
            if (!migratedEquipmentSlotRunes && owned != null)
            {
                foreach (var item in owned)
                {
                    var legacyRunes = item?.LegacySocketedRuneIds;
                    if (legacyRunes == null) continue;
                    foreach (string runeId in legacyRunes)
                        if (runeId == id && --amount == 0) return 0;
                }
            }

            return amount;
        }

        private RuneStack FindRuneStack(string id) => awardedRunes?.Find(stack => stack != null && stack.id == id);
        internal int RuneAmount(string id) => System.Math.Max(0, FindRuneStack(id)?.amount ?? 0);

        internal void MigrateEquipmentSlotRunes(ArmoryDatabase database)
        {
            if (migratedEquipmentSlotRunes || database == null) return;

            var equipped = new Dictionary<EquipmentSlot, ItemSaveData>();
            var legacyItems = new List<(ItemSaveData Item, EquipmentSlotRunes State)>();
            var legacyRuneCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in Items)
            {
                if (item == null) continue;
                var runeIds = item.LegacySocketedRuneIds;
                if (runeIds != null)
                {
                    foreach (string id in runeIds)
                    {
                        if (string.IsNullOrEmpty(id)) continue;
                        legacyRuneCounts.TryGetValue(id, out int count);
                        if (count < int.MaxValue) legacyRuneCounts[id] = count + 1;
                    }
                }

                var data = database.GetItem(item.Id);
                if (data == null || !EquipmentRuneSockets.IsValidSlot(data.RuneTargetSlot)) continue;

                var slot = data.RuneTargetSlot;
                var state = GetOrCreateEquipmentSlotRunes(slot);
                state.openedSockets = Mathf.Max(state.OpenedCount, item.LegacyOpenedRuneSocketCount);
                if (runeIds == null || runeIds.Length == 0) continue;

                legacyItems.Add((item, state));
                if (item.IsEquipped && (!equipped.TryGetValue(slot, out var previous) ||
                    (slot == EquipmentSlot.Ring && item.IsSecondRingSlot && !previous.IsSecondRingSlot)))
                    equipped[slot] = item;
            }

            // Preserve overflow and any valid ownership from older saves before
            // clearing the item fields. Even obsolete rune IDs remain in inventory.
            foreach (var entry in legacyRuneCounts)
            {
                int missing = entry.Value - RuneAmount(entry.Key);
                if (missing > 0) CreditRune(entry.Key, missing);
            }

            foreach (var entry in equipped)
            {
                var state = FindEquipmentSlotRunes(entry.Key);
                var runeIds = entry.Value.LegacySocketedRuneIds;
                for (int index = 0; index < runeIds.Length && index < state.OpenedCount; index++)
                    if (state.GetRuneId(index) == null && EquipmentRuneSockets.IsCompatible(entry.Key, RuneInventory.Find(runeIds[index])))
                        state.SetRuneId(index, runeIds[index]);
            }

            foreach (var entry in legacyItems)
            {
                var state = entry.State;
                if (equipped.TryGetValue(state.slot, out var equippedItem) && entry.Item == equippedItem) continue;

                var runeIds = entry.Item.LegacySocketedRuneIds;
                for (int index = 0; index < runeIds.Length; index++)
                {
                    string runeId = runeIds[index];
                    if (!EquipmentRuneSockets.IsCompatible(state.slot, RuneInventory.Find(runeId))) continue;

                    int target = index;
                    if (target >= state.OpenedCount || state.GetRuneId(target) != null)
                    {
                        target = 0;
                        while (target < state.OpenedCount && state.GetRuneId(target) != null) target++;
                    }
                    if (target < state.OpenedCount) state.SetRuneId(target, runeId);
                }
            }

            foreach (var item in Items) item?.ClearLegacyRuneSockets();
            migratedEquipmentSlotRunes = true;
            RevalidateRuneSockets();
        }

        private void MigrateStandardRuneOwnership()
        {
            if (migratedStandardRuneOwnership) return;

            // Legacy saves did not record ownership for Standard runes. Account
            // for copies already socketed so they can be removed normally.
            var socketedCounts = new Dictionary<RuneData, int>();
            foreach (var item in Items)
            {
                var runeIds = item?.LegacySocketedRuneIds;
                if (runeIds == null) continue;
                foreach (string id in runeIds)
                {
                    var rune = RuneInventory.Find(id);
                    if (rune == null || rune.Quality != RuneQuality.Standard) continue;
                    socketedCounts.TryGetValue(rune, out int count);
                    socketedCounts[rune] = count + 1;
                }
            }
            foreach (var entry in socketedCounts)
            {
                int missing = entry.Value - RuneAmount(entry.Key.Id);
                if (missing > 0) CreditRune(entry.Key.Id, missing);
            }

            migratedStandardRuneOwnership = true;
        }

        public virtual ItemSaveData GetItem(string id)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Id == id)
                {
                    return Items[i];
                }
            }

            return null;
        }

        public virtual ItemSaveData AddItem(string id)
        {
            var itemSaveData = GetItem(id);

            if(itemSaveData == null)
            {
                itemSaveData = new ItemSaveData(id);

                Items.Add(itemSaveData);
            }

            return itemSaveData;
        }

        internal ItemSaveData AddItem(ItemData data, int rollSeed = 0)
        {
            return GetItem(data.Id) ?? AddEquipmentCopy(data, rollSeed);
        }

        internal ItemSaveData AddEquipmentCopy(ItemData data, int rollSeed)
        {
            var item = new ItemSaveData(data.Id);
            item.RollStats(data, rollSeed);
            Items.Add(item);
            return item;
        }

        public virtual List<ItemSaveData> GetItems()
        {
            return Items;
        }

        public virtual void RemoveItem(string id)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Id == id)
                {
                    Items.RemoveAt(i);
                    return;
                }
            }
        }

        internal void RemoveItem(ItemSaveData item) => Items.Remove(item);

        #endregion

        #region Heroes

        public virtual HeroSaveData GetHeroSave(string id)
        {
            for (int i = 0; i < Heroes.Count; i++)
            {
                if (Heroes[i].Id == id)
                {
                    return Heroes[i];
                }
            }

            var heroSaveData = new HeroSaveData(id);
            heroSaveData.IsEquipped = false;
            heroSaveData.Level = 0;
            heroSaveData.IsUnlocked = false;

            Heroes.Add(heroSaveData);

            return heroSaveData;
        }

        public virtual List<HeroSaveData> GetHeroes()
        {
            return Heroes;
        }

        #endregion

        public virtual void Flush()
        {
            items = Items.ToArray();
            heroes = Heroes.ToArray();
        }
    }
}
