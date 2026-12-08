using MrX.Armory;
using UnityEngine;

namespace MrX.Development
{
    [CreateAssetMenu(menuName = "MrX Studio/Developer Tools Settings")]
    public sealed class DeveloperToolsSettings : ScriptableObject
    {
        [Tooltip("Cho phép mở bảng DEV trong Editor hoặc trong loại build đã được cấp quyền bên dưới.")]
        public bool toolsEnabled = true;
        [Tooltip("Áp dụng bộ khởi đầu và ghi tiến độ thật cho các lượt Alpha Test. Quyền mở bảng DEV do Tools Enabled điều khiển.")]
        public bool alphaTest;

        [Header("Tính năng Main Menu (Menu Features)")]
        [InspectorName("showShop · Hiện Cửa hàng")]
        [Tooltip("Hiện nút Cửa hàng và cho phép mở trang Shop.")]
        public bool showShop;
        [InspectorName("showHeavenlyTower · Hiện Thiên Tầng Tháp")]
        [Tooltip("Hiện lối vào Thiên Tầng Tháp và cho phép bắt đầu lượt vào tháp nếu đủ điều kiện.")]
        public bool showHeavenlyTower;
        [InspectorName("showForge · Hiện Lò Rèn")]
        [Tooltip("Hiện nút Lò Rèn và cho phép mở trang Forge.")]
        public bool showForge;

        [Header("Hồ sơ trên điện thoại (Mobile Profile)")]
        [InspectorName("Đặt lại hồ sơ khi mở bản mobile (Reset Mobile Profile)")]
        [Tooltip("Mỗi thiết bị đặt lại tiến trình và tùy chọn game một lần khi mở bản build Android hoặc iOS có bật ô này. Game tiếp tục lưu từ hồ sơ mới. Bỏ chọn trước khi đóng gói bản cập nhật cần giữ tiến trình.")]
        public bool resetMobileProfileOnStartup;

        [Header("Bộ khởi đầu Alpha Test")]
        [InspectorName("Cấp độ nhân vật"), Min(0)]
        [Tooltip("Cấp tối thiểu của hero đang chọn, từ 1 đến 60. Nhập 0 để bỏ qua. Bộ khởi đầu được áp dụng một lần cho mỗi hồ sơ khi bật Alpha Test.")]
        public int alphaHeroLevel;
        [InspectorName("Vàng (Gold)"), Min(0), Tooltip("Số dư vàng tối thiểu khi khởi tạo.")] public int alphaGold;
        [InspectorName("Đá quý (Gems)"), Min(0), Tooltip("Số dư đá quý tối thiểu khi khởi tạo.")] public int alphaGems;
        [InspectorName("Loại thẻ hero")]
        [Tooltip("Để trống để cấp thẻ của hero đang chọn.")]
        public HeroShardDefinition alphaHeroCardType;
        [InspectorName("Số lượng thẻ hero"), Min(0)] public int alphaHeroCards;
        [InspectorName("Số búa đục lỗ"), Min(0)] public int alphaSocketHammers;
        [InspectorName("Rune khởi đầu")] public AlphaRuneEntry[] alphaStartingRunes;
        [InspectorName("Trang bị khởi đầu")] public ItemData[] alphaStartingEquipment;
        [InspectorName("Mở khóa toàn bộ độ khó")]
        [Tooltip("Mở mọi độ khó được cấu hình của tất cả stage khi bật Alpha Test.")]
        public bool alphaUnlockAllStages;

        [Space]
        public bool allowInDevelopmentBuilds = true;
        public bool allowInReleaseBuilds;
        public ArmoryDatabase armory;
        public HeroShardDefinition heroShard;
        public int[] currencyAmounts = { 100, 1000, 10, 1, 5, 25, 50, 10000, 100000 };
        public event System.Action Changed;
        public bool Allows(bool editor, bool developmentBuild) => toolsEnabled &&
            (editor || (developmentBuild ? allowInDevelopmentBuilds : allowInReleaseBuilds));
        public bool IsAvailable => Allows(Application.isEditor, Debug.isDebugBuild);

        public bool ShouldResetMobileProfile(RuntimePlatform platform, string buildId, string lastResetBuildId) =>
            resetMobileProfileOnStartup && (platform == RuntimePlatform.Android || platform == RuntimePlatform.IPhonePlayer) &&
            !string.IsNullOrEmpty(buildId) && !string.Equals(buildId, lastResetBuildId, System.StringComparison.Ordinal);

        [System.Serializable]
        public sealed class AlphaRuneEntry
        {
            public RuneData rune;
            [InspectorName("Số lượng"), Min(1)] public int quantity = 1;
        }

        private void OnValidate() => Changed?.Invoke();
    }
}
