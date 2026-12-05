using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using MrX.Upgrades;
using UnityEditor;
using UnityEditorInternal;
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
                ProgressionCostInspector.DrawValue($"Hero ({heroes.Length})", $"{heroTotal.Format()} + {heroes.Sum(hero => (long)hero.Shards):N0} thẻ hero");
                EditorGUILayout.HelpBox("Gán trang bị mới vào danh sách Items bên dưới để tự thêm dòng và cộng giá nâng từ cấp 1. Hero tính giá mở khóa ban đầu, các cấp nâng và thẻ yêu cầu.", MessageType.None);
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
                            $"{hero.Cost.Format()} + {hero.Shards:N0} thẻ hero");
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
        private static readonly GUIContent AllowedHeroClassesLabel = new("Lớp hero được sử dụng",
            "Thêm các lớp được phép trang bị. Để trống nếu món đồ dùng chung.");
        private static readonly GUIContent InitialStatsLabel = new("Chỉ số cơ bản chịu cường hóa (+0)");
        private static readonly GUIContent FixedStatsLabel = new("Chỉ số cơ bản",
            "Các chỉ số ở đây giữ nguyên khi cường hóa. Đánh dấu Quay để trang bị nhận một giá trị từ Min–Max khi mở khóa.");
        private static readonly GUIContent FixedStatRollLabel = new("Quay",
            "Nhận một giá trị trong khoảng Min–Max khi nhận trang bị. Tấn công ngoại và nội luôn dùng khoảng.");
        private static readonly GUIContent TierStatGrowthLabel = new("Mức tăng theo cấp",
            "Mức thay đổi của hai đầu khoảng so với chỉ số ban đầu. Phần chỉ số cộng khi cường hóa bên dưới được tính thêm sau đó.");
        private static readonly GUIContent EnhancementStatsLabel = new("Chỉ số cộng khi cường hóa",
            "Cộng các dòng theo thứ tự từ cấp +0 đến cấp hiện tại. Cộng số thêm trực tiếp vào giá trị đang có. Cộng % tính trên giá trị đang có tại thời điểm áp dụng.");
        private static readonly GUIContent MilestoneStatsLabel = new("Thưởng mốc cường hóa",
            "Thưởng này bắt đầu có hiệu lực ở cấp đang mở và được giữ ở các cấp sau.");
        private static readonly GUIContent PerLevelStatsLabel = new("Chỉ số tăng mỗi cấp",
            "Mức cộng được nhân với cấp cường hóa. Ví dụ +10% mỗi cấp thành +40% của chỉ số gốc tại +4.");
        private static readonly GUIContent AttachedAbilitiesLabel = new("Attached Abilities",
            "Kỹ năng có hiệu lực khi đang đeo trang bị ở cấp cường hóa này. Đặt cấp kỹ năng từ 1 trở lên.");
        private static readonly GUIContent LegacyAbilitiesLabel = new("Attached Abilities (dữ liệu cũ)",
            "Kỹ năng đã nhập từ trước được tính là cấp 1. Có thể chuyển sang danh sách Attached Abilities ở trên để đặt cấp.");

        private ReorderableList fixedStatsList;
        private ReorderableList initialStatsList;
        private int previewLevel = 1;
        private bool showEnhancementPreview;

        public override void OnInspectorGUI()
        {
            var item = (ItemData)target;
            serializedObject.UpdateIfRequiredOrScript();
            var baseStats = serializedObject.FindProperty("baseStats");

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                ProgressionCostInspector.DrawValue("Chi phí cường hóa từ +0 đến tối đa", ItemBudget(item, 1).Format());
                if (item.ItemLevelCount > 0) EditorGUILayout.LabelField($"Cường hóa tối đa +{item.ItemLevelCount - 1}");
            }

            EditorGUILayout.PropertyField(serializedObject.FindProperty("allowedHeroClasses"), AllowedHeroClassesLabel, true);
            DrawFixedEquipmentStats(serializedObject.FindProperty("fixedStats"));
            if (baseStats != null)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    EditorGUILayout.PropertyField(baseStats, InitialStatsLabel);
            }
            else if (item.UsesInitialEquipmentStats)
                DrawInitialEquipmentStats(serializedObject.FindProperty("initialEquipmentStats"));

            bool usePerLevelGrowth = DrawPerLevelGrowth();
            DrawItemProperties(baseStats?.FindPropertyRelative("enabled").boolValue == true, item.UsesInitialEquipmentStats,
                usePerLevelGrowth);
            if (serializedObject.ApplyModifiedProperties()) Repaint();
            if (item.UsesPerLevelEnhancementStats && item.ItemLevelCount > 1) DrawEnhancementPreview(item);
        }

        private bool DrawPerLevelGrowth()
        {
            using var section = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Tăng đều mỗi cấp", EditorStyles.boldLabel);
            var enabled = serializedObject.FindProperty("usePerLevelEnhancementStats");
            EditorGUILayout.PropertyField(enabled, new GUIContent("Dùng quy tắc tăng đều"));
            if (enabled.boolValue)
            {
                EditorGUILayout.LabelField("Dùng chỉ số gốc +0. Phần tăng theo % tính từ chỉ số gốc. Thưởng riêng được đặt ở mốc tương ứng bên dưới.",
                    EditorStyles.wordWrappedMiniLabel);
                DrawEnhancementStats(serializedObject.FindProperty("perLevelEnhancementStats"), PerLevelStatsLabel);
            }
            return enabled.boolValue;
        }

        private void DrawEnhancementPreview(ItemData item)
        {
            using var section = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            showEnhancementPreview = EditorGUILayout.Foldout(showEnhancementPreview, "Xem trước chỉ số theo cấp", true);
            if (!showEnhancementPreview) return;

            previewLevel = EditorGUILayout.IntSlider("Cấp xem trước", Mathf.Clamp(previewLevel, 0, item.ItemLevelCount - 1),
                0, item.ItemLevelCount - 1);
            var stats = item.GetItemLevel(previewLevel)?.Stats;
            if (stats == null) return;
            foreach (var stat in stats)
            {
                if (stat == null || !stat.IsVisibleOnUI) continue;
                float min = EquipmentStatData.WholeUnits(stat.StatType, stat.MinValue);
                float max = EquipmentStatData.WholeUnits(stat.StatType, stat.MaxValue);
                string unit = EquipmentStatData.UsesPercentUnits(stat.StatType) ? "%" : string.Empty;
                EditorGUILayout.LabelField(EquipmentStatLabels.Name(stat.StatType),
                    min == max ? $"{max:0}{unit}" : $"{min:0}{unit}–{max:0}{unit}");
            }
        }

        private void DrawFixedEquipmentStats(SerializedProperty stats)
        {
            fixedStatsList ??= new ReorderableList(serializedObject, stats, true, true, true, true)
            {
                elementHeight = EditorGUIUtility.singleLineHeight + 4f,
                drawHeaderCallback = row =>
                {
                    var columns = new StatRangeColumns(row, leftPadding: 16f, rightPadding: 5f, withRoll: true);
                    EditorGUI.LabelField(columns.Type, "Chỉ số", EditorStyles.miniBoldLabel);
                    EditorGUI.LabelField(columns.Roll, FixedStatRollLabel, EditorStyles.miniBoldLabel);
                    EditorGUI.LabelField(columns.Min, "Giá trị / Min", EditorStyles.miniBoldLabel);
                    EditorGUI.LabelField(columns.Max, "Max", EditorStyles.miniBoldLabel);
                    EditorGUI.LabelField(columns.Visible, "UI", EditorStyles.miniBoldLabel);
                },
                drawElementCallback = (row, index, _, _) =>
                {
                    var stat = fixedStatsList.serializedProperty.GetArrayElementAtIndex(index);
                    var columns = new StatRangeColumns(row, withRoll: true);
                    var typeProperty = stat.FindPropertyRelative("statType");
                    var type = (StatType)typeProperty.intValue;
                    var selected = EquipmentStatLabels.DrawType(columns.Type, GUIContent.none, typeProperty, fixedStat: true);
                    if (selected != type) SetFixedStatDefaults(stat, selected);

                    var hasRollRange = stat.FindPropertyRelative("hasRollRange");
                    bool isAttack = FixedEquipmentStat.IsAttackRange(selected);
                    if (isAttack)
                        using (new EditorGUI.DisabledScope(true))
                            EditorGUI.Toggle(columns.Roll, true);
                    else
                    {
                        EditorGUI.BeginChangeCheck();
                        EditorGUI.PropertyField(columns.Roll, hasRollRange, GUIContent.none);
                        if (EditorGUI.EndChangeCheck() && hasRollRange.boolValue)
                        {
                            float scalar = stat.FindPropertyRelative("value").floatValue;
                            if (!float.IsFinite(scalar)) scalar = ItemLevel.IsEnhancementMultiplier(selected) ? 1f : 0f;
                            if (ItemLevel.IsEnhancementMultiplier(selected)) scalar = Mathf.Max(0f, scalar);
                            stat.FindPropertyRelative("min").floatValue = scalar;
                            stat.FindPropertyRelative("max").floatValue = scalar;
                        }
                    }

                    if (isAttack || hasRollRange.boolValue)
                        DrawFixedStatRange(columns.Min, columns.Max, stat, selected);
                    else
                    {
                        var value = stat.FindPropertyRelative("value");
                        var valueRect = columns.Min;
                        valueRect.xMax = columns.Max.xMax;
                        float units = EquipmentStatDataDrawer.ReadWholeUnits(value, selected);
                        EditorGUI.BeginChangeCheck();
                        int modified = EquipmentStatDataDrawer.DrawWholeUnitField(valueRect, GUIContent.none, selected, units);
                        if (EditorGUI.EndChangeCheck())
                            value.floatValue = EquipmentStatData.FromWholeUnits(selected, modified);
                    }
                    EditorGUI.PropertyField(columns.Visible, stat.FindPropertyRelative("isVisibleOnUI"), GUIContent.none);
                },
                onCanAddCallback = list => GetUnusedStat(list.serializedProperty, EquipmentStatLabels.FixedTypes).HasValue,
                onAddCallback = AddFixedStat
            };
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(FixedStatsLabel, EditorStyles.boldLabel);
                fixedStatsList.DoLayoutList();
            }
        }

        private static void AddFixedStat(ReorderableList list)
        {
            var stats = list.serializedProperty;
            var availableType = GetUnusedStat(stats, EquipmentStatLabels.FixedTypes);
            if (!availableType.HasValue) return;
            int index = stats.arraySize;
            ReorderableList.defaultBehaviours.DoAddButton(list);
            var stat = stats.GetArrayElementAtIndex(index);
            stat.FindPropertyRelative("statType").intValue = (int)availableType.Value;
            SetFixedStatDefaults(stat, availableType.Value);
            stat.FindPropertyRelative("rollId").stringValue = Guid.NewGuid().ToString("N");
            stat.FindPropertyRelative("isVisibleOnUI").boolValue = true;
        }

        private static void SetFixedStatDefaults(SerializedProperty stat, StatType type)
        {
            float initial = ItemLevel.IsEnhancementMultiplier(type) ? 1f : 0f;
            stat.FindPropertyRelative("value").floatValue = initial;
            stat.FindPropertyRelative("min").floatValue = initial;
            stat.FindPropertyRelative("max").floatValue = initial;
            stat.FindPropertyRelative("hasRollRange").boolValue = FixedEquipmentStat.IsAttackRange(type);
        }

        private static void DrawFixedStatRange(Rect minRect, Rect maxRect, SerializedProperty stat, StatType type)
        {
            if (FixedEquipmentStat.IsAttackRange(type) || ItemLevel.IsEnhancementMultiplier(type))
            {
                WeaponBaseStatsDrawer.DrawNonnegativeRange(minRect, maxRect, stat, type);
                return;
            }

            var minProperty = stat.FindPropertyRelative("min");
            var maxProperty = stat.FindPropertyRelative("max");
            float min = EquipmentStatDataDrawer.ReadWholeUnits(minProperty, type);
            float max = EquipmentStatDataDrawer.ReadWholeUnits(maxProperty, type);

            EditorGUI.BeginChangeCheck();
            int editedMin = EquipmentStatDataDrawer.DrawWholeUnitField(minRect, GUIContent.none, type, min);
            bool minChanged = EditorGUI.EndChangeCheck();
            EditorGUI.BeginChangeCheck();
            int editedMax = EquipmentStatDataDrawer.DrawWholeUnitField(maxRect, GUIContent.none, type, max);
            bool maxChanged = EditorGUI.EndChangeCheck();
            if (!minChanged && !maxChanged) return;

            if (minChanged)
            {
                min = editedMin;
                max = Mathf.Max(min, maxChanged ? editedMax : max);
            }
            else
            {
                max = editedMax;
                min = Mathf.Min(min, max);
            }
            minProperty.floatValue = EquipmentStatData.FromWholeUnits(type, min);
            maxProperty.floatValue = EquipmentStatData.FromWholeUnits(type, max);
        }

        private void DrawInitialEquipmentStats(SerializedProperty stats)
        {
            initialStatsList ??= new ReorderableList(serializedObject, stats, true, true, true, true)
            {
                elementHeight = EditorGUIUtility.singleLineHeight + 4f,
                drawHeaderCallback = row =>
                {
                    var columns = new StatRangeColumns(row, leftPadding: 16f, rightPadding: 5f);
                    EditorGUI.LabelField(columns.Type, "Chỉ số", EditorStyles.miniBoldLabel);
                    EditorGUI.LabelField(columns.Min, "Min", EditorStyles.miniBoldLabel);
                    EditorGUI.LabelField(columns.Max, "Max", EditorStyles.miniBoldLabel);
                    EditorGUI.LabelField(columns.Visible, "UI", EditorStyles.miniBoldLabel);
                },
                drawElementCallback = (row, index, _, _) =>
                {
                    var stat = initialStatsList.serializedProperty.GetArrayElementAtIndex(index);
                    var columns = new StatRangeColumns(row);
                    EquipmentStatLabels.DrawType(columns.Type, GUIContent.none, stat.FindPropertyRelative("statType"));
                    EquipmentStatDataDrawer.DrawRange(stat, columns.Min, columns.Max, GUIContent.none, GUIContent.none,
                        updateFallback: true);
                    EditorGUI.PropertyField(columns.Visible, stat.FindPropertyRelative("isVisibleOnUI"), GUIContent.none);
                },
                onCanAddCallback = list => GetUnusedStat(list.serializedProperty, EquipmentStatLabels.EnhancementTypes).HasValue,
                onAddCallback = AddInitialStat
            };

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(InitialStatsLabel, EditorStyles.boldLabel);
                initialStatsList.DoLayoutList();
            }
        }

        private static StatType? GetUnusedStat(SerializedProperty stats, IReadOnlyList<StatType> availableTypes)
        {
            foreach (StatType type in availableTypes)
            {
                bool used = false;
                for (int i = 0; i < stats.arraySize && !used; i++)
                    used = stats.GetArrayElementAtIndex(i).FindPropertyRelative("statType").intValue == (int)type;
                if (!used) return type;
            }
            return null;
        }

        private static void AddInitialStat(ReorderableList list)
        {
            var stats = list.serializedProperty;
            var availableType = GetUnusedStat(stats, EquipmentStatLabels.EnhancementTypes);
            if (!availableType.HasValue) return;
            var type = availableType.Value;
            int index = stats.arraySize;
            ReorderableList.defaultBehaviours.DoAddButton(list);
            var stat = stats.GetArrayElementAtIndex(index);
            float initial = ItemLevel.IsEnhancementMultiplier(type) ? 1f : 0f;
            stat.FindPropertyRelative("statType").intValue = (int)type;
            stat.FindPropertyRelative("hasRollRange").boolValue = true;
            stat.FindPropertyRelative("value").floatValue = initial;
            stat.FindPropertyRelative("minValue").floatValue = initial;
            stat.FindPropertyRelative("maxValue").floatValue = initial;
            stat.FindPropertyRelative("isVisibleOnUI").boolValue = true;
        }

        private void DrawItemProperties(bool useSeparateWeaponStats, bool useInitialEquipmentStats, bool usePerLevelGrowth)
        {
            var property = serializedObject.GetIterator();
            for (bool enterChildren = true; property.NextVisible(enterChildren); enterChildren = false)
            {
                if (property.name is "allowedHeroClasses" or "baseStats" or "fixedStats" or "hasFixedAttackRange" or
                    "fixedPhysicalAttack" or "fixedMagicAttack")
                    continue;
                if (property.name == "itemLevels")
                {
                    DrawEnhancementLevels(property, useSeparateWeaponStats, useInitialEquipmentStats, usePerLevelGrowth);
                    continue;
                }

                using (new EditorGUI.DisabledScope(property.name == "m_Script"))
                    EditorGUILayout.PropertyField(property, true);
            }
        }

        private static void DrawEnhancementLevels(SerializedProperty levels, bool useSeparateWeaponStats,
            bool useInitialEquipmentStats, bool usePerLevelGrowth)
        {
            levels.isExpanded = EditorGUILayout.Foldout(levels.isExpanded, "Cấp cường hóa", true);
            if (!levels.isExpanded) return;

            using (new EditorGUI.IndentLevelScope())
            {
                int count = Mathf.Max(0, EditorGUILayout.DelayedIntField("Số cấp", levels.arraySize));
                if (count != levels.arraySize) levels.arraySize = count;

                for (int i = 0; i < levels.arraySize; i++)
                {
                    var level = levels.GetArrayElementAtIndex(i);
                    level.isExpanded = EditorGUILayout.Foldout(level.isExpanded, $"Cấp +{i}", true);
                    if (!level.isExpanded) continue;

                    using (new EditorGUI.IndentLevelScope())
                    {
                        EditorGUILayout.PropertyField(level.FindPropertyRelative("price"), true);
                        EditorGUILayout.PropertyField(level.FindPropertyRelative("itemRarity"));
                        if (!usePerLevelGrowth && useInitialEquipmentStats && i > 0)
                            DrawTierStatGrowth(level.FindPropertyRelative("stats"));
                        else if ((!usePerLevelGrowth || i == 0) && !useSeparateWeaponStats && !useInitialEquipmentStats)
                            EditorGUILayout.PropertyField(level.FindPropertyRelative("stats"),
                                usePerLevelGrowth ? InitialStatsLabel : new GUIContent("Stats"), true);
                        DrawEnhancementStats(level.FindPropertyRelative("enhancementStats"),
                            usePerLevelGrowth ? MilestoneStatsLabel : EnhancementStatsLabel);
                        EditorGUILayout.PropertyField(level.FindPropertyRelative("attachedAbilityLevels"), AttachedAbilitiesLabel, true);
                        var legacy = level.FindPropertyRelative("attachedAbilities");
                        if (legacy.arraySize > 0)
                            EditorGUILayout.PropertyField(legacy, LegacyAbilitiesLabel, true);
                    }
                }
            }
        }

        private static void DrawTierStatGrowth(SerializedProperty stats)
        {
            if (stats.arraySize == 0) return;
            stats.isExpanded = EditorGUILayout.Foldout(stats.isExpanded, TierStatGrowthLabel, true);
            if (!stats.isExpanded) return;

            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.LabelField("Chỉ số", "Thay đổi Min / Max", EditorStyles.miniBoldLabel);
                for (int i = 0; i < stats.arraySize; i++)
                {
                    var stat = stats.GetArrayElementAtIndex(i);
                    var type = stat.FindPropertyRelative("statType");
                    float min = stat.FindPropertyRelative("minValue").floatValue;
                    float max = stat.FindPropertyRelative("maxValue").floatValue;
                    var statType = (StatType)type.intValue;
                    string suffix = statType == StatType.PhysicalAttackPercent ? "%" : string.Empty;
                    EditorGUILayout.LabelField(EquipmentStatLabels.Name(statType),
                        $"{min:+0.#####;-0.#####;0}{suffix} / {max:+0.#####;-0.#####;0}{suffix}");
                }
            }
        }

        private static void DrawEnhancementStats(SerializedProperty stats, GUIContent label)
        {
            int previousCount = stats.arraySize;
            EditorGUILayout.PropertyField(stats, label, true);
            for (int i = previousCount; i < stats.arraySize; i++)
            {
                var stat = stats.GetArrayElementAtIndex(i);
                stat.FindPropertyRelative("mode").intValue = (int)EquipmentEnhancementMode.Flat;
                stat.FindPropertyRelative("value").floatValue = 0f;
                stat.FindPropertyRelative("isVisibleOnUI").boolValue = true;
            }
        }

        private readonly struct StatRangeColumns
        {
            internal readonly Rect Type, Roll, Min, Max, Visible;

            internal StatRangeColumns(Rect row, float leftPadding = 0f, float rightPadding = 0f, bool withRoll = false)
            {
                const float gap = 5f;
                const float toggleWidth = 22f;
                row.xMin += leftPadding;
                row.xMax -= rightPadding;
                row.y += 2f;
                row.height = EditorGUIUtility.singleLineHeight;
                float typeWidth = row.width * 0.43f;
                float rollWidth = withRoll ? 33f : 0f;
                float numberWidth = (row.width - typeWidth - toggleWidth - rollWidth - (withRoll ? 4f : 3f) * gap) / 2f;
                Type = new Rect(row.x, row.y, typeWidth, row.height);
                Roll = new Rect(Type.xMax + gap, row.y, rollWidth, row.height);
                Min = new Rect(withRoll ? Roll.xMax + gap : Type.xMax + gap, row.y, numberWidth, row.height);
                Max = new Rect(Min.xMax + gap, row.y, numberWidth, row.height);
                Visible = new Rect(Max.xMax + gap, row.y, toggleWidth, row.height);
            }
        }
    }

    internal static class EquipmentStatLabels
    {
        internal static readonly StatType[] FixedTypes = (StatType[])Enum.GetValues(typeof(StatType));
        internal static readonly StatType[] EnhancementTypes = FixedTypes.Where(type => !FixedEquipmentStat.IsAttackRange(type)).ToArray();
        private static readonly GUIContent[] FixedLabels = Array.ConvertAll(FixedTypes, type => new GUIContent(Name(type)));
        private static readonly GUIContent[] EnhancementLabels = Array.ConvertAll(EnhancementTypes, type => new GUIContent(Name(type)));
        private static readonly int[] FixedValues = Array.ConvertAll(FixedTypes, type => (int)type);
        private static readonly int[] EnhancementValues = Array.ConvertAll(EnhancementTypes, type => (int)type);

        internal static string Name(StatType type) => type switch
        {
            StatType.Damage => "Vật công",
            StatType.HP => "Sinh lực tối đa",
            StatType.AttackSpeed => "Tốc độ đánh",
            StatType.MovementSpeed => "Tốc độ di chuyển",
            StatType.HPRecovery => "Hồi sinh lực mỗi wave",
            StatType.CriticalChance => "Tỷ lệ chí mạng",
            StatType.DamageReduction => "Hệ số sát thương nhận",
            StatType.Accuracy => "Điểm đánh trúng",
            StatType.LifeRegeneration => "Hồi sinh lực mỗi giây",
            StatType.StaminaRecoveryPerFiveSeconds => "Hồi thể lực mỗi 5 giây",
            StatType.PhysicalAttackPercent => "Vật công (%)",
            StatType.BasePhysicalAttack => "Tấn công ngoại",
            StatType.BaseMagicAttack => "Tấn công nội",
            StatType.DodgeRating => "Điểm né tránh",
            StatType.FireResistance => "Kháng hỏa công",
            StatType.ColdResistance => "Kháng băng công",
            StatType.PoisonResistance => "Kháng độc công",
            StatType.LightningResistance => "Kháng lôi công",
            StatType.PhysicalResistance => "Kháng vật công",
            _ => type.ToString()
        };

        internal static StatType DrawType(Rect row, GUIContent label, SerializedProperty property, bool fixedStat = false)
        {
            label = EditorGUI.BeginProperty(row, label, property);
            EditorGUI.BeginChangeCheck();
            int selected = EditorGUI.IntPopup(row, label, property.intValue,
                fixedStat ? FixedLabels : EnhancementLabels, fixedStat ? FixedValues : EnhancementValues);
            if (EditorGUI.EndChangeCheck()) property.intValue = selected;
            EditorGUI.EndProperty();
            return (StatType)property.intValue;
        }
    }

    [CustomPropertyDrawer(typeof(EquipmentEnhancementStat))]
    internal sealed class EquipmentEnhancementStatDrawer : PropertyDrawer
    {
        private static readonly GUIContent[] Modes = { new("Cộng số"), new("Cộng %") };
        private static readonly GUIContent[] AttackPercentModes = { new("Cộng điểm %"), new("Cộng % tương đối") };
        private static readonly GUIContent ModeLabel = new("Cách cộng");
        private static readonly GUIContent FlatValueLabel = new("Giá trị",
            "Cộng trực tiếp. Ví dụ 5 tăng 5 điểm sinh lực. Với chỉ số dùng hệ số, 0.05 tăng thêm 0.05 vào hệ số.");
        private static readonly GUIContent PercentValueLabel = new("Giá trị (%)",
            "Nhập 10 để tăng 10%. Tăng đều mỗi cấp tính từ chỉ số gốc. Thưởng mốc tính từ chỉ số tại lúc áp thưởng.");
        private static readonly GUIContent AttackPercentFlatLabel = new("Giá trị (điểm %)",
            "Nhập 10 để cộng 10 điểm phần trăm vào Vật công (%). Ví dụ từ 20% lên 30%.");
        private static readonly GUIContent AttackPercentRelativeLabel = new("Giá trị (%)",
            "Nhập 10 để tăng chỉ số Vật công (%) thêm 10% tương đối. Ví dụ từ 20% lên 22%.");
        private static readonly GUIContent StatTypeLabel = new("Chỉ số");
        private static readonly GUIContent VisibleLabel = new("Hiển thị trong game");

        private static float RowStep => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            (property.isExpanded ? 4 * RowStep : 0f) + EditorGUIUtility.singleLineHeight;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            var type = (StatType)property.FindPropertyRelative("statType").intValue;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, EquipmentStatLabels.Name(type), true);
            if (property.isExpanded)
                using (new EditorGUI.IndentLevelScope())
                    DrawFields(position, property);
            EditorGUI.EndProperty();
        }

        private static void DrawFields(Rect row, SerializedProperty property)
        {
            var type = property.FindPropertyRelative("statType");
            var mode = property.FindPropertyRelative("mode");
            var amount = property.FindPropertyRelative("value");
            bool legacyMultiplier = mode.intValue == (int)EquipmentEnhancementMode.Legacy &&
                ItemLevel.IsEnhancementMultiplier((StatType)type.intValue);
            bool percent = legacyMultiplier || mode.intValue == (int)EquipmentEnhancementMode.Percent;
            float value = legacyMultiplier ? (amount.floatValue - 1f) * 100f : amount.floatValue;

            row.y += RowStep;
            var oldType = (StatType)type.intValue;
            var selectedType = EquipmentStatLabels.DrawType(row, StatTypeLabel, type);
            bool typeChanged = selectedType != oldType;
            bool attackPercent = selectedType == StatType.PhysicalAttackPercent;

            row.y += RowStep;
            EditorGUI.BeginChangeCheck();
            bool usePercent = EditorGUI.Popup(row, ModeLabel, percent ? 1 : 0, attackPercent ? AttackPercentModes : Modes) == 1;
            bool modeChanged = EditorGUI.EndChangeCheck();
            if (modeChanged && legacyMultiplier && !usePercent)
                value = amount.floatValue - 1f;

            row.y += RowStep;
            EditorGUI.BeginChangeCheck();
            var valueLabel = attackPercent
                ? usePercent ? AttackPercentRelativeLabel : AttackPercentFlatLabel
                : usePercent ? PercentValueLabel : FlatValueLabel;
            value = EditorGUI.DelayedFloatField(row, valueLabel, value);
            bool valueChanged = EditorGUI.EndChangeCheck();
            if ((modeChanged || valueChanged || typeChanged && mode.intValue == (int)EquipmentEnhancementMode.Legacy) &&
                float.IsFinite(value))
            {
                mode.intValue = (int)(usePercent ? EquipmentEnhancementMode.Percent : EquipmentEnhancementMode.Flat);
                amount.floatValue = usePercent ? Mathf.Max(-100f, value) : value;
            }

            row.y += RowStep;
            EditorGUI.PropertyField(row, property.FindPropertyRelative("isVisibleOnUI"), VisibleLabel);
        }
    }

    [CustomPropertyDrawer(typeof(EquipmentAttachedAbility))]
    internal sealed class EquipmentAttachedAbilityDrawer : PropertyDrawer
    {
        private static readonly GUIContent LevelLabel = new("Cấp kỹ năng", "Cấp 1 hiển thị +1, cấp 2 hiển thị +2.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            label = EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            EditorGUI.PropertyField(position, property.FindPropertyRelative("ability"), label);
            position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
            var level = property.FindPropertyRelative("level");
            var levelLabel = EditorGUI.BeginProperty(position, LevelLabel, level);
            EditorGUI.BeginChangeCheck();
            int value = EditorGUI.DelayedIntField(position, levelLabel, Mathf.Max(1, level.intValue));
            if (EditorGUI.EndChangeCheck()) level.intValue = Mathf.Max(1, value);
            EditorGUI.EndProperty();
            EditorGUI.EndProperty();
        }
    }

    [CustomEditor(typeof(UpgradesDatabase), true)]
    internal sealed class PermanentUpgradesCostInspector : Editor
    {
        private bool showUpgrades = true;

        public override void OnInspectorGUI()
        {
            var database = (UpgradesDatabase)target;
            var upgrades = database.GetAvailableUpgrades()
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
                DrawValue("Nâng từ cấp 1", $"{upgrade.Format()} + {shards:N0} thẻ hero");
                if (!unlocked) DrawValue("Mở khóa và nâng tối đa", $"{HeroBudget(hero).Format()} + {shards:N0} thẻ hero");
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
