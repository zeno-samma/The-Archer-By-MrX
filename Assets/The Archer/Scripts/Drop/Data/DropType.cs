using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Drop
{
    public enum DropType
    {
        [InspectorName("Heal · Hồi máu")] Heal,

        [InspectorName("RageStar · Sao cuồng nộ")] RageStar,
        [InspectorName("InvincibilityStar · Sao bất tử")] InvincibilityStar,

        [InspectorName("XPGem · Ngọc kinh nghiệm")] XPGem,

        [InspectorName("Item · Trang bị")] Item,
        [InspectorName("CraftingResource · Nguyên liệu")] CraftingResource = 5,
        [InspectorName("BossChest · Rương boss")] BossChest = 6,
    }
}
