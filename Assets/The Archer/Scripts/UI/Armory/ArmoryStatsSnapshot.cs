using System;
using System.Collections.Generic;
using System.Text;
using MrX.Armory;
using MrX.Player;
using MrX.Upgrades;

namespace MrX.UI
{
    public sealed class ArmoryStatsSnapshot
    {
        public PlayerStatsHandler Total { get; private set; }
        public PlayerStatsHandler HeroOnly { get; private set; }
        public float WaveEndHealing { get; private set; }
        public static ArmoryStatsSnapshot Calculate(HeroLevel hero, IReadOnlyList<ItemLevel> equipment, IUpgradesManager upgrades)
        {
            var snapshot = new ArmoryStatsSnapshot { Total = new PlayerStatsHandler(), HeroOnly = new PlayerStatsHandler() };
            snapshot.HeroOnly.Init(hero, Array.Empty<ItemLevel>()); snapshot.Total.Init(hero, equipment);
            if (upgrades != null)
                foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
                {
                    var level = upgrades.GetUpgradeLevel(type); var data = upgrades.GetUpgradeData(type);
                    if (level < 0 || data == null || data.LevelsCount == 0) continue;
                    var value = data.GetLevel(Math.Min(level, data.LevelsCount - 1)).Value;
                    var stats = snapshot.Total;
                    // Same units and effects as the nine existing upgrade behaviors.
                    switch (type)
                    {
                        case UpgradeType.MorePower: stats.AttackDamageStat.AddMultiplier(value); break;
                        case UpgradeType.BaseHp: stats.MaxHPStat.AddMultiplier(value); break;
                        case UpgradeType.AttackSpeed: stats.AttackSpeedStat.AddMultiplier(value); break;
                        case UpgradeType.MoveSpeed: stats.MovementSpeedStat.AddMultiplier(value); break;
                        case UpgradeType.Shield: stats.DamageReduction.AddMultiplier(1 - value / 100f); break;
                        case UpgradeType.CritChance: stats.CritChanceStat.AddAdder((int)value); break;
                        case UpgradeType.DodgeChance: stats.DodgeChanceStat.AddAdder((int)value); break;
                        case UpgradeType.Revive: stats.RevivesStat.AddAdder((int)value); break;
                        case UpgradeType.HPRecovery: snapshot.WaveEndHealing = value; break;
                    }
                }
            return snapshot;
        }
        public static ArmoryStatsSnapshot Current(IUpgradesManager upgrades = null)
        {
            var armory = GameController.ArmoryManager;
            var snapshot = Calculate(armory.GetEquippedHeroLevel(), armory.GetEquippedItemLevels(), upgrades ?? GameController.UpgradesManager);
            snapshot.Total.ApplyEquipmentRunes(armory.GetEquippedRunes());
            return snapshot;
        }
        public string Details()
        {
            var text = new StringBuilder(1024);
            AppendHeading(text, "Combat");
            AppendNumber(text, "Attack Damage", Total.AttackDamageStat.Value);
            AppendNumber(text, "Attack Speed", Total.AttackSpeedStat.Value, "×");
            AppendNumber(text, "Crit Chance", Total.CritChanceStat.Value, "%");
            AppendNumber(text, "Critical Damage", Total.CritDamageMultiplierStat.Value, "×");
            AppendNumber(text, "Front Arrows Count", Total.FrontArrowsCountStat.Value);

            text.AppendLine();
            AppendHeading(text, "Survival");
            AppendNumber(text, "Max HP", Total.MaxHPStat.Value);
            AppendNumber(text, "Movement Speed", Total.MovementSpeedStat.Value);
            AppendNumber(text, "Dodge Chance", Total.DodgeChanceStat.Value, "%");
            AppendNumber(text, "Damage Reduction", (1f - Total.DamageReduction.Value) * 100f, "%");
            AppendNumber(text, "HP Recovery", Total.HPRecoveryStat.Value);
            AppendNumber(text, "Base wave healing", WaveEndHealing, "%");
            AppendNumber(text, "Revives", Total.RevivesStat.Value);

            text.AppendLine();
            AppendHeading(text, "Rune bonuses in combat");
            AppendNumber(text, "Wave Gold", Total.RuneGoldBonus * 100f, "%");
            AppendNumber(text, "Combat XP", Total.RuneExperienceBonus * 100f, "%");
            AppendNumber(text, "Debuff Duration", Total.RuneDebuffDurationBonus * 100f, "%");
            return text.ToString();
        }

        private static void AppendHeading(StringBuilder text, string title)
        {
            text.Append("<size=120%><b>").Append(title).AppendLine("</b></size>");
        }

        private static void AppendNumber(StringBuilder text, string label, float value, string unit = "")
        {
            text.Append(label).Append(": <b>").Append(value.ToString("0.##")).Append(unit).AppendLine("</b>");
        }
    }
}
