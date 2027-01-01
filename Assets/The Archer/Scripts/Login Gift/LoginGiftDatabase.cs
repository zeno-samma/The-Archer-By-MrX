using System;
using System.Collections.Generic;
using MrX.Armory;
using UnityEngine;

namespace MrX.LoginGifts
{
    public enum LoginGiftRewardKind
    {
        [InspectorName("Currency · Vàng, ngọc hoặc chìa")] Currency = 0,
        [InspectorName("EnhancementStone · Đá cường hóa cấp 1")] EnhancementStone = 1,
        [InspectorName("HeroCards · Thẻ hero ngẫu nhiên")] HeroCards = 2,
        [InspectorName("Equipment · Trang bị")] Equipment = 3
    }

    [Serializable]
    public sealed class LoginGiftReward
    {
        [InspectorName("Loại quà"), Tooltip("Thẻ hero chia ngẫu nhiên cho các hero đã mở khóa và chưa tối đa cấp. Trang bị luôn phát một món với chỉ số ngẫu nhiên.")]
        [SerializeField] private LoginGiftRewardKind kind;
        [InspectorName("Mã loại tiền"), Tooltip("Chỉ dùng khi loại quà là tiền: gold, gem, silver_chest_key, gold_chest_key hoặc socket_hammer.")]
        [SerializeField] private string currencyId = LoginGift.GemCurrencyId;
        [InspectorName("Trang bị"), Tooltip("Chỉ dùng khi loại quà là trang bị. Với vũ khí, người chơi nhận vũ khí cùng bộ của hero đang dùng.")]
        [SerializeField] private ItemData item;
        [InspectorName("Số lượng"), Tooltip("Trang bị luôn phát một món, không dùng ô này.")]
        [SerializeField, Min(1)] private int amount = 1;
        [InspectorName("Biểu tượng"), Tooltip("Trang bị tự lấy hình của món đồ, có thể để trống.")]
        [SerializeField] private Sprite icon;

        public LoginGiftRewardKind Kind => kind;
        public string CurrencyId => currencyId;
        public ItemData Item => item;
        public int Amount => amount;
        public Sprite Icon => icon;
    }

    [Serializable]
    public sealed class LoginGiftDay
    {
        [InspectorName("Các món quà"), Tooltip("Mỗi ô trong bảng quà vẽ sẵn hai món. Ngày có trang bị chỉ để một món vì hình chiếm cả ô.")]
        [SerializeField] private LoginGiftReward[] rewards = Array.Empty<LoginGiftReward>();

        public IReadOnlyList<LoginGiftReward> Rewards => rewards;
    }

    [CreateAssetMenu(fileName = "Login Gift Database", menuName = "MrX Studio/Progression/Login Gift Database")]
    public sealed class LoginGiftDatabase : ScriptableObject
    {
        public const string ResourcePath = "Login Gift Database";

        [Header("Rules · Luật nhận quà")]
        [InspectorName("Đang mở"), Tooltip("Tắt thì nút ở sảnh và bảng quà không hiện. Số ngày đã nhận vẫn được giữ.")]
        [SerializeField] private bool open = true;
        [InspectorName("Ngọc thay cho mỗi thẻ hero"), Tooltip("Dùng khi mọi hero đã mở đều tối đa cấp nên không nhận thêm thẻ được.")]
        [SerializeField, Min(1)] private int gemsPerUnusableCard = 1;

        [Header("Days · Quà từng ngày")]
        [InspectorName("Danh sách ngày"), Tooltip("Bảng quà vẽ sẵn bảy ô. Mỗi người chơi chỉ nhận cả chuỗi một lần, nên thêm ngày sẽ mở lại nút cho người đã nhận đủ.")]
        [SerializeField] private LoginGiftDay[] days = Array.Empty<LoginGiftDay>();

        public bool IsOpen => open;
        public int GemsPerUnusableCard => gemsPerUnusableCard;
        public IReadOnlyList<LoginGiftDay> Days => days;
    }
}
