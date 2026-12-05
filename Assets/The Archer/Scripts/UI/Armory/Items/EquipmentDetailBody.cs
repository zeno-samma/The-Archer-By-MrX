using System;
using MrX.Abilities;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Localization;
using MrX.Progression;
using MrX.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentDetailBody : MonoBehaviour
    {
        private const int FinalEnhancement = 16;

        [SerializeField] private AbilitiesDatabase abilityDatabase;
        [SerializeField] private GameObject attackBlock, setSection, enhancementSection, progressionSection, abilitySection;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title, enhancementLabel, classification, requirement, tier;
        [SerializeField] private TMP_Text statsTitle, statValueHeading;
        [SerializeField] private TMP_Text setName, setCount, enhancementCount, progressionLabel, abilitiesLabel, itemRarity;
        [SerializeField] private GameObject setPieceCards, setPieceText;
        [SerializeField] private TMP_Text[] setPieceTextRows;
        [SerializeField] private StatRow[] fixedStats, stats;
        [SerializeField] private PieceRow[] pieces;
        [SerializeField] private BonusRow[] setBonuses, enhancementBonuses;

        private List<StatRow> fixedStatRows, statRows;
        private List<BonusRow> setBonusRows, enhancementBonusRows;
        private readonly List<StatType> visibleStatTypes = new List<StatType>();
        private readonly List<EquipmentStatData> currentStatGroup = new List<EquipmentStatData>();
        private readonly List<EquipmentStatData> otherStatGroup = new List<EquipmentStatData>();
        private readonly HashSet<AbilityType> displayedCurrentSkills = new HashSet<AbilityType>();

        private static readonly Color Active = new Color32(168, 236, 202, 255);
        private static readonly Color Inactive = new Color32(156, 181, 203, 255);
        private static readonly Color Gold = new Color32(255, 203, 113, 255);

        private static readonly StatType[] StatOrder =
        {
            StatType.PhysicalAttackPercent, StatType.Damage, StatType.Accuracy, StatType.HP, StatType.AttackSpeed, StatType.MovementSpeed,
            StatType.HPRecovery, StatType.CriticalChance, StatType.DamageReduction, StatType.LifeRegeneration,
            StatType.StaminaRecoveryPerFiveSeconds
        };

        internal bool Bind(ItemData item, ItemSaveData owned, ArmoryManager armory, ItemLevel comparedLevel = null,
            bool showDeltas = false, bool showSetUpgrade = false, bool useCompactSetPieces = false)
        {
            if (item == null || owned == null) return false;
            var level = armory.GetResolvedItemLevel(item, owned.Level);
            var next = armory.GetResolvedItemLevel(item, owned.Level + 1);
            return BindDetails(item, owned, armory, level, next, comparedLevel, showDeltas, showSetUpgrade,
                upgradePreview: false, useCompactSetPieces: useCompactSetPieces);
        }

        internal bool BindUpgrade(ItemData item, ItemSaveData owned, ArmoryManager armory, ItemLevel current, ItemLevel next)
        {
            if (item == null || owned == null) return false;
            return BindDetails(item, owned, armory, current, next, null, false, false, upgradePreview: true);
        }

        private bool BindDetails(ItemData item, ItemSaveData owned, ArmoryManager armory, ItemLevel level, ItemLevel next,
            ItemLevel comparedLevel, bool showDeltas, bool showSetUpgrade, bool upgradePreview, bool useCompactSetPieces = false)
        {
            if (level == null) return false;

            var set = item.EquipmentSet;
            var weapon = item as WeaponData;
            bool usesBaseStats = weapon?.UsesBaseStats == true;
            bool previewNext = upgradePreview && next != null;
            int enhancementCap = Mathf.Max(0, item.ItemLevelCount - 1);
            int enhancement = Mathf.Clamp(owned.Level, 0, enhancementCap);
            bool showEnhancement = set != null || enhancementCap > 8 || HasEnhancementRewards(item);
            icon.sprite = item.Icon;
            title.text = Text(item.ItemName);
            enhancementLabel.text = upgradePreview
                ? (previewNext ? $"+{enhancement} → +{enhancement + 1}" : $"+{enhancement}")
                : (showEnhancement ? $"+{enhancement}" : string.Format(Text("Lv. {0}"), owned.Level + 1));
            itemRarity.text = Text(level.ItemRarity.ToString());
            var rarity = armory.GetItemRarityData(level.ItemRarity);
            if (rarity != null) itemRarity.color = rarity.MainColor;
            classification.text = $"{Text(item.ItemType.ToString())}  ·  {ClassText(item, armory)}";
            requirement.text = string.Format(Text("Level {0}"), (long)item.PlayerLevelThreshold + 1);
            tier.text = string.Format(Text("Level {0}"), set != null ? set.Tier : owned.Level + 1);
            requirement.color = item.MeetsPlayerLevelRequirement(PlayerProgression.Current.Level) ? Active : Gold;

            bool showsBaseStats = BindFixedStats(level);
            statsTitle.text = Text(showsBaseStats || weapon != null ? "Enhanceable Stats"
                : item.UsesInitialEquipmentStats || set == null ? "Base Stats" : "Bonus Stats");
            if (statValueHeading != null)
                statValueHeading.text = previewNext ? $"{Text("Current")} → {Text("Next")}" : Text("Rolled value");
            BindStats(level, previewNext ? next : comparedLevel, usesBaseStats, previewNext, showDeltas);

            setSection.SetActive(set != null);
            enhancementSection.SetActive(showEnhancement);
            displayedCurrentSkills.Clear();
            if (set != null)
            {
                int equippedCount = armory.GetEquippedSetPieceCount(set);
                setName.text = Text(set.DisplayName);
                setCount.text = $"{equippedCount}/{set.Pieces.Count}";
                BindSetPieces(set.Pieces, armory, useCompactSetPieces);
                BindMilestones(ref setBonusRows, setBonuses, set.SetBonuses, equippedCount, false);
            }
            if (showEnhancement)
            {
                enhancementCount.text = $"{enhancement}/{enhancementCap}";
                BindEnhancementMilestones(item, level, enhancement, enhancementCap);
            }

            bool showUpgrade = !upgradePreview && (set == null || showSetUpgrade);
            progressionSection.SetActive(showUpgrade);
            if (showUpgrade)
            {
                string nextLevel = showEnhancement ? $"+{owned.Level + 1}" : (owned.Level + 2).ToString();
                progressionLabel.text = next?.Price == null ? Text("Max Level")
                    : string.Format(Text("Next level {0} · {1} {2}"), nextLevel,
                        next.Price.Amount.ToString("N0"), Text(next.Price.CurrencyId == "gold" ? "Gold" : next.Price.CurrencyId));
                if (next?.Stats != null)
                {
                    var changes = new List<string>();
                    foreach (var stat in next.Stats)
                    {
                        if (stat == null || !stat.IsVisibleOnUI) continue;
                        changes.Add($"{StatName(stat.StatType)}  {FormatEquipmentStat(stat.StatType, stat.Value)}  ({FormatRange(stat)})");
                    }
                    if (changes.Count > 0) progressionLabel.text += "\n" + string.Join("\n", changes);
                }
            }

            string currentAbilities = string.Join("\n", AbilityNames(level));
            string nextAbilities = showEnhancement ? string.Empty : string.Join("\n", AbilityNames(next, level));
            abilitySection.SetActive(currentAbilities.Length > 0 || nextAbilities.Length > 0);
            abilitiesLabel.text = (currentAbilities.Length > 0 ? Text("Current abilities") + "\n" + currentAbilities : string.Empty)
                + (currentAbilities.Length > 0 && nextAbilities.Length > 0 ? "\n" : string.Empty)
                + (nextAbilities.Length > 0 ? Text("Next level abilities") + "\n" + nextAbilities : string.Empty);
            return true;
        }

        private void BindStats(ItemLevel level, ItemLevel other, bool baseStats, bool previewNext, bool showDeltas)
        {
            statRows ??= new List<StatRow>(stats);
            visibleStatTypes.Clear();
            CollectVisibleStatTypes(level);
            CollectVisibleStatTypes(other);
            visibleStatTypes.Sort(CompareStatTypes);

            int rowIndex = 0;
            foreach (var type in visibleStatTypes)
            {
                CollectVisibleStats(level, type, currentStatGroup);
                CollectVisibleStats(other, type, otherStatGroup);
                int entryCount = Mathf.Max(currentStatGroup.Count, otherStatGroup.Count);
                for (int i = 0; i < entryCount; i++, rowIndex++)
                {
                    var current = i < currentStatGroup.Count ? currentStatGroup[i] : null;
                    var compared = i < otherStatGroup.Count ? otherStatGroup[i] : null;
                    float delta = 0f;
                    if (showDeltas && other != null)
                    {
                        if (i == 0) delta = level.GetStatValue(type) - other.GetStatValue(type);
                        else if (current != null && compared != null) delta = current.Value - compared.Value;
                    }
                    GetStatRow(statRows, stats, rowIndex).Bind(type, current, baseStats, delta, previewNext, compared);
                }
            }
            for (; rowIndex < statRows.Count; rowIndex++) statRows[rowIndex].root.SetActive(false);
        }

        private void CollectVisibleStatTypes(ItemLevel level)
        {
            if (level?.Stats == null) return;
            foreach (var stat in level.Stats)
                if (stat != null && stat.IsVisibleOnUI && !visibleStatTypes.Contains(stat.StatType))
                    visibleStatTypes.Add(stat.StatType);
        }

        private static void CollectVisibleStats(ItemLevel level, StatType type, List<EquipmentStatData> result)
        {
            result.Clear();
            if (level?.Stats == null) return;
            foreach (var stat in level.Stats)
                if (stat != null && stat.IsVisibleOnUI && stat.StatType == type)
                    result.Add(stat);
        }

        private static int CompareStatTypes(StatType first, StatType second)
        {
            int firstIndex = Array.IndexOf(StatOrder, first);
            int secondIndex = Array.IndexOf(StatOrder, second);
            if (firstIndex < 0) firstIndex = int.MaxValue;
            if (secondIndex < 0) secondIndex = int.MaxValue;
            int order = firstIndex.CompareTo(secondIndex);
            return order == 0 ? ((int)first).CompareTo((int)second) : order;
        }

        private void BindSetPieces(IReadOnlyList<ItemData> members, ArmoryManager armory, bool useCompactSetPieces)
        {
            bool compact = setPieceText != null && useCompactSetPieces;
            if (setPieceText != null)
            {
                setPieceCards.SetActive(!compact);
                setPieceText.SetActive(compact);
            }

            if (compact)
            {
                var names = new List<string>(members.Count);
                string equippedColor = ColorUtility.ToHtmlStringRGB(Active);
                foreach (var member in members)
                {
                    if (member == null) continue;
                    string name = Text(member.ItemName);
                    bool equipped = armory.GetEquippedItemData(member.RuneTargetSlot) == member;
                    names.Add(equipped ? $"<color=#{equippedColor}><b>{name}</b></color>" : name);
                }

                var labels = names.ToArray();
                int firstCount = (labels.Length + 1) / 2;
                setPieceTextRows[0].text = string.Join(" · ", labels, 0, firstCount);
                setPieceTextRows[1].text = string.Join(" · ", labels, firstCount, labels.Length - firstCount);
                setPieceTextRows[0].gameObject.SetActive(firstCount > 0);
                setPieceTextRows[1].gameObject.SetActive(labels.Length > firstCount);
                return;
            }

            for (int i = 0; i < pieces.Length; i++)
            {
                var member = i < members.Count ? members[i] : null;
                bool equipped = member != null && armory.GetEquippedItemData(member.RuneTargetSlot) == member;
                pieces[i].Bind(member, equipped);
            }
        }

        private bool BindFixedStats(ItemLevel level)
        {
            fixedStatRows ??= new List<StatRow>(fixedStats);
            int rowIndex = 0;
            foreach (var stat in level.FixedStats)
            {
                if (stat is not { IsVisibleOnUI: true }) continue;
                GetStatRow(fixedStatRows, fixedStats, rowIndex++).BindFixed(stat);
            }

            bool showSection = rowIndex > 0;
            for (; rowIndex < fixedStatRows.Count; rowIndex++) fixedStatRows[rowIndex].root.SetActive(false);
            attackBlock.SetActive(showSection);
            return showSection;
        }

        private static StatRow GetStatRow(List<StatRow> rows, StatRow[] authored, int index)
        {
            if (index == rows.Count)
            {
                var template = authored[index % Mathf.Min(2, authored.Length)];
                rows.Add(template.Clone(rows[index - 1].root));
            }
            return rows[index];
        }

        private IEnumerable<string> AbilityNames(ItemLevel level, ItemLevel previous = null)
        {
            if (abilityDatabase == null || level == null) yield break;
            foreach (var grant in level.GetAttachedAbilityLevels())
            {
                if (displayedCurrentSkills.Contains(grant.Ability)) continue;
                var ability = abilityDatabase.GetAbility(grant.Ability);
                int skillLevel = grant.GetEffectiveLevel(ability);
                if (skillLevel > 0 && GetSkillLevel(previous, ability) != skillLevel && !string.IsNullOrWhiteSpace(ability.Title))
                    yield return $"{Text(ability.Title)} +{skillLevel}";
            }
        }

        private static int GetSkillLevel(ItemLevel level, AbilityData ability)
        {
            if (level == null || ability == null) return 0;
            foreach (var grant in level.GetAttachedAbilityLevels())
                if (grant.Ability == ability.AbilityType) return grant.GetEffectiveLevel(ability);
            return 0;
        }

        private static bool HasEnhancementRewards(ItemData item)
        {
            for (int i = 0; i < item.ItemLevelCount; i++)
            {
                var level = item.ItemLevels[i];
                if (level != null && ((level.EnhancementStats?.Count ?? 0) > 0 || (i > 0 && level.GetAttachedAbilityLevels().Count > 0)))
                    return true;
            }
            return false;
        }

        private static string ClassText(ItemData item, ArmoryManager armory)
        {
            if (item.ItemType != ItemType.Weapon && !item.HasHeroRestrictions) return Text("All classes");
            var names = new List<string>();
            foreach (var hero in armory.GetCompatibleItemHeroes(item))
            {
                string name = Text(hero.Class == HeroClass.Unassigned ? hero.Name : hero.Class.ToString());
                if (!string.IsNullOrWhiteSpace(name) && !names.Contains(name)) names.Add(name);
            }
            return names.Count == 0 ? Text("Unavailable") : string.Join(", ", names);
        }

        private void BindEnhancementMilestones(ItemData item, ItemLevel currentLevel, int current, int cap)
        {
            enhancementBonusRows ??= new List<BonusRow>(enhancementBonuses);
            int row = 0;
            int capStart = 0;
            var milestones = item.EquipmentSet?.EnhancementBonuses;
            for (int tier = 0; tier <= cap; tier++)
            {
                capStart = row;
                if (milestones != null)
                {
                    foreach (var milestone in milestones)
                        if (milestone.RequiredCount == tier)
                            GetBonusRow(enhancementBonusRows, enhancementBonuses, row++).Bind(milestone, current, true);
                }

                var level = item.ItemLevels[tier];
                if (level == null) continue;
                if (level.EnhancementStats != null)
                    foreach (var stat in level.EnhancementStats)
                        if (ItemLevel.IsValidEnhancementStat(stat) && stat.IsVisibleOnUI)
                            GetBonusRow(enhancementBonusRows, enhancementBonuses, row++).BindEnhancementStat(tier, stat, current >= tier);

                if (tier == 0 || abilityDatabase == null) continue;
                var previous = item.ItemLevels[tier - 1];
                foreach (var grant in level.GetAttachedAbilityLevels())
                {
                    var ability = abilityDatabase.GetAbility(grant.Ability);
                    int skillLevel = grant.GetEffectiveLevel(ability);
                    if (skillLevel <= 0 || string.IsNullOrWhiteSpace(ability.Title)) continue;
                    if (tier != FinalEnhancement && GetSkillLevel(previous, ability) == skillLevel) continue;
                    int ownedSkillLevel = GetSkillLevel(currentLevel, ability);
                    bool reached = current >= tier && ownedSkillLevel >= skillLevel;
                    if (reached && ownedSkillLevel == skillLevel) displayedCurrentSkills.Add(grant.Ability);
                    GetBonusRow(enhancementBonusRows, enhancementBonuses, row++).BindSkill(tier, ability.Title, skillLevel, reached);
                }
            }

            if (cap > 0 && cap != FinalEnhancement && capStart == row)
                GetBonusRow(enhancementBonusRows, enhancementBonuses, row++).BindMaximum(cap, current >= cap);

            for (; row < enhancementBonusRows.Count; row++)
                enhancementBonusRows[row].root.SetActive(false);
        }

        private static void BindMilestones(ref List<BonusRow> rows, BonusRow[] authored,
            IReadOnlyList<EquipmentBonusMilestone> milestones, int current, bool enhancement)
        {
            rows ??= new List<BonusRow>(authored);
            int count = milestones?.Count ?? 0;
            for (int i = 0; i < count; i++)
                GetBonusRow(rows, authored, i).Bind(milestones[i], current, enhancement);
            for (int i = count; i < rows.Count; i++)
                rows[i].root.SetActive(false);
        }

        private static BonusRow GetBonusRow(List<BonusRow> rows, BonusRow[] authored, int index)
        {
            if (index == rows.Count)
                rows.Add(authored[authored.Length - 1].Clone(rows[rows.Count - 1].root));
            return rows[index];
        }

        private static GameObject CloneAuthoredRow(GameObject template, GameObject previous)
        {
            bool wasActive = template.activeSelf;
            template.SetActive(false);
            try
            {
                var clone = Instantiate(template, template.transform.parent, false);
                clone.transform.SetSiblingIndex(previous.transform.GetSiblingIndex() + 1);
                return clone;
            }
            finally
            {
                template.SetActive(wasActive);
            }
        }

        private static T CloneReference<T>(T reference, GameObject template, GameObject clone) where T : Component =>
            reference != null ? FindClone(reference.transform, template.transform, clone.transform).GetComponent<T>() : null;

        private static Transform FindClone(Transform source, Transform template, Transform clone) =>
            source == template ? clone : FindClone(source.parent, template, clone).GetChild(source.GetSiblingIndex());

        private static string StatName(StatType type) => Text(type switch
        {
            StatType.Damage => "Physical Attack",
            StatType.BasePhysicalAttack => "Base Physical Attack",
            StatType.BaseMagicAttack => "Base Magic Attack",
            StatType.PhysicalAttackPercent => "Physical Attack Bonus",
            StatType.DodgeRating => "Dodge Rating",
            StatType.PhysicalResistance => "Physical Resistance",
            StatType.FireResistance => "Fire Resistance",
            StatType.ColdResistance => "Cold Resistance",
            StatType.PoisonResistance => "Poison Resistance",
            StatType.LightningResistance => "Lightning Resistance",
            StatType.HP => "Maximum life",
            StatType.AttackSpeed => "Attack Speed",
            StatType.MovementSpeed => "Movement Speed",
            StatType.HPRecovery => "HP Recovery per wave",
            StatType.LifeRegeneration => "HP Recovery per second",
            StatType.StaminaRecoveryPerFiveSeconds => "Stamina Recovery every 5 seconds",
            StatType.CriticalChance => "Critical Chance",
            StatType.DamageReduction => "Damage Taken",
            StatType.Accuracy => "Accuracy",
            _ => type.ToString()
        });

        private static string Unit(StatType type) => type switch
        {
            StatType.AttackSpeed or StatType.MovementSpeed or StatType.DamageReduction => "×",
            StatType.CriticalChance or StatType.PhysicalAttackPercent => "%",
            _ => string.Empty
        };

        private static string Text(string value) => MenuLanguage.Text(value);
        private static string Number(float value) => value.ToString("0.###");

        internal static string FormatEquipmentStat(StatType type, float value, bool signed = false)
        {
            float units = EquipmentStatData.WholeUnits(type, value);
            return units.ToString(signed ? "+0;-0;0" : "0") + (EquipmentStatData.UsesPercentUnits(type) ? "%" : "");
        }

        private static string FormatRange(EquipmentStatData stat) =>
            FormatRange(stat.StatType, stat.MinValue, stat.MaxValue);

        private static string FormatRange(StatType type, float min, float max) =>
            $"{EquipmentStatData.WholeUnits(type, min):0}–{FormatEquipmentStat(type, max)}";

        [Serializable]
        private sealed class StatRow
        {
            public GameObject root;
            public TMP_Text name, value, range, change;

            public StatRow Clone(GameObject previous)
            {
                var clone = CloneAuthoredRow(root, previous);
                return new StatRow
                {
                    root = clone,
                    name = CloneReference(name, root, clone),
                    value = CloneReference(value, root, clone),
                    range = CloneReference(range, root, clone),
                    change = CloneReference(change, root, clone)
                };
            }

            public void Bind(StatType type, EquipmentStatData stat, bool baseStat, float delta,
                bool preview, EquipmentStatData next)
            {
                root.SetActive(true);
                name.text = baseStat && type == StatType.Accuracy ? Text("Hit Rating") : StatName(type);
                string currentValue = FormatStatValue(stat);
                value.text = preview
                    ? $"<color=#9CB5CB>{currentValue} →</color> {FormatStatValue(next)}"
                    : currentValue;
                var rangeStat = preview ? next : stat;
                range.text = rangeStat == null ? "—" : FormatRange(rangeStat);
                if (change == null) return;
                bool improved = type == StatType.DamageReduction ? delta < 0 : delta > 0;
                change.text = EquipmentStatData.WholeUnits(type, delta) == 0f ? string.Empty : FormatEquipmentStat(type, delta, signed: true);
                change.color = improved ? Active : new Color32(255, 144, 132, 255);
            }

            public void BindFixed(FixedEquipmentStat stat)
            {
                root.SetActive(true);
                name.text = StatName(stat.StatType);
                value.text = FormatEquipmentStat(stat.StatType, stat.Value, signed: !ItemLevel.IsEnhancementMultiplier(stat.StatType));
                range.text = stat.HasRollRange ? FormatRange(stat.StatType, stat.Min, stat.Max) : "—";
                if (change != null) change.text = string.Empty;
            }

            private static string FormatStatValue(EquipmentStatData stat) => stat == null ? "—" :
                FormatEquipmentStat(stat.StatType, stat.Value, signed: !ItemLevel.IsEnhancementMultiplier(stat.StatType));
        }

        [Serializable]
        private sealed class PieceRow
        {
            public GameObject root;
            public Image icon, marker;
            public TMP_Text name;

            public void Bind(ItemData data, bool equipped)
            {
                root.SetActive(data != null);
                if (data == null) return;
                icon.sprite = data.Icon;
                icon.color = equipped ? Color.white : new Color32(186, 199, 211, 220);
                name.text = Text(data.ItemName);
                marker.color = equipped ? Active : Inactive;
            }
        }

        [Serializable]
        private sealed class BonusRow
        {
            public GameObject root;
            public Image background;
            public TMP_Text threshold, name, value;

            public BonusRow Clone(GameObject previous)
            {
                var clone = CloneAuthoredRow(root, previous);
                return new BonusRow
                {
                    root = clone,
                    background = CloneReference(background, root, clone),
                    threshold = CloneReference(threshold, root, clone),
                    name = CloneReference(name, root, clone),
                    value = CloneReference(value, root, clone)
                };
            }

            public void Bind(EquipmentBonusMilestone milestone, int current, bool enhancement)
            {
                string milestoneLabel = enhancement ? $"+{milestone.RequiredCount}" : string.Format(Text("{0} pieces"), milestone.RequiredCount);
                string prefix = milestone.Amount >= 0f ? "+" : string.Empty;
                Show(milestoneLabel, StatName(milestone.StatType), prefix + Number(milestone.Amount) + Unit(milestone.StatType),
                    milestone.IsActive(current));
            }

            public void BindMaximum(int cap, bool reached)
            {
                Show($"+{cap}", Text("Maximum enhancement level"), string.Empty, reached);
            }

            public void BindEnhancementStat(int tier, EquipmentEnhancementStat stat, bool reached)
            {
                string unit = stat.Mode == EquipmentEnhancementMode.Percent ? "%" : Unit(stat.StatType);
                if ((stat.StatType is StatType.CriticalChance or StatType.PhysicalAttackPercent) && stat.Mode == EquipmentEnhancementMode.Flat)
                    unit = " " + Text("pp");
                bool legacyFactor = stat.Mode == EquipmentEnhancementMode.Legacy && ItemLevel.IsEnhancementMultiplier(stat.StatType);
                string prefix = legacyFactor || stat.Value < 0f ? string.Empty : "+";
                Show($"+{tier}", StatName(stat.StatType), prefix + Number(stat.Value) + unit, reached);
            }

            public void BindSkill(int tier, string skill, int skillLevel, bool reached)
            {
                Show($"+{tier}", $"{Text("Skill")} · {Text(skill)}", $"+{skillLevel}", reached);
            }

            private void Show(string label, string statName, string amount, bool reached)
            {
                root.SetActive(true);
                var ink = reached ? Active : Inactive;
                background.color = reached ? new Color32(26, 61, 66, 255) : new Color32(22, 40, 61, 255);
                threshold.text = label;
                name.text = statName;
                value.text = amount;
                threshold.color = name.color = value.color = ink;
            }
        }
    }
}
