using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Equipment Set", menuName = "MrX Studio/Armory/Equipment Set")]
    public sealed class EquipmentSetData : ScriptableObject
    {
        [InspectorName("Tên bộ")]
        [SerializeField] private string displayName;
        [InspectorName("Bậc của bộ"), Tooltip("Số càng lớn bộ càng mạnh. Dùng để tính cường hóa tối đa.")]
        [SerializeField, Min(1)] private int tier = 1;
        [InspectorName("Các món trong bộ")]
        [SerializeField] private ItemData[] pieces = Array.Empty<ItemData>();
        [InspectorName("Thưởng theo số món đang mặc")]
        [SerializeField] private EquipmentBonusMilestone[] setBonuses = Array.Empty<EquipmentBonusMilestone>();
        [InspectorName("Thưởng theo cấp cường hóa cả bộ")]
        [SerializeField] private EquipmentBonusMilestone[] enhancementBonuses = Array.Empty<EquipmentBonusMilestone>();

        public string DisplayName => displayName;
        public int Tier => tier;
        public IReadOnlyList<ItemData> Pieces => pieces;
        public IReadOnlyList<EquipmentBonusMilestone> SetBonuses => setBonuses;
        public IReadOnlyList<EquipmentBonusMilestone> EnhancementBonuses => enhancementBonuses;
    }

    [Serializable]
    public struct EquipmentBonusMilestone
    {
        [InspectorName("Số món hoặc cấp yêu cầu")]
        [SerializeField, Min(1)] private int requiredCount;
        [InspectorName("Chỉ số")]
        [SerializeField] private StatType statType;
        [InspectorName("Giá trị")]
        [SerializeField] private float amount;
        [InspectorName("Chu kỳ hồi (giây)"), Tooltip("Chỉ dùng cho chỉ số hồi theo chu kỳ.")]
        [SerializeField, Min(0)] private int recoveryIntervalSeconds;

        public int RequiredCount => requiredCount;
        public StatType StatType => statType;
        public float Amount => EquipmentStatData.IsPeriodicRecovery(statType)
            ? EquipmentStatData.WholeUnits(statType, amount) : amount;
        public int RecoveryIntervalSeconds => EquipmentStatData.RecoveryIntervalOrDefault(recoveryIntervalSeconds);

        internal EquipmentBonusMilestone(StatType statType, float amount, int recoveryIntervalSeconds = 0)
        {
            requiredCount = 1;
            this.statType = statType;
            this.amount = amount;
            this.recoveryIntervalSeconds = recoveryIntervalSeconds;
        }

        internal bool IsActive(int count) => requiredCount > 0 && count >= requiredCount &&
            !float.IsNaN(amount) && !float.IsInfinity(amount);
    }
}
