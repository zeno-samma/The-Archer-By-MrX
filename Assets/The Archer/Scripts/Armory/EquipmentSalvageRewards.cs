using System.Collections.Generic;
using MrX.Crafting;

namespace MrX.Armory
{
    internal sealed class EquipmentSalvageRewards
    {
        private readonly Dictionary<CraftingMaterial, long> stones = new();

        internal int MaterialAmount { get; private set; }
        internal long Gold { get; private set; }
        internal IReadOnlyDictionary<CraftingMaterial, long> Stones => stones;

        internal EquipmentSalvageRewards(int materialAmount = 0, long gold = 0)
        {
            MaterialAmount = materialAmount;
            Gold = gold;
            AddStone(CraftingMaterial.RefinementEssence, materialAmount);
        }

        internal void AddStone(CraftingMaterial material, long amount)
        {
            if (amount > 0) stones[material] = StoneCount(material) + amount;
        }

        internal bool TryAdd(EquipmentSalvageRewards other)
        {
            if (MaterialAmount > int.MaxValue - other.MaterialAmount || Gold > long.MaxValue - other.Gold)
                return false;
            foreach (var stone in other.stones)
                if (StoneCount(stone.Key) > long.MaxValue - stone.Value) return false;

            MaterialAmount += other.MaterialAmount;
            Gold += other.Gold;
            foreach (var stone in other.stones) AddStone(stone.Key, stone.Value);
            return true;
        }

        internal bool Matches(EquipmentSalvageRewards other)
        {
            if (other == null || MaterialAmount != other.MaterialAmount || Gold != other.Gold || stones.Count != other.stones.Count)
                return false;
            foreach (var stone in stones)
                if (other.StoneCount(stone.Key) != stone.Value) return false;
            return true;
        }

        private long StoneCount(CraftingMaterial material) => stones.TryGetValue(material, out long count) ? count : 0;
    }
}
