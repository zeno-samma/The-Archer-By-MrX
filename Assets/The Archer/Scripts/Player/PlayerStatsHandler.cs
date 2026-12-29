using MrX.Armory;
using MrX.Combat;
using MrX.Progression;
using MrX.Skills;
using MrX.StatusEffects;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Player
{
    public readonly struct EquipmentRecovery
    {
        public StatType StatType { get; }
        public float Amount { get; }
        public int IntervalSeconds { get; }

        internal EquipmentRecovery(StatType statType, float amount, int intervalSeconds)
        {
            StatType = statType;
            Amount = amount;
            IntervalSeconds = intervalSeconds;
        }
    }

    public class PlayerStatsHandler
    {
        internal const float DodgeRatingPerPercent = 10f;

        #region HP Stats

        public MultiplicativeStat MaxHPStat { get; protected set; } = 1;
        public MultiplicativeStat HealingStat { get; protected set; } = 1;
        private readonly StatMultiplier equipmentMaxLifeMultiplier = 1f;
        private readonly StatMultiplier equipmentHealingMultiplier = 1f;
        private float maxLifePercent;

        #endregion

        #region Elemental Stats

        public MultiplicativeStat PoisonArrowSpeedMultiplierStat { get; protected set; } = 1;
        public MultiplicativeStat FreezeArrowSpeedMultiplierStat { get; protected set; } = 1;
        public MultiplicativeStat BurnArrowSpeedMultiplierStat { get; protected set; } = 1;
        public MultiplicativeStat ShockArrowSpeedMultiplierStat { get; protected set; } = 1;

        public MultiplicativeStat PoisonDamageMultiplierStat { get; protected set; } = 1;
        public MultiplicativeStat FreezeDamageMultiplierStat { get; protected set; } = 1;
        public MultiplicativeStat BurnDamageMultiplierStat { get; protected set; } = 1;
        public MultiplicativeStat ShockDamageMultiplierStat { get; protected set; } = 1;

        public MultiplicativeStat MeteorSpawnDelayStat { get; protected set; } = 1;
        public MultiplicativeStat StarSpawnIntervalMultiplierStat { get; protected set; } = 1;

        #endregion

        #region Arrows Stats

        public MultiplicativeStat FrontArrowDamageStat { get; protected set; } = 1;
        public MultiplicativeStat RearArrowDamageStat { get; protected set; } = 1;
        public MultiplicativeStat DiagonalArrowDamageStat { get; protected set; } = 1;

        public AdditiveStat FrontArrowsCountStat { get; protected set; } = 1;
        public AdditiveStat RearArrowsCountStat { get; protected set; } = 0;
        public AdditiveStat DiagonalArrowsCountStat { get; protected set; } = 0;

        public AdditiveStat ArrowBounceCountStat { get; protected set; } = 0;
        public MultiplicativeStat ArrowBounceDamageStat { get; protected set; } = 1;

        public AdditiveStat ArrowRicochetCountStat { get; protected set; } = 0;
        public MultiplicativeStat ArrowRicochetDamageStat { get; protected set; } = 1;

        public MultiplicativeStat ArrowSizeStat { get; protected set; } = 1;
        public AdditiveStat ArrowSpreadStat { get; protected set; } = 0;

        public MultiplicativeStat ArrowRangeStat { get; protected set; } = 1;

        public AdditiveStat MultishotStat { get; protected set; } = 0;

        public AdditiveStat SplitArrowCountStat { get; protected set; } = 0;
        public MultiplicativeStat SpliArrowDamageMultiplierStat { get; protected set; } = 1;

        public MultiplicativeStat MagnetismStat { get; protected set; } = 0;

        public StatMultiplier SlowDownMultiplier { get; protected set; } = StatMultiplier.Temporary();

        #endregion

        #region Character Stats

        public MultiplicativeStat MovementSpeedStat { get; protected set; } = 1;

        public MultiplicativeStat SizeStat { get; protected set; } = 1;

        public MultiplicativeStat AttackDamageStat { get; protected set; } = 1;
        public bool UsesMagicAttack { get; private set; }
        private readonly StatMultiplier equipmentAttackMultiplier = 1f;
        public float PhysicalAttackPercent { get; private set; }
        public float MagicAttackPercent { get; private set; }
        public float PhysicalAttackPoints { get; private set; }
        public float MagicAttackPoints { get; private set; }
        public float BasePhysicalAttackMin => WithWeaponBaseAttackBonuses(basePhysicalAttackMin);
        public float BasePhysicalAttackMax => WithWeaponBaseAttackBonuses(Mathf.Max(basePhysicalAttackMin, basePhysicalAttackMax));
        public float BaseMagicAttackMin => WithWeaponBaseAttackBonuses(baseMagicAttackMin);
        public float BaseMagicAttackMax => WithWeaponBaseAttackBonuses(Mathf.Max(baseMagicAttackMin, baseMagicAttackMax));
        public float MeleeReflectPercent { get; private set; }
        public float DamageTakenToManaPercent { get; private set; }
        public float CriticalDamageTakenReductionPercent { get; private set; }
        internal float ManaRecoveryMultiplier => Mathf.Max(0f, 1f + manaRecoveryEfficiencyPercent / 100f);
        internal float StaminaRecoveryMultiplier { get; private set; } = 1f;
        private float basePhysicalAttackMin;
        private float basePhysicalAttackMax;
        private float baseMagicAttackMin;
        private float baseMagicAttackMax;
        private float weaponBaseAttackBonus;
        private float weaponBaseAttackPercent;
        private float lifeRecoveryEfficiencyPercent;
        private float manaRecoveryEfficiencyPercent;
        private float criticalDamageBonusPercent;
        private float maxMana = HeroRunResources.DefaultMaxMana;
        private float maxManaPercent;
        private float maxStamina = HeroRunResources.DefaultMaxStamina;
        private readonly float[] resistancePoints = new float[(int)DamageType.Magic + 1];
        private float allResistancePoints;
        private readonly float[] durationReductionPoints =
            new float[(int)StatType.StunDurationReduction - (int)StatType.BurnDurationReduction + 1];
        private readonly float[] statusChanceReductionPoints =
            new float[(int)StatType.WeakenChanceReduction - (int)StatType.HurtChanceReduction + 1];
        public float MaxMana => Mathf.Max(0f, maxMana * Mathf.Max(0f, 1f + maxManaPercent / 100f));
        public float MaxStamina => Mathf.Max(0f, maxStamina);
        public MultiplicativeStat AttackSpeedStat { get; protected set; } = 1;
        public float PhysicalAttackSpeedRating { get; private set; }
        private readonly StatMultiplier physicalAttackSpeedMultiplier = 1f;
        public MultiplicativeStat DamageReduction { get; protected set; } = 1;

        public MultiplicativeStat DamageToBossesMultiplierStat { get; protected set; } = 1;

        public AdditiveStat DodgeChanceStat { get; protected set; } = 0;
        public AdditiveStat CritChanceStat { get; protected set; } = 0;

        public AdditiveStat HPRecoveryStat { get; protected set; } = 0;

        private float rolledCriticalChance;
        private float rolledHPRecovery;
        public float CriticalChance => CritChanceStat.Value + rolledCriticalChance;
        public float StableCriticalChance => CritChanceStat.StableValue + rolledCriticalChance;
        public float HPRecovery => HPRecoveryStat.Value + rolledHPRecovery;
        public float Accuracy { get; private set; }
        public int DodgeRating { get; private set; }
        public float DodgeChancePercent => Mathf.Clamp(DodgeChanceStat.Value + DodgeRating / DodgeRatingPerPercent, 0f, 100f);
        public float LifeRegeneration { get; private set; }
        public float StaminaRecoveryPerFiveSeconds { get; private set; }
        private readonly List<EquipmentRecovery> equipmentRecoveries = new();
        public IReadOnlyList<EquipmentRecovery> EquipmentRecoveries => equipmentRecoveries;

        public float GetResistancePoints(DamageType type) => resistancePoints[(int)type] + allResistancePoints;

        internal float GetResistanceMultiplier(DamageType type) =>
            1f - Mathf.Clamp(GetResistancePoints(type) / 1000f, -0.85f, 0.85f);

        internal float GetDurationMultiplier(StatType reductionType)
        {
            int index = (int)reductionType - (int)StatType.BurnDurationReduction;
            return (uint)index < durationReductionPoints.Length
                ? 1f - Mathf.Clamp01(durationReductionPoints[index] / 100f) : 1f;
        }

        internal float GetIncomingElementStatusChance(WuxingElement element, float baseChance)
        {
            var reductionType = element switch
            {
                WuxingElement.Metal => StatType.HurtChanceReduction,
                WuxingElement.Water => StatType.SlowChanceReduction,
                WuxingElement.Fire => StatType.BurnChanceReduction,
                WuxingElement.Earth => StatType.StunChanceReduction,
                WuxingElement.Wood => StatType.WeakenChanceReduction,
                _ => (StatType)(-1)
            };
            int index = (int)reductionType - (int)StatType.HurtChanceReduction;
            if ((uint)index >= statusChanceReductionPoints.Length) return 0f;
            return Mathf.Clamp01(baseChance - statusChanceReductionPoints[index] / 1000f);
        }
        public float AccuracySpreadFactor => 100f / (100f + Mathf.Max(0, Accuracy));

        public MultiplicativeStat CritDamageMultiplierStat { get; protected set; } = 1.75f;
        private readonly StatMultiplier equipmentCriticalDamageMultiplier = 1f;

        public AdditiveStat RevivesStat { get; protected set; } = 0;

        public AdditiveStat ChanceToIncreaseRarity { get; protected set; } = 0;

        public float RuneGoldBonus { get; private set; }
        public float RuneExperienceBonus { get; private set; }
        public float RuneDebuffDurationBonus { get; private set; }
        public float RuneWaveRecoveryFraction { get; private set; }

        public float GetWaveRecovery(float maxHP, float waveRecoveryFactor) =>
            HPRecovery * waveRecoveryFactor + maxHP * RuneWaveRecoveryFraction;

        #endregion

        public virtual float GetDamageMultiplier(DamageType damageType)
        {
            switch (damageType)
            {
                case DamageType.Burning: return BurnDamageMultiplierStat;
                case DamageType.Freezing: return FreezeDamageMultiplierStat;
                case DamageType.Poison: return PoisonDamageMultiplierStat;
                case DamageType.Shock: return ShockDamageMultiplierStat;
                default: return 1;
            }
        }

        public virtual float GetArrowSpeedMultiplier(StatusEffectType statusEffectType)
        {
            switch (statusEffectType)
            {
                case StatusEffectType.Ignite: return BurnArrowSpeedMultiplierStat;
                case StatusEffectType.Freeze: return FreezeArrowSpeedMultiplierStat;
                case StatusEffectType.Poison: return PoisonArrowSpeedMultiplierStat;
                case StatusEffectType.Shock: return ShockArrowSpeedMultiplierStat;
                default: return 1;
            }
        }

        public virtual void Init()
        {
            var armory = GameController.ArmoryManager;
            bool useHeroProfile = StageController.PcCombat == null;
            var pcBase = useHeroProfile ? GetCurrentCharacterBase() : null;
            Init(armory.GetEquippedHeroLevel(), armory.GetEquippedItemLevels(), pcBase, useHeroProfile ? armory.EquippedHero : null);
            ApplyEquipmentBonuses(armory.GetActiveEquipmentBonuses());
            ApplyEquipmentRunes(armory.GetEquippedRunes());
        }

        internal static PcCharacterBaseStats.LevelStats? GetCurrentCharacterBase()
        {
            var table = GameController.CharacterBaseStats;
            var heroClass = GameController.ArmoryManager?.EquippedHero?.Class ?? HeroClass.Unassigned;
            return table != null && table.LevelCount > 0
                ? table.GetGameplayBase(PlayerProgression.Current.Level, heroClass)
                : null;
        }

        internal void ApplyEquipmentBonuses(IEnumerable<EquipmentBonusMilestone> bonuses)
        {
            float baseDamage = AttackDamageStat.InitialValue - EquipmentAttackDamage;
            foreach (var bonus in bonuses)
            {
                switch (bonus.StatType)
                {
                    case StatType.HP: MaxHPStat.ChangeInitialValue(MaxHPStat.InitialValue + bonus.Amount); break;
                    case StatType.MaxLifePercent: maxLifePercent += bonus.Amount; break;
                    case StatType.Damage: baseDamage += bonus.Amount; break;
                    case StatType.MaxMana: maxMana += bonus.Amount; break;
                    case StatType.MaxManaPercent: maxManaPercent += bonus.Amount; break;
                    case StatType.MaxStamina: maxStamina += bonus.Amount; break;
                    case StatType.PhysicalAttack: PhysicalAttackPoints += bonus.Amount; break;
                    case StatType.MagicAttack: MagicAttackPoints += bonus.Amount; break;
                    case StatType.PhysicalAttackPercent: PhysicalAttackPercent += bonus.Amount; break;
                    case StatType.MagicAttackPercent: MagicAttackPercent += bonus.Amount; break;
                    case StatType.PhysicalAttackSpeedRating: PhysicalAttackSpeedRating += bonus.Amount; break;
                    case StatType.BasePhysicalAttackMin: basePhysicalAttackMin += bonus.Amount; break;
                    case StatType.BasePhysicalAttackMax: basePhysicalAttackMax += bonus.Amount; break;
                    case StatType.BaseMagicAttackMin: baseMagicAttackMin += bonus.Amount; break;
                    case StatType.BaseMagicAttackMax: baseMagicAttackMax += bonus.Amount; break;
                    case StatType.WeaponBaseAttack: weaponBaseAttackBonus += bonus.Amount; break;
                    case StatType.WeaponBaseAttackPercent: weaponBaseAttackPercent += bonus.Amount; break;
                    case StatType.CriticalDamageBonusPercent: criticalDamageBonusPercent += bonus.Amount; break;
                    case StatType.CriticalDamageTakenReductionPercent: CriticalDamageTakenReductionPercent += bonus.Amount; break;
                    case StatType.LifeRecoveryEfficiencyPercent: lifeRecoveryEfficiencyPercent += bonus.Amount; break;
                    case StatType.ManaRecoveryEfficiencyPercent: manaRecoveryEfficiencyPercent += bonus.Amount; break;
                    case StatType.MeleeReflectPercent: MeleeReflectPercent += bonus.Amount; break;
                    case StatType.DamageTakenToManaPercent: DamageTakenToManaPercent += bonus.Amount; break;
                    case StatType.CriticalChance: rolledCriticalChance += bonus.Amount; break;
                    case StatType.HPRecovery: rolledHPRecovery += bonus.Amount; break;
                    case StatType.Accuracy: Accuracy += bonus.Amount; break;
                    case StatType.LifeRegeneration: LifeRegeneration += bonus.Amount; break;
                    case StatType.StaminaRecoveryPerFiveSeconds: StaminaRecoveryPerFiveSeconds += bonus.Amount; break;
                    case StatType.LifeRecoveryPerInterval:
                    case StatType.ManaRecoveryPerInterval:
                        AddEquipmentRecovery(bonus.StatType, bonus.Amount, bonus.RecoveryIntervalSeconds);
                        break;
                    case StatType.DodgeRating: DodgeRating = Mathf.Max(0, DodgeRating + Mathf.RoundToInt(bonus.Amount)); break;
                    case StatType.PhysicalResistance: resistancePoints[(int)DamageType.Physical] += bonus.Amount; break;
                    case StatType.FireResistance: resistancePoints[(int)DamageType.Burning] += bonus.Amount; break;
                    case StatType.ColdResistance: resistancePoints[(int)DamageType.Freezing] += bonus.Amount; break;
                    case StatType.PoisonResistance: resistancePoints[(int)DamageType.Poison] += bonus.Amount; break;
                    case StatType.LightningResistance: resistancePoints[(int)DamageType.Shock] += bonus.Amount; break;
                    case StatType.AllResistance: allResistancePoints += bonus.Amount; break;
                    case StatType.BurnDurationReduction:
                    case StatType.WeakenDurationReduction:
                    case StatType.SlowDurationReduction:
                    case StatType.HurtDurationReduction:
                    case StatType.StunDurationReduction:
                        durationReductionPoints[(int)bonus.StatType - (int)StatType.BurnDurationReduction] += bonus.Amount;
                        break;
                    case StatType.HurtChanceReduction:
                    case StatType.SlowChanceReduction:
                    case StatType.BurnChanceReduction:
                    case StatType.StunChanceReduction:
                    case StatType.WeakenChanceReduction:
                        statusChanceReductionPoints[(int)bonus.StatType - (int)StatType.HurtChanceReduction] += bonus.Amount;
                        break;
                }
            }
            AttackDamageStat.ChangeInitialValue(baseDamage + EquipmentAttackDamage);
            UpdateEquipmentLifeAndCriticalMultipliers();
            UpdateEquipmentAttackMultiplier();
            UpdatePhysicalAttackSpeedMultiplier();
        }

        internal void ApplyEquipmentRunes(IEnumerable<RuneData> runes)
        {
            var totals = new float[(int)RuneBonusType.FlatHPRecovery + 1];
            var counts = new int[totals.Length];
            var slotCounts = new Dictionary<(EquipmentSlot, RuneBonusType), int>();
            foreach (var rune in runes)
            {
                if (rune == null || RuneAvailabilitySettings.IsBanned(rune)) continue;
                var effect = rune.BonusType;
                int index = (int)effect;
                var key = (rune.TargetSlot.ToItemType().ToEquipmentSlot(), effect);
                slotCounts.TryGetValue(key, out int inSlot);
                if (inSlot >= RuneBalanceSettings.MaxPerSlot(effect) || counts[index] >= RuneBalanceSettings.MaxCopies(effect)) continue;
                slotCounts[key] = inSlot + 1;
                counts[index]++;
                totals[index] = Mathf.Min(RuneBalanceSettings.Limit(effect), totals[index] + rune.BonusAmount);
            }

            MaxHPStat.AddMultiplier(1f + totals[(int)RuneBonusType.MaxHealth] / 100f);
            AttackSpeedStat.AddMultiplier(1f + totals[(int)RuneBonusType.AttackSpeed] / 100f);
            rolledCriticalChance += totals[(int)RuneBonusType.CriticalChance];
            CritDamageMultiplierStat.AddMultiplier(1f + totals[(int)RuneBonusType.CriticalDamage] / 100f);
            AttackDamageStat.AddMultiplier(1f + totals[(int)RuneBonusType.AttackDamage] / 100f);
            RuneWaveRecoveryFraction = totals[(int)RuneBonusType.FlatHPRecovery] / 100f;
            RuneDebuffDurationBonus = totals[(int)RuneBonusType.DebuffDuration] / 100f;
            RuneGoldBonus = totals[(int)RuneBonusType.GoldGain] / 100f;
            RuneExperienceBonus = totals[(int)RuneBonusType.CombatExperience] / 100f;
        }

        // Shared by gameplay and the Armory snapshot, without spawning a player.
        public virtual void Init(HeroLevel heroLevel, IReadOnlyList<ItemLevel> itemLevels)
        {
            Init(heroLevel, itemLevels, null, null);
        }

        internal void Init(HeroLevel heroLevel, IReadOnlyList<ItemLevel> itemLevels,
            PcCharacterBaseStats.LevelStats? characterBase, HeroData hero)
        {
            var pc = characterBase.GetValueOrDefault();
            UsesMagicAttack = hero != null && hero.UsesMagicAttack;
            maxMana = characterBase.HasValue ? pc.Mana + (hero?.MaxManaBonus ?? 0f) : HeroRunResources.DefaultMaxMana;
            maxStamina = characterBase.HasValue ? pc.Stamina + (hero?.MaxStaminaBonus ?? 0f) : HeroRunResources.DefaultMaxStamina;
            maxStamina += SkillTree.GetBonus(SkillNodeEffect.MaxStamina);
            StaminaRecoveryMultiplier = 1f + SkillTree.GetBonus(SkillNodeEffect.StaminaRecovery);

            var maxHP = pc.HitPoints + heroLevel.GetStatValue(StatType.HP);
            maxLifePercent = maxManaPercent = 0f;
            float baseAttack = UsesMagicAttack ? pc.MagicDamage : pc.PhysicalDamage;
            var damage = baseAttack + heroLevel.GetStatValue(StatType.Damage);

            var movementSpeed = heroLevel.GetStatValue(StatType.MovementSpeed) * (1f + pc.MoveSpeedAddPercent / 100f);
            var attackSpeed = heroLevel.GetStatValue(StatType.AttackSpeed);
            var damageReduction = heroLevel.GetStatValue(StatType.DamageReduction);

            var criticalChance = heroLevel.GetStatValue(StatType.CriticalChance);
            var hpRecovery = heroLevel.GetStatValue(StatType.HPRecovery);
            rolledCriticalChance = 0;
            rolledHPRecovery = 0;
            Accuracy = pc.Accuracy + heroLevel.GetStatValue(StatType.Accuracy);
            float dodgeRating = pc.Defence;
            LifeRegeneration = 0;
            StaminaRecoveryPerFiveSeconds = 0;
            PhysicalAttackPercent = MagicAttackPercent = 0;
            PhysicalAttackPoints = MagicAttackPoints = 0;
            PhysicalAttackSpeedRating = 0f;
            basePhysicalAttackMin = basePhysicalAttackMax = baseMagicAttackMin = baseMagicAttackMax = 0;
            weaponBaseAttackBonus = weaponBaseAttackPercent = criticalDamageBonusPercent = 0f;
            lifeRecoveryEfficiencyPercent = CriticalDamageTakenReductionPercent = 0f;
            manaRecoveryEfficiencyPercent = SkillTree.GetBonus(SkillNodeEffect.ManaRecovery) * 100f;
            MeleeReflectPercent = 0;
            DamageTakenToManaPercent = 0f;
            allResistancePoints = 0f;
            equipmentRecoveries.Clear();
            System.Array.Clear(resistancePoints, 0, resistancePoints.Length);
            System.Array.Clear(durationReductionPoints, 0, durationReductionPoints.Length);
            System.Array.Clear(statusChanceReductionPoints, 0, statusChanceReductionPoints.Length);

            for (int i = 0; i < itemLevels.Count; i++)
            {
                var itemLevel = itemLevels[i];

                if (itemLevel == null) continue;

                maxHP += itemLevel.GetCombatStatValue(StatType.HP);
                maxMana += itemLevel.GetCombatStatValue(StatType.MaxMana);
                maxLifePercent += itemLevel.GetCombatStatValue(StatType.MaxLifePercent);
                maxManaPercent += itemLevel.GetCombatStatValue(StatType.MaxManaPercent);
                maxStamina += itemLevel.GetCombatStatValue(StatType.MaxStamina);
                damage += itemLevel.GetCombatStatValue(StatType.Damage);
                PhysicalAttackPoints += itemLevel.GetCombatStatValue(StatType.PhysicalAttack);
                MagicAttackPoints += itemLevel.GetCombatStatValue(StatType.MagicAttack);
                PhysicalAttackPercent += itemLevel.GetCombatStatValue(StatType.PhysicalAttackPercent);
                MagicAttackPercent += itemLevel.GetCombatStatValue(StatType.MagicAttackPercent);
                MeleeReflectPercent += itemLevel.GetCombatStatValue(StatType.MeleeReflectPercent);
                DamageTakenToManaPercent += itemLevel.GetCombatStatValue(StatType.DamageTakenToManaPercent);

                // Existing fixed gear rolls contribute the same amount to both ends of the attack range.
                float physicalRoll = itemLevel.GetCombatStatValue(StatType.BasePhysicalAttack);
                float magicRoll = itemLevel.GetCombatStatValue(StatType.BaseMagicAttack);
                basePhysicalAttackMin += physicalRoll + itemLevel.GetCombatStatValue(StatType.BasePhysicalAttackMin);
                basePhysicalAttackMax += physicalRoll + itemLevel.GetCombatStatValue(StatType.BasePhysicalAttackMax);
                baseMagicAttackMin += magicRoll + itemLevel.GetCombatStatValue(StatType.BaseMagicAttackMin);
                baseMagicAttackMax += magicRoll + itemLevel.GetCombatStatValue(StatType.BaseMagicAttackMax);
                weaponBaseAttackBonus += itemLevel.GetCombatStatValue(StatType.WeaponBaseAttack);
                weaponBaseAttackPercent += itemLevel.GetCombatStatValue(StatType.WeaponBaseAttackPercent);
                criticalDamageBonusPercent += itemLevel.GetCombatStatValue(StatType.CriticalDamageBonusPercent);
                CriticalDamageTakenReductionPercent += itemLevel.GetCombatStatValue(StatType.CriticalDamageTakenReductionPercent);
                lifeRecoveryEfficiencyPercent += itemLevel.GetCombatStatValue(StatType.LifeRecoveryEfficiencyPercent);
                manaRecoveryEfficiencyPercent += itemLevel.GetCombatStatValue(StatType.ManaRecoveryEfficiencyPercent);

                movementSpeed *= itemLevel.GetCombatStatValue(StatType.MovementSpeed);
                attackSpeed *= itemLevel.GetCombatStatValue(StatType.AttackSpeed);
                PhysicalAttackSpeedRating += itemLevel.GetCombatStatValue(StatType.PhysicalAttackSpeedRating);
                damageReduction *= itemLevel.GetCombatStatValue(StatType.DamageReduction);
                Accuracy += itemLevel.GetCombatStatValue(StatType.Accuracy);
                dodgeRating += itemLevel.GetCombatStatValue(StatType.DodgeRating);
                LifeRegeneration += itemLevel.GetCombatStatValue(StatType.LifeRegeneration);
                StaminaRecoveryPerFiveSeconds += itemLevel.GetCombatStatValue(StatType.StaminaRecoveryPerFiveSeconds);
                if (itemLevel.Stats != null)
                    foreach (var stat in itemLevel.Stats)
                        if (stat != null && EquipmentStatData.IsPeriodicRecovery(stat.StatType))
                            AddEquipmentRecovery(stat.StatType, stat.Value, stat.RecoveryIntervalSeconds);
                foreach (var stat in itemLevel.FixedStats)
                    if (stat != null && EquipmentStatData.IsPeriodicRecovery(stat.StatType))
                        AddEquipmentRecovery(stat.StatType, stat.Value, stat.RecoveryIntervalSeconds);
                resistancePoints[(int)DamageType.Physical] += itemLevel.GetCombatStatValue(StatType.PhysicalResistance);
                resistancePoints[(int)DamageType.Burning] += itemLevel.GetCombatStatValue(StatType.FireResistance);
                resistancePoints[(int)DamageType.Freezing] += itemLevel.GetCombatStatValue(StatType.ColdResistance);
                resistancePoints[(int)DamageType.Poison] += itemLevel.GetCombatStatValue(StatType.PoisonResistance);
                resistancePoints[(int)DamageType.Shock] += itemLevel.GetCombatStatValue(StatType.LightningResistance);
                allResistancePoints += itemLevel.GetCombatStatValue(StatType.AllResistance);
                for (int j = 0; j < durationReductionPoints.Length; j++)
                    durationReductionPoints[j] += itemLevel.GetCombatStatValue((StatType)((int)StatType.BurnDurationReduction + j));
                for (int j = 0; j < statusChanceReductionPoints.Length; j++)
                    statusChanceReductionPoints[j] += itemLevel.GetCombatStatValue((StatType)((int)StatType.HurtChanceReduction + j));

                float itemCriticalChance = itemLevel.GetCombatStatValue(StatType.CriticalChance, out bool preciseCriticalChance);
                if (preciseCriticalChance) rolledCriticalChance += itemCriticalChance;
                else criticalChance += itemCriticalChance;

                float itemHPRecovery = itemLevel.GetCombatStatValue(StatType.HPRecovery, out bool preciseHPRecovery);
                if (preciseHPRecovery) rolledHPRecovery += itemHPRecovery;
                else hpRecovery += itemHPRecovery;
            }

            DodgeRating = Mathf.Max(0, Mathf.RoundToInt(dodgeRating));
            UpdateEquipmentLifeAndCriticalMultipliers();
            MaxHPStat.ChangeInitialValue(maxHP);
            MaxHPStat.AddMultiplier(equipmentMaxLifeMultiplier);
            HealingStat.AddMultiplier(equipmentHealingMultiplier);
            CritDamageMultiplierStat.AddMultiplier(equipmentCriticalDamageMultiplier);
            AttackDamageStat.ChangeInitialValue(damage + EquipmentAttackDamage);
            UpdateEquipmentAttackMultiplier();
            AttackDamageStat.AddMultiplier(equipmentAttackMultiplier);

            MovementSpeedStat.ChangeInitialValue(movementSpeed);
            AttackSpeedStat.ChangeInitialValue(attackSpeed);
            UpdatePhysicalAttackSpeedMultiplier();
            AttackSpeedStat.AddMultiplier(physicalAttackSpeedMultiplier);
            DamageReduction.ChangeInitialValue(damageReduction);

            CritChanceStat.AddAdder((int)criticalChance);
            HPRecoveryStat.AddAdder((int)hpRecovery);

            FrontArrowDamageStat.AddChildStat(AttackDamageStat);
            RearArrowDamageStat.AddChildStat(AttackDamageStat);
            DiagonalArrowDamageStat.AddChildStat(AttackDamageStat);

            MovementSpeedStat.AddMultiplier(SlowDownMultiplier);
        }

        private float EquipmentAttackMin => UsesMagicAttack ? BaseMagicAttackMin : BasePhysicalAttackMin;
        private float EquipmentAttackMax => UsesMagicAttack ? BaseMagicAttackMax : BasePhysicalAttackMax;
        private float EquipmentAttackDamage => (UsesMagicAttack ? MagicAttackPoints : PhysicalAttackPoints) +
            (EquipmentAttackMin + EquipmentAttackMax) * .5f;

        private float WithWeaponBaseAttackBonuses(float attack) =>
            Mathf.Max(0f, (attack + weaponBaseAttackBonus) * (1f + weaponBaseAttackPercent / 100f));

        private void UpdateEquipmentLifeAndCriticalMultipliers()
        {
            equipmentMaxLifeMultiplier.Value = Mathf.Max(0f, 1f + maxLifePercent / 100f);
            equipmentHealingMultiplier.Value = Mathf.Max(0f, 1f + lifeRecoveryEfficiencyPercent / 100f);
            equipmentCriticalDamageMultiplier.Value = Mathf.Max(0f, 1f + criticalDamageBonusPercent / 100f);
        }

        private void AddEquipmentRecovery(StatType type, float amount, int interval)
        {
            if (!float.IsFinite(amount) || amount == 0f) return;

            for (int i = 0; i < equipmentRecoveries.Count; i++)
            {
                var existing = equipmentRecoveries[i];
                if (existing.StatType != type || existing.IntervalSeconds != interval) continue;

                equipmentRecoveries[i] = new EquipmentRecovery(type, existing.Amount + amount, interval);
                return;
            }

            equipmentRecoveries.Add(new EquipmentRecovery(type, amount, interval));
        }

        internal float RollWeaponAttack()
        {
            float halfRange = (EquipmentAttackMax - EquipmentAttackMin) * .5f;
            if (halfRange <= 0f) return AttackDamageStat.Value;

            float rolledBase = Mathf.Max(0f, AttackDamageStat.InitialValue + Random.Range(-halfRange, halfRange));
            return AttackDamageStat.GetValueWithBase(rolledBase);
        }

        private void UpdateEquipmentAttackMultiplier() => equipmentAttackMultiplier.Value =
            Mathf.Max(0f, 1f + (UsesMagicAttack ? MagicAttackPercent : PhysicalAttackPercent) / 100f);

        // Unity converts each point of the PC physical attack speed rating to 1% of attack rate.
        private void UpdatePhysicalAttackSpeedMultiplier() => physicalAttackSpeedMultiplier.Value = UsesMagicAttack
            ? 1f : Mathf.Max(0.01f, 1f + PhysicalAttackSpeedRating / 100f);
    }
}
