using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using MrX.Upgrades;
using UnityEditor;
using UnityEngine;
using static MrX.EditorTools.ProgressionBalanceModel;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(ArmoryDatabase), true)]
    internal sealed class ArmoryCostInspector : Editor
    {
        private bool showItems = true;
        private bool showHeroes = true;

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Repaint;
            EditorApplication.projectChanged += Repaint;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Repaint;
            EditorApplication.projectChanged -= Repaint;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.UpdateIfRequiredOrScript();
            var database = (ArmoryDatabase)target;
            var (items, equipment, emptySlots, duplicates) = ReadEquipmentCosts(serializedObject.FindProperty("items"));
            var heroes = (database.Heroes ?? Enumerable.Empty<HeroData>())
                .Select(hero => (Asset: hero, Cost: HeroBudget(hero), Shards: hero ? HeroShardBudget(hero) : 0)).ToArray();
            var heroTotal = new Budget();
            foreach (var hero in heroes) heroTotal.Add(hero.Cost);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Chi phí lên cấp tối đa", EditorStyles.boldLabel);
                ProgressionCostInspector.DrawValue($"Trang bị đã đăng ký ({items.Count})", equipment.Format());
                ProgressionCostInspector.DrawValue($"Hero ({heroes.Length})", $"{heroTotal.Format()} + {heroes.Sum(hero => (long)hero.Shards):N0} mảnh riêng");
                EditorGUILayout.HelpBox("Gán trang bị mới vào danh sách Items bên dưới để tự thêm dòng và cộng giá nâng từ cấp 1. Hero tính giá mở khóa ban đầu, các cấp nâng và mảnh yêu cầu.", MessageType.None);
                if (emptySlots > 0 || duplicates > 0)
                    EditorGUILayout.HelpBox($"Danh sách Items có {emptySlots} ô trống hoặc thiếu asset và {duplicates} mục trùng.", MessageType.Warning);

                showItems = EditorGUILayout.Foldout(showItems, $"Từng trang bị ({items.Count})", true);
                if (showItems)
                {
                    var repeatedNames = items.GroupBy(item => item.Asset.ItemName)
                        .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
                    foreach (var item in items)
                    {
                        string assetName = repeatedNames.Contains(item.Asset.ItemName) ? item.Asset.name : null;
                        ProgressionCostInspector.DrawAsset(item.Asset, item.Asset.ItemName,
                            item.Asset.ItemLevelCount, item.Cost.Format(), assetName);
                    }
                }

                showHeroes = EditorGUILayout.Foldout(showHeroes, "Từng hero", true);
                if (showHeroes)
                    foreach (var hero in heroes)
                        ProgressionCostInspector.DrawAsset(hero.Asset, hero.Asset ? hero.Asset.Name : "Thiếu hero", hero.Asset ? hero.Asset.HeroLevelCount : 0,
                            $"{hero.Cost.Format()} + {hero.Shards:N0} mảnh riêng");
            }

            if (DrawDefaultInspector()) Repaint();
        }

        internal static (List<(ItemData Asset, Budget Cost)> Rows, Budget Total, int EmptySlots, int Duplicates)
            ReadEquipmentCosts(SerializedProperty items)
        {
            var rows = new List<(ItemData, Budget)>();
            var total = new Budget();
            var seen = new HashSet<ItemData>();
            int emptySlots = 0;
            int duplicates = 0;
            for (int i = 0; i < items.arraySize; i++)
            {
                var item = items.GetArrayElementAtIndex(i).objectReferenceValue as ItemData;
                if (!item)
                {
                    emptySlots++;
                    continue;
                }
                if (!seen.Add(item))
                {
                    duplicates++;
                    continue;
                }

                var cost = ItemBudget(item, 1);
                rows.Add((item, cost));
                total.Add(cost);
            }
            return (rows, total, emptySlots, duplicates);
        }
    }

    [CustomEditor(typeof(ItemData), true)]
    internal sealed class ItemCostInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            var item = (ItemData)target;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                ProgressionCostInspector.DrawValue("Chi phí nâng từ cấp 1 đến tối đa", ItemBudget(item, 1).Format());
                if (item.ItemLevelCount > 0) EditorGUILayout.LabelField($"Cấp tối đa {item.ItemLevelCount}");
            }

            if (DrawDefaultInspector()) Repaint();
        }
    }

    [CustomEditor(typeof(UpgradesDatabase), true)]
    internal sealed class PermanentUpgradesCostInspector : Editor
    {
        private bool showUpgrades = true;

        public override void OnInspectorGUI()
        {
            var database = (UpgradesDatabase)target;
            var upgrades = Enumerable.Range(0, database.UpgradesCount)
                .Select(index => database.GetUpgrade(index))
                .Select(upgrade => (Asset: upgrade, Cost: UpgradeBudget(upgrade))).ToArray();
            var total = new Budget();
            foreach (var upgrade in upgrades) total.Add(upgrade.Cost);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                ProgressionCostInspector.DrawValue($"Chi phí lên tối đa ({upgrades.Length})", total.Format());
                if (upgrades.Any(upgrade => upgrade.Asset && upgrade.Asset.DevStartLevel >= 0))
                {
                    var authoredTotal = new Budget();
                    foreach (var upgrade in upgrades) authoredTotal.Add(UpgradeBudget(upgrade.Asset, true));
                    ProgressionCostInspector.DrawValue("Giá cấu hình của tất cả các cấp", authoredTotal.Format());
                }
                EditorGUILayout.HelpBox("Chi phí người chơi trả được tính từ cấp khởi đầu do Dev Start Level quy định.", MessageType.None);

                showUpgrades = EditorGUILayout.Foldout(showUpgrades, "Từng nâng cấp", true);
                if (showUpgrades)
                    foreach (var upgrade in upgrades)
                        ProgressionCostInspector.DrawAsset(upgrade.Asset, upgrade.Asset ? upgrade.Asset.Title : "Thiếu nâng cấp",
                            upgrade.Asset ? upgrade.Asset.LevelsCount : 0, upgrade.Cost.Format());
            }

            if (DrawDefaultInspector()) Repaint();
        }
    }

    [CustomEditor(typeof(UpgradeData), true)]
    internal sealed class PermanentUpgradeCostInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            var upgrade = (UpgradeData)target;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                ProgressionCostInspector.DrawValue("Chi phí người chơi trả để lên tối đa", UpgradeBudget(upgrade).Format());
                if (upgrade.DevStartLevel >= 0)
                    ProgressionCostInspector.DrawValue("Giá cấu hình của tất cả các cấp", UpgradeBudget(upgrade, true).Format());
                if (upgrade.LevelsCount > 0)
                    EditorGUILayout.LabelField($"Cấp khởi đầu {Math.Max(0L, (long)upgrade.DevStartLevel + 1)} · Cấp tối đa {upgrade.LevelsCount}");
            }

            if (DrawDefaultInspector()) Repaint();
        }
    }

    internal static class ProgressionCostInspector
    {
        internal static void DrawHero(HeroData hero)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                bool unlocked = hero.IsDefaultHero || hero.IsUnlockedByDefault;
                var upgrade = HeroUpgradeBudget(hero);
                int shards = HeroShardBudget(hero);
                EditorGUILayout.LabelField("Chi phí hero lên cấp tối đa", EditorStyles.boldLabel);
                DrawValue("Mở khóa ban đầu", unlocked ? "Đã mở sẵn" : HeroUnlockBudget(hero).Format());
                DrawValue("Nâng từ cấp 1", $"{upgrade.Format()} + {shards:N0} mảnh riêng");
                if (!unlocked) DrawValue("Mở khóa và nâng tối đa", $"{HeroBudget(hero).Format()} + {shards:N0} mảnh riêng");
                if (hero.HeroLevelCount > 0) EditorGUILayout.LabelField($"Cấp tối đa {hero.HeroLevelCount}");
            }
        }

        internal static void DrawValue(string label, string value)
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(value, EditorStyles.wordWrappedLabel);
        }

        internal static void DrawAsset(UnityEngine.Object asset, string title, int maxLevel, string value, string assetName = null)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (asset && string.IsNullOrWhiteSpace(title)) title = asset.name;
                    EditorGUILayout.LabelField(maxLevel > 0 ? $"{title} · Cấp {maxLevel}" : title, EditorStyles.boldLabel);
                    if (asset && GUILayout.Button("Mở", EditorStyles.miniButton, GUILayout.Width(42)))
                        Selection.activeObject = asset;
                }
                if (assetName != null) EditorGUILayout.LabelField(assetName, EditorStyles.miniLabel);
                EditorGUILayout.LabelField(value, EditorStyles.wordWrappedLabel);
            }
        }
    }
}
