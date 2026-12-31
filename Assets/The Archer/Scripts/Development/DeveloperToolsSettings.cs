using MrX.Armory;
using UnityEngine;

namespace MrX.Development
{
    [CreateAssetMenu(menuName = "MrX Studio/Developer Tools Settings")]
    public sealed class DeveloperToolsSettings : ScriptableObject
    {
        [InspectorName("Bật bảng DEV")]
        [Tooltip("Cho phép mở bảng DEV trong Editor hoặc trong loại build đã được cấp quyền bên dưới.")]
        public bool toolsEnabled = true;
        [InspectorName("Chế độ Alpha Test"), Tooltip("Áp dụng bộ khởi đầu và ghi tiến độ thật cho các lượt Alpha Test. Quyền mở bảng DEV do ô Tools Enabled điều khiển.")]
        public bool alphaTest;

        [InspectorName("Phát hành mở")]
        [Tooltip("Dùng bộ khởi đầu và các tính năng Open. Khi cả hai ô được bật, Open được ưu tiên và các ải mở theo tiến độ.")]
        public bool open;

        [Header("Alpha Features · Tính năng khi thử Alpha")]
        [InspectorName("Hiện Cửa hàng")]
        [Tooltip("Hiện nút Cửa hàng và cho phép mở trang Shop.")]
        public bool showShop;
        [InspectorName("Hiện Thiên Tầng Tháp")]
        [Tooltip("Hiện lối vào Thiên Tầng Tháp và cho phép bắt đầu lượt vào tháp nếu đủ điều kiện.")]
        public bool showHeavenlyTower;
        [InspectorName("Hiện Lò Rèn")]
        [Tooltip("Hiện nút Lò Rèn và cho phép mở trang Forge.")]
        public bool showForge;

        [Header("Mobile Profile · Hồ sơ trên điện thoại")]
        [InspectorName("Đặt lại hồ sơ khi mở bản điện thoại")]
        [Tooltip("Mỗi thiết bị đặt lại tiến trình và tùy chọn game một lần khi mở bản build Android hoặc iOS có bật ô này. Game tiếp tục lưu từ hồ sơ mới. Bỏ chọn trước khi đóng gói bản cập nhật cần giữ tiến trình.")]
        public bool resetMobileProfileOnStartup;

        [Header("Alpha Starter Kit · Bộ khởi đầu Alpha Test")]
        [InspectorName("Cấp hero")]
        [Min(0)]
        [Tooltip("Cấp tối thiểu của hero đang chọn, từ 1 đến 60. Nhập 0 để bỏ qua. Bộ khởi đầu được áp dụng một lần cho mỗi hồ sơ khi bật Alpha Test.")]
        public int alphaHeroLevel;
        [InspectorName("Vàng")]
        [Min(0), Tooltip("Số dư vàng tối thiểu khi khởi tạo.")] public int alphaGold;
        [InspectorName("Ngọc")]
        [Min(0), Tooltip("Số dư đá quý tối thiểu khi khởi tạo.")] public int alphaGems;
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

        [Header("Open Features · Tính năng khi phát hành")]
        [InspectorName("Hiện Cửa hàng")]
        public bool openShowShop;
        [InspectorName("Hiện Thiên Tầng Tháp")]
        public bool openShowHeavenlyTower;
        [InspectorName("Hiện Lò Rèn")]
        public bool openShowForge;

        [Header("Open Starter Kit · Bộ khởi đầu khi phát hành")]
        [InspectorName("Trang bị và tài nguyên khởi đầu")]
        [Tooltip("Bộ khởi đầu Open áp dụng một lần cho mỗi hồ sơ, độc lập với Alpha Test.")]
        public StarterLoadout openStarterProfile = new();

        [InspectorName("Cho dùng bảng DEV trong bản Development")]
        [Space]
        public bool allowInDevelopmentBuilds = true;
        [InspectorName("Cho dùng bảng DEV trong bản phát hành"), Tooltip("Phải tắt trước khi đưa lên cửa hàng.")]
        public bool allowInReleaseBuilds;
        [InspectorName("Dữ liệu trang bị")]
        public ArmoryDatabase armory;
        [InspectorName("Thẻ hero mặc định")]
        public HeroShardDefinition heroShard;
        [InspectorName("Các mức tiền để cấp")]
        public int[] currencyAmounts = { 100, 1000, 10, 1, 5, 25, 50, 10000, 100000 };
        public event System.Action Changed;
        public bool Allows(bool editor, bool developmentBuild) => toolsEnabled &&
            (editor || (developmentBuild ? allowInDevelopmentBuilds : allowInReleaseBuilds));
        public bool IsAvailable => Allows(Application.isEditor, Debug.isDebugBuild);
        internal bool IsAlphaTest => alphaTest && !open;
        public bool ShowShop => open ? openShowShop : showShop;
        public bool ShowHeavenlyTower => open ? openShowHeavenlyTower : showHeavenlyTower;
        public bool ShowForge => open ? openShowForge : showForge;

        internal StarterLoadout GetStarterLoadout()
        {
            if (open) return openStarterProfile;
            if (!IsAlphaTest) return null;
            return new StarterLoadout
            {
                heroLevel = alphaHeroLevel,
                gold = alphaGold,
                gems = alphaGems,
                heroCardType = alphaHeroCardType,
                heroCards = alphaHeroCards,
                socketHammers = alphaSocketHammers,
                startingRunes = alphaStartingRunes,
                startingEquipment = alphaStartingEquipment
            };
        }

        public bool ShouldResetMobileProfile(RuntimePlatform platform, string buildId, string lastResetBuildId) =>
            resetMobileProfileOnStartup && (platform == RuntimePlatform.Android || platform == RuntimePlatform.IPhonePlayer) &&
            !string.IsNullOrEmpty(buildId) && !string.Equals(buildId, lastResetBuildId, System.StringComparison.Ordinal);

        [System.Serializable]
        public sealed class AlphaRuneEntry
        {
            [InspectorName("Rune")]
            public RuneData rune;
            [InspectorName("Số lượng"), Min(1)] public int quantity = 1;
        }

        [System.Serializable]
        public sealed class StarterLoadout
        {
            [InspectorName("Cấp hero")]
            [Min(0)] public int heroLevel;
            [InspectorName("Vàng")]
            [Min(0)] public int gold;
            [InspectorName("Ngọc")]
            [Min(0)] public int gems;
            [InspectorName("Loại thẻ hero")]
            public HeroShardDefinition heroCardType;
            [InspectorName("Số thẻ hero")]
            [Min(0)] public int heroCards;
            [InspectorName("Số búa đục lỗ")]
            [Min(0)] public int socketHammers;
            [InspectorName("Rune khởi đầu")]
            public AlphaRuneEntry[] startingRunes;
            [InspectorName("Trang bị khởi đầu")]
            public ItemData[] startingEquipment;
        }

        private void OnValidate() => Changed?.Invoke();
    }
}
