using UnityEngine;

namespace MrX.Armory
{
    public enum ItemRarityType
    {
        [InspectorName("Common · Thường")] Common,
        [InspectorName("Uncommon · Khá")] Uncommon,
        [InspectorName("Rare · Hiếm")] Rare,
        [InspectorName("Mystic · Thần bí")] Mystic,
        [InspectorName("Legendary · Huyền thoại")] Legendary,
        [InspectorName("Mythic · Thần thoại")] Mythic
    }
}