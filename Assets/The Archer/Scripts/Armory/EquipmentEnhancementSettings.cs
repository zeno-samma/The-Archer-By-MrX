using System;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Equipment Enhancement Settings", menuName = "MrX Studio/Armory/Equipment Enhancement Settings")]
    public sealed class EquipmentEnhancementSettings : ScriptableObject
    {
        internal const string ResourcePath = "Equipment/Equipment Enhancement Settings";
        internal const string CurrencyId = "gold";
        internal const int MaxChance = 100;
        internal const int StoneGrades = 12;

        [Serializable]
        internal struct LevelValue
        {
            [InspectorName("Giá trị cường hóa")]
            [Min(1)] public int enhanceValue;
            [InspectorName("Giá trị gia cố")]
            [Min(0)] public int strengthenValue;
        }

        [Serializable]
        internal struct StoneValue
        {
            [InspectorName("Đá thường")]
            [Min(1)] public int normal;
            [InspectorName("Đá khóa")]
            [Min(1)] public int bound;
        }

        [InspectorName("Bảng giá trị theo cấp cường hóa")]
        [SerializeField] private LevelValue[] levels = new LevelValue[16];
        [InspectorName("Hệ số theo loại trang bị (%)")]
        [SerializeField] private int[] itemTypeRates = new int[10];
        [InspectorName("Giá trị từng cấp Đá cường hóa")]
        [SerializeField] private StoneValue[] stoneValues = new StoneValue[StoneGrades];
        [InspectorName("Cấp cường hóa tối đa theo bậc trang bị")]
        [SerializeField] private int[] tierCaps = new int[10];

        [SerializeField, Range(0, 99), InspectorName("Phần trăm tính phí")]
        [Tooltip("Phần lấy từ giá trị sau hệ số loại để tính phí vàng. Phần còn lại là chuẩn Đá cường hoá.")]
        private int feePercent;
        [SerializeField, Min(1), InspectorName("Tỷ giá phí (%)")]
        [Tooltip("100 là tỷ giá 1 lần. Tỷ giá được giới hạn giữa mức tối thiểu và tối đa bên dưới.")]
        private int exchangeRatePercent;
        [SerializeField, Min(1), InspectorName("Tỷ giá tối thiểu (%)")]
        private int minimumExchangeRatePercent;
        [SerializeField, Min(1), InspectorName("Tỷ giá tối đa (%)")]
        private int maximumExchangeRatePercent;

        [SerializeField, Range(1, MaxChance), InspectorName("Tỷ lệ tối thiểu để thử (%)")]
        private int minimumChance;
        [SerializeField, Min(1), InspectorName("Mốc bắt buộc đạt 100%")]
        private int guaranteedFromLevel;
        [SerializeField, Min(MaxChance), InspectorName("Ngưỡng tỷ lệ thô dư đá (%)")]
        private int excessChance;
        [SerializeField, Min(0), InspectorName("Ngưỡng tổng giá trị dư đá")]
        [Tooltip("Chỉ chặn dư đá khi vượt cả ngưỡng tổng giá trị này và ngưỡng tỷ lệ thô.")]
        private int excessStoneValue;

        internal int MinimumChance => minimumChance;
        internal int GuaranteedFromLevel => guaranteedFromLevel;
        internal bool HasValidRules => feePercent is >= 0 and < 100 &&
            minimumExchangeRatePercent > 0 && maximumExchangeRatePercent >= minimumExchangeRatePercent &&
            exchangeRatePercent > 0 && minimumChance is > 0 and <= MaxChance && guaranteedFromLevel > 0 &&
            excessChance >= MaxChance && excessStoneValue >= 0;

        internal int LevelCap(int tier)
        {
            if (tierCaps == null || tierCaps.Length == 0 || levels == null) return 0;
            return Math.Clamp(tierCaps[Math.Clamp(tier, 1, tierCaps.Length) - 1], 0, levels.Length);
        }

        internal int GetStoneValue(int grade, bool bound)
        {
            if (stoneValues == null || grade < 1 || grade > stoneValues.Length) return 0;
            var stone = stoneValues[grade - 1];
            return bound ? stone.bound : stone.normal;
        }

        internal (decimal StoneValue, int Fee) Cost(ItemType type, int targetLevel, bool strengthened = false, decimal? exchangeRate = null)
        {
            int index = (int)type;
            if (!HasValidRules || levels == null || targetLevel <= 0 || targetLevel > levels.Length ||
                itemTypeRates == null || index < 0 || index >= itemTypeRates.Length || itemTypeRates[index] <= 0)
                return default;

            int offset = strengthened && targetLevel > 1 ? levels[targetLevel - 2].strengthenValue : 0;
            long baseValue = (long)levels[targetLevel - 1].enhanceValue - offset;
            if (offset < 0 || baseValue <= 0) return default;
            decimal total = baseValue * itemTypeRates[index] / 100m;
            decimal fee = total * feePercent / 100m;
            decimal rate = Math.Clamp(exchangeRate ?? exchangeRatePercent / 100m,
                minimumExchangeRatePercent / 100m, maximumExchangeRatePercent / 100m);
            decimal gold = decimal.Floor(fee * rate);
            return gold <= int.MaxValue ? (total - fee, (int)gold) : default;
        }

        internal ForgeResult CheckChance(int level, long stoneValue, decimal requiredValue, out long rawChance, out int chance)
        {
            rawChance = (long)Math.Min(long.MaxValue, decimal.Floor(stoneValue * 100m / requiredValue));
            chance = (int)Math.Min(MaxChance, rawChance);
            if (chance < minimumChance) return ForgeResult.BelowMinimumChance;
            if (level >= guaranteedFromLevel && chance < MaxChance) return ForgeResult.GuaranteedChanceRequired;
            if (rawChance > excessChance && stoneValue > excessStoneValue) return ForgeResult.ExcessStones;
            return ForgeResult.Ready;
        }
    }
}
