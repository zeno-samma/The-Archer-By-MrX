namespace MrX.Armory
{
    public enum ItemType
    {
        Weapon,
        Armor,
        Helmet,
        Ring,
        Necklace,
        Boots = 5,
    }

    public enum EquipmentSlot
    {
        Weapon = 0,
        Armor = 1,
        Helmet = 2,
        Ring = 3,
        Necklace = 4,
        // Preserved for serialized slot IDs from the two-ring layout.
        SecondRing = 5,
        Boots = 6,
    }

    public static class EquipmentSlotExtensions
    {
        public static EquipmentSlot ToEquipmentSlot(this ItemType type) =>
            type == ItemType.Boots ? EquipmentSlot.Boots : (EquipmentSlot)type;

        public static ItemType ToItemType(this EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Boots => ItemType.Boots,
            EquipmentSlot.SecondRing => ItemType.Ring,
            _ => (ItemType)slot,
        };
    }
}
