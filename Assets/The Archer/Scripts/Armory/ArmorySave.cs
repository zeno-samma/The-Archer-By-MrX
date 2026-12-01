using MrX.Armory;
using MrX.Save;
using System.Collections.Generic;
using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class ArmorySave : ISave
    {
        [SerializeField] protected ItemSaveData[] items;
        protected List<ItemSaveData> Items { get; set; }

        [SerializeField] protected HeroSaveData[] heroes;
        protected List<HeroSaveData> Heroes { get; set; }

        [SerializeField] private int bagCapacity = 40;
        [SerializeField] private List<PendingEquipmentEntry> pendingEquipment = new List<PendingEquipmentEntry>();
        [SerializeField] private List<RuneStack> awardedRunes = new List<RuneStack>();
        public int BagCapacity => System.Math.Max(40, bagCapacity);
        public int UsedSlots
        {
            get
            {
                IReadOnlyList<ItemSaveData> owned = Items;
                owned ??= items;
                if (owned == null) return 0;

                int used = 0;
                for (int i = 0; i < owned.Count; i++)
                    if (owned[i] != null && !owned[i].IsEquipped) used++;
                return used;
            }
        }
        public bool HasBagSpace => UsedSlots < BagCapacity;
        public List<PendingEquipmentEntry> PendingEquipment => pendingEquipment;
        public void SetBagCapacity(int capacity) { bagCapacity = System.Math.Max(BagCapacity, capacity); }
        public void QueueEquipment(string id)
        {
            foreach (var entry in pendingEquipment) if (entry.id == id) { if (entry.amount < int.MaxValue) entry.amount++; return; }
            pendingEquipment.Add(new PendingEquipmentEntry { id = id, amount = 1 });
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
            // Keep all items in bags from old saves, even if their count exceeds 40.
            bagCapacity = System.Math.Max(BagCapacity, UsedSlots);
        }

        #region Items

        [System.Serializable] public class PendingEquipmentEntry { public string id; public int amount; }

        [System.Serializable]
        private sealed class RuneStack
        {
            public string id;
            public int amount;
        }

        public bool CanReceiveRune(RuneData rune, int amount)
        {
            return rune != null && rune.Quality != RuneQuality.Standard && amount > 0 &&
                RuneInventory.Find(rune.Id) == rune && RuneAmount(rune.Id) <= int.MaxValue - amount;
        }

        public bool TryReceiveRune(RuneData rune, int amount)
        {
            if (!CanReceiveRune(rune, amount)) return false;
            awardedRunes ??= new List<RuneStack>();
            var stack = FindRuneStack(rune.Id);
            if (stack == null)
            {
                stack = new RuneStack { id = rune.Id };
                awardedRunes.Add(stack);
            }
            stack.amount = System.Math.Max(0, stack.amount) + amount;
            return true;
        }

        public int AvailableRuneAmount(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int amount = RuneAmount(id);
            if (amount == 0) return 0;
            IReadOnlyList<ItemSaveData> owned = Items;
            owned ??= items;
            if (owned == null) return amount;

            // All socketed copies still belong to the player. Removing a rune makes it available again.
            foreach (var item in owned)
                for (int i = 0; item != null && i < EquipmentRuneSockets.MaxSockets; i++)
                    if (item.GetSocketedRuneId(i) == id && --amount == 0) return 0;

            return amount;
        }

        private RuneStack FindRuneStack(string id) => awardedRunes?.Find(stack => stack != null && stack.id == id);
        private int RuneAmount(string id) => System.Math.Max(0, FindRuneStack(id)?.amount ?? 0);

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
