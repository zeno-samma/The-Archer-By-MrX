namespace MrX.Armory
{
    internal sealed class EquipmentSalvageRewards
    {
        internal int MaterialAmount { get; private set; }
        internal long StoneAmount { get; private set; }
        internal long Gold { get; private set; }

        internal EquipmentSalvageRewards(int materialAmount = 0, long gold = 0, long refundedStones = 0)
        {
            MaterialAmount = materialAmount;
            StoneAmount = materialAmount + refundedStones;
            Gold = gold;
        }

        internal bool TryAdd(EquipmentSalvageRewards other)
        {
            if (other == null || MaterialAmount > int.MaxValue - other.MaterialAmount ||
                Gold > long.MaxValue - other.Gold || StoneAmount > long.MaxValue - other.StoneAmount)
                return false;

            MaterialAmount += other.MaterialAmount;
            Gold += other.Gold;
            StoneAmount += other.StoneAmount;
            return true;
        }

        internal bool Matches(EquipmentSalvageRewards other) =>
            other != null && MaterialAmount == other.MaterialAmount && Gold == other.Gold && StoneAmount == other.StoneAmount;
    }
}
