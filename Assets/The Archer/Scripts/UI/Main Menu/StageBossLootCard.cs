using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Localization;
using MrX.Rewards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class StageBossLootCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text bossName;
        [SerializeField] private LuckyPrizeView rowTemplate;
        [SerializeField] private CurrenciesDatabase currencies;
        [SerializeField] private Sprite experienceIcon;
        [SerializeField] private Sprite randomRuneIcon;

        private readonly List<(LuckyPrizeView View, Button Button)> rows = new();
        private readonly List<ItemData> equipmentRows = new();
        private Action<ItemData, Button> inspectEquipment;

        internal void Bind(int number, StageBossLootInfo.Encounter encounter, StageDifficulty difficulty, CultureInfo culture,
            Action<ItemData, Button> onInspectEquipment)
        {
            inspectEquipment = onInspectEquipment;
            bossName.text = Format("Boss {0} · {1}", number, MenuLanguage.Text(encounter.Boss.Name));

            int rowIndex = BindEquipmentRows(encounter.Table, difficulty, encounter.TotalWeight, culture);
            var stone = encounter.Table.GetStoneReward(difficulty);
            if (stone.ChancePercent > 0f) BindStoneRow(rowIndex++, stone, culture);

            string waveReward = MenuLanguage.Text("Wave reward");
            if (encounter.Wave.WaveDropExperience > 0)
                BindRow(rowIndex++, experienceIcon, MenuLanguage.Text("XP"),
                    $"{Quantity(encounter.Wave.WaveDropExperience, culture)} · {waveReward}", 100, culture);
            foreach (var reward in encounter.Wave.Rewards)
            {
                if (reward == null || reward.Amount <= 0) continue;
                var currency = currencies.GetCurrency(reward.CurrencyId);
                BindRow(rowIndex++, currency?.Icon, MenuLanguage.Text(currency?.Name ?? reward.CurrencyId),
                    $"{Quantity(reward.Amount, culture)} · {waveReward}", 100, culture);
            }

            int cards = encounter.ShardDrop?.GetAmount(difficulty) ?? 0;
            var shard = encounter.ShardDrop?.Shard;
            if (cards > 0 && shard?.Hero != null && GameController.ArmoryManager != null)
            {
                var targets = GameController.ArmoryManager.GetHeroCardTargets(shard.Hero, cards);
                foreach (var hero in targets)
                    BindRow(rowIndex++, hero.Shard.Icon, MenuLanguage.Text($"{hero.Name} Hero Cards"),
                        Quantity(cards, culture), 100d / targets.Count, culture);
            }

            if (encounter.Table.bonusHammers > 0)
                BindRow(rowIndex++, currencies.GetCurrency("socket_hammer")?.Icon, MenuLanguage.Text("Socket Hammer"),
                    Quantity(encounter.Table.bonusHammers, culture), 100, culture);

            if (encounter.Table.GetRandomBonusRuneQuality(difficulty, encounter.CampaignNumber) is RuneQuality quality)
            {
                // One guaranteed roll, with different odds per effect.
                if (BossChestRewards.GetRandomBonusRunes(quality).Any())
                    BindRow(rowIndex++, randomRuneIcon, MenuLanguage.Text($"{quality.DisplayName()} · Random"),
                        Quantity(1, culture), 100, culture);
            }
            else if (encounter.Table.GetFixedBonusRune(difficulty, encounter.CampaignNumber) is RuneData rune)
                BindRow(rowIndex++, rune.Icon, MenuLanguage.Text(rune.Name),
                    $"×1 · {MenuLanguage.Text(rune.TargetSlot.ToString())}", 100, culture);

            HideUnusedRows(rowIndex);
        }

        internal void BindNightmare(BossStoneReward stone, CultureInfo culture)
        {
            inspectEquipment = null;
            bossName.text = MenuLanguage.Text("Each Nightmare Boss");
            BindStoneRow(0, stone, culture);
            HideUnusedRows(1);
        }

        private int BindEquipmentRows(BossChestRewards table, StageDifficulty difficulty, double totalWeight, CultureInfo culture)
        {
            int rowIndex = 0;
            foreach (var prize in table.GetPrizes(difficulty))
            {
                if (prize == null || !prize.enabled || prize.weight <= 0f || table.dropChance <= 0f) continue;
                var armory = GameController.ArmoryManager;
                var item = armory != null ? armory.ForEquippedHero(prize.item) : prize.item;
                string name = EquipmentQualityText.ColorName(item, MenuLanguage.Text(item.ItemName));
                string detail = prize.kind == LuckyRewardKind.Fragments
                    ? Format("{0} fragments", prize.minimumAmount == prize.maximumAmount
                        ? prize.minimumAmount.ToString(culture) : $"{prize.minimumAmount}–{prize.maximumAmount}")
                    : Format("Account Lv. {0}", item.PlayerLevelThreshold + 1);
                if (item.ItemLevelCount > 0 && item.ItemLevels[0] != null)
                    detail = $"{MenuLanguage.Text(item.ItemLevels[0].ItemRarity.ToString())} · {detail}";
                detail = EquipmentQualityText.WithStars(item, detail);
                BindRow(rowIndex++, item.Icon, name, detail, table.dropChance * (prize.weight / totalWeight), culture, item);
            }
            return rowIndex;
        }

        private void BindStoneRow(int index, BossStoneReward stone, CultureInfo culture)
        {
            var database = Resources.Load<CraftingDatabase>(CraftingDatabase.ResourcePath);
            var material = database?.Material(CraftingMaterial.RefinementEssence);
            int min = stone.Quantity.Min;
            int max = stone.Quantity.Max;
            string detail = min == max ? Quantity(min, culture) : $"{Quantity(min, culture)}–{max.ToString("#,0", culture)}";
            BindRow(index, material?.icon, Format("Grade {0} Enhancement Stone", 1), detail, stone.ChancePercent, culture);
        }

        private void HideUnusedRows(int firstUnusedRow)
        {
            for (int i = firstUnusedRow; i < rows.Count; i++)
                rows[i].View.gameObject.SetActive(false);
        }

        internal void CollectEquipmentButtons(List<Button> buttons)
        {
            foreach (var (_, button) in rows)
                if (button != null && button.IsActive() && button.IsInteractable()) buttons.Add(button);
        }

        private void BindRow(int index, Sprite icon, string title, string detail, double chance, CultureInfo culture,
            ItemData equipment = null)
        {
            if (index == rows.Count)
            {
                var instance = Instantiate(rowTemplate, transform);
                var button = instance.GetComponent<Button>();
                rows.Add((instance, button));
                equipmentRows.Add(null);
                if (button != null)
                    button.onClick.AddListener(() =>
                    {
                        var selected = equipmentRows[index];
                        if (selected != null) inspectEquipment?.Invoke(selected, button);
                    });
            }
            var (row, rowButton) = rows[index];
            equipmentRows[index] = equipment;
            if (rowButton != null) rowButton.interactable = EquipmentTooltip.Supports(equipment);
            row.icon.sprite = icon;
            row.icon.enabled = icon != null;
            row.title.text = title;
            row.amount.text = detail;
            string percent = chance is > 0 and < 0.00000001
                ? "<" + 0.00000001d.ToString("0.########", culture)
                : chance.ToString("0.00######", culture);
            row.odds.text = percent + "%";
            row.gameObject.SetActive(true);
        }

        private static string Quantity(double quantity, CultureInfo culture) => $"×{quantity.ToString("#,0.##", culture)}";
        private static string Format(string key, params object[] values) => string.Format(MenuLanguage.Text(key), values);
    }
}
