using System;
using System.Collections.Generic;
using System.Globalization;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Rewards;
using UnityEngine;

namespace MrX.Shop
{
    public enum ShopCategory { [InspectorName("New · Hàng mới")] New, [InspectorName("Promotion · Khuyến mãi")] Promotion, [InspectorName("LimitedTime · Có thời hạn")] LimitedTime, [InspectorName("Common · Hàng thường")] Common }

    [CreateAssetMenu(menuName = "MrX Studio/Shop/Catalog", fileName = "Shop Catalog")]
    public sealed class ShopCatalog : ScriptableObject
    {
        public const string ResourcePath = "Shop Catalog";
        [InspectorName("Các mặt hàng")]
        [SerializeField] private List<ShopOffer> offers = new();

        public IReadOnlyList<ShopOffer> Offers => offers != null ? offers : Array.Empty<ShopOffer>();

        internal bool Contains(ShopOffer offer) => offers != null && offers.Contains(offer);
    }

    [Serializable]
    public sealed class ShopOffer
    {
        private static readonly string[] DateFormats = { "yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm:ss'Z'" };

        [InspectorName("Mã mặt hàng"), Tooltip("Được lưu trong hồ sơ người chơi nên không đổi sau khi phát hành.")]
        [SerializeField] private string id;
        [InspectorName("Đang bán")]
        [SerializeField] private bool enabled = true;
        [InspectorName("Nhóm hàng")]
        [SerializeField] private ShopCategory category;
        [InspectorName("Tên hiển thị")]
        [SerializeField] private string title;
        [InspectorName("Biểu tượng")]
        [SerializeField] private Sprite icon;
        [InspectorName("Giá bán")]
        [SerializeField] private Price price = new("gold", 1);
        [InspectorName("Giá gốc gạch ngang"), Tooltip("Chỉ hiện khi cao hơn giá bán.")]
        [SerializeField, Min(0)] private int comparisonPrice;
        [InspectorName("Số lượng nhận")]
        [SerializeField, Min(1)] private int quantity = 1;
        [InspectorName("Bắt đầu bán (giờ UTC)")]
        [Tooltip("Ngày hoặc thời điểm UTC: yyyy-MM-dd hoặc yyyy-MM-ddTHH:mm:ssZ. Có thể để trống.")]
        [SerializeField] private string startsUtc;
        [InspectorName("Ngừng bán (giờ UTC)")]
        [Tooltip("Ngày UTC kết thúc (không bao gồm ngày này). Ví dụ 2027-01-01. Bắt buộc với vật phẩm có thời hạn.")]
        [SerializeField] private string endsUtc;
        [InspectorName("Loại hàng"), Tooltip("Quyết định ô nào bên dưới được dùng.")]
        [SerializeField] private LuckyRewardKind rewardKind = LuckyRewardKind.Material;
        [InspectorName("Nguyên liệu")]
        [SerializeField] private CraftingMaterial material;
        [InspectorName("Mã loại tiền nhận")]
        [SerializeField] private string rewardCurrencyId;
        [InspectorName("Trang bị")]
        [SerializeField] private ItemData item;
        [InspectorName("Rune")]
        [SerializeField] private RuneData rune;

        public string Id => id;
        internal bool IsEquipment => rewardKind == LuckyRewardKind.Equipment;
        internal ItemData Equipment => IsEquipment ? item : null;
        internal int Grade => item == null ? 0 : (int)(item.GetItemLevel(0)?.ItemRarity ?? ItemRarityType.Common);
        public string Title => title;
        public Sprite Icon => icon != null ? icon : item != null ? item.Icon : rune != null ? rune.Icon : null;
        public ShopCategory Category => category;
        public string CurrencyId => price?.CurrencyId;
        public int PriceAmount => price?.Amount ?? 0;
        public int ComparisonPrice => comparisonPrice > PriceAmount ? comparisonPrice : 0;
        public int Quantity => quantity;
        public DateTime? EndUtc => TryDate(endsUtc, out var end) ? end : null;

        internal bool IsConfigured =>
            enabled && !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(title) &&
            Enum.IsDefined(typeof(ShopCategory), category) && quantity > 0 && PriceAmount > 0 &&
            (CurrencyId == "gold" || CurrencyId == "gem") && HasValidTimeWindow &&
            (rewardKind switch
            {
                LuckyRewardKind.Currency => !string.IsNullOrWhiteSpace(rewardCurrencyId) && rewardCurrencyId != CurrencyId,
                LuckyRewardKind.Material => Enum.IsDefined(typeof(CraftingMaterial), material),
                LuckyRewardKind.Equipment => item != null && quantity == 1,
                LuckyRewardKind.Fragments => item != null,
                LuckyRewardKind.Rune => rune != null,
                _ => false
            });

        private bool HasValidTimeWindow
        {
            get
            {
                bool hasStart = TryDate(startsUtc, out var start);
                bool hasEnd = TryDate(endsUtc, out var end);
                if (!hasStart && !string.IsNullOrWhiteSpace(startsUtc)) return false;
                if (!hasEnd && (!string.IsNullOrWhiteSpace(endsUtc) || category == ShopCategory.LimitedTime)) return false;
                return !hasStart || !hasEnd || start < end;
            }
        }

        internal bool IsInTimeWindow(DateTime now) =>
            (!TryDate(startsUtc, out var start) || now >= start) &&
            (!TryDate(endsUtc, out var end) || now < end);

        private static bool TryDate(string date, out DateTime utc) =>
            DateTime.TryParseExact(date, DateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out utc);

        internal LuckyPrize CreatePrize() => new()
        {
            id = id,
            kind = rewardKind,
            material = material,
            currencyId = rewardCurrencyId,
            item = item,
            rune = rune
        };
    }
}
