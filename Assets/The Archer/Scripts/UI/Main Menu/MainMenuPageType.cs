using UnityEngine;

namespace MrX.UI
{
    public enum MainMenuPageType
    {
        [InspectorName("Stages · Phiêu lưu")] Stages = 0,
        [InspectorName("Armory · Trang bị")] Armory = 1,
        [InspectorName("Upgrades · Nâng cấp")] Upgrades = 2,
        [InspectorName("DailyQuests · Nhiệm vụ hằng ngày")] DailyQuests = 3,
        [InspectorName("Achievements · Thành tựu")] Achievements = 4,
        [InspectorName("Forge · Lò Rèn")] Forge = 5,
        [InspectorName("Pets · Thú cưng")] Pets = 6,
        [InspectorName("Heroes · Anh hùng")] Heroes = 7,
        [InspectorName("Shop · Cửa hàng")] Shop = 8,
    }
}
