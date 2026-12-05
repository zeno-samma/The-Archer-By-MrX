using MrX.Armory;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Weapon
{
    [CreateAssetMenu(fileName = "Weapon Data 001", menuName = "MrX Studio/Armory/Weapon Data")]
    public class WeaponData : ItemData
    {
        [Space]
        [SerializeField] protected GameObject weaponPrefab;
        public GameObject WeaponPrefab => weaponPrefab;

        [SerializeField] protected bool isRightHandWeapon = true;
        public bool IsRightHandWeapon => isRightHandWeapon;

        [SerializeField, HideInInspector] private bool hasFixedAttackRange;
        [SerializeField, HideInInspector] private WeaponStatRange fixedPhysicalAttack;
        [SerializeField, HideInInspector] private WeaponStatRange fixedMagicAttack;

        public override IReadOnlyList<FixedEquipmentStat> FixedStats
        {
            get
            {
                var configured = base.FixedStats;
                if (!hasFixedAttackRange || configured.Count > 0) return configured;
                return new[]
                {
                    FixedEquipmentStat.AttackRange(StatType.BasePhysicalAttack, fixedPhysicalAttack.Min, fixedPhysicalAttack.Max),
                    FixedEquipmentStat.AttackRange(StatType.BaseMagicAttack, fixedMagicAttack.Min, fixedMagicAttack.Max)
                };
            }
        }

        [SerializeField] private WeaponBaseStats baseStats = new WeaponBaseStats();
        public WeaponBaseStats BaseStats => baseStats;
        public bool UsesBaseStats => baseStats?.Enabled == true;

        internal override ItemLevel GetUnenhancedItemLevel(int levelId)
        {
            var itemLevel = base.GetUnenhancedItemLevel(levelId);
            return UsesBaseStats && itemLevel != null ? itemLevel.WithStats(baseStats.CreateStats(), false) : itemLevel;
        }

        protected override void OnValidate()
        {
            base.OnValidate();

            itemType = ItemType.Weapon;
        }
    }

    [Serializable]
    public sealed class WeaponBaseStats
    {
        [SerializeField] private bool enabled;
        [SerializeField] private bool physicalAttackIsPercent;
        [SerializeField] private WeaponStatRange physicalAttack;
        [SerializeField] private WeaponStatRange hitRating;
        [SerializeField] private WeaponStatRange maximumLife;
        [SerializeField] private List<EquipmentStatData> additionalStats = new List<EquipmentStatData>();

        public bool Enabled => enabled;
        public bool PhysicalAttackIsPercent => physicalAttackIsPercent;

        internal List<EquipmentStatData> CreateStats()
        {
            var stats = new List<EquipmentStatData>(3 + (additionalStats?.Count ?? 0))
            {
                physicalAttack.CreateStat(PhysicalAttackIsPercent ? StatType.PhysicalAttackPercent : StatType.Damage),
                hitRating.CreateStat(StatType.Accuracy),
                maximumLife.CreateStat(StatType.HP)
            };
            if (additionalStats == null) return stats;

            foreach (var stat in additionalStats)
            {
                if (stat == null || stats.Exists(entry => entry.StatType == stat.StatType)) continue;
                stats.Add(stat.WithResolvedValue(Mathf.Clamp(stat.Value, stat.MinValue, stat.MaxValue)));
            }

            return stats;
        }
    }

    [Serializable]
    public struct WeaponStatRange
    {
        [SerializeField, Min(0)] private float min;
        [SerializeField, Min(0)] private float max;

        public float Min => Mathf.Min(NonNegative(min), NonNegative(max));
        public float Max => Mathf.Max(NonNegative(min), NonNegative(max));

        internal EquipmentStatData CreateStat(StatType type) => EquipmentStatData.CreateRange(type, Min, Max);

        private static float NonNegative(float value) => float.IsInfinity(value) || float.IsNaN(value) ? 0 : Mathf.Max(0, value);
    }
}
