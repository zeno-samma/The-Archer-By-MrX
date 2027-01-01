using System;
using System.Collections.Generic;
using MrX.Abilities;
using MrX.Armory;
using MrX.GiftCodes;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    /// <summary>
    /// Applies the two-language names to the groups nested in a ScriptableObject, wherever they appear.
    /// A new nested type needs one more line here. BilingualFieldsVerification reports the missing ones.
    /// </summary>
    [CustomPropertyDrawer(typeof(MrX.Abilities.AbilityRarityData))]
    [CustomPropertyDrawer(typeof(MrX.Achievements.AchievementCategoryDefinition))]
    [CustomPropertyDrawer(typeof(MrX.Achievements.AchievementDefinition))]
    [CustomPropertyDrawer(typeof(MrX.Achievements.AchievementFeatureUnlock))]
    [CustomPropertyDrawer(typeof(MrX.Armory.EquipmentElementActivation))]
    [CustomPropertyDrawer(typeof(MrX.Armory.EquipmentElementActivationBonus))]
    [CustomPropertyDrawer(typeof(MrX.Armory.EquipmentElementEnhancementStep))]
    [CustomPropertyDrawer(typeof(MrX.Armory.EquipmentEnhancementSettings.LevelValue))]
    [CustomPropertyDrawer(typeof(MrX.Armory.EquipmentEnhancementSettings.StoneValue))]
    [CustomPropertyDrawer(typeof(MrX.Armory.EquipmentQualityDisplay))]
    [CustomPropertyDrawer(typeof(MrX.Armory.FixedEquipmentStat))]
    [CustomPropertyDrawer(typeof(MrX.Armory.HeroAbilityVariant))]
    [CustomPropertyDrawer(typeof(MrX.Armory.HeroLevel))]
    [CustomPropertyDrawer(typeof(MrX.Armory.HeroProfile))]
    [CustomPropertyDrawer(typeof(MrX.Armory.HeroProfileLine))]
    [CustomPropertyDrawer(typeof(MrX.Armory.ItemLevel))]
    [CustomPropertyDrawer(typeof(MrX.Armory.ItemRarityData))]
    [CustomPropertyDrawer(typeof(MrX.GiftCodes.GiftCode))]
    [CustomPropertyDrawer(typeof(MrX.GiftCodes.GiftCodeReward))]
    [CustomPropertyDrawer(typeof(MrX.Armory.ItemTypeData))]
    [CustomPropertyDrawer(typeof(MrX.Armory.RuneBalanceSettings.Rule))]
    [CustomPropertyDrawer(typeof(MrX.Armory.WeaponAnimation))]
    [CustomPropertyDrawer(typeof(MrX.Armory.WeaponAnimationSetData))]
    [CustomPropertyDrawer(typeof(MrX.Audio.AudioSample))]
    [CustomPropertyDrawer(typeof(MrX.CampaignPacingSettings.StageFactors))]
    [CustomPropertyDrawer(typeof(MrX.ChestData))]
    [CustomPropertyDrawer(typeof(MrX.ChestSpawnData))]
    [CustomPropertyDrawer(typeof(MrX.Combat.CombatPowerTier))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcCharacterBaseStats.LevelStats))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcCharacterBaseStats.PotentialPreset))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcEnemyStatsData.NpcBinding))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcCurve))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcCurvePoint))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcElementValue))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcProfile))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcRankCurveSet))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcRankRow))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcRow))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcSkillEntry))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcSkillProfile))]
    [CustomPropertyDrawer(typeof(MrX.Combat.PcNpcTables))]
    [CustomPropertyDrawer(typeof(MrX.Crafting.CraftingLootSettings))]
    [CustomPropertyDrawer(typeof(MrX.Crafting.CraftingMaterialData))]
    [CustomPropertyDrawer(typeof(MrX.Crafting.CraftingRecipe))]
    [CustomPropertyDrawer(typeof(MrX.Currency.CurrencyData))]
    [CustomPropertyDrawer(typeof(MrX.Development.DeveloperToolsSettings.AlphaRuneEntry))]
    [CustomPropertyDrawer(typeof(MrX.Development.DeveloperToolsSettings.StarterLoadout))]
    [CustomPropertyDrawer(typeof(MrX.Drop.DropData))]
    [CustomPropertyDrawer(typeof(MrX.Enemy.EnemyData))]
    [CustomPropertyDrawer(typeof(MrX.Enemy.EnemyStatBonuses))]
    [CustomPropertyDrawer(typeof(MrX.EnemyDropData.HPZone))]
    [CustomPropertyDrawer(typeof(MrX.EnemyOverrideData))]
    [CustomPropertyDrawer(typeof(MrX.EnemySpawnData))]
    [CustomPropertyDrawer(typeof(MrX.ExperienceDataLevel))]
    [CustomPropertyDrawer(typeof(MrX.HeavenlyTowerBalanceSettings.Floor))]
    [CustomPropertyDrawer(typeof(MrX.HeavenlyTowerBalanceSettings.RewardBand))]
    [CustomPropertyDrawer(typeof(MrX.HeroShardDrop))]
    [CustomPropertyDrawer(typeof(MrX.Localization.TranslationEntry))]
    [CustomPropertyDrawer(typeof(MrX.LoginGifts.LoginGiftDay))]
    [CustomPropertyDrawer(typeof(MrX.LoginGifts.LoginGiftReward))]
    [CustomPropertyDrawer(typeof(MrX.PrefabData))]
    [CustomPropertyDrawer(typeof(MrX.Progression.AccountProgressionConfig.Level))]
    [CustomPropertyDrawer(typeof(MrX.Quests.DailyQuestDefinition))]
    [CustomPropertyDrawer(typeof(MrX.Quests.DailyQuestMilestone))]
    [CustomPropertyDrawer(typeof(MrX.Rewards.BossStoneQuantity))]
    [CustomPropertyDrawer(typeof(MrX.Rewards.BossStoneReward))]
    [CustomPropertyDrawer(typeof(MrX.Rewards.EquipmentChestData.RarityPool))]
    [CustomPropertyDrawer(typeof(MrX.Rewards.LuckyGiftReward))]
    [CustomPropertyDrawer(typeof(MrX.Rewards.LuckyPrize))]
    [CustomPropertyDrawer(typeof(MrX.Rewards.LuckyWheelEventSettings))]
    [CustomPropertyDrawer(typeof(MrX.Rewards.LuckyWheelMilestone))]
    [CustomPropertyDrawer(typeof(MrX.RoomData))]
    [CustomPropertyDrawer(typeof(MrX.Shop.ShopOffer))]
    [CustomPropertyDrawer(typeof(MrX.Skills.ArrowRainSettings))]
    [CustomPropertyDrawer(typeof(MrX.Skills.DashSettings))]
    [CustomPropertyDrawer(typeof(MrX.Skills.HeroSkillBranch))]
    [CustomPropertyDrawer(typeof(MrX.Skills.SkillTreeNode))]
    [CustomPropertyDrawer(typeof(MrX.StageClearReward))]
    [CustomPropertyDrawer(typeof(MrX.StageDifficultyStarRewards))]
    [CustomPropertyDrawer(typeof(MrX.StageDifficultyTuning))]
    [CustomPropertyDrawer(typeof(MrX.StageStarReward))]
    [CustomPropertyDrawer(typeof(MrX.StatData))]
    [CustomPropertyDrawer(typeof(MrX.TestingPreset))]
    [CustomPropertyDrawer(typeof(MrX.TransformData))]
    [CustomPropertyDrawer(typeof(MrX.UI.MenuHeroAnimationSequence.Step))]
    [CustomPropertyDrawer(typeof(MrX.UI.WorldSpaceIndicatorData))]
    [CustomPropertyDrawer(typeof(MrX.Upgrades.UpgradeLevel))]
    [CustomPropertyDrawer(typeof(MrX.WaveData))]
    [CustomPropertyDrawer(typeof(MrX.Weapon.WeaponBaseStats))]
    [CustomPropertyDrawer(typeof(MrX.Weapon.WeaponStatRange))]
    [CustomPropertyDrawer(typeof(AbilityLevel), true)]
    [CustomPropertyDrawer(typeof(StageUnlockCondition), true)]
    internal sealed class BilingualGroupDrawer : PropertyDrawer
    {
        // The equipment names describe multipliers. A hero stores the base value itself.
        private static readonly StatType[] HeroStats =
        {
            StatType.Damage, StatType.HP, StatType.AttackSpeed, StatType.MovementSpeed,
            StatType.HPRecovery, StatType.CriticalChance, StatType.DamageReduction
        };

        private static string StatName(StatType type) => type switch
        {
            StatType.Damage => "Sức công",
            StatType.HP => "Máu",
            StatType.AttackSpeed => "Số đòn mỗi giây",
            StatType.MovementSpeed => "Tốc độ chạy (mét/giây)",
            StatType.HPRecovery => "Hồi máu mỗi đợt quái (điểm)",
            StatType.CriticalChance => "Tỉ lệ chí mạng (%)",
            StatType.DamageReduction => "Hệ số sát thương nhận (1 = nhận đủ)",
            _ => EquipmentStatLabels.Name(type)
        };

        // A managed reference stores its concrete type in the value, not in the field.
        private Type GroupOf(SerializedProperty property) =>
            property.propertyType == SerializedPropertyType.ManagedReference
                ? property.managedReferenceValue?.GetType()
                : ConcreteType(property);

        private Type ConcreteType(SerializedProperty property)
        {
            var type = BilingualFields.ElementType(fieldInfo.FieldType);
            return type.IsGenericParameter || type.ContainsGenericParameters || type.IsAbstract ? BilingualFields.TypeOf(property) : type;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return height;
            var group = GroupOf(property);
            foreach (var child in Children(property))
            {
                height += EditorGUIUtility.standardVerticalSpacing + (NeedsOwnLine(group, child)
                    ? BilingualFields.HeightBelow(child, BilingualFields.Text(group, child), Room(child))
                    : EditorGUI.GetPropertyHeight(child, BilingualFields.Label(group, child), true));
            }
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var group = GroupOf(property);
            var row = new Rect(position) { height = EditorGUIUtility.singleLineHeight };
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, Header(group, property, label), true);
            if (!property.isExpanded) return;

            float previousWidth = EditorGUIUtility.labelWidth;
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUIUtility.labelWidth = WidenLabels(group, property, position.width, previousWidth);
                foreach (var child in Children(property))
                {
                    var name = BilingualFields.Label(group, child);
                    row.y = row.yMax + EditorGUIUtility.standardVerticalSpacing;
                    if (NeedsOwnLine(group, child))
                    {
                        row.height = BilingualFields.HeightBelow(child, name.text, Room(child));
                        BilingualFields.FieldBelow(row, child, name);
                        continue;
                    }
                    row.height = EditorGUI.GetPropertyHeight(child, name, true);
                    if (group == typeof(StatData) && child.name == "statType") DrawStatType(row, child, name);
                    else EditorGUI.PropertyField(row, child, name, true);
                }
            }
            EditorGUIUtility.labelWidth = previousWidth;
        }

        // Height is asked before the row width is known, so both passes use the same estimate:
        // the Inspector minus its margins, 30 px per surrounding list and 15 px per level.
        private static float RowWidth(SerializedProperty child)
        {
            int lists = child.propertyPath.Split(new[] { ".Array.data[" }, StringSplitOptions.None).Length - 1;
            return EditorGUIUtility.currentViewWidth - 45f - 30f * lists;
        }

        private static float Room(SerializedProperty child) => RowWidth(child) - child.depth * 15f;

        // The stat type has its own list of choices and a short name, so it always stays on one line.
        private static bool NeedsOwnLine(Type group, SerializedProperty child) =>
            !(group == typeof(StatData) && child.name == "statType") && BilingualFields.NeedsOwnLine(child,
                BilingualFields.Text(group, child), RowWidth(child) * BilingualFields.WidestLabelShare - child.depth * 15f);

        // Unity narrows the label column at every nesting level, which would cut the longer two-language names.
        private static float WidenLabels(Type group, SerializedProperty property, float width, float current)
        {
            float widest = 0f;
            foreach (var child in Children(property))
                if (BilingualFields.SharesLine(child) && !NeedsOwnLine(group, child))
                    widest = Mathf.Max(widest, BilingualFields.TextWidth(BilingualFields.Text(group, child)));
            widest += EditorGUI.indentLevel * 15f + 4f;
            return Mathf.Clamp(widest, current, Mathf.Max(current, width * BilingualFields.WidestLabelShare));
        }

        private static GUIContent Header(Type group, SerializedProperty property, GUIContent label)
        {
            if (group == typeof(StatData))
            {
                var type = (StatType)property.FindPropertyRelative("statType").intValue;
                return new GUIContent($"{type} · {StatName(type)}", label.tooltip);
            }
            if (group == typeof(HeroAbilityVariant))
            {
                string title = property.FindPropertyRelative("title.vietnamese").stringValue;
                return new GUIContent($"{label.text} · {(title.Length > 0 ? title : EnumText(property, "type"))}", label.tooltip);
            }
            if (property.propertyType == SerializedPropertyType.ManagedReference)
                return new GUIContent($"{label.text} · {ConditionName(group)}", label.tooltip);
            if (!TryGetIndex(property, out int index)) return label;

            // Lists where the position itself is a level.
            if (group == typeof(HeroLevel) || group == typeof(MrX.Upgrades.UpgradeLevel) || group == typeof(MrX.Progression.AccountProgressionConfig.Level) || typeof(AbilityLevel).IsAssignableFrom(group))
                return new GUIContent($"Element {index} · Cấp {index + 1}", label.tooltip);
            if (group == typeof(StageUnlockCondition)) return label;

            // Unity titles a row by its first text field. Rows without one show their type instead of a bare number.
            if (group == typeof(GiftCodeReward)) return new GUIContent($"Element {index} · {EnumText(property, "kind")}", label.tooltip);
            foreach (string key in new[] { "enemyType", "chestType", "dropType", "itemType", "rarityType", "rarity", "category" })
                if (label.text.StartsWith("Element ") && property.FindPropertyRelative(key)?.propertyType == SerializedPropertyType.Enum)
                    return new GUIContent($"{label.text} · {EnumText(property, key)}", label.tooltip);
            return label;
        }

        private static string ConditionName(Type type) => type?.Name switch
        {
            null => "Trống",
            nameof(AllStagesCompletedCondition) => "Thắng mọi ải trong danh sách",
            nameof(AnyStageCompletedCondition) => "Thắng một ải trong danh sách",
            nameof(ClearStageThroughDifficultyCondition) => "Thắng một ải ở độ khó yêu cầu",
            nameof(PurchasedCondition) => "Mua bằng tiền",
            _ => ObjectNames.NicifyVariableName(type.Name)
        };

        // Enum names are already written as "Name · Tên". A row title only needs the second half.
        private static string EnumText(SerializedProperty property, string field)
        {
            var value = property.FindPropertyRelative(field);
            if (value.enumValueIndex < 0) return value.intValue.ToString();
            string name = value.enumDisplayNames[value.enumValueIndex];
            int split = name.IndexOf(" · ", StringComparison.Ordinal);
            return split < 0 ? name : name.Substring(split + 3);
        }

        private static bool TryGetIndex(SerializedProperty property, out int index)
        {
            string path = property.propertyPath;
            int start = path.LastIndexOf('[') + 1;
            index = -1;
            return path.EndsWith("]") && start > 0 && int.TryParse(path.Substring(start, path.Length - start - 1), out index);
        }

        private static void DrawStatType(Rect row, SerializedProperty property, GUIContent label)
        {
            var current = (StatType)property.intValue;
            var types = new List<StatType>(HeroStats);
            if (!types.Contains(current)) types.Add(current);
            label = EditorGUI.BeginProperty(row, label, property);
            EditorGUI.BeginChangeCheck();
            int selected = EditorGUI.Popup(row, label, types.IndexOf(current),
                types.ConvertAll(type => new GUIContent($"{type} · {StatName(type)}")).ToArray());
            if (EditorGUI.EndChangeCheck()) property.intValue = (int)types[selected];
            EditorGUI.EndProperty();
        }

        private static IEnumerable<SerializedProperty> Children(SerializedProperty property)
        {
            var child = property.Copy();
            var end = property.GetEndProperty();
            for (bool enter = true; child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end); enter = false)
                if (IsUsed(property, child)) yield return child.Copy();
        }

        // A gift code has many options. Only the boxes that do something right now are shown.
        private static bool IsUsed(SerializedProperty property, SerializedProperty child)
        {
            if (property.type == nameof(GiftCode))
                return child.name switch
                {
                    "startsAt" => property.FindPropertyRelative("hasStart").boolValue,
                    "endsAt" => property.FindPropertyRelative("hasEnd").boolValue,
                    _ => true
                };
            if (property.type != nameof(GiftCodeReward)) return true;
            var kind = (GiftCodeRewardKind)property.FindPropertyRelative("kind").intValue;
            return child.name switch
            {
                "currencyId" => kind == GiftCodeRewardKind.Currency,
                "material" => kind == GiftCodeRewardKind.Material,
                "item" or "matchEquippedHero" => kind == GiftCodeRewardKind.Equipment,
                "rune" => kind == GiftCodeRewardKind.Rune,
                "hero" => kind == GiftCodeRewardKind.HeroCards,
                _ => true
            };
        }
    }
}
