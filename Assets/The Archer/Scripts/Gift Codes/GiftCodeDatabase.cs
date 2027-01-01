using System;
using System.Collections.Generic;
using System.Text;
using MrX.Armory;
using MrX.Crafting;
using UnityEngine;

namespace MrX.GiftCodes
{
    public enum GiftCodeRewardKind
    {
        [InspectorName("Currency · Vàng, ngọc hoặc chìa")] Currency = 0,
        [InspectorName("Material · Nguyên liệu, đá cường hóa")] Material = 1,
        [InspectorName("Equipment · Trang bị")] Equipment = 2,
        [InspectorName("Rune · Rune")] Rune = 3,
        [InspectorName("HeroCards · Thẻ của một hero")] HeroCards = 4,
        [InspectorName("RandomHeroCards · Thẻ hero ngẫu nhiên")] RandomHeroCards = 5
    }

    public enum GiftCodeRepeat
    {
        [InspectorName("Never · Không làm mới, tính cả đời")] Never = 0,
        [InspectorName("Daily · Làm mới mỗi ngày lúc 00:00 UTC")] Daily = 1
    }

    /// <summary>A moment in UTC, authored as separate numbers so it cannot be read as another date order.</summary>
    [Serializable]
    public sealed class GiftCodeDate
    {
        [InspectorName("Ngày"), SerializeField] private int day = 1;
        [InspectorName("Tháng"), SerializeField] private int month = 1;
        [InspectorName("Năm"), SerializeField] private int year = 2027;
        [InspectorName("Giờ"), SerializeField] private int hour;
        [InspectorName("Phút"), SerializeField] private int minute;

