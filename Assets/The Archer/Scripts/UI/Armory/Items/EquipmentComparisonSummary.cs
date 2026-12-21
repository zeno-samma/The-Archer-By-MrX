using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed partial class EquipmentComparisonPopup
    {
        [Header("Swap overview")]
        [SerializeField] private GameObject summary, unavailable, availableArt, blockedArt;
        [SerializeField] private Button detailsButton, summaryClose, replaceButton, backButton;
        [SerializeField] private TMP_Text restriction, heading, statsHeading, setHeading, detailsLabel;
        [SerializeField] private ComparisonItem currentCard, bagCard;
        [SerializeField] private ScrollRect statScroll;
        [SerializeField] private EquipmentComparisonLine statTemplate, firstSet, secondSet;

        [Serializable]
        private class ComparisonItem
        {
            public Image frame, icon;
            public TMP_Text name, enhancement, quality, caption;

            public void Show(ItemData item, ItemSaveData save, ItemLevel level, ArmoryManager armory, string label)
            {
                caption.text = label;
                name.text = MenuLanguage.Text(item.ItemName);
                enhancement.text = $"+{save.Level}";
                var tier = item.EquipmentSet != null ? item.EquipmentSet.Tier : save.Level + 1;
                quality.text = MenuLanguage.Text(level.ItemRarity.ToString()) + " · " +
                    string.Format(MenuLanguage.Text("Level {0}"), tier);
                icon.overrideSprite = item.Icon;
                var rarity = armory.GetItemRarityData(level.ItemRarity);
                frame.overrideSprite = rarity?.NarrowBorderBackground ?? rarity?.WideBorderBackground;
            }
        }

        private readonly List<EquipmentComparisonLine> lines = new();
        private int used;
        private static string Local(string vi, string en) => MenuLanguage.Code == "vi" ? vi : MenuLanguage.Text(en);

        private void SwitchDetails(bool show)
        {
            summary.SetActive(!show);
            panel.gameObject.SetActive(show);
            if (show) Refresh();
            if (!isActiveAndEnabled) return;
            var scroll = show ? comparisonScroll : statScroll;
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            var focus = show ? backButton : replaceButton.interactable ? replaceButton : detailsButton;
            EventSystem.current?.SetSelectedGameObject(focus.gameObject);
        }

        private void RefreshSummary(ItemData current, ItemLevel before, ItemLevel after, string reason)
        {
            heading.text = Local("SO SÁNH TRANG BỊ", "Compare equipment");
            statsHeading.text = candidate.ItemType == ItemType.Weapon
                ? Local("Chỉ số khi đổi vũ khí", "Weapon stat changes") : Local("Chỉ số khi thay thế", "Stat changes");
            setHeading.text = Local("Thay đổi bộ trang bị", "Set bonus changes");
            var from = current.EquipmentSet;
            var to = candidate.EquipmentSet;
            detailsLabel.text = from || to ? Local("Xem cả bộ", "View set details") : Local("Xem chi tiết", "View details");
            currentCard.Show(current, equippedSave, before, armory, Local("ĐANG MẶC", "Equipped"));
            bagCard.Show(candidate, owned, after, armory, Local("TRONG TÚI", "In your bag"));
            var allowed = equipButton.interactable;
            unavailable.SetActive(!allowed);
            restriction.text = reason != null && reason.StartsWith("Account Lv. ", StringComparison.Ordinal)
                ? Local($"Cần tài khoản cấp {(long)candidate.PlayerLevelThreshold + 1} để thay thế", reason)
                : reason == null ? "" : MenuLanguage.Text(reason);
            replaceButton.interactable = allowed;
            availableArt.SetActive(allowed);
            blockedArt.SetActive(!allowed);

            used = 0;
            ShowSet(firstSet, from ?? to);
            ShowSet(secondSet, from && from != to ? to : null);
            if (!from && !to) firstSet.Bind(Local("Không thuộc bộ", "No set"), "—", "→", "—", 0);
            BindStats(before, after);
            for (int i = used; i < lines.Count; ++i) lines[i].gameObject.SetActive(false);
            if (!allowed && EventSystem.current?.currentSelectedGameObject == replaceButton.gameObject)
                EventSystem.current.SetSelectedGameObject(detailsButton.gameObject);
        }

        private EquipmentComparisonLine NextLine()
        {
            if (lines.Count == 0) lines.Add(statTemplate);
            if (used == lines.Count) lines.Add(Instantiate(statTemplate, statScroll.content, false));
            return lines[used++];
        }

        private void ShowSet(EquipmentComparisonLine row, EquipmentSetData set)
        {
            if (!set) { row.gameObject.SetActive(false); return; }
            int count = armory.GetEquippedSetPieceCount(set);
            int projected = count;
            foreach (var piece in set.Pieces)
            {
                if (!piece || piece.RuneTargetSlot != candidate.RuneTargetSlot) continue;
                if (piece.Id == equippedSave.Id) projected--;
                if (piece.Id == owned.Id) projected++;
            }
            string setName = MenuLanguage.Text(set.DisplayName);
            if (setName.StartsWith("Bộ ", StringComparison.Ordinal)) setName = setName.Substring(3);
            row.Bind(setName, $"{count}/{set.Pieces.Count}", "→", $"{projected}/{set.Pieces.Count}", projected-count);
            foreach (var bonus in set.SetBonuses)
            {
                if (bonus.IsActive(count) == bonus.IsActive(projected)) continue;
                bool added = bonus.IsActive(projected);
                string value = bonus.Amount.ToString("0.###") + (EquipmentStatData.UsesPercentUnits(bonus.StatType) ? "%" : "");
                NextLine().Bind(Local("Bộ · ", "Set · ") + EquipmentDetailBody.StatName(bonus.StatType, bonus.RecoveryIntervalSeconds),
                    added ? "—" : value, added ? value : "—", added ? Local("Thêm","Gain") : Local("Mất","Loss"), added ? 1 : -1);
            }
        }

        private void BindStats(ItemLevel before, ItemLevel after)
        {
            var types = new List<(StatType type, int period)>();
            void Add(StatType type, int period)
            {
                var key = (type, EquipmentStatData.IsPeriodicRecovery(type) ? period : 0);
                if (!types.Contains(key)) types.Add(key);
            }
            foreach (var level in new[]{before,after})
            {
                foreach (var stat in level.FixedStats)
                    if (stat is { IsVisibleOnUI:true }) Add(stat.StatType,stat.RecoveryIntervalSeconds);
                if (level.Stats == null) continue;
                foreach (var stat in level.Stats)
                    if (stat is { IsVisibleOnUI:true }) Add(stat.StatType,stat.RecoveryIntervalSeconds);
            }
            void AttackRange(StatType min, StatType max, string label)
            {
                if (!types.Contains((min,0)) || !types.Contains((max,0))) return;
                float low = before.GetCombatStatValue(min), high = before.GetCombatStatValue(max);
                float lowAfter = after.GetCombatStatValue(min), highAfter = after.GetCombatStatValue(max);
                float delta = lowAfter-low;
                if (!Mathf.Approximately(delta, highAfter-high)) return;
                types.Remove((min,0));
                types.Remove((max,0));
                NextLine().Bind(label,$"{low:0}–{high:0}",$"{lowAfter:0}–{highAfter:0}",delta.ToString("+0;-0;—"),delta);
            }
            AttackRange(StatType.BasePhysicalAttackMin,StatType.BasePhysicalAttackMax,Local("Ngoại công","Physical attack"));
            AttackRange(StatType.BaseMagicAttackMin,StatType.BaseMagicAttackMax,Local("Nội công","Magic attack"));

            foreach (var (type,period) in types)
            {
                float Read(ItemLevel level)
                {
                    if (period == 0) return level.GetCombatStatValue(type);
                    float sum = 0;
                    foreach(var stat in level.FixedStats)
                        if(stat != null && stat.StatType == type && stat.RecoveryIntervalSeconds == period) sum += stat.Value;
                    if (level.Stats != null)
                        foreach(var stat in level.Stats)
                            if(stat != null && stat.StatType == type && stat.RecoveryIntervalSeconds == period) sum += stat.Value;
                    return sum;
                }
                var previous = Read(before);
                var next = Read(after);
                var delta = EquipmentStatData.ToDisplayUnits(type,next)-EquipmentStatData.ToDisplayUnits(type,previous);
                var change = delta == 0 ? "—" : EquipmentDetailBody.FormatEquipmentStat(type,
                    EquipmentStatData.FromWholeUnits(type,delta),signed:true,isDelta:true);
                string name = EquipmentDetailBody.StatName(type,period).Replace(" (%)","");
                NextLine().Bind(name,EquipmentDetailBody.FormatEquipmentStat(type,previous),
                    EquipmentDetailBody.FormatEquipmentStat(type,next),change,type==StatType.DamageReduction ? -delta : delta);
            }
            if (used==0) NextLine().Bind(Local("Không có chỉ số","No stats"),"—","—","—",0);
        }
    }
}
