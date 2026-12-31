using UnityEngine;

namespace MrX
{
    public enum WorldSpaceTextType
    {
        [InspectorName("Default · Mặc định")] Default = 0,
        [InspectorName("PhysicalDamage · Sát thương vật lý")] PhysicalDamage = 1,

        [InspectorName("BurningDamage · Sát thương cháy")] BurningDamage = 2,
        [InspectorName("FreezingDamage · Sát thương băng")] FreezingDamage = 3,
        [InspectorName("PoisonDamage · Sát thương độc")] PoisonDamage = 4,
        [InspectorName("ShockDamage · Sát thương sét")] ShockDamage = 5,

        [InspectorName("PlayerPhysicalDamage · Người chơi nhận: vật lý")] PlayerPhysicalDamage = 6,

        [InspectorName("PlayerBurningDamage · Người chơi nhận: cháy")] PlayerBurningDamage = 7,
        [InspectorName("PlayerFreezingDamage · Người chơi nhận: băng")] PlayerFreezingDamage = 8,
        [InspectorName("PlayerPoisonDamage · Người chơi nhận: độc")] PlayerPoisonDamage = 9,
        [InspectorName("PlayerShockDamage · Người chơi nhận: sét")] PlayerShockDamage = 10,

        [InspectorName("PlayerHeal · Người chơi hồi máu")] PlayerHeal = 11,

        [InspectorName("ItemPickUp · Nhặt trang bị")] ItemPickUp = 12,
        [InspectorName("AbiltiySelect · Chọn thẻ kỹ năng")] AbiltiySelect = 13,

        [InspectorName("Combo · Liên kích")] Combo = 14,
        [InspectorName("CritDamage · Chí mạng")] CritDamage = 15,
        [InspectorName("Dodge · Né tránh")] Dodge = 16,
    }
}