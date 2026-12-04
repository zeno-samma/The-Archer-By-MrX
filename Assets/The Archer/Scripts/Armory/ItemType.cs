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
        Talisman = 6,
        Bracers = 7,
        Charm = 8,
        Belt = 9,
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
        Talisman = 7,
        Bracers = 8,
        Charm = 9,
        Belt = 10,
    }

    public static class EquipmentSlotExtensions
    {
        public static EquipmentSlot ToEquipmentSlot(this ItemType type) => type switch
        {
            ItemType.Boots => EquipmentSlot.Boots,
            ItemType.Talisman => EquipmentSlot.Talisman,
            ItemType.Bracers => EquipmentSlot.Bracers,
            ItemType.Charm => EquipmentSlot.Charm,
            ItemType.Belt => EquipmentSlot.Belt,
            _ => (EquipmentSlot)type,
        };

        public static ItemType ToItemType(this EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Boots => ItemType.Boots,
            EquipmentSlot.Talisman => ItemType.Talisman,
            EquipmentSlot.Bracers => ItemType.Bracers,
            EquipmentSlot.Charm => ItemType.Charm,
            EquipmentSlot.Belt => ItemType.Belt,
            EquipmentSlot.SecondRing => ItemType.Ring,
            _ => (ItemType)slot,
        };
    }
}
