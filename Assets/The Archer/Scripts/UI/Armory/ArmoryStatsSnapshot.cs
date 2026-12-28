using System;
using System.Collections.Generic;
using System.Text;
using MrX.Armory;
using MrX.Combat;
using MrX.Player;
using MrX.Upgrades;

namespace MrX.UI
{
    public sealed class ArmoryStatsSnapshot
    {
        public readonly struct AttackRange
        {
            public float Min { get; }
            public float Max { get; }
            public float Value { get; }
            public bool HasRange { get; }

            private AttackRange(float min, float max, float value)
            {
                Min = min;
                Max = max;
                Value = value;
                HasRange = true;
            }

            internal AttackRange Add(FixedEquipmentStat stat) => new(Min + stat.Min, Max + stat.Max, Value + stat.Value);
        }

        public PlayerStatsHandler Total { get; private set; }
        public PlayerStatsHandler HeroOnly { get; private set; }
        public PcCharacterBaseStats.LevelStats? CharacterBase { get; private set; }
        public AttackRange PhysicalEquipmentAttack { get; private set; }
        public AttackRange MagicEquipmentAttack { get; private set; }
        public float MovementBonusPercent => baseMovementSpeed > 0f ? (Total.MovementSpeedStat.Value / baseMovementSpeed - 1f) * 100f : 0f;

        private float baseMovementSpeed;

        public static ArmoryStatsSnapshot Calculate(HeroLevel hero, IReadOnlyList<ItemLevel> equipment, IUpgradesManager upgrades)
        {
            return Calculate(hero, equipment, upgrades, null, null);
        }

