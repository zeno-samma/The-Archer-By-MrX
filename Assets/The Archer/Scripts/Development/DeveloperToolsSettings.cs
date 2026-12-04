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

        [System.Serializable]
        public sealed class AlphaRuneEntry
        {
            public RuneData rune;
            [InspectorName("Số lượng"), Min(1)] public int quantity = 1;
        }

        private void OnValidate() => Changed?.Invoke();
    }
}
