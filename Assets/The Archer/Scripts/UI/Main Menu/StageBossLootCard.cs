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

namespace MrX.UI
{
    public sealed class StageBossLootCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text bossName;
        [SerializeField] private LuckyPrizeView rowTemplate;
        [SerializeField] private CurrenciesDatabase currencies;
        [SerializeField] private Sprite experienceIcon;
        [SerializeField] private Sprite randomRuneIcon;

        private readonly List<LuckyPrizeView> rows = new();

        internal void Bind(int number, StageBossLootInfo.Encounter encounter, StageDifficulty difficulty, CultureInfo culture)
        {
            bossName.text = Format("Boss {0} · {1}", number, MenuLanguage.Text(encounter.Boss.Name));

            int rowIndex = 0;
            foreach (var prize in encounter.Table.GetPrizes(difficulty))
            {
                if (prize == null || !prize.enabled || prize.weight <= 0f || encounter.Table.dropChance <= 0f) continue;
                string name = MenuLanguage.Text(prize.item.ItemName);
                string detail = prize.kind == LuckyRewardKind.Fragments
                    ? Format("{0} fragments", prize.minimumAmount == prize.maximumAmount
                        ? prize.minimumAmount.ToString(culture) : $"{prize.minimumAmount}–{prize.maximumAmount}")
                    : Format("Account Lv. {0}", prize.item.PlayerLevelThreshold + 1);
                if (prize.item.ItemLevelCount > 0 && prize.item.ItemLevels[0] != null)
                    detail = $"{MenuLanguage.Text(prize.item.ItemLevels[0].ItemRarity.ToString())} · {detail}";
                BindRow(rowIndex++, prize.item.Icon, name, detail, encounter.GetChancePercent(prize), culture);
            }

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
            if (cards > 0 && shard?.Hero != null)
                BindRow(rowIndex++, shard.Icon, MenuLanguage.Text($"{shard.Hero.Name} Hero Cards"),
                    Quantity(cards, culture), 100, culture);

            if (encounter.Table.bonusHammers > 0)
                BindRow(rowIndex++, currencies.GetCurrency("socket_hammer")?.Icon, MenuLanguage.Text("Socket Hammer"),
                    Quantity(encounter.Table.bonusHammers, culture), 100, culture);

            if (encounter.Table.GetRandomBonusRuneQuality(difficulty) is RuneQuality quality)
            {
                int runeCount = BossChestRewards.GetRandomBonusRunes(quality).Count();
                if (runeCount > 0)
                    BindRow(rowIndex++, randomRuneIcon, MenuLanguage.Text($"{quality.DisplayName()} · Random"),
                        $"×1 · {Format("1/{0} per rune", runeCount)}", 100, culture);
            }
            else if (!encounter.Table.randomBonusRuneByDifficulty && encounter.Table.bonusRune is RuneData rune)
                BindRow(rowIndex++, rune.Icon, MenuLanguage.Text(rune.Name),
                    $"×1 · {MenuLanguage.Text(rune.TargetSlot.ToString())}", 100, culture);

            HideUnusedRows(rowIndex);
        }

        internal void BindNightmare(BossStoneReward stone, CultureInfo culture)
        {
            bossName.text = MenuLanguage.Text("Each Nightmare Boss");
            BindStoneRow(0, stone, culture);
            HideUnusedRows(1);
        }

        private void BindStoneRow(int index, BossStoneReward stone, CultureInfo culture)
        {
            var database = Resources.Load<CraftingDatabase>(CraftingDatabase.ResourcePath);
            var material = database?.Material(CraftingMaterial.RefinementEssence);
            int min = stone.Quantity.Min;
            int max = stone.Quantity.Max;
            string detail = min == max ? Quantity(min, culture) : $"{Quantity(min, culture)}–{max.ToString("#,0", culture)}";
            BindRow(index, material?.icon, Format("Huyen Tinh {0}", 1), detail, stone.ChancePercent, culture);
        }

        private void HideUnusedRows(int firstUnusedRow)
        {
            for (int i = firstUnusedRow; i < rows.Count; i++)
                rows[i].gameObject.SetActive(false);
        }

        private void BindRow(int index, Sprite icon, string title, string detail, double chance, CultureInfo culture)
        {
            if (index == rows.Count) rows.Add(Instantiate(rowTemplate, transform));
            var row = rows[index];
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
