using System;
using System.Collections.Generic;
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
        [SerializeField] private TMP_Text levelText, statsText, abilitiesText;
        [SerializeField] private GameObject currentIndicator;
        [SerializeField] private Selectable focusTarget;

        private Action<RectTransform> reveal;
        internal Selectable FocusTarget => focusTarget;

        internal void Bind(int index, int current, ItemLevel data, AbilitiesDatabase abilities, Action<RectTransform> onSelect)
        {
            reveal = onSelect;
            string state = index == current ? "Current" : index > current ? "Upcoming" : "Previous";
            levelText.text = $"Lv. {index + 1} · {state}";
            if (currentIndicator != null) currentIndicator.SetActive(index == current);
            if (data == null)
            {
                statsText.text = "Level data unavailable";
                abilitiesText.text = string.Empty;
                return;
            }

            var stats = new List<string>();
            if (data.Stats != null)
                foreach (var stat in data.Stats)
                    if (stat != null && stat.IsVisibleOnUI) stats.Add(FormatStat(stat));
            statsText.text = stats.Count == 0 ? "No listed stats" : string.Join("\n", stats);

            var skills = new List<string>();
            if (data.AttachedAbilities != null)
                foreach (var type in data.AttachedAbilities)
                {
                    var ability = abilities?.GetAbility(type);
                    string title = string.IsNullOrWhiteSpace(ability?.Title) ? type.ToString() : ability.Title;
                    skills.Add(string.IsNullOrWhiteSpace(ability?.Description) ? title : $"{title}\n{ability.Description}");
                }
            abilitiesText.text = skills.Count == 0 ? "No ability at this level" : string.Join("\n", skills);
        }

        public void OnSelect(BaseEventData eventData) => reveal?.Invoke((RectTransform)transform);

        internal static string FormatStat(StatData stat) => stat.StatType switch
        {
            StatType.Damage => $"ATK {stat.Value:0.##}",
            StatType.HP => $"HP {stat.Value:0.##}",
            StatType.AttackSpeed => $"ATK Speed {stat.Value:0.##}x",
            StatType.MovementSpeed => $"Move Speed {stat.Value:0.##}x",
            StatType.HPRecovery => $"HP Recovery {stat.Value:0.##}",
            StatType.CriticalChance => $"CRIT Rate {stat.Value:0.##}%",
            StatType.DamageReduction => $"Damage Taken {stat.Value:0.##}x",
            _ => $"{stat.StatType} {stat.Value:0.##}"
        };
    }
}
