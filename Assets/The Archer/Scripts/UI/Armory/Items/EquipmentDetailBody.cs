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
        [SerializeField] private Image rarityFrame;
        [SerializeField] private TMP_Text title, enhancementLabel, classification, requirement, tier;
        [SerializeField] private TMP_Text vendorPrice;
        [SerializeField] private TMP_Text statsTitle, statValueHeading;
        [SerializeField] private TMP_Text setName, setCount, enhancementCount, progressionLabel, abilitiesHeading, abilitiesLabel, itemRarity;
        [SerializeField, InspectorName("Màu nguồn khớp hệ (matchingElementSourceColor)")]
        private Color matchingElementSourceColor = new Color32(168, 236, 202, 255);
        [SerializeField, InspectorName("Màu hệ của ấn đang chọn (selectedSealColor)")]
        private Color selectedSealColor = new Color32(255, 203, 113, 255);
        [SerializeField] private GameObject setPieceCards, setPieceText;
        [SerializeField] private TMP_Text[] setPieceTextRows;
        [SerializeField] private bool preferCompactSetNames;
        [SerializeField] private StatRow[] fixedStats, stats;
        [SerializeField] private PieceRow[] pieces;
        [SerializeField] private BonusRow[] setBonuses, enhancementBonuses;

        private List<StatRow> fixedStatRows, statRows;
        private List<BonusRow> setBonusRows, enhancementBonusRows;
        private readonly List<StatType> visibleStatTypes = new List<StatType>();
        private readonly List<EquipmentStatData> currentStatGroup = new List<EquipmentStatData>();
        private readonly List<EquipmentStatData> otherStatGroup = new List<EquipmentStatData>();
        private readonly List<EquipmentStatData> dropStatGroup = new List<EquipmentStatData>();
        private readonly HashSet<AbilityType> displayedCurrentSkills = new HashSet<AbilityType>();

        private static readonly Color Active = new Color32(168, 236, 202, 255);
        private static readonly Color Inactive = new Color32(156, 181, 203, 255);
        private static readonly Color Gold = new Color32(255, 203, 113, 255);

        internal bool Bind(ItemData item, ItemSaveData owned, ArmoryManager armory, ItemLevel comparedLevel = null,
            bool showDeltas = false, bool showSetUpgrade = false, bool useCompactSetPieces = false)
        {
            if (item == null || owned == null) return false;
            var level = owned.ResolveLevel(item, owned.Level);
            var next = owned.ResolveLevel(item, owned.Level + 1);
            return BindDetails(item, owned, armory, level, next, comparedLevel, showDeltas, showSetUpgrade,
                upgradePreview: false, useCompactSetPieces: useCompactSetPieces);
        }

        internal bool BindUpgrade(ItemData item, ItemSaveData owned, ArmoryManager armory, ItemLevel current, ItemLevel next)
        {
            if (item == null || owned == null) return false;
            return BindDetails(item, owned, armory, current, next, null, false, false, upgradePreview: true);
        }

        internal bool BindRewardPreview(ItemData item, ArmoryManager armory) =>
            item != null && BindDetails(item, null, armory, item.GetItemLevel(0), null, null, false, false,
                upgradePreview: false, useCompactSetPieces: true);

        private bool BindDetails(ItemData item, ItemSaveData owned, ArmoryManager armory, ItemLevel level, ItemLevel next,
            ItemLevel comparedLevel, bool showDeltas, bool showSetUpgrade, bool upgradePreview, bool useCompactSetPieces = false)
        {
            if (level == null) return false;

            var set = item.EquipmentSet;
            var weapon = item as WeaponData;
            bool usesBaseStats = weapon?.UsesBaseStats == true;
            bool previewNext = upgradePreview && next != null;
            int enhancement = Mathf.Clamp(owned?.Level ?? 0, 0, item.ItemLevelCount - 1);
            int enhancementCap = Mathf.Max(enhancement, EquipmentEnhancementRules.MaximumLevel(item));
            bool showEnhancement = set != null || enhancementCap > 8 || HasEnhancementRewards(item);
            icon.sprite = item.Icon;
            title.text = EquipmentQualityText.ColorName(item, Text(item.ItemName));
            enhancementLabel.text = upgradePreview
                ? (previewNext ? $"+{enhancement} → +{enhancement + 1}" : $"+{enhancement}")
                : (showEnhancement ? $"+{enhancement}" : string.Format(Text("Lv. {0}"), enhancement + 1));
            itemRarity.text = EquipmentQualityText.WithStars(item, Text(level.ItemRarity.ToString()));
            var rarity = armory.GetItemRarityData(level.ItemRarity);
            if (rarityFrame != null) rarityFrame.overrideSprite = rarity?.WideBorderBackground ?? rarity?.NarrowBorderBackground;
            if (rarity != null) itemRarity.color = rarity.MainColor;
            classification.text = $"{Text(item.ItemType.ToString())}  ·  {ClassText(item, armory)}";
            if (WuxingEncounter.IsElement(item.EquipmentElement))
                classification.text = Text($"{classification.text} (Element: {WuxingUiText.Name(item.EquipmentElement)})");
            if (owned?.IsBound == true)
                classification.text += " · " + Text("Bound equipment");
            requirement.text = string.Format(Text("Level {0}"), (long)item.PlayerLevelThreshold + 1);
            tier.text = string.Format(Text("Level {0}"), set != null ? set.Tier : enhancement + 1);
            requirement.color = item.MeetsPlayerLevelRequirement(PlayerProgression.Current.Level) ? Active : Gold;
            if (vendorPrice != null)
            {
                vendorPrice.gameObject.SetActive(item.VendorSellPrice > 0);
                vendorPrice.text = item.VendorSellPrice > 0
                    ? string.Format(Text("Vendor sale price · {0} {1}"), item.VendorSellPrice.ToString("N0"), Text("Gold"))
                    : string.Empty;
            }

            bool showsBaseStats = BindFixedStats(level);
            statsTitle.text = Text(showsBaseStats || weapon != null ? "Enhanceable Stats"
                : item.UsesInitialEquipmentStats || set == null ? "Base Stats" : "Bonus Stats");
            if (statValueHeading != null)
                statValueHeading.text = previewNext ? $"{Text("Current")} → {Text("Next")}" :
                    Text(owned == null ? "Base value" : "Rolled value");
            var dropLevel = item.UsesPerLevelEnhancementStats ? item.GetUnenhancedItemLevel(0) : null;
            BindStats(level, previewNext ? next : comparedLevel, dropLevel, usesBaseStats, previewNext, showDeltas);

            setSection.SetActive(set != null);
            enhancementSection.SetActive(showEnhancement);
            displayedCurrentSkills.Clear();
            if (set != null)
            {
                int equippedCount = armory.GetEquippedSetPieceCount(set);
                setName.text = Text(set.DisplayName);
                setCount.text = $"{equippedCount}/{set.Pieces.Count}";
                BindSetPieces(item, set, armory, useCompactSetPieces);
                BindMilestones(ref setBonusRows, setBonuses, set.SetBonuses, equippedCount, false);
            }
            if (showEnhancement)
            {
                enhancementCount.text = $"{enhancement}/{enhancementCap}";
                BindEnhancementMilestones(item, level, enhancement, enhancementCap);
            }

            bool showUpgrade = owned != null && !upgradePreview && (set == null || showSetUpgrade);
            progressionSection.SetActive(showUpgrade);
            if (showUpgrade)
            {
                int targetLevel = owned.Level + 1;
                string nextLevel = showEnhancement ? $"+{targetLevel}" : (targetLevel + 1).ToString();
                var price = next == null || targetLevel > EquipmentEnhancementRules.MaximumLevel(item)
                    ? null : EquipmentEnhancementRules.GetPrice(item.ItemType, targetLevel);
                progressionLabel.text = price == null ? Text("Max Level")
                    : string.Format(Text("Next level {0} · {1} {2}"), nextLevel,
                        price.Amount.ToString("N0"), Text("Gold"));
                if (price != null && next.Stats != null)
                {
                    var changes = new List<string>();
                    foreach (var stat in next.Stats)
                    {
                        if (stat == null || !stat.IsVisibleOnUI) continue;
                        changes.Add($"{StatName(stat.StatType, stat.RecoveryIntervalSeconds)}  {FormatEquipmentStat(stat.StatType, stat.Value)}  ({FormatRange(stat)})");
                    }
                    if (changes.Count > 0) progressionLabel.text += "\n" + string.Join("\n", changes);
                }
            }

            string currentAbilities = string.Join("\n", AbilityNames(level));
            string nextAbilities = showEnhancement ? string.Empty : string.Join("\n", AbilityNames(next, level));
            var effects = new List<string>();
            if (currentAbilities.Length > 0) effects.Add(Text("Current abilities") + "\n" + currentAbilities);
            if (nextAbilities.Length > 0) effects.Add(Text("Next level abilities") + "\n" + nextAbilities);
            var activation = item.ElementActivation;
            if (activation != null)
                effects.Add(FormatElementActivation(item, owned, armory, activation, enhancement, previewNext));
            abilitySection.SetActive(effects.Count > 0);
            if (abilitiesHeading != null)
                abilitiesHeading.text = Text(activation != null ? "Equipment effects" : "Abilities");
            abilitiesLabel.text = string.Join("\n", effects);
            return true;
        }

        private string FormatElementActivation(ItemData item, ItemSaveData owned, ArmoryManager armory,
            EquipmentElementActivation activation, int enhancement, bool previewNext)
        {
            var bonuses = owned?.ResolveElementActivationBonuses(item, enhancement) ?? activation.CreateBonuses();
            var nextBonuses = previewNext ? owned?.ResolveElementActivationBonuses(item, enhancement + 1) : null;
            var (first, second, seal, isActive) = armory.GetElementActivationState(item);
            int activeCount = isActive ? bonuses.Count : 0;
            string status = owned == null ? Text("Elemental activation") :
                string.Format(Text("Elemental activation ({0}/{1})"), activeCount, bonuses.Count);
            var required = activation.RequiredElement;
            var firstSource = FormatSource(Text(activation.FirstSlot.ToItemType().ToString()), first);
            var secondSource = FormatSource(Text(activation.SecondSlot.ToItemType().ToString()), second);
            var sealSource = FormatSource(Text("Character seal"), seal, isSeal: true);
            var lines = new List<string>(bonuses.Count + 2) { status, $"{firstSource} · {secondSource} · {sealSource}" };
            for (int i = 0; i < bonuses.Count; i++)
            {
                var bonus = bonuses[i];
                string amount = FormatEquipmentStat(bonus.StatType, bonus.Value, true);
                if (nextBonuses != null && nextBonuses[i].Value != bonus.Value)
                    amount += $" → {FormatEquipmentStat(bonus.StatType, nextBonuses[i].Value, true)}";
                string name = StatName(bonus.StatType, bonus.RecoveryIntervalSeconds);
                string range = FormatRange(bonus.StatType, bonus.Min, bonus.Max);
                string line = owned == null ? $"{name} · {range}" : $"{name} {amount} ({range})";
                lines.Add(owned != null && isActive ? Highlight(line, matchingElementSourceColor) : line);
            }
            return string.Join("\n", lines);

            string FormatSource(string label, WuxingElement element, bool isSeal = false)
            {
                if (owned == null) return $"{label} ({Text(WuxingUiText.Name(required))})";
                if (!WuxingEncounter.IsElement(element)) return label;
                string elementName = Text(WuxingUiText.Name(element));
                if (element == required)
                    return Highlight($"{label} ({elementName})", matchingElementSourceColor);
                return isSeal ? $"{label} ({Highlight(elementName, selectedSealColor)})" : $"{label} ({elementName})";
            }
        }

        private static string Highlight(string text, Color color) =>
            $"<color=#{ColorUtility.ToHtmlStringRGBA(color)}><b>{text}</b></color>";

        private void BindStats(ItemLevel level, ItemLevel other, ItemLevel dropLevel,
            bool baseStats, bool previewNext, bool showDeltas)
        {
            statRows ??= new List<StatRow>(stats);
            visibleStatTypes.Clear();
            // The same stat must occupy the same row on both sides of a swap.
            CollectVisibleStatTypes(showDeltas ? other : level);
            CollectVisibleStatTypes(showDeltas ? level : other);
            if (other != null)
            {
                int firstUnchanged = 0;
                for (int i = 0; i < visibleStatTypes.Count; ++i)
                {
                    var type = visibleStatTypes[i];
                    if (EquipmentStatData.WholeUnits(type, level.GetStatValue(type) - other.GetStatValue(type)) == 0f)
                        continue;
                    visibleStatTypes.RemoveAt(i);
                    visibleStatTypes.Insert(firstUnchanged++, type);
                }
            }

            int rowIndex = 0;
            foreach (var type in visibleStatTypes)
            {
                CollectVisibleStats(level, type, currentStatGroup);
                CollectVisibleStats(other, type, otherStatGroup);
                CollectVisibleStats(dropLevel, type, dropStatGroup);
                int entryCount = Mathf.Max(currentStatGroup.Count, otherStatGroup.Count);
                for (int i = 0; i < entryCount; i++, rowIndex++)
                {
                    var current = i < currentStatGroup.Count ? currentStatGroup[i] : null;
                    var compared = i < otherStatGroup.Count ? otherStatGroup[i] : null;
                    var dropStat = i < dropStatGroup.Count ? dropStatGroup[i] : null;
                    float delta = 0f;
                    if (showDeltas && other != null)
                    {
                        if (i == 0) delta = level.GetStatValue(type) - other.GetStatValue(type);
                        else if (current != null && compared != null) delta = current.Value - compared.Value;
                    }
                    GetStatRow(statRows, stats, rowIndex).Bind(type, current, baseStats, delta, previewNext, compared, dropStat);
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

        private void BindSetPieces(ItemData item, EquipmentSetData set, ArmoryManager armory, bool useCompactSetPieces)
        {
            // The set lists one weapon. Show the one being viewed, or the one this hero uses.
            var members = new List<ItemData>(set.Pieces.Count);
            foreach (var piece in set.Pieces)
                members.Add(piece != null && piece.RuneTargetSlot == item.RuneTargetSlot ? item : armory.ForEquippedHero(piece));
            bool compact = setPieceText != null && (preferCompactSetNames || useCompactSetPieces);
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
                    if (preferCompactSetNames) name = $"<nobr>{name}</nobr>";
                    bool equipped = armory.IsSetPieceEquipped(set, member);
                    names.Add(equipped ? $"<color=#{equippedColor}><b>{name}</b></color>" : name);
                }

                if (setPieceTextRows.Length == 1)
                {
                    setPieceTextRows[0].text = string.Join(" · ", names);
                    setPieceText.gameObject.SetActive(names.Count > 0);
                    return;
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
                bool equipped = armory.IsSetPieceEquipped(set, member);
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
                {
                    ItemLevel resolved = null;
                    foreach (var stat in level.EnhancementStats)
                    {
                        if (ItemLevel.IsValidEnhancementStat(stat) && stat.IsVisibleOnUI)
                        {
                            int interval = 0;
                            if (EquipmentStatData.IsPeriodicRecovery(stat.StatType))
                            {
                                resolved ??= item.GetItemLevel(tier);
                                interval = resolved?.Stats?.Find(entry => entry?.StatType == stat.StatType)?.RecoveryIntervalSeconds ?? 0;
                            }
                            GetBonusRow(enhancementBonusRows, enhancementBonuses, row++)
                                .BindEnhancementStat(tier, stat, current >= tier, interval);
                        }
                    }
                }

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

        internal static string StatName(StatType type, int recoveryIntervalSeconds = 0, int nextIntervalSeconds = 0)
        {
            string name = Text(type switch
            {
                StatType.Damage => "Attack Damage",
                StatType.BasePhysicalAttack => "Base Physical Attack",
                StatType.BaseMagicAttack => "Base Magic Attack",
                StatType.BasePhysicalAttackMin => "Physical Attack Roll Min",
                StatType.BasePhysicalAttackMax => "Physical Attack Roll Max",
                StatType.BaseMagicAttackMin => "Magic Attack Roll Min",
                StatType.BaseMagicAttackMax => "Magic Attack Roll Max",
                StatType.PhysicalAttack => "Equipment Physical Attack",
                StatType.MagicAttack => "Equipment Magic Attack",
                StatType.WeaponBaseAttack => "Base Weapon Attack",
                StatType.WeaponBaseAttackPercent => "Base Weapon Attack Bonus",
                StatType.PhysicalAttackPercent => "Physical Attack Bonus",
                StatType.MagicAttackPercent => "Magic Attack Bonus",
                StatType.MeleeReflectPercent => "Melee Reflection",
                StatType.DodgeRating => "Dodge Rating",
                StatType.PhysicalResistance => "Physical Resistance",
                StatType.FireResistance => "Fire Resistance",
                StatType.ColdResistance => "Cold Resistance",
                StatType.PoisonResistance => "Poison Resistance",
                StatType.LightningResistance => "Lightning Resistance",
                StatType.AllResistance => "All Resistances",
                StatType.BurnDurationReduction => "Burn duration",
                StatType.WeakenDurationReduction => "Weakness duration",
                StatType.SlowDurationReduction => "Slow duration",
                StatType.HurtDurationReduction => "Wound duration",
                StatType.StunDurationReduction => "Stun duration",
                StatType.HurtChanceReduction => "Chance to be wounded",
                StatType.SlowChanceReduction => "Chance to be slowed",
                StatType.BurnChanceReduction => "Chance to be burned",
                StatType.StunChanceReduction => "Chance to be stunned",
                StatType.WeakenChanceReduction => "Chance to be weakened",
                StatType.HP => "Maximum life",
                StatType.MaxLifePercent => "Maximum Life Bonus",
                StatType.MaxMana => "Max Mana",
                StatType.MaxManaPercent => "Maximum Mana Bonus",
                StatType.DamageTakenToManaPercent => "Damage Taken Restored as Mana",
                StatType.MaxStamina => "Max Stamina",
                StatType.AttackSpeed => "Attack Speed",
                StatType.PhysicalAttackSpeedRating => "Physical Attack Speed Rating",
                StatType.MovementSpeed => "Movement Speed Bonus",
                StatType.HPRecovery => "HP Recovery per wave",
                StatType.LifeRegeneration => "HP Recovery per second",
                StatType.LifeRecoveryPerInterval => "Periodic HP Recovery",
                StatType.ManaRecoveryPerInterval => "Periodic Mana Recovery",
                StatType.StaminaRecoveryPerFiveSeconds => "Stamina Recovery every 5 seconds",
                StatType.CriticalChance => "Critical Chance",
                StatType.CriticalDamageBonusPercent => "Critical Damage Bonus",
                StatType.CriticalDamageTakenReductionPercent => "Critical Damage Taken",
                StatType.LifeRecoveryEfficiencyPercent => "Life Recovery Efficiency",
                StatType.ManaRecoveryEfficiencyPercent => "Mana Recovery Efficiency",
                StatType.DamageReduction => "Damage Taken",
                StatType.Accuracy => "Hit Rating",
                _ => type.ToString()
            });
            if (!EquipmentStatData.IsPeriodicRecovery(type) || recoveryIntervalSeconds <= 0) return name;
            return nextIntervalSeconds > 0 && nextIntervalSeconds != recoveryIntervalSeconds
                ? string.Format(Text("{0} ({1} → {2} s)"), name, recoveryIntervalSeconds, nextIntervalSeconds)
                : string.Format(Text("{0} every {1} s"), name, recoveryIntervalSeconds);
        }

        internal static string FormatRecovery(float amount, int intervalSeconds) =>
            string.Format(Text("{0} / {1} s"), EquipmentStatData.WholeUnits(StatType.LifeRecoveryPerInterval, amount).ToString("+0;-0;0"), intervalSeconds);

        private static string Unit(StatType type) => type switch
        {
            StatType.AttackSpeed or StatType.MovementSpeed or StatType.DamageReduction => "×",
            _ => EquipmentStatData.UsesPercentUnits(type) ? "%" : string.Empty
        };

        private static string Text(string value) => MenuLanguage.Text(value);
        private static string Number(float value) => value.ToString("0.###");

        // Show the effect of each reduction on the value it modifies.
        private static float ToDisplayedStatValue(StatType type, float value) => type switch
        {
            StatType.BurnDurationReduction or StatType.WeakenDurationReduction or StatType.SlowDurationReduction
                or StatType.HurtDurationReduction or StatType.StunDurationReduction or StatType.CriticalDamageTakenReductionPercent => -value,
            _ when IsStatusChanceReduction(type) => -value,
            _ => value
        };

        private static bool IsStatusChanceReduction(StatType type) => type is
            StatType.HurtChanceReduction or StatType.SlowChanceReduction or StatType.BurnChanceReduction
            or StatType.StunChanceReduction or StatType.WeakenChanceReduction;

        internal static string FormatEquipmentStat(StatType type, float value, bool signed = false, bool isDelta = false)
        {
            float units = isDelta ? EquipmentStatData.WholeUnits(type, value) : EquipmentStatData.ToDisplayUnits(type, value);
            return ToDisplayedStatValue(type, units).ToString(signed ? "+0;-0;0" : "0") +
                (EquipmentStatData.UsesPercentUnits(type) ? "%" : "");
        }

        private static string FormatRange(EquipmentStatData stat) =>
            FormatRange(stat.StatType, stat.MinValue, stat.MaxValue);

        internal static string FormatRange(StatType type, float min, float max)
        {
            string unit = EquipmentStatData.UsesPercentUnits(type) ? "%" : "";
            float displayMin = EquipmentStatData.ToDisplayUnits(type, min);
            float displayMax = EquipmentStatData.ToDisplayUnits(type, max);
            if (IsStatusChanceReduction(type)) (displayMin, displayMax) = (-displayMax, -displayMin);
            return $"{displayMin:0}–{displayMax:0}{unit}";
        }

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
                bool preview, EquipmentStatData next, EquipmentStatData dropStat)
            {
                root.SetActive(true);
                int interval = stat?.RecoveryIntervalSeconds ?? next?.RecoveryIntervalSeconds ?? 0;
                int nextInterval = next?.RecoveryIntervalSeconds ?? 0;
                name.text = baseStat && type == StatType.Accuracy ? Text("Hit Rating") :
                    StatName(type, interval, preview ? nextInterval : 0);
                string currentValue = FormatStatValue(stat);
                value.text = preview
                    ? $"<color=#9CB5CB>{currentValue} →</color> {FormatStatValue(next)}"
                    : currentValue;
                var rangeStat = dropStat ?? (preview ? next : stat);
                range.text = rangeStat == null ? "—" : FormatRange(rangeStat);
                if (change == null) return;
                bool improved = type == StatType.DamageReduction ? delta < 0 : delta > 0;
                bool differentPeriods = EquipmentStatData.IsPeriodicRecovery(type) && stat != null && next != null && interval != nextInterval;
                change.text = differentPeriods || EquipmentStatData.WholeUnits(type, delta) == 0f ? string.Empty :
                    FormatEquipmentStat(type, delta, signed: true, isDelta: true);
                change.color = improved ? Active : new Color32(255, 144, 132, 255);
            }

            public void BindFixed(FixedEquipmentStat stat)
            {
                root.SetActive(true);
                name.text = StatName(stat.StatType, stat.RecoveryIntervalSeconds);
                value.text = FormatStatValue(stat.StatType, stat.Value);
                range.text = stat.HasRollRange ? FormatRange(stat.StatType, stat.Min, stat.Max) : "—";
                if (change != null) change.text = string.Empty;
            }

            private static string FormatStatValue(EquipmentStatData stat) => stat == null ? "—" :
                FormatStatValue(stat.StatType, stat.Value);

            private static string FormatStatValue(StatType type, float value) =>
                FormatEquipmentStat(type, value, signed: type == StatType.MovementSpeed || !ItemLevel.IsEnhancementMultiplier(type));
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
                float amount = ToDisplayedStatValue(milestone.StatType, milestone.Amount);
                string prefix = amount >= 0f ? "+" : string.Empty;
                Show(milestoneLabel, StatName(milestone.StatType, milestone.RecoveryIntervalSeconds), prefix + Number(amount) + Unit(milestone.StatType),
                    milestone.IsActive(current));
            }

            public void BindMaximum(int cap, bool reached)
            {
                Show($"+{cap}", Text("Maximum enhancement level"), string.Empty, reached);
            }

            public void BindEnhancementStat(int tier, EquipmentEnhancementStat stat, bool reached, int intervalSeconds)
            {
                string unit = stat.Mode == EquipmentEnhancementMode.Percent ? "%" : Unit(stat.StatType);
                bool legacyFactor = stat.Mode == EquipmentEnhancementMode.Legacy && ItemLevel.IsEnhancementMultiplier(stat.StatType);
                float amount = ToDisplayedStatValue(stat.StatType, stat.Value);
                string prefix = legacyFactor || amount < 0f ? string.Empty : "+";
                Show($"+{tier}", StatName(stat.StatType, intervalSeconds), prefix + Number(amount) + unit, reached);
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