        private static ArmoryStatsSnapshot Calculate(HeroLevel hero, IReadOnlyList<ItemLevel> equipment,
            IUpgradesManager upgrades, PcCharacterBaseStats.LevelStats? characterBase, HeroData heroData)
        {
            var snapshot = new ArmoryStatsSnapshot
            {
                Total = new PlayerStatsHandler(),
                HeroOnly = new PlayerStatsHandler(),
                CharacterBase = characterBase,
                baseMovementSpeed = hero.GetStatValue(StatType.MovementSpeed)
            };
            snapshot.HeroOnly.Init(hero, Array.Empty<ItemLevel>(), characterBase, heroData);
            snapshot.Total.Init(hero, equipment, characterBase, heroData);
            foreach (var level in equipment)
            {
                if (level == null) continue;
                foreach (var stat in level.FixedStats)
                {
                    if (stat == null) continue;
                    if (stat.StatType == StatType.BasePhysicalAttack)
                        snapshot.PhysicalEquipmentAttack = snapshot.PhysicalEquipmentAttack.Add(stat);
                    if (stat.StatType == StatType.BaseMagicAttack)
                        snapshot.MagicEquipmentAttack = snapshot.MagicEquipmentAttack.Add(stat);
                }
            }
            if (upgrades != null)
                foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
                {
                    if (!UpgradesDatabase.IsAvailable(type)) continue;
                    var level = upgrades.GetUpgradeLevel(type); var data = upgrades.GetUpgradeData(type);
                    if (level < 0 || data == null || data.LevelsCount == 0) continue;
                    var value = data.GetLevel(Math.Min(level, data.LevelsCount - 1)).Value;
                    var stats = snapshot.Total;
                    // Same units and effects as the available upgrade behaviors.
                    switch (type)
                    {
                        case UpgradeType.MorePower: stats.AttackDamageStat.AddMultiplier(value); break;
                        case UpgradeType.BaseHp: stats.MaxHPStat.AddMultiplier(value); break;
                        case UpgradeType.AttackSpeed: stats.AttackSpeedStat.AddMultiplier(value); break;
                        case UpgradeType.MoveSpeed: stats.MovementSpeedStat.AddMultiplier(value); break;
                        case UpgradeType.Shield: stats.DamageReduction.AddMultiplier(1 - value / 100f); break;
                        case UpgradeType.CritChance: stats.CritChanceStat.AddAdder((int)value); break;
                        case UpgradeType.DodgeChance: stats.DodgeChanceStat.AddAdder((int)value); break;
                    }
                }
            return snapshot;
        }
        public static ArmoryStatsSnapshot Current(IUpgradesManager upgrades = null)
        {
            var armory = GameController.ArmoryManager;
            var snapshot = Calculate(armory.GetEquippedHeroLevel(), armory.GetEquippedItemLevels(),
                upgrades ?? GameController.UpgradesManager, PlayerStatsHandler.GetCurrentCharacterBase(), armory.EquippedHero);
            snapshot.Total.ApplyEquipmentBonuses(armory.GetActiveEquipmentBonuses());
            snapshot.Total.ApplyEquipmentRunes(armory.GetEquippedRunes());
            return snapshot;
        }
        public string Details()
        {
            var text = new StringBuilder(1024);
            AppendHeading(text, "Combat");
            AppendNumber(text, Total.UsesMagicAttack ? "Magic Attack" : "Physical Attack", StatNumber.Attack(Total.AttackDamageStat.Value));
            if (Total.PhysicalAttackPercent != 0f)
                AppendNumber(text, "Physical Attack Bonus", Total.PhysicalAttackPercent, "%");
            if (Total.MagicAttackPercent != 0f)
                AppendNumber(text, "Magic Attack Bonus", Total.MagicAttackPercent, "%");
            if (Total.MeleeReflectPercent != 0f)
                AppendNumber(text, "Melee Reflection", Total.MeleeReflectPercent, "%");
            AppendNumber(text, "Attack Speed", Total.AttackSpeedStat.Value, "×");
            AppendNumber(text, "Crit Chance", Total.CriticalChance, "%");
            if (Total.Accuracy > 0) AppendNumber(text, "Accuracy", Total.Accuracy);
            AppendNumber(text, "Critical Damage", Total.CritDamageMultiplierStat.Value, "×");
            AppendNumber(text, "Front Arrows Count", Total.FrontArrowsCountStat.Value);

            text.AppendLine();
            AppendHeading(text, "Survival");
            AppendNumber(text, "Max HP", StatNumber.Health(Total.MaxHPStat.Value));
            AppendNumber(text, "Max Mana", Total.MaxMana);
            AppendNumber(text, "Max Stamina", Total.MaxStamina);
            AppendNumber(text, "Movement Speed", Total.MovementSpeedStat.Value);
            if (Total.DodgeRating > 0) AppendNumber(text, "Dodge Rating", Total.DodgeRating);
            AppendNumber(text, "Dodge Chance", Total.DodgeChancePercent, "%");
            AppendNumber(text, "Damage Reduction", (1f - Total.DamageReduction.Value) * 100f, "%");
            AppendNumber(text, "HP Recovery", Total.HPRecovery);
            if (Total.LifeRegeneration > 0) AppendNumber(text, "HP Recovery per second", Total.LifeRegeneration);
            foreach (var recovery in Total.EquipmentRecoveries)
                if (recovery.Amount > 0f)
                    AppendNumber(text, EquipmentDetailBody.StatName(recovery.StatType, recovery.IntervalSeconds), recovery.Amount);
            if (Total.StaminaRecoveryPerFiveSeconds > 0)
                AppendNumber(text, "Stamina Recovery every 5 seconds", Total.StaminaRecoveryPerFiveSeconds);
            AppendResistance(text, "Physical Resistance", DamageType.Physical);
            AppendResistance(text, "Fire Resistance", DamageType.Burning);
            AppendResistance(text, "Cold Resistance", DamageType.Freezing);
            AppendResistance(text, "Poison Resistance", DamageType.Poison);
            AppendResistance(text, "Lightning Resistance", DamageType.Shock);

            text.AppendLine();
            AppendHeading(text, "Rune bonuses in combat");
            if (Total.RuneWaveRecoveryFraction > 0)
                AppendNumber(text, "HP Recovery per wave", Total.RuneWaveRecoveryFraction * 100f, "% HP");
            AppendNumber(text, "Wave Gold", Total.RuneGoldBonus * 100f, "%");
            AppendNumber(text, "Combat XP", Total.RuneExperienceBonus * 100f, "%");
            AppendNumber(text, "Debuff Duration", Total.RuneDebuffDurationBonus * 100f, "%");
            return text.ToString();
        }

        private static void AppendHeading(StringBuilder text, string title)
        {
            text.Append("<size=120%><b>").Append(title).AppendLine("</b></size>");
        }

        private void AppendResistance(StringBuilder text, string label, DamageType type)
        {
            float points = Total.GetResistancePoints(type);
            if (points != 0f) AppendNumber(text, label, points);
        }

        private static void AppendNumber(StringBuilder text, string label, float value, string unit = "")
        {
            text.Append(label).Append(": <b>").Append(value.ToString("0.##")).Append(unit).AppendLine("</b>");
        }
    }
}
