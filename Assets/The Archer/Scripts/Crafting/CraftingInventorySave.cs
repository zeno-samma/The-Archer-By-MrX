using System;
using System.Collections.Generic;
using MrX.Save;
using UnityEngine;

namespace MrX.Crafting
{
    [Serializable] public class CraftingStack { public string id; public long amount; }
    [Serializable] public class CraftingInventorySave : ISave
    {
        internal const string SaveKey = "Crafting Inventory";
        [SerializeField] private List<CraftingStack> stacks = new List<CraftingStack>();
        [NonSerialized] private Dictionary<string, CraftingStack> lookup;
        public static string FragmentKey(string itemId) => "fragment:" + itemId;
        public static string MaterialKey(CraftingMaterial material) => material switch
        {
            CraftingMaterial.Iron => "material:iron",
            CraftingMaterial.Crystal => "material:crystal",
            CraftingMaterial.Scroll => "material:scroll",
            CraftingMaterial.Leather => "material:leather",
            CraftingMaterial.Wood => "material:wood",
            CraftingMaterial.RefinementEssence => "material:refinement_essence",
            >= CraftingMaterial.EnhancementStone2 and <= CraftingMaterial.EnhancementStone12 =>
                "material:huyen_tinh:" + ((int)material - (int)CraftingMaterial.RefinementEssence + 1),
            >= CraftingMaterial.BoundEnhancementStone1 and <= CraftingMaterial.BoundEnhancementStone12 =>
                "material:huyen_tinh_bound:" + ((int)material - (int)CraftingMaterial.BoundEnhancementStone1 + 1),
            _ => null
        };
        private void Initialize()
        {
            if (lookup != null) return;
            lookup = new Dictionary<string, CraftingStack>(StringComparer.Ordinal);
            if (stacks == null) stacks = new List<CraftingStack>();
            foreach (var stack in stacks)
            {
                if (stack == null || string.IsNullOrEmpty(stack.id)) continue;
                stack.amount = Math.Max(0, stack.amount);
                if (lookup.TryGetValue(stack.id, out var prior)) prior.amount = Math.Max(prior.amount, stack.amount);
                else lookup.Add(stack.id, stack);
            }
            stacks = new List<CraftingStack>(lookup.Values);
        }
        public long Count(string id) { Initialize(); return id != null && lookup.TryGetValue(id, out var stack) ? stack.amount : 0; }
        public bool Add(string id, long amount)
        {
            if (string.IsNullOrEmpty(id) || amount <= 0) return false;
            var before = Count(id); var after = before > long.MaxValue - amount ? long.MaxValue : before + amount;
            if (after == before) return false;
            if (!lookup.TryGetValue(id, out var stack)) { stack = new CraftingStack { id = id }; lookup.Add(id, stack); stacks.Add(stack); }
            stack.amount = after; return true;
        }
        internal void SpendValidated(string id, int amount) { lookup[id].amount -= amount; }
        public void Flush() { Initialize(); }
    }
}
