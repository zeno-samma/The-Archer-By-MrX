using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Abilities;
using MrX.Armory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquippedItemLevelRow : MonoBehaviour, ISelectHandler
    {
        private static readonly StatType[] StatTypes = (StatType[])Enum.GetValues(typeof(StatType));

        [SerializeField] private TMP_Text levelText, statsText, abilitiesText;
        [SerializeField] private GameObject currentIndicator;
        [SerializeField] private Selectable focusTarget;

        private Action<RectTransform> reveal;
        internal Selectable FocusTarget => focusTarget;

        internal void Bind(int index, int current, ItemLevel data, ItemLevel previous,
            AbilitiesDatabase abilities, Action<RectTransform> onSelect, bool enhancement = false)
        {
            reveal = onSelect;
            bool isCurrent = index == current;
            string state = isCurrent ? "Current" : "Next level";
            levelText.text = enhancement ? $"+{index} · {state}" : $"Lv. {index + 1} · {state}";
            if (currentIndicator != null) currentIndicator.SetActive(isCurrent);
            bool hasData = data?.Stats != null;
            abilitiesText.gameObject.SetActive(hasData);
            if (!hasData)
            {
                statsText.text = "Level data unavailable";
                abilitiesText.text = string.Empty;
                return;
            }

            statsText.text = DescribeStats(data, previous);
            abilitiesText.text = isCurrent ? DescribeCurrentAbilities(data, abilities) :
                DescribeNextAbilities(data, previous, abilities);
        }

        internal void BindMaxLevel(Action<RectTransform> onSelect)
        {
            reveal = onSelect;
            if (currentIndicator != null) currentIndicator.SetActive(false);
            levelText.text = "Next level";
            statsText.text = "This item is already at max level.";
            abilitiesText.text = string.Empty;
            abilitiesText.gameObject.SetActive(false);
        }

        public void OnSelect(BaseEventData eventData) => reveal?.Invoke((RectTransform)transform);

        private static string DescribeStats(ItemLevel data, ItemLevel previous)
        {
            var lines = new List<string>(StatTypes.Length);
            foreach (var type in StatTypes)
            {
                var stat = GetVisibleStat(data, type);
                var earlier = GetVisibleStat(previous, type);
                if (stat == null && earlier == null) continue;
                float amount = data.GetStatValue(type);
                float? delta = previous == null ? null : amount - previous.GetStatValue(type);
                lines.Add(FormatStat(type, amount, delta, stat, earlier));
            }
            return lines.Count == 0 ? "No listed stats" : string.Join("\n", lines);
        }

        private static EquipmentStatData GetVisibleStat(ItemLevel level, StatType type) =>
            level?.Stats?.Find(stat => stat != null && stat.StatType == type && stat.IsVisibleOnUI);

        private static string FormatStat(StatType type, float amount, float? delta, EquipmentStatData stat, EquipmentStatData previous)
        {
            string label = type switch
            {
                StatType.Damage => "ATK",
                StatType.PhysicalAttackPercent => "Physical Attack Bonus",
                StatType.HP => "HP",
                StatType.AttackSpeed => "ATK Speed",
                StatType.MovementSpeed => EquipmentDetailBody.StatName(type),
                StatType.HPRecovery => "HP Recovery",
                StatType.CriticalChance => "CRIT Rate",
                StatType.DamageReduction => "Damage Taken",
                StatType.Accuracy => "Accuracy",
                StatType.LifeRegeneration => "HP Recovery per second",
                StatType.StaminaRecoveryPerFiveSeconds => "Stamina Recovery every 5 seconds",
                StatType.DodgeRating => "Dodge Rating",
                StatType.FireResistance => "Fire Resistance",
                StatType.ColdResistance => "Cold Resistance",
                StatType.PoisonResistance => "Poison Resistance",
                StatType.LightningResistance => "Lightning Resistance",
                StatType.PhysicalResistance => "Physical Resistance",
                _ => EquipmentDetailBody.StatName(type, previous?.RecoveryIntervalSeconds ?? stat?.RecoveryIntervalSeconds ?? 0,
                    stat?.RecoveryIntervalSeconds ?? 0)
            };

            string total = $"{label} {EquipmentDetailBody.FormatEquipmentStat(type, amount)}";
            bool differentPeriods = EquipmentStatData.IsPeriodicRecovery(type) && stat != null && previous != null &&
                stat.RecoveryIntervalSeconds != previous.RecoveryIntervalSeconds;
            return !differentPeriods && delta.HasValue && EquipmentStatData.WholeUnits(type, delta.Value) != 0f
                ? $"{total} ({EquipmentDetailBody.FormatEquipmentStat(type, delta.Value, signed: true, isDelta: true)})"
                : total;
        }

        private static string DescribeCurrentAbilities(ItemLevel level, AbilitiesDatabase abilities)
        {
            var skills = GetAbilities(level);
            if (skills.Length == 0) return "No ability at this level";
            var lines = new List<string> { "Active abilities" };
            AppendAbilities(lines, skills, abilities, true);
            return string.Join("\n", lines);
        }

        private static string DescribeNextAbilities(ItemLevel next, ItemLevel previous, AbilitiesDatabase abilities)
        {
            var currentSkills = GetAbilities(previous);
            var nextSkills = GetAbilities(next);
            var unlocked = nextSkills.Except(currentSkills).ToArray();
            var retained = nextSkills.Intersect(currentSkills).ToArray();
            var removed = currentSkills.Except(nextSkills).ToArray();

            var lines = new List<string>();
            lines.Add(unlocked.Length == 0 ? "No new ability at the next level" : "Unlocked at next level");
            AppendAbilities(lines, unlocked, abilities, true);
            if (retained.Length > 0)
            {
                lines.Add("Retained at next level");
                AppendAbilities(lines, retained, abilities, true);
            }
            if (removed.Length > 0)
            {
                lines.Add("Lost on upgrade");
                AppendAbilities(lines, removed, abilities, false);
            }
            return string.Join("\n", lines);
        }

        private static AbilityType[] GetAbilities(ItemLevel level) =>
            level?.AttachedAbilities?.Distinct().ToArray() ?? Array.Empty<AbilityType>();

        private static void AppendAbilities(List<string> lines, AbilityType[] types,
            AbilitiesDatabase abilities, bool includeDescription)
        {
            foreach (var type in types)
            {
                var ability = abilities?.GetAbility(type);
                lines.Add(string.IsNullOrWhiteSpace(ability?.Title) ? type.ToString() : ability.Title);
                if (includeDescription && !string.IsNullOrWhiteSpace(ability?.Description)) lines.Add(ability.Description);
            }
        }
    }
}
