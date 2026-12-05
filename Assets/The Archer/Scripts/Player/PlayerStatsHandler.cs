using MrX.Armory;
using MrX.Combat;
using MrX.Progression;
using MrX.StatusEffects;
using System.Collections.Generic;
using UnityEngine;

namespace MrX.Player
{
    public class PlayerStatsHandler
    {
        internal const float DodgeRatingPerPercent = 10f;

        #region HP Stats

        public MultiplicativeStat MaxHPStat { get; protected set; } = 1;
        public MultiplicativeStat HealingStat { get; protected set; } = 1;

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

        public StatMultiplier SlowDownMultiplier { get; protected set; } = 1;

        #endregion

        #region Character Stats

        public MultiplicativeStat MovementSpeedStat { get; protected set; } = 1;

        public MultiplicativeStat SizeStat { get; protected set; } = 1;

        public MultiplicativeStat AttackDamageStat { get; protected set; } = 1;
        public bool UsesMagicAttack { get; private set; }
        private readonly StatMultiplier equipmentPhysicalAttackMultiplier = 1f;
        public float PhysicalAttackPercent { get; private set; }
        private readonly float[] resistancePoints = new float[(int)DamageType.Magic + 1];
        public float MaxMana { get; private set; } = HeroRunResources.DefaultMaxMana;
        public float MaxStamina { get; private set; } = HeroRunResources.DefaultMaxStamina;
        public MultiplicativeStat AttackSpeedStat { get; protected set; } = 1;
        public MultiplicativeStat DamageReduction { get; protected set; } = 1;

        public MultiplicativeStat DamageToBossesMultiplierStat { get; protected set; } = 1;

        public AdditiveStat DodgeChanceStat { get; protected set; } = 0;
        public AdditiveStat CritChanceStat { get; protected set; } = 0;

        public AdditiveStat HPRecoveryStat { get; protected set; } = 0;

        private float rolledCriticalChance;
        private float rolledHPRecovery;
        public float CriticalChance => CritChanceStat.Value + rolledCriticalChance;
        public float HPRecovery => HPRecoveryStat.Value + rolledHPRecovery;
        public float Accuracy { get; private set; }
        public int DodgeRating { get; private set; }
        public float DodgeChancePercent => Mathf.Clamp(DodgeChanceStat.Value + DodgeRating / DodgeRatingPerPercent, 0f, 100f);
        public float LifeRegeneration { get; private set; }
        public float StaminaRecoveryPerFiveSeconds { get; private set; }

        public float GetResistancePoints(DamageType type) => resistancePoints[(int)type];

        internal float GetResistanceMultiplier(DamageType type) =>
            1f - Mathf.Clamp(GetResistancePoints(type) / 1000f, -0.85f, 0.85f);
        public float AccuracySpreadFactor => 100f / (100f + Mathf.Max(0, Accuracy));

        public MultiplicativeStat CritDamageMultiplierStat { get; protected set; } = 1.75f;

        public AdditiveStat RevivesStat { get; protected set; } = 0;

        public AdditiveStat ChanceToIncreaseRarity { get; protected set; } = 0;

        public float RuneGoldBonus { get; private set; }
        public float RuneExperienceBonus { get; private set; }
        public float RuneDebuffDurationBonus { get; private set; }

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
            return table != null && table.LevelCount > 0 ? table.GetGameplayBase(PlayerProgression.Current.Level) : null;
        }

        internal void ApplyEquipmentBonuses(IEnumerable<EquipmentBonusMilestone> bonuses)
        {
            foreach (var bonus in bonuses)
            {
                switch (bonus.StatType)
                {
                    case StatType.HP: MaxHPStat.ChangeInitialValue(MaxHPStat.InitialValue + bonus.Amount); break;
                    case StatType.Damage: AttackDamageStat.ChangeInitialValue(AttackDamageStat.InitialValue + bonus.Amount); break;
                    case StatType.PhysicalAttackPercent: PhysicalAttackPercent += bonus.Amount; break;
                    case StatType.CriticalChance: rolledCriticalChance += bonus.Amount; break;
                    case StatType.HPRecovery: rolledHPRecovery += bonus.Amount; break;
                    case StatType.Accuracy: Accuracy += bonus.Amount; break;
                    case StatType.LifeRegeneration: LifeRegeneration += bonus.Amount; break;
                    case StatType.StaminaRecoveryPerFiveSeconds: StaminaRecoveryPerFiveSeconds += bonus.Amount; break;
                    case StatType.DodgeRating: DodgeRating = Mathf.Max(0, DodgeRating + Mathf.RoundToInt(bonus.Amount)); break;
                    case StatType.PhysicalResistance: resistancePoints[(int)DamageType.Physical] += bonus.Amount; break;
                    case StatType.FireResistance: resistancePoints[(int)DamageType.Burning] += bonus.Amount; break;
                    case StatType.ColdResistance: resistancePoints[(int)DamageType.Freezing] += bonus.Amount; break;
                    case StatType.PoisonResistance: resistancePoints[(int)DamageType.Poison] += bonus.Amount; break;
                    case StatType.LightningResistance: resistancePoints[(int)DamageType.Shock] += bonus.Amount; break;
                }
            }
            UpdateEquipmentPhysicalAttackMultiplier();
        }

