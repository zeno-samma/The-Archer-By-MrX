using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Equipment Set", menuName = "MrX Studio/Armory/Equipment Set")]
    public sealed class EquipmentSetData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Min(1)] private int tier = 1;
        [SerializeField] private ItemData[] pieces = Array.Empty<ItemData>();
        [SerializeField] private EquipmentBonusMilestone[] setBonuses = Array.Empty<EquipmentBonusMilestone>();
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
        [SerializeField, Min(1)] private int requiredCount;
        [SerializeField] private StatType statType;
        [SerializeField] private float amount;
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