        public bool TryGetUtc(out DateTime utc)
        {
            utc = default;
            if (year < 2026 || year > 9998 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year, month) ||
                hour < 0 || hour > 23 || minute < 0 || minute > 59) return false;
            utc = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);
            return true;
        }
    }

    [Serializable]
    public sealed class GiftCodeReward
    {
        [InspectorName("Loại quà"), Tooltip("Quyết định ô nào bên dưới được hiện ra để nhập.")]
        [SerializeField] private GiftCodeRewardKind kind;
        [InspectorName("Mã loại tiền"), Tooltip("gold, gem, silver_chest_key, gold_chest_key hoặc socket_hammer.")]
        [SerializeField] private string currencyId = "gem";
        [InspectorName("Nguyên liệu"), Tooltip("Gồm cả các cấp đá cường hóa.")]
        [SerializeField] private CraftingMaterial material = CraftingMaterial.RefinementEssence;
        [InspectorName("Trang bị"), Tooltip("Mỗi món có chỉ số ngẫu nhiên. Túi đầy thì món đồ vào hàng chờ.")]
        [SerializeField] private ItemData item;
        [InspectorName("Đổi vũ khí theo hero"), Tooltip("Bật: người chơi nhận vũ khí cùng bộ của hero đang dùng. Tắt: nhận đúng món đã chọn, kể cả vũ khí của hero khác. Trang bị không phải vũ khí thì không bị đổi.")]
        [SerializeField] private bool matchEquippedHero = true;
        [InspectorName("Rune")]
        [SerializeField] private RuneData rune;
        [InspectorName("Hero nhận thẻ"), Tooltip("Hero đang khóa vẫn nhận được thẻ để mở khóa. Hero đã tối đa cấp thì thẻ đổi thành ngọc.")]
        [SerializeField] private HeroData hero;
        [InspectorName("Số lượng")]
        [SerializeField, Min(1)] private int amount = 1;

        public GiftCodeRewardKind Kind => kind;
        public string CurrencyId => currencyId;
        public CraftingMaterial Material => material;
        public ItemData Item => item;
        public bool MatchEquippedHero => matchEquippedHero;
        public RuneData Rune => rune;
        public HeroData Hero => hero;
        public int Amount => amount;
    }

    [Serializable]
    public sealed class GiftCode
    {
        [InspectorName("Mã quà"), Tooltip("Chữ không dấu và số, từ 4 đến 20 ký tự. Người chơi gõ chữ thường, chữ hoa, dấu cách hay gạch nối đều được. Đổi mã sau khi phát hành thì game coi là mã mới, người đã nhận sẽ nhận lại được.")]
        [SerializeField] private string code;
        [InspectorName("Đang dùng"), Tooltip("Tắt thì game báo mã không đúng, như thể mã không tồn tại.")]
        [SerializeField] private bool enabled = true;
        [InspectorName("Ghi chú riêng"), Tooltip("Chỉ để bạn nhớ mã này dùng làm gì. Người chơi không thấy trong game.")]
        [SerializeField] private string note;

        [Header("Time · Thời gian dùng mã")]
        [InspectorName("Có ngày bắt đầu"), Tooltip("Tắt thì mã dùng được ngay khi người chơi có bản game này.")]
        [SerializeField] private bool hasStart;
        [InspectorName("Bắt đầu (giờ UTC)")]
        [SerializeField] private GiftCodeDate startsAt = new GiftCodeDate();
        [InspectorName("Có ngày hết hạn"), Tooltip("Tắt thì mã dùng được mãi.")]
        [SerializeField] private bool hasEnd = true;
        [InspectorName("Hết hạn (giờ UTC)"), Tooltip("Đúng phút này là mã không nhập được nữa.")]
        [SerializeField] private GiftCodeDate endsAt = new GiftCodeDate();

        [Header("Limits · Giới hạn người dùng")]
        [InspectorName("Số lần mỗi người"), Tooltip("Số lần một người được nhập mã này. 0: không giới hạn.")]
        [SerializeField, Min(0)] private int usesPerPlayer = 1;
        [InspectorName("Làm mới số lần")]
        [SerializeField] private GiftCodeRepeat repeat;
        [InspectorName("Nhóm mã"), Tooltip("Mỗi người chỉ dùng được một mã trong các mã có cùng tên nhóm. Để trống: không theo nhóm.")]
        [SerializeField] private string group;
        [InspectorName("Cấp tài khoản thấp nhất"), Tooltip("0: mọi cấp đều nhập được.")]
        [SerializeField, Min(0)] private int minimumAccountLevel;
        [InspectorName("Cấp tài khoản cao nhất"), Tooltip("0: không giới hạn. Ví dụ đặt 10 cho mã chỉ dành cho người mới.")]
        [SerializeField, Min(0)] private int maximumAccountLevel;
        [InspectorName("Chỉ dùng ở phiên bản"), Tooltip("Ví dụ 1.0.9. Để trống: mọi phiên bản.")]
        [SerializeField] private string[] versions = Array.Empty<string>();

        [Header("Gift · Quà và lời nhắn")]
        [InspectorName("Các món quà"), Tooltip("Bảng nhận quà vẽ sẵn sáu ô. Thẻ hero ngẫu nhiên có thể chiếm mỗi hero một ô.")]
        [SerializeField] private GiftCodeReward[] rewards = Array.Empty<GiftCodeReward>();
        [InspectorName("Lời nhắn tiếng Việt"), Tooltip("Hiện cùng quà khi nhập thành công. Có thể để trống.")]
        [SerializeField, TextArea(2, 3)] private string messageVietnamese;
        [InspectorName("Lời nhắn tiếng Anh"), Tooltip("Hiện cùng quà khi nhập thành công. Có thể để trống.")]
        [SerializeField, TextArea(2, 3)] private string messageEnglish;

        public string Code => GiftCodeDatabase.Normalize(code);
        public bool IsEnabled => enabled;
        public bool HasStart => hasStart;
        public GiftCodeDate StartsAt => startsAt;
        public bool HasEnd => hasEnd;
        public GiftCodeDate EndsAt => endsAt;
        public int UsesPerPlayer => usesPerPlayer;
        public GiftCodeRepeat Repeat => repeat;
        public string Group => string.IsNullOrWhiteSpace(group) ? "" : group.Trim();
        public int MinimumAccountLevel => minimumAccountLevel;
        public int MaximumAccountLevel => maximumAccountLevel;
        public IReadOnlyList<string> Versions => versions;
        public IReadOnlyList<GiftCodeReward> Rewards => rewards;
        public string MessageVietnamese => messageVietnamese;
        public string MessageEnglish => messageEnglish;
    }

    [CreateAssetMenu(fileName = "Gift Code Database", menuName = "MrX Studio/Progression/Gift Code Database")]
    public sealed class GiftCodeDatabase : ScriptableObject
    {
        public const string ResourcePath = "Gift Code Database";
        public const int ShortestCode = 4, LongestCode = 20, RewardSlots = 6;

        [Header("Rules · Luật chung")]
        [InspectorName("Đang mở"), Tooltip("Tắt thì nút nhập mã không hiện trong Cài đặt. Các mã đã nhận vẫn được nhớ.")]
        [SerializeField] private bool open = true;
        [InspectorName("Số lần gõ sai trước khi phải chờ"), Tooltip("Ngăn việc gõ bừa để dò mã. 0: không bắt chờ.")]
        [SerializeField, Min(0)] private int wrongTriesBeforeWait = 5;
        [InspectorName("Thời gian chờ (giây)"), Tooltip("Tính từ lần gõ sai cuối cùng.")]
        [SerializeField, Min(0)] private int waitSeconds = 60;
        [InspectorName("Ngọc thay cho mỗi thẻ hero"), Tooltip("Dùng khi hero nhận thẻ đã tối đa cấp nên không nhận thêm được.")]
        [SerializeField, Min(1)] private int gemsPerUnusableCard = 1;

        [Header("Codes · Các mã quà")]
        [InspectorName("Danh sách mã"), Tooltip("Mã mới chỉ có tác dụng với người chơi đã cập nhật bản game chứa mã đó.")]
        [SerializeField] private GiftCode[] codes = Array.Empty<GiftCode>();

        public bool IsOpen => open;
        public int WrongTriesBeforeWait => wrongTriesBeforeWait;
        public int WaitSeconds => waitSeconds;
        public int GemsPerUnusableCard => gemsPerUnusableCard;
        public IReadOnlyList<GiftCode> Codes => codes;

        public GiftCode Find(string normalizedCode)
        {
            foreach (var gift in codes)
                if (gift != null && gift.IsEnabled && gift.Code.Length > 0 && gift.Code == normalizedCode) return gift;
            return null;
        }

        /// <summary>Players may type a code in any case, with spaces or dashes.</summary>
        public static string Normalize(string typed)
        {
            if (string.IsNullOrEmpty(typed)) return "";
            var result = new StringBuilder(typed.Length);
            foreach (char letter in typed)
                if (!char.IsWhiteSpace(letter) && !char.IsControl(letter) && letter != '-' && letter != '\u200B')
                    result.Append(char.ToUpperInvariant(letter));
            return result.ToString();
        }
    }
}
