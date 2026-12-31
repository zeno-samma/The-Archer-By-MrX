using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Achievements;
using MrX.Armory;
using MrX.Crafting;
using MrX.Currency;
using MrX.Pets;
using MrX.Progression;
using MrX.Quests;
using MrX.Rewards;
using MrX.UI;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    internal abstract class EconomyAssetInspector<T> : Editor where T : ScriptableObject
    {
        public sealed override void OnInspectorGUI()
        {
            if (targets.Length == 1)
            {
                using (BilingualFields.WideLabels())
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    DrawSummary((T)target);
                EditorGUILayout.Space();
            }
            BilingualFields.DrawAll(serializedObject);
        }

        protected abstract void DrawSummary(T asset);

        protected static string PriceTotal(IEnumerable<Price> prices)
        {
            var totals = new SortedDictionary<string, long>(StringComparer.Ordinal);
            int invalid = 0;
            foreach (var price in prices)
            {
                if (price == null || price.Amount < 0 || string.IsNullOrWhiteSpace(price.CurrencyId))
                {
                    invalid++;
                    continue;
                }
                totals.TryGetValue(price.CurrencyId, out long count);
                totals[price.CurrencyId] = count + price.Amount;
            }
            totals.TryGetValue("gold", out long gold);
            var other = totals.Where(pair => pair.Key != "gold" && pair.Value != 0)
                .Select(pair => $"{pair.Value:N0} {pair.Key}");
            string summary = string.Join(" + ", new[] { $"{gold:N0} vàng" }.Concat(other));
            return invalid == 0 ? summary : $"{summary} · {invalid} giá chưa hợp lệ";
        }
    }

    [CustomEditor(typeof(ArmoryDashboardDatabase)), CanEditMultipleObjects]
    internal sealed class BagExpansionCostInspector : EconomyAssetInspector<ArmoryDashboardDatabase>
    {
        internal static long ExpansionCount(ArmoryDashboardDatabase config)
        {
            long remaining = Math.Max(0L, (long)config.maximumCapacity - new ArmorySave().BagCapacity);
            return config.expansionSlots > 0 ? (remaining + config.expansionSlots - 1) / config.expansionSlots : 0;
        }

        protected override void DrawSummary(ArmoryDashboardDatabase config)
        {
            EditorGUILayout.LabelField("Bag Expansion Cost · Chi phí để mở tối đa túi", EditorStyles.boldLabel);
            var price = config.expansionPrice;
            int startingSlots = new ArmorySave().BagCapacity;
            if (config.maximumCapacity < startingSlots || config.expansionSlots <= 0 ||
                price == null || price.Amount < 0 || string.IsNullOrWhiteSpace(price.CurrencyId))
            {
                EditorGUILayout.HelpBox("Kiểm tra giới hạn túi, số ô mỗi lần mở và giá.", MessageType.Warning);
                return;
            }
            long count = ExpansionCount(config);
            EditorGUILayout.LabelField($"Từ {startingSlots} đến {config.maximumCapacity} ô", $"{count:N0} lần mở");
            string unit = price.CurrencyId == "gold" ? "vàng" : price.CurrencyId;
            EditorGUILayout.LabelField("Total Cost · Tổng chi phí", $"{price.Amount * count:N0} {unit}");
        }
    }

    [CustomEditor(typeof(AccountProgressionConfig)), CanEditMultipleObjects]
    internal sealed class AccountXpTotalInspector : EconomyAssetInspector<AccountProgressionConfig>
    {
        protected override void DrawSummary(AccountProgressionConfig config)
        {
            EditorGUILayout.LabelField("Max Account Level · Cấp tài khoản tối đa", EditorStyles.boldLabel);
            var levels = serializedObject.FindProperty("levels");
            if (levels == null || levels.arraySize == 0)
            {
                EditorGUILayout.HelpBox("Chưa cấu hình cấp tài khoản.", MessageType.Warning);
                return;
            }
            var gates = ProgressionBalanceModel.AccountGates(config, out long xp);
            EditorGUILayout.LabelField($"Từ Lv.1 đến Lv.{levels.arraySize}", $"{xp:N0} XP · 0 vàng");
            foreach (var (page, requiredXp) in gates)
                EditorGUILayout.LabelField("Mở " + page, $"{requiredXp:N0} XP");
        }
    }

    [CustomEditor(typeof(DailyQuestsDatabase)), CanEditMultipleObjects]
    internal sealed class DailyRewardTotalInspector : EconomyAssetInspector<DailyQuestsDatabase>
    {
        protected override void DrawSummary(DailyQuestsDatabase config)
        {
            EditorGUILayout.LabelField("Daily Total · Tổng thưởng cấu hình mỗi ngày", EditorStyles.boldLabel);
            var quests = (config.quests ?? new List<DailyQuestDefinition>()).Where(quest => quest != null)
                .Select(quest => quest.reward).ToArray();
            var milestones = (config.milestones ?? new List<DailyQuestMilestone>()).Where(row => row != null)
                .Select(row => row.reward).ToArray();
            EditorGUILayout.LabelField("Quests · Thưởng nhiệm vụ", PriceTotal(quests));
            EditorGUILayout.LabelField("Milestones · Thưởng mốc", PriceTotal(milestones));
            EditorGUILayout.LabelField("Total · Nhận đủ tất cả", PriceTotal(quests.Concat(milestones)));
        }
    }

    [CustomEditor(typeof(AchievementsDatabase)), CanEditMultipleObjects]
    internal sealed class AchievementRewardTotalInspector : EconomyAssetInspector<AchievementsDatabase>
    {
        protected override void DrawSummary(AchievementsDatabase config)
        {
            EditorGUILayout.LabelField("Achievement Total · Tổng thưởng thành tựu một lần", EditorStyles.boldLabel);
            var achievements = (config.achievements ?? new List<AchievementDefinition>()).Where(row => row != null).ToArray();
            EditorGUILayout.LabelField($"{achievements.Length} thành tựu cấu hình", PriceTotal(achievements.Select(row => row.reward)));
            if (!config.armory || !config.stages || config.achievements == null) return;
            foreach (string blocker in ProgressionBalanceModel.ImpossibleAchievements(config))
                EditorGUILayout.LabelField(blocker, EditorStyles.wordWrappedLabel);
        }
    }

    [CustomEditor(typeof(CraftingDatabase)), CanEditMultipleObjects]
    internal sealed class CraftingCostInspector : EconomyAssetInspector<CraftingDatabase>
    {
        protected override void DrawSummary(CraftingDatabase config)
        {
            EditorGUILayout.LabelField("Crafting Cost · Chi phí rèn mỗi công thức một lần", EditorStyles.boldLabel);
            var forge = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath);
            if (!forge || !forge.armory || forge.armory.Items == null)
            {
                EditorGUILayout.HelpBox("Không tìm thấy danh mục trang bị của Forge.", MessageType.Warning);
                return;
            }
            var recipes = forge.armory.Items.Where(item => item && item.Crafting?.IsValid() == true).ToArray();
            EditorGUILayout.LabelField($"{recipes.Length} công thức đang bật", "0 vàng");
            EditorGUILayout.LabelField("Fragments · Mảnh theo từng trang bị", $"{recipes.Sum(item => (long)item.Crafting.requiredFragments):N0}");
            foreach (var group in recipes.SelectMany(item => item.Crafting.materials).GroupBy(cost => cost.material).OrderBy(group => group.Key))
            {
                string name = config.materials?.Find(material => material != null && material.material == group.Key)?.title ?? group.Key.ToString();
                EditorGUILayout.LabelField(name, $"{group.Sum(cost => (long)cost.amount):N0}");
            }
            EditorGUILayout.LabelField("Rèn mở trang bị ở Lv.1. Xem chi phí nâng cấp tại Armory Database.", EditorStyles.wordWrappedLabel);
        }
    }

    [CustomEditor(typeof(RuneInventory)), CanEditMultipleObjects]
    internal sealed class RuneInventoryCostInspector : EconomyAssetInspector<RuneInventory>
    {
        protected override void DrawSummary(RuneInventory config)
        {
            var entries = serializedObject.FindProperty("runes");
            EditorGUILayout.LabelField("Runes · Tiến trình Rune", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Entries · Mục cấu hình", $"{entries.arraySize:N0}");
            EditorGUILayout.LabelField("Socketing · Khảm và tháo", "0 vàng");
            EditorGUILayout.LabelField("Lỗ khảm mở theo cấp trang bị. Tinh luyện chưa có chi phí cấu hình.", EditorStyles.wordWrappedLabel);
        }
    }

    [CustomEditor(typeof(PetDefinition)), CanEditMultipleObjects]
    internal sealed class PetFoodCostInspector : EconomyAssetInspector<PetDefinition>
    {
        protected override void DrawSummary(PetDefinition config)
        {
            EditorGUILayout.LabelField("Pet Care Cost · Chi phí chăm Pet", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Starting Cakes · Bánh ban đầu", $"{config.StartingCakes:N0}");
            EditorGUILayout.LabelField($"Hồi lên {PetProfileSave.FullHealth}% HP", $"{config.CakesPerFeeding:N0} bánh");
            EditorGUILayout.LabelField("Pet hiện có hồi phục bằng bánh. Chưa có cấp nâng bằng vàng.", EditorStyles.wordWrappedLabel);
        }
    }

    [CustomEditor(typeof(EquipmentChestData)), CanEditMultipleObjects]
    internal sealed class EquipmentChestCostInspector : EconomyAssetInspector<EquipmentChestData>
    {
        protected override void DrawSummary(EquipmentChestData config)
        {
            EditorGUILayout.LabelField("Chest Cost · Chi phí mở rương", EditorStyles.boldLabel);
            string unit = config.CurrencyId == "gem" ? "ngọc" : config.CurrencyId;
            EditorGUILayout.LabelField("Single / Ten · Giá mở ×1 / ×10", $"{config.SinglePrice:N0} / {config.TenPrice:N0} {unit}");
            if (!string.IsNullOrWhiteSpace(config.KeyCurrencyId))
                EditorGUILayout.LabelField("Key First · Chìa ưu tiên", config.KeyCurrencyId == "silver_chest_key" ? "Chìa Bạc" :
                    config.KeyCurrencyId == "gold_chest_key" ? "Chìa Vàng" : config.KeyCurrencyId);
            EditorGUILayout.LabelField("Rương mở lặp lại theo xác suất và bảo hiểm.", EditorStyles.wordWrappedLabel);
        }
    }
}
