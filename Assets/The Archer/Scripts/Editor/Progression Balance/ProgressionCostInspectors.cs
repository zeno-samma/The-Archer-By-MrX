using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using MrX.Upgrades;
using MrX.Weapon;
using static MrX.EditorTools.EquipmentInspectorLabels;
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
                EditorGUILayout.LabelField("Max Level Cost · Chi phí lên cấp tối đa", EditorStyles.boldLabel);
                ProgressionCostInspector.DrawValue($"Registered Items · Trang bị đã đăng ký ({items.Count})", equipment.Format());
                ProgressionCostInspector.DrawValue($"Heroes · Hero đã đăng ký ({heroes.Length})", $"{heroTotal.Format()} + {heroes.Sum(hero => (long)hero.Shards):N0} thẻ hero");
                EditorGUILayout.HelpBox("Gán trang bị mới vào danh sách Items bên dưới để tự thêm dòng và cộng giá nâng từ cấp 1. Hero tính giá mở khóa ban đầu, các cấp nâng và thẻ yêu cầu.", MessageType.None);
                if (emptySlots > 0 || duplicates > 0)
                    EditorGUILayout.HelpBox($"Danh sách Items có {emptySlots} ô trống hoặc thiếu asset và {duplicates} mục trùng.", MessageType.Warning);

                showItems = EditorGUILayout.Foldout(showItems, $"Items · Từng trang bị ({items.Count})", true);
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

                showHeroes = EditorGUILayout.Foldout(showHeroes, "Heroes · Từng hero", true);
                if (showHeroes)
                    foreach (var hero in heroes)
                        ProgressionCostInspector.DrawAsset(hero.Asset, hero.Asset ? hero.Asset.Name : "Thiếu hero", hero.Asset ? hero.Asset.HeroLevelCount : 0,
                            $"{hero.Cost.Format()} + {hero.Shards:N0} thẻ hero");
            }

            if (BilingualFields.DrawAll(serializedObject)) Repaint();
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
        private static readonly GUIContent AllowedHeroClassesLabel = WithCode("Lớp hero được sử dụng", "allowedHeroClasses",
            "Thêm các lớp được phép trang bị. Để trống nếu món đồ dùng chung.");
        private static readonly GUIContent InitialStatsLabel = WithCode("Chỉ số cơ bản chịu cường hóa (+0)", "initialEquipmentStats");
        private static readonly GUIContent WeaponBaseStatsLabel = WithCode("Chỉ số cơ bản chịu cường hóa (+0)", "baseStats");
        private static readonly GUIContent WeaponBaseStatsEnabledLabel = WithCode("Dùng chỉ số riêng", "enabled");
        private static readonly GUIContent FixedStatsLabel = WithCode("Chỉ số cơ bản", "fixedStats",
            "Các chỉ số ở đây giữ nguyên khi cường hóa. Đánh dấu Quay để trang bị nhận một giá trị từ Min–Max khi mở khóa.");
        private static readonly GUIContent FixedStatRollLabel = new("Roll · Quay",
            "Nhận một giá trị trong khoảng Min–Max khi nhận trang bị. Tấn công ngoại và nội luôn dùng khoảng.\nTên trong C# · hasRollRange");
        private static readonly GUIContent StatTypeColumn = WithCode("Chỉ số", "statType");
        private static readonly GUIContent FixedMinColumn = new("Value / Min · Giá trị");
        private static readonly GUIContent FixedMaxColumn = new("Max · Tối đa");
        private static readonly GUIContent InitialMinColumn = new("Min · Tối thiểu");
        private static readonly GUIContent InitialMaxColumn = new("Max · Tối đa");
        private static readonly GUIContent VisibleColumn = new("UI · Hiện", "Hiển thị trong game (isVisibleOnUI)");
        private static readonly GUIContent PerLevelEnabledLabel = WithCode("Dùng quy tắc tăng đều", "usePerLevelEnhancementStats");
        private static readonly GUIContent TierStatGrowthLabel = WithCode("Mức tăng theo cấp", "stats",
            "Mức thay đổi của hai đầu khoảng so với chỉ số ban đầu. Phần chỉ số cộng khi cường hóa bên dưới được tính thêm sau đó.");
        private static readonly GUIContent EnhancementStatsLabel = WithCode("Chỉ số cộng khi cường hóa", "enhancementStats",
            "Cộng các dòng theo thứ tự từ cấp +0 đến cấp hiện tại. Cộng số thêm trực tiếp vào giá trị đang có. Cộng % tính trên giá trị đang có tại thời điểm áp dụng.");
        private static readonly GUIContent MilestoneStatsLabel = WithCode("Thưởng mốc cường hóa", "enhancementStats",
            "Thưởng này bắt đầu có hiệu lực ở cấp đang mở và được giữ ở các cấp sau.");
        private static readonly GUIContent PerLevelStatsLabel = WithCode("Chỉ số tăng mỗi cấp", "perLevelEnhancementStats",
            "Mức cộng được nhân với cấp cường hóa. Ví dụ +10% mỗi cấp thành +40% của chỉ số gốc tại +4.");
        private static readonly GUIContent LevelsLabel = WithCode("Cấp cường hóa", "itemLevels");
        private static readonly GUIContent LevelCountLabel = WithCode("Số cấp", nameof(ItemData.ItemLevelCount));
        private static readonly GUIContent LevelStatsLabel = WithCode("Chỉ số", "stats");
        private static readonly GUIContent LevelBaseStatsLabel = WithCode("Chỉ số gốc (+0)", "stats");
        private static readonly GUIContent RarityLabel = WithCode("Độ hiếm", "itemRarity");
        private static readonly GUIContent PreviewLabel = WithCode("Xem trước chỉ số theo cấp", nameof(ItemData.GetItemLevel));
        private static readonly GUIContent AttachedAbilitiesLabel = WithCode("Kỹ năng đi kèm", "attachedAbilityLevels",
            "Kỹ năng có hiệu lực khi đang đeo trang bị ở cấp cường hóa này. Đặt cấp kỹ năng từ 1 trở lên.");
        private static readonly GUIContent LegacyAbilitiesLabel = WithCode("Kỹ năng đi kèm cũ", "attachedAbilities",
            "Kỹ năng đã nhập từ trước được tính là cấp 1. Dùng danh sách Kỹ năng đi kèm để chỉnh cấp.");
        private static readonly GUIContent[] ItemTypes = EnumLabels<ItemType>(type => type switch
        {
            ItemType.Weapon => "Vũ khí",
            ItemType.Armor => "Áo giáp",
            ItemType.Helmet => "Nón",
            ItemType.Ring => "Nhẫn",
            ItemType.Necklace => "Dây chuyền",
            ItemType.Boots => "Giày",
            ItemType.Talisman => "Phù",
            ItemType.Bracers => "Giáp tay",
            ItemType.Charm => "Bội",
            ItemType.Belt => "Thắt lưng",
            _ => type.ToString()
        });
        internal static readonly GUIContent[] Rarities = EnumLabels<ItemRarityType>(rarity => rarity switch
        {
            ItemRarityType.Common => "Thường",
            ItemRarityType.Uncommon => "Tốt",
            ItemRarityType.Rare => "Hiếm",
            ItemRarityType.Mystic => "Thần bí",
            ItemRarityType.Legendary => "Huyền thoại",
            ItemRarityType.Mythic => "Thần thoại",
            _ => rarity.ToString()
        });

        private ReorderableList fixedStatsList;
        private ReorderableList initialStatsList;
        private bool statRowHeightChanged;
        private int previewLevel = 1;
        private bool showEnhancementPreview;

        public override void OnInspectorGUI()
        {
            using var labelColumn = BilingualFields.WideLabels();
            var item = (ItemData)target;
            serializedObject.UpdateIfRequiredOrScript();
            var baseStats = serializedObject.FindProperty("baseStats");

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                ProgressionCostInspector.DrawValue("Item Budget · Chi phí cường hóa từ +0 đến tối đa", ItemBudget(item, 1).Format());
                if (item.ItemLevelCount > 0) EditorGUILayout.LabelField($"Max Enhancement · Cường hóa tối đa +{EquipmentEnhancementRules.MaximumLevel(item)}");
            }

            EditorGUILayout.PropertyField(serializedObject.FindProperty("allowedHeroClasses"), AllowedHeroClassesLabel, true);
            DrawFixedEquipmentStats(serializedObject.FindProperty("fixedStats"));
            if (item is WeaponData weapon)
                DrawWeaponBaseStats(baseStats, weapon);
            if (baseStats?.FindPropertyRelative("enabled").boolValue != true && item.UsesInitialEquipmentStats)
            {
                using var section = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                EditorGUILayout.LabelField(InitialStatsLabel, EditorStyles.boldLabel);
                DrawInitialEquipmentStats(serializedObject.FindProperty("initialEquipmentStats"));
            }

            bool usePerLevelGrowth = DrawPerLevelGrowth();
            DrawItemProperties(baseStats?.FindPropertyRelative("enabled").boolValue == true, item.UsesInitialEquipmentStats,
                usePerLevelGrowth);
            if (serializedObject.ApplyModifiedProperties()) Repaint();
            if (statRowHeightChanged)
            {
                // The reorderable lists cache row positions. Rebuild them after a type gains or loses the interval field.
                fixedStatsList = null;
                initialStatsList = null;
                statRowHeightChanged = false;
            }
            if (item.UsesPerLevelEnhancementStats && item.ItemLevelCount > 1) DrawEnhancementPreview(item);
        }

        private void DrawWeaponBaseStats(SerializedProperty baseStats, WeaponData weapon)
        {
            using var section = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            EditorGUILayout.LabelField(WeaponBaseStatsLabel, EditorStyles.boldLabel);
            var enabled = baseStats.FindPropertyRelative("enabled");
            var useList = baseStats.FindPropertyRelative("useStatList");
            var stats = baseStats.FindPropertyRelative("stats");
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(enabled, WeaponBaseStatsEnabledLabel);
            bool enabledChanged = EditorGUI.EndChangeCheck();
            if (!enabled.boolValue) return;

            if (!useList.boolValue)
            {
                var legacyStats = weapon.BaseStats.GetStatsForAuthoring();
                bool hasLegacyValues = baseStats.FindPropertyRelative("physicalAttackIsPercent").boolValue ||
                    baseStats.FindPropertyRelative("additionalStats").arraySize > 0 ||
                    legacyStats.Exists(stat => stat.MinValue != 0f || stat.MaxValue != 0f);
                if (enabledChanged && !hasLegacyValues)
                    useList.boolValue = true;
                else
                {
                    if (!GUILayout.Button("Convert · Chuyển chỉ số cũ sang danh sách chỉnh sửa")) return;
                    stats.arraySize = legacyStats.Count;
                    for (int i = 0; i < legacyStats.Count; i++)
                    {
                        var source = legacyStats[i];
                        var row = stats.GetArrayElementAtIndex(i);
                        row.FindPropertyRelative("statType").intValue = (int)source.StatType;
                        row.FindPropertyRelative("hasRollRange").boolValue = true;
                        row.FindPropertyRelative("minValue").floatValue = source.MinValue;
                        row.FindPropertyRelative("maxValue").floatValue = source.MaxValue;
                        row.FindPropertyRelative("value").floatValue = source.Value;
                        row.FindPropertyRelative("isVisibleOnUI").boolValue = source.IsVisibleOnUI;
                        row.FindPropertyRelative("recoveryIntervalSeconds").intValue = EquipmentStatData.IsPeriodicRecovery(source.StatType)
                            ? source.RecoveryIntervalSeconds : 0;
                    }
                    useList.boolValue = true;
                }
            }

            DrawInitialEquipmentStats(stats, uniqueTypes: true);
        }

        private bool DrawPerLevelGrowth()
        {
            using var section = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Per Level Growth · Tăng đều mỗi cấp", EditorStyles.boldLabel);
            var enabled = serializedObject.FindProperty("usePerLevelEnhancementStats");
            BilingualFields.Field(enabled, PerLevelEnabledLabel);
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
            showEnhancementPreview = EditorGUILayout.Foldout(showEnhancementPreview, PreviewLabel, true);
            if (!showEnhancementPreview) return;

            previewLevel = EditorGUILayout.IntSlider("Preview Level · Cấp xem trước", Mathf.Clamp(previewLevel, 0, item.ItemLevelCount - 1),
                0, item.ItemLevelCount - 1);
            var stats = item.GetItemLevel(previewLevel)?.Stats;
            if (stats == null) return;
            foreach (var stat in stats)
            {
                if (stat == null || !stat.IsVisibleOnUI) continue;
                float min = EquipmentStatData.ToDisplayUnits(stat.StatType, stat.MinValue);
                float max = EquipmentStatData.ToDisplayUnits(stat.StatType, stat.MaxValue);
                string unit = EquipmentStatData.UsesPercentUnits(stat.StatType) ? "%" : string.Empty;
                string amount = min == max ? $"{max:0}{unit}" : $"{min:0}{unit}–{max:0}{unit}";
                if (EquipmentStatData.IsPeriodicRecovery(stat.StatType)) amount += $" / {stat.RecoveryIntervalSeconds} giây";
                EditorGUILayout.LabelField(EquipmentStatLabels.WithCode(stat.StatType),
                    amount);
            }
        }

        private void DrawFixedEquipmentStats(SerializedProperty stats)
        {
            fixedStatsList ??= new ReorderableList(serializedObject, stats, true, true, true, true)
            {
                headerHeight = BilingualFields.ColumnHeaderHeight,
                elementHeightCallback = index => StatElementHeight(stats, index),
                drawHeaderCallback = row =>
                {
                    BilingualFields.HeaderBackground(row);
                    var columns = new StatRangeColumns(row, leftPadding: 16f, rightPadding: 5f, withRoll: true);
                    BilingualFields.ColumnHeader(columns.Type, StatTypeColumn);
                    BilingualFields.ColumnHeader(columns.Roll, FixedStatRollLabel);
                    BilingualFields.ColumnHeader(columns.Min, FixedMinColumn);
                    BilingualFields.ColumnHeader(columns.Max, FixedMaxColumn);
                    BilingualFields.ColumnHeader(columns.Visible, VisibleColumn);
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
                        float units = EquipmentStatDataDrawer.ReadDisplayUnits(value, selected);
                        EditorGUI.BeginChangeCheck();
                        int modified = EquipmentStatDataDrawer.DrawWholeUnitField(valueRect, GUIContent.none, selected, units);
                        if (EditorGUI.EndChangeCheck())
                            value.floatValue = EquipmentStatData.FromDisplayUnits(selected, modified);
                    }
                    EditorGUI.PropertyField(columns.Visible, stat.FindPropertyRelative("isVisibleOnUI"), GUIContent.none);
                    DrawStatInterval(columns, stat, type, selected);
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
            stat.FindPropertyRelative("recoveryIntervalSeconds").intValue = 0;
        }

        private static void DrawFixedStatRange(Rect minRect, Rect maxRect, SerializedProperty stat, StatType type)
        {
            if (FixedEquipmentStat.IsAttackRange(type) || ItemLevel.IsEnhancementMultiplier(type))
            {
                EquipmentStatRangeDrawer.DrawNonnegativeRange(minRect, maxRect, stat, type);
                return;
            }

            var minProperty = stat.FindPropertyRelative("min");
            var maxProperty = stat.FindPropertyRelative("max");
            float min = EquipmentStatDataDrawer.ReadDisplayUnits(minProperty, type);
            float max = EquipmentStatDataDrawer.ReadDisplayUnits(maxProperty, type);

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
            minProperty.floatValue = EquipmentStatData.FromDisplayUnits(type, min);
            maxProperty.floatValue = EquipmentStatData.FromDisplayUnits(type, max);
        }

        private void DrawInitialEquipmentStats(SerializedProperty stats, bool uniqueTypes = false)
        {
            if (initialStatsList != null && initialStatsList.serializedProperty.propertyPath != stats.propertyPath)
                initialStatsList = null;
            initialStatsList ??= new ReorderableList(serializedObject, stats, true, true, true, true)
            {
                headerHeight = BilingualFields.ColumnHeaderHeight,
                elementHeightCallback = index => StatElementHeight(stats, index),
                drawHeaderCallback = row =>
                {
                    BilingualFields.HeaderBackground(row);
                    var columns = new StatRangeColumns(row, leftPadding: 16f, rightPadding: 5f);
                    BilingualFields.ColumnHeader(columns.Type, StatTypeColumn);
                    BilingualFields.ColumnHeader(columns.Min, InitialMinColumn);
                    BilingualFields.ColumnHeader(columns.Max, InitialMaxColumn);
                    BilingualFields.ColumnHeader(columns.Visible, VisibleColumn);
                },
                drawElementCallback = (row, index, _, _) =>
                {
                    var stat = initialStatsList.serializedProperty.GetArrayElementAtIndex(index);
                    var columns = new StatRangeColumns(row);
                    var typeProperty = stat.FindPropertyRelative("statType");
                    var oldType = (StatType)typeProperty.intValue;
                    var type = EquipmentStatLabels.DrawType(columns.Type, GUIContent.none, typeProperty,
                        allowed: uniqueTypes ? GetAvailableStatTypes(stats, index, oldType) : null);
                    if (uniqueTypes && oldType != type) ConvertStatRange(stat, oldType, type);
                    EquipmentStatDataDrawer.DrawRange(stat, columns.Min, columns.Max, GUIContent.none, GUIContent.none,
                        updateFallback: true);
                    EditorGUI.PropertyField(columns.Visible, stat.FindPropertyRelative("isVisibleOnUI"), GUIContent.none);
                    DrawStatInterval(columns, stat, oldType, type);
                },
                onCanAddCallback = list => GetUnusedStat(list.serializedProperty, EquipmentStatLabels.EnhancementTypes).HasValue,
                onAddCallback = AddInitialStat
            };

            initialStatsList.DoLayoutList();
        }

        private static StatType[] GetAvailableStatTypes(SerializedProperty stats, int rowIndex, StatType current)
        {
            var used = new HashSet<StatType>();
            for (int i = 0; i < stats.arraySize; i++)
            {
                if (i != rowIndex)
                    used.Add((StatType)stats.GetArrayElementAtIndex(i).FindPropertyRelative("statType").intValue);
            }
            return EquipmentStatLabels.EnhancementTypes.Where(type => type == current || !used.Contains(type)).ToArray();
        }

        private static void ConvertStatRange(SerializedProperty stat, StatType oldType, StatType type)
        {
            var value = stat.FindPropertyRelative("value");
            var min = stat.FindPropertyRelative("minValue");
            var max = stat.FindPropertyRelative("maxValue");
            value.floatValue = Convert(value);
            min.floatValue = Convert(min);
            max.floatValue = Convert(max);
            if (EquipmentStatData.IsPeriodicRecovery(oldType) != EquipmentStatData.IsPeriodicRecovery(type))
                stat.FindPropertyRelative("recoveryIntervalSeconds").intValue = 0;

            float Convert(SerializedProperty property) =>
                EquipmentStatData.FromDisplayUnits(type, EquipmentStatDataDrawer.ReadDisplayUnits(property, oldType));
        }

        private static float StatElementHeight(SerializedProperty stats, int index)
        {
            bool hasInterval = index >= 0 && index < stats.arraySize &&
                EquipmentRecoveryIntervalDrawer.HasInterval(stats.GetArrayElementAtIndex(index));
            return EditorGUIUtility.singleLineHeight + 4f + (hasInterval ? EquipmentRecoveryIntervalDrawer.RowStep : 0f);
        }

        private void DrawStatInterval(StatRangeColumns columns, SerializedProperty stat, StatType oldType, StatType type)
        {
            bool hadInterval = EquipmentStatData.IsPeriodicRecovery(oldType);
            bool hasInterval = EquipmentStatData.IsPeriodicRecovery(type);
            statRowHeightChanged |= hadInterval != hasInterval;
            if (!hadInterval || !hasInterval) return;

            var row = new Rect(columns.Type.x, columns.Type.y + EquipmentRecoveryIntervalDrawer.RowStep,
                columns.Visible.xMax - columns.Type.x, columns.Type.height);
            EquipmentRecoveryIntervalDrawer.Draw(row, stat);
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
            stat.FindPropertyRelative("recoveryIntervalSeconds").intValue = 0;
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
                    DrawEnhancementLevels(property, (ItemData)target, useSeparateWeaponStats, useInitialEquipmentStats, usePerLevelGrowth);
                    continue;
                }
                if (property.name == "crafting")
                {
                    EquipmentCraftingField.Draw(property);
                    continue;
                }
                if (property.name == "elementActivation")
                {
                    DrawElementActivation(property, (ItemData)target);
                    continue;
                }

                using (new EditorGUI.DisabledScope(property.name == "m_Script"))
                {
                    var label = WithCode(property.name switch
                    {
                        "m_Script" => "Tập lệnh",
                        "itemType" => "Loại trang bị",
                        "itemName" => "Tên trang bị",
                        "icon" => "Biểu tượng",
                        "vendorSellPrice" => "Giá bán cửa hàng",
                        "equipmentSet" => "Bộ trang bị",
                        "isDefaultItem" => "Trang bị mặc định",
                        "isUnlockedByDefault" => "Mở khóa mặc định",
                        "weaponPrefab" => "Prefab vũ khí",
                        "isRightHandWeapon" => "Vũ khí tay phải",
                        _ => BilingualFields.VietnameseName(target.GetType(), property.name) ?? property.displayName
                    }, property.name, property.tooltip);

                    if (property.name == "playerLevelThreshold") DrawRequiredAccountLevel(property);
                    else if (property.name == "itemType") DrawEnum(EditorGUILayout.GetControlRect(), property, label, ItemTypes);
                    else BilingualFields.Field(property, label);
                }
            }
        }

        private static void DrawElementActivation(SerializedProperty activation, ItemData item)
        {
            EditorGUILayout.PropertyField(activation, WithCode("Kích hoạt Ngũ Hành", activation.name), true);
            if (!activation.isExpanded || !activation.FindPropertyRelative("enabled").boolValue) return;

            int maximum = EquipmentEnhancementRules.MaximumLevel(item);
            if (HasInvalidElementSteps(activation.FindPropertyRelative("bonusEnhancementSteps"), maximum))
                EditorGUILayout.HelpBox($"Thưởng chính có mốc trùng hoặc nằm ngoài +1 đến +{maximum}. Các dòng trùng sẽ cộng dồn cùng lúc.", MessageType.Warning);

            var additional = activation.FindPropertyRelative("additionalBonuses");
            for (int i = 0; i < additional.arraySize; i++)
            {
                var bonus = additional.GetArrayElementAtIndex(i);
                if (HasInvalidElementSteps(bonus.FindPropertyRelative("enhancementSteps"), maximum))
                    EditorGUILayout.HelpBox($"Thưởng bổ sung #{i + 1} có mốc trùng hoặc nằm ngoài +1 đến +{maximum}. Các dòng trùng sẽ cộng dồn cùng lúc.", MessageType.Warning);
            }
        }

        private static bool HasInvalidElementSteps(SerializedProperty steps, int maximum)
        {
            if (steps.arraySize == 0) return false;

            var levels = new HashSet<int>();
            for (int i = 0; i < steps.arraySize; i++)
            {
                int level = steps.GetArrayElementAtIndex(i).FindPropertyRelative("level").intValue;
                if (level < 1 || level > maximum || !levels.Add(level)) return true;
            }
            return false;
        }

        private static void DrawRequiredAccountLevel(SerializedProperty threshold)
        {
            var row = EditorGUILayout.GetControlRect();
            var label = EditorGUI.BeginProperty(row, WithCode("Cấp tài khoản tối thiểu", threshold.name,
                "Nhập đúng cấp có thể đeo trang bị. Dữ liệu lưu ngưỡng bằng cấp đó trừ 1."), threshold);
            using var column = BilingualFields.LabelsFor(row, label);
            int required = Mathf.Clamp(threshold.intValue, 0, int.MaxValue - 1) + 1;
            EditorGUI.BeginChangeCheck();
            required = EditorGUI.DelayedIntField(row, label, required);
            if (EditorGUI.EndChangeCheck()) threshold.intValue = Mathf.Max(1, required) - 1;
            EditorGUI.EndProperty();
        }

        private static void DrawEnhancementLevels(SerializedProperty levels, ItemData item, bool useSeparateWeaponStats,
            bool useInitialEquipmentStats, bool usePerLevelGrowth)
        {
            levels.isExpanded = EditorGUILayout.Foldout(levels.isExpanded, LevelsLabel, true);
            if (!levels.isExpanded) return;

            using (new EditorGUI.IndentLevelScope())
            {
                int count = Mathf.Max(0, EditorGUILayout.DelayedIntField(LevelCountLabel, levels.arraySize));
                if (count != levels.arraySize) levels.arraySize = count;

                for (int i = 0; i < levels.arraySize; i++)
                {
                    var level = levels.GetArrayElementAtIndex(i);
                    level.isExpanded = EditorGUILayout.Foldout(level.isExpanded, $"Level +{i} · Cấp +{i}", true);
                    if (!level.isExpanded) continue;

                    using (new EditorGUI.IndentLevelScope())
                    {
                        if (i > 0)
                        {
                            var fee = EquipmentEnhancementRules.GetPrice(item.ItemType, i);
                            EditorGUILayout.LabelField("Enhancement Fee · Phí cường hóa", i <= EquipmentEnhancementRules.MaximumLevel(item)
                                ? fee == null ? "Thiếu cấu hình phí" : $"{fee.Amount:N0} vàng"
                                : "Vượt trần cường hóa");
                        }
                        DrawEnum(EditorGUILayout.GetControlRect(), level.FindPropertyRelative("itemRarity"), RarityLabel, Rarities);
                        if (!usePerLevelGrowth && useInitialEquipmentStats && i > 0)
                            DrawTierStatGrowth(level.FindPropertyRelative("stats"));
                        else if ((!usePerLevelGrowth || i == 0) && !useSeparateWeaponStats && !useInitialEquipmentStats)
                            EditorGUILayout.PropertyField(level.FindPropertyRelative("stats"),
                                usePerLevelGrowth ? LevelBaseStatsLabel : LevelStatsLabel, true);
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
                EditorGUILayout.LabelField("Stat · Chỉ số", "Min / Max · Thay đổi", EditorStyles.miniBoldLabel);
                for (int i = 0; i < stats.arraySize; i++)
                {
                    var stat = stats.GetArrayElementAtIndex(i);
                    var type = stat.FindPropertyRelative("statType");
                    float min = stat.FindPropertyRelative("minValue").floatValue;
                    float max = stat.FindPropertyRelative("maxValue").floatValue;
                    var statType = (StatType)type.intValue;
                    string suffix = EquipmentStatLabels.UsesPercentagePoints(statType) ? "%" : string.Empty;
                    EditorGUILayout.LabelField(EquipmentStatLabels.WithCode(statType),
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
                stat.FindPropertyRelative("recoveryIntervalSeconds").intValue = 0;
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

    internal static class EquipmentInspectorLabels
    {
        internal static GUIContent WithCode(string vietnamese, string identifier, string tooltip = null) =>
            new($"{BilingualFields.Nicify(identifier)} · {vietnamese}", string.IsNullOrEmpty(tooltip)
                ? $"Tên trong C# · {identifier}" : $"{tooltip}\nTên trong C# · {identifier}");

        internal static GUIContent[] EnumLabels<T>(Func<T, string> vietnamese) where T : struct, Enum =>
            Array.ConvertAll((T[])Enum.GetValues(typeof(T)), entry => WithCode(vietnamese(entry), entry.ToString()));

        internal static void DrawEnum(Rect row, SerializedProperty property, GUIContent label, GUIContent[] options)
        {
            label = EditorGUI.BeginProperty(row, label, property);
            EditorGUI.BeginChangeCheck();
            int selected = EditorGUI.Popup(row, label, property.enumValueIndex, options);
            if (EditorGUI.EndChangeCheck()) property.enumValueIndex = selected;
            EditorGUI.EndProperty();
        }
    }

    [CustomPropertyDrawer(typeof(HeroClass))]
    internal sealed class EquipmentHeroClassDrawer : PropertyDrawer
    {
        private static readonly GUIContent[] Options = EnumLabels<HeroClass>(heroClass => heroClass switch
        {
            HeroClass.Ranger => "Cung thủ",
            HeroClass.Mage => "Pháp sư",
            HeroClass.Thief => "Đạo tặc",
            HeroClass.Knight => "Hiệp sĩ",
            HeroClass.Guardian => "Hộ pháp",
            _ => "Chưa gán"
        });

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) =>
            DrawEnum(position, property, label, Options);
    }

    internal static class EquipmentStatLabels
    {
        internal static readonly StatType[] FixedTypes = (StatType[])Enum.GetValues(typeof(StatType));
        internal static readonly StatType[] EnhancementTypes = FixedTypes.Where(type => !FixedEquipmentStat.IsAttackRange(type)).ToArray();
        private static readonly GUIContent[] FixedLabels = Array.ConvertAll(FixedTypes, Option);
        private static readonly GUIContent[] EnhancementLabels = Array.ConvertAll(EnhancementTypes, Option);
        private static readonly int[] FixedValues = Array.ConvertAll(FixedTypes, type => (int)type);
        private static readonly int[] EnhancementValues = Array.ConvertAll(EnhancementTypes, type => (int)type);

        internal static string WithCode(StatType type) => $"{type} · {Name(type)}";

        // These stats store percentage points directly. Multipliers store 1 as 100% instead.
        internal static bool UsesPercentagePoints(StatType type) =>
            EquipmentStatData.UsesPercentUnits(type) && !ItemLevel.IsEnhancementMultiplier(type);

        private static GUIContent Option(StatType type) => new(WithCode(type), type switch
        {
            StatType.MovementSpeed => "StatType.MovementSpeed. Nhập 10 để tăng tốc độ 10%. Nhập 0 để giữ tốc độ gốc.",
            StatType.PhysicalAttackSpeedRating => "StatType.PhysicalAttackSpeedRating. Mỗi điểm tăng 1% tốc độ đánh của hero dùng ngoại công.",
            StatType.HurtChanceReduction => "StatType.HurtChanceReduction. Điểm dương giảm xác suất bị thương do hệ Kim.",
            StatType.SlowChanceReduction => "StatType.SlowChanceReduction. Điểm dương giảm xác suất bị làm chậm do hệ Thủy.",
            StatType.BurnChanceReduction => "StatType.BurnChanceReduction. Điểm dương giảm xác suất bị bỏng do hệ Hỏa.",
            StatType.StunChanceReduction => "StatType.StunChanceReduction. Điểm dương giảm xác suất bị choáng do hệ Thổ.",
            StatType.WeakenChanceReduction => "StatType.WeakenChanceReduction. Điểm dương giảm xác suất bị suy yếu do hệ Mộc.",
            _ => $"StatType.{type}"
        });

        internal static string Name(StatType type) => type switch
        {
            StatType.Damage => "Sát thương chung",
            StatType.HP => "Sinh lực tối đa",
            StatType.AttackSpeed => "Tốc độ đánh",
            StatType.PhysicalAttackSpeedRating => "Tốc độ xuất chiêu hệ ngoại công",
            StatType.MovementSpeed => "Tốc độ di chuyển (%)",
            StatType.HPRecovery => "Hồi sinh lực mỗi đợt quái",
            StatType.CriticalChance => "Tỷ lệ chí mạng",
            StatType.DamageReduction => "Hệ số sát thương nhận",
            StatType.Accuracy => "Điểm đánh trúng",
            StatType.LifeRegeneration => "Hồi sinh lực mỗi giây",
            StatType.LifeRecoveryPerInterval => "Hồi sinh lực theo chu kỳ",
            StatType.ManaRecoveryPerInterval => "Hồi nội lực theo chu kỳ",
            StatType.StaminaRecoveryPerFiveSeconds => "Hồi thể lực mỗi 5 giây",
            StatType.PhysicalAttackPercent => "Vật công ngoại (%)",
            StatType.BasePhysicalAttack => "Tấn công ngoại",
            StatType.BaseMagicAttack => "Tấn công nội",
            StatType.DodgeRating => "Điểm né tránh",
            StatType.FireResistance => "Kháng hỏa công",
            StatType.ColdResistance => "Kháng băng công",
            StatType.PoisonResistance => "Kháng độc công",
            StatType.LightningResistance => "Kháng lôi công",
            StatType.BurnDurationReduction => "Giảm thời gian bị bỏng",
            StatType.WeakenDurationReduction => "Giảm thời gian bị suy yếu",
            StatType.SlowDurationReduction => "Giảm thời gian bị làm chậm",
            StatType.HurtDurationReduction => "Giảm thời gian bị thương",
            StatType.StunDurationReduction => "Giảm thời gian bị choáng",
            StatType.HurtChanceReduction => "Xác suất bị thương",
            StatType.SlowChanceReduction => "Xác suất bị làm chậm",
            StatType.BurnChanceReduction => "Xác suất bị bỏng",
            StatType.StunChanceReduction => "Xác suất bị choáng",
            StatType.WeakenChanceReduction => "Xác suất bị suy yếu",
            StatType.PhysicalResistance => "Kháng vật công",
            StatType.MaxMana => "Nội lực tối đa",
            StatType.MaxStamina => "Thể lực tối đa",
            StatType.BasePhysicalAttackMin => "Tấn công ngoại tối thiểu",
            StatType.BasePhysicalAttackMax => "Tấn công ngoại tối đa",
            StatType.BaseMagicAttackMin => "Tấn công nội tối thiểu",
            StatType.BaseMagicAttackMax => "Tấn công nội tối đa",
            StatType.PhysicalAttack => "Vật công ngoại",
            StatType.MagicAttack => "Vật công nội",
            StatType.MagicAttackPercent => "Vật công nội (%)",
            StatType.MeleeReflectPercent => "Phản đòn cận chiến (%)",
            _ => type.ToString()
        };

        internal static StatType DrawType(Rect row, GUIContent label, SerializedProperty property, bool fixedStat = false,
            StatType[] allowed = null)
        {
            label = EditorGUI.BeginProperty(row, label, property);
            EditorGUI.BeginChangeCheck();
            var labels = allowed != null ? Array.ConvertAll(allowed, Option) : fixedStat ? FixedLabels : EnhancementLabels;
            var values = allowed != null ? Array.ConvertAll(allowed, type => (int)type) : fixedStat ? FixedValues : EnhancementValues;
            int selected = EditorGUI.IntPopup(row, label, property.intValue, labels, values);
            if (EditorGUI.EndChangeCheck()) property.intValue = selected;
            EditorGUI.EndProperty();
            return (StatType)property.intValue;
        }
    }

    [CustomPropertyDrawer(typeof(EquipmentEnhancementStat))]
    internal sealed class EquipmentEnhancementStatDrawer : PropertyDrawer
    {
        private static readonly GUIContent[] Modes =
        {
            WithCode("Cộng số", nameof(EquipmentEnhancementMode.Flat)),
            WithCode("Cộng %", nameof(EquipmentEnhancementMode.Percent))
        };
        private static readonly GUIContent[] PercentagePointModes =
        {
            WithCode("Cộng điểm %", nameof(EquipmentEnhancementMode.Flat)),
            WithCode("Cộng % tương đối", nameof(EquipmentEnhancementMode.Percent))
        };
        private static readonly GUIContent LegacyMode = WithCode("Thiết lập cũ", nameof(EquipmentEnhancementMode.Legacy));
        private static readonly GUIContent ModeLabel = WithCode("Cách cộng", "mode");
        private static readonly GUIContent FlatValueLabel = WithCode("Giá trị", "value",
            "Cộng trực tiếp. Ví dụ 5 tăng 5 điểm sinh lực. Với chỉ số dùng hệ số, 0.05 tăng thêm 0.05 vào hệ số.");
        private static readonly GUIContent PercentValueLabel = WithCode("Giá trị (%)", "value",
            "Nhập 10 để tăng 10%. Tăng đều mỗi cấp tính từ chỉ số gốc. Thưởng mốc tính từ chỉ số tại lúc áp thưởng.");
        private static readonly GUIContent PercentagePointFlatLabel = WithCode("Giá trị (điểm %)", "value",
            "Nhập 10 để cộng 10 điểm phần trăm. Ví dụ từ 20% lên 30%.");
        private static readonly GUIContent PercentagePointRelativeLabel = WithCode("Giá trị (%)", "value",
            "Nhập 10 để tăng chỉ số hiện tại thêm 10% tương đối. Ví dụ từ 20% lên 22%.");
        private static readonly GUIContent StatTypeLabel = WithCode("Chỉ số", "statType");
        private static readonly GUIContent VisibleLabel = WithCode("Hiển thị trong game", "isVisibleOnUI");

        private static float RowStep => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            (property.isExpanded ? (EquipmentRecoveryIntervalDrawer.HasInterval(property) ? 5 : 4) * RowStep : 0f) +
            EditorGUIUtility.singleLineHeight;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            var type = (StatType)property.FindPropertyRelative("statType").intValue;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, EquipmentStatLabels.WithCode(type), true);
            if (property.isExpanded)
                using (new EditorGUI.IndentLevelScope())
                    DrawFields(position, property);
            EditorGUI.EndProperty();
        }

        private static void DrawFields(Rect row, SerializedProperty property)
        {
            using var column = BilingualFields.LabelsFor(row, StatTypeLabel, ModeLabel, VisibleLabel, PercentagePointFlatLabel);
            var type = property.FindPropertyRelative("statType");
            var mode = property.FindPropertyRelative("mode");
            var amount = property.FindPropertyRelative("value");
            bool legacy = mode.intValue == (int)EquipmentEnhancementMode.Legacy;
            bool legacyMultiplier = legacy && ItemLevel.IsEnhancementMultiplier((StatType)type.intValue);
            bool percent = legacyMultiplier || mode.intValue == (int)EquipmentEnhancementMode.Percent;
            float value = legacyMultiplier ? (amount.floatValue - 1f) * 100f : amount.floatValue;

            row.y += RowStep;
            var oldType = (StatType)type.intValue;
            var selectedType = EquipmentStatLabels.DrawType(row, StatTypeLabel, type);
            bool typeChanged = selectedType != oldType;
            bool percentagePoints = EquipmentStatLabels.UsesPercentagePoints(selectedType);

            row.y += RowStep;
            EditorGUI.BeginChangeCheck();
            var options = percentagePoints ? PercentagePointModes : Modes;
            int selectedMode = legacy
                ? EditorGUI.Popup(row, ModeLabel, 0, new[] { LegacyMode, options[0], options[1] }) - 1
                : EditorGUI.Popup(row, ModeLabel, percent ? 1 : 0, options);
            bool usePercent = selectedMode < 0 ? percent : selectedMode == 1;
            bool modeChanged = EditorGUI.EndChangeCheck();
            if (modeChanged && legacyMultiplier && !usePercent)
                value = amount.floatValue - 1f;

            row.y += RowStep;
            EditorGUI.BeginChangeCheck();
            var valueLabel = percentagePoints
                ? usePercent ? PercentagePointRelativeLabel : PercentagePointFlatLabel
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
            if (EquipmentStatData.IsPeriodicRecovery(oldType) && EquipmentStatData.IsPeriodicRecovery(selectedType))
            {
                row.y += RowStep;
                EquipmentRecoveryIntervalDrawer.Draw(row, property, allowInheritance: true);
            }
        }
    }

    [CustomPropertyDrawer(typeof(EquipmentAttachedAbility))]
    internal sealed class EquipmentAttachedAbilityDrawer : PropertyDrawer
    {
        private static readonly GUIContent LevelLabel = WithCode("Cấp kỹ năng", "level", "Cấp 1 hiển thị +1, cấp 2 hiển thị +2.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            var ability = property.FindPropertyRelative("ability");
            int abilityIndex = ability.enumValueIndex;
            var names = ability.enumNames;
            string enumName = abilityIndex >= 0 && abilityIndex < names.Length ? $"AbilityType.{names[abilityIndex]}" : null;
            using var column = BilingualFields.LabelsFor(position, LevelLabel);
            EditorGUI.PropertyField(position, ability, WithCode("Kỹ năng", "ability", enumName));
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
                ProgressionCostInspector.DrawValue($"Max Level Cost · Chi phí lên tối đa ({upgrades.Length})", total.Format());
                if (upgrades.Any(upgrade => upgrade.Asset && upgrade.Asset.DevStartLevel >= 0))
                {
                    var authoredTotal = new Budget();
                    foreach (var upgrade in upgrades) authoredTotal.Add(UpgradeBudget(upgrade.Asset, true));
                    ProgressionCostInspector.DrawValue("Configured Cost · Giá cấu hình của tất cả các cấp", authoredTotal.Format());
                }
                EditorGUILayout.HelpBox("Chi phí người chơi trả được tính từ cấp khởi đầu do Dev Start Level quy định.", MessageType.None);

                showUpgrades = EditorGUILayout.Foldout(showUpgrades, "Upgrades · Từng nâng cấp", true);
                if (showUpgrades)
                    foreach (var upgrade in upgrades)
                        ProgressionCostInspector.DrawAsset(upgrade.Asset, upgrade.Asset ? upgrade.Asset.Title : "Thiếu nâng cấp",
                            upgrade.Asset ? upgrade.Asset.LevelsCount : 0, upgrade.Cost.Format());
            }

            if (BilingualFields.DrawAll(serializedObject)) Repaint();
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
                ProgressionCostInspector.DrawValue("Player Cost · Chi phí người chơi trả để lên tối đa", UpgradeBudget(upgrade).Format());
                if (upgrade.DevStartLevel >= 0)
                    ProgressionCostInspector.DrawValue("Configured Cost · Giá cấu hình của tất cả các cấp", UpgradeBudget(upgrade, true).Format());
                if (upgrade.LevelsCount > 0)
                    EditorGUILayout.LabelField($"Cấp khởi đầu {Math.Max(0L, (long)upgrade.DevStartLevel + 1)} · Cấp tối đa {upgrade.LevelsCount}");
            }

            if (BilingualFields.DrawAll(serializedObject)) Repaint();
        }
    }

    [CustomPropertyDrawer(typeof(EquipmentElementPerLevelEnhancement))]
    internal sealed class EquipmentElementPerLevelEnhancementDrawer : PropertyDrawer
    {
        private static readonly GUIContent Amount = WithCode("Mức cộng mỗi cấp", "amount",
            "Giá trị này nhân với số cấp được tính thưởng và cộng vào chỉ số đã quay ở +0. Với chỉ số theo %, nhập điểm phần trăm.");
        private static readonly GUIContent MaximumLevel = WithCode("Cấp cuối tính thưởng", "maximumLevel",
            "Nhập 0 để cộng đến trần cường hóa của món. Ví dụ nhập 4 để cộng đều từ +1 đến +4 và giữ phần đã cộng ở các cấp sau.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            property.FindPropertyRelative("enabled").boolValue
                ? 3f * EditorGUIUtility.singleLineHeight + 2f * EditorGUIUtility.standardVerticalSpacing
                : EditorGUIUtility.singleLineHeight;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var toggleLabel = WithCode("Tăng đều mỗi cấp", property.name,
                "Bật để cộng một mức cố định mỗi cấp. Có thể đặt thưởng riêng ở danh sách mốc bên dưới.");
            var enabled = property.FindPropertyRelative("enabled");
            bool showValues = enabled.boolValue;
            var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            using (new EditorGUI.PropertyScope(position, label, property))
            {
                using (BilingualFields.LabelsFor(row, .92f, toggleLabel))
                    EditorGUI.PropertyField(row, enabled, toggleLabel);
                if (!showValues) return;

                using (new EditorGUI.IndentLevelScope())
                using (BilingualFields.LabelsFor(row, Amount, MaximumLevel))
                {
                    float step = row.height + EditorGUIUtility.standardVerticalSpacing;
                    row.y += step;
                    EditorGUI.PropertyField(row, property.FindPropertyRelative("amount"), Amount);
                    row.y += step;
                    EditorGUI.PropertyField(row, property.FindPropertyRelative("maximumLevel"), MaximumLevel);
                }
            }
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
                EditorGUILayout.LabelField("Max Level Cost · Chi phí hero lên cấp tối đa", EditorStyles.boldLabel);
                DrawValue("Unlock Cost · Mở khóa ban đầu", unlocked ? "Đã mở sẵn" : HeroUnlockBudget(hero).Format());
                DrawValue("Upgrade Cost · Nâng từ cấp 1", $"{upgrade.Format()} + {shards:N0} thẻ hero");
                if (!unlocked) DrawValue("Unlock And Max · Mở khóa và nâng tối đa", $"{HeroBudget(hero).Format()} + {shards:N0} thẻ hero");
                if (hero.HeroLevelCount > 0) EditorGUILayout.LabelField($"Max Level · Cấp tối đa {hero.HeroLevelCount}");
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
                    if (asset && GUILayout.Button("Open · Mở", EditorStyles.miniButton, GUILayout.Width(76)))
                        Selection.activeObject = asset;
                }
                if (assetName != null) EditorGUILayout.LabelField(assetName, EditorStyles.miniLabel);
                EditorGUILayout.LabelField(value, EditorStyles.wordWrappedLabel);
            }
        }
    }
}
