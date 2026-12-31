using UnityEngine;

namespace MrX.Armory
{
    public enum ItemType
    {
        [InspectorName("Weapon · Vũ khí")] Weapon,
        [InspectorName("Armor · Áo giáp")] Armor,
        [InspectorName("Helmet · Mũ")] Helmet,
        [InspectorName("Ring · Nhẫn")] Ring,
        [InspectorName("Necklace · Dây chuyền")] Necklace,
        [InspectorName("Boots · Giày")] Boots = 5,
        [InspectorName("Talisman · Phù")] Talisman = 6,
        [InspectorName("Bracers · Giáp tay")] Bracers = 7,
        [InspectorName("Charm · Bội")] Charm = 8,
        [InspectorName("Belt · Thắt lưng")] Belt = 9,
    }

    public enum EquipmentSlot
    {
        [InspectorName("Weapon · Vũ khí")] Weapon = 0,
        [InspectorName("Armor · Áo giáp")] Armor = 1,
        [InspectorName("Helmet · Mũ")] Helmet = 2,
        [InspectorName("Ring · Nhẫn")] Ring = 3,
        [InspectorName("Necklace · Dây chuyền")] Necklace = 4,
        // Preserved for serialized slot IDs from the two-ring layout.
        [InspectorName("SecondRing · Nhẫn thứ hai (dữ liệu cũ)")] SecondRing = 5,
        [InspectorName("Boots · Giày")] Boots = 6,
        [InspectorName("Talisman · Phù")] Talisman = 7,
        [InspectorName("Bracers · Giáp tay")] Bracers = 8,
        [InspectorName("Charm · Bội")] Charm = 9,
        [InspectorName("Belt · Thắt lưng")] Belt = 10,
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
