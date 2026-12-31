using UnityEngine;

namespace MrX.Currency
{
    [CreateAssetMenu(menuName = "MrX Studio/Menu Economy Settings")]
    public sealed class MenuEconomySettings : ScriptableObject
    {
        public const string ResourcePath = "Menu Economy Settings";
        [InspectorName("Năng lượng tối đa")]
        [Min(1)] public int maximumEnergy = 30;
        [InspectorName("Năng lượng hồi mỗi giờ")]
        [Min(1)] public int energyPerHour = 5;
        [InspectorName("Năng lượng nhận mỗi lần mua")]
        [Min(1)] public int energyPurchaseAmount = 10;
        [InspectorName("Giá mua năng lượng (ngọc)")]
        [Min(1)] public int energyGemPrice = 20;
        [InspectorName("Số lần mua năng lượng mỗi ngày"), Tooltip("Đặt 0 là tắt mua bằng ngọc. Hồi theo giờ và phí vào ải không đổi.")]
        [Min(0)]
        public int dailyEnergyPurchaseLimit;
        [InspectorName("Múi giờ tính ngày mới (UTC +)"), Tooltip("7 là giờ Việt Nam.")]
        [Range(-12,14)] public int purchaseResetUtcOffsetHours = 7;
        [InspectorName("Vàng nhận mỗi lần đổi")]
        [Min(1)] public int goldPurchaseAmount = 1000;
        [InspectorName("Giá đổi vàng (ngọc)")]
        [Min(1)] public int goldGemPrice = 10;
        [InspectorName("Biểu tượng năng lượng")]
        public Sprite energyIcon;
    }
}