        internal void ApplyEquipmentRunes(IEnumerable<RuneData> runes)
        {
            var totals = new float[(int)RuneBonusType.FlatHPRecovery + 1];
            foreach (var rune in runes)
            {
                int index = (int)rune.BonusType;
                if (index > 0 && index < totals.Length && rune.BonusAmount > 0 && !float.IsInfinity(rune.BonusAmount))
                    totals[index] += rune.BonusAmount;
            }

            MaxHPStat.AddMultiplier(1f + totals[(int)RuneBonusType.MaxHealth] / 100f);
            FrontArrowsCountStat.AddAdder(Mathf.Clamp(Mathf.FloorToInt(totals[(int)RuneBonusType.ExtraFrontArrow]), 0, 1));
            AttackSpeedStat.AddMultiplier(1f + totals[(int)RuneBonusType.AttackSpeed] / 100f);
            CritChanceStat.AddAdder(Mathf.RoundToInt(totals[(int)RuneBonusType.CriticalChance]));
            CritDamageMultiplierStat.AddMultiplier(1f + totals[(int)RuneBonusType.CriticalDamage] / 100f);
            AttackDamageStat.AddMultiplier(1f + totals[(int)RuneBonusType.AttackDamage] / 100f);
            HPRecoveryStat.AddAdder(Mathf.RoundToInt(totals[(int)RuneBonusType.FlatHPRecovery]));
            RuneDebuffDurationBonus = Mathf.Min(0.45f, totals[(int)RuneBonusType.DebuffDuration] / 100f);
            RuneGoldBonus = Mathf.Min(0.20f, totals[(int)RuneBonusType.GoldGain] / 100f);
            RuneExperienceBonus = Mathf.Min(0.30f, totals[(int)RuneBonusType.CombatExperience] / 100f);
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
            MaxMana = characterBase.HasValue ? Mathf.Max(0f, pc.Mana + (hero?.MaxManaBonus ?? 0f)) : HeroRunResources.DefaultMaxMana;
            MaxStamina = characterBase.HasValue ? Mathf.Max(0f, pc.Stamina + (hero?.MaxStaminaBonus ?? 0f)) : HeroRunResources.DefaultMaxStamina;

            var maxHP = pc.HitPoints + heroLevel.GetStatValue(StatType.HP);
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
            PhysicalAttackPercent = 0;
            System.Array.Clear(resistancePoints, 0, resistancePoints.Length);
            var equipmentAttackType = UsesMagicAttack ? StatType.BaseMagicAttack : StatType.BasePhysicalAttack;

            for (int i = 0; i < itemLevels.Count; i++)
            {
                var itemLevel = itemLevels[i];

                if (itemLevel == null) continue;

                maxHP += itemLevel.GetCombatStatValue(StatType.HP);
                damage += itemLevel.GetCombatStatValue(StatType.Damage) + itemLevel.GetCombatStatValue(equipmentAttackType);
                PhysicalAttackPercent += itemLevel.GetCombatStatValue(StatType.PhysicalAttackPercent);

                movementSpeed *= itemLevel.GetCombatStatValue(StatType.MovementSpeed);
                attackSpeed *= itemLevel.GetCombatStatValue(StatType.AttackSpeed);
                damageReduction *= itemLevel.GetCombatStatValue(StatType.DamageReduction);
                Accuracy += itemLevel.GetCombatStatValue(StatType.Accuracy);
                dodgeRating += itemLevel.GetCombatStatValue(StatType.DodgeRating);
                LifeRegeneration += itemLevel.GetCombatStatValue(StatType.LifeRegeneration);
                StaminaRecoveryPerFiveSeconds += itemLevel.GetCombatStatValue(StatType.StaminaRecoveryPerFiveSeconds);
                resistancePoints[(int)DamageType.Physical] += itemLevel.GetCombatStatValue(StatType.PhysicalResistance);
                resistancePoints[(int)DamageType.Burning] += itemLevel.GetCombatStatValue(StatType.FireResistance);
                resistancePoints[(int)DamageType.Freezing] += itemLevel.GetCombatStatValue(StatType.ColdResistance);
                resistancePoints[(int)DamageType.Poison] += itemLevel.GetCombatStatValue(StatType.PoisonResistance);
                resistancePoints[(int)DamageType.Shock] += itemLevel.GetCombatStatValue(StatType.LightningResistance);

                float itemCriticalChance = itemLevel.GetCombatStatValue(StatType.CriticalChance, out bool preciseCriticalChance);
                if (preciseCriticalChance) rolledCriticalChance += itemCriticalChance;
                else criticalChance += itemCriticalChance;

                float itemHPRecovery = itemLevel.GetCombatStatValue(StatType.HPRecovery, out bool preciseHPRecovery);
                if (preciseHPRecovery) rolledHPRecovery += itemHPRecovery;
                else hpRecovery += itemHPRecovery;
            }

            DodgeRating = Mathf.Max(0, Mathf.RoundToInt(dodgeRating));
            MaxHPStat.ChangeInitialValue(maxHP);
            AttackDamageStat.ChangeInitialValue(damage);
            UpdateEquipmentPhysicalAttackMultiplier();
            AttackDamageStat.AddMultiplier(equipmentPhysicalAttackMultiplier);

            MovementSpeedStat.ChangeInitialValue(movementSpeed);
            AttackSpeedStat.ChangeInitialValue(attackSpeed);
            DamageReduction.ChangeInitialValue(damageReduction);

            CritChanceStat.AddAdder((int)criticalChance);
            HPRecoveryStat.AddAdder((int)hpRecovery);

            FrontArrowDamageStat.AddChildStat(AttackDamageStat);
            RearArrowDamageStat.AddChildStat(AttackDamageStat);
            DiagonalArrowDamageStat.AddChildStat(AttackDamageStat);

            MovementSpeedStat.AddMultiplier(SlowDownMultiplier);
        }

        private void UpdateEquipmentPhysicalAttackMultiplier() =>
            equipmentPhysicalAttackMultiplier.Value = UsesMagicAttack ? 1f : Mathf.Max(0f, 1f + PhysicalAttackPercent / 100f);
    }
}
