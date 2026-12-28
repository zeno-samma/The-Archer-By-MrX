using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class CharacterStatsPopup : MonoBehaviour
    {
        internal const string ResourcePath = "Equipment/Character Stats";
        private const string Unavailable = "—";

        [Serializable]
        private struct StatRow
        {
            public string key;
            public TMP_Text label;
            public TMP_Text value;
            public LayoutElement recoveryLayout;
        }

        [SerializeField] private Button closeButton;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private StatRow[] rows;

        private MainMenuScreenBehavior menu;
        private Button opener;
        private InputAction cancel, navigate;

        private void Awake() => closeButton.onClick.AddListener(Close);

        internal void Open(Button source)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (gameObject.activeSelf || screen == null || !screen.IsDockEnabled || GameController.ArmoryManager == null)
                return;

            Bind(ArmoryStatsSnapshot.Current());
            menu = screen;
            opener = source;
            transform.SetAsLastSibling();
            menu.DisableDock();
            gameObject.SetActive(true);

            var input = GameController.InputManager?.InputAsset;
            if (input != null)
            {
                cancel = input.UI.Cancel;
                navigate = input.UI.Navigate;
                cancel.performed += Cancel;
            }

            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            EventSystem.current?.SetSelectedGameObject(closeButton.gameObject);
        }

        internal void Close()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void Cancel(InputAction.CallbackContext _) => Close();

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= Cancel;
            cancel = navigate = null;
            if (menu != null) menu.EnableDock();
            if (opener != null && opener.IsActive() && opener.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(opener.gameObject);
            menu = null;
            opener = null;
        }

        private void Update()
        {
            if (navigate == null) return;
            float direction = navigate.ReadValue<Vector2>().y;
            if (Mathf.Abs(direction) < 0.2f) return;

            float viewportHeight = scroll.viewport.rect.height;
            float overflow = scroll.content.rect.height - viewportHeight;
            if (overflow <= 0f) return;

            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition +
                direction * viewportHeight * Time.unscaledDeltaTime / overflow);
        }

        internal void Bind(ArmoryStatsSnapshot snapshot)
        {
            var stats = snapshot.Total;
            var attributes = snapshot.CharacterBase;

            foreach (var row in rows)
            {
                if (row.key == "periodicLifeRecovery" || row.key == "periodicManaRecovery")
                {
                    BindPeriodicRecovery(row, stats, row.key == "periodicLifeRecovery"
                        ? StatType.LifeRecoveryPerInterval : StatType.ManaRecoveryPerInterval);
                    continue;
                }

                if (row.key == "attack")
                    row.label.text = stats.UsesMagicAttack ? "Total Magic Attack" : "Total Physical Attack";

                row.value.text = row.key switch
                {
                    "attack" => Points(stats.AttackDamageStat.Value),
                    "physicalMin" => Points(stats.BasePhysicalAttackMin),
                    "physicalMax" => Points(stats.BasePhysicalAttackMax),
                    "physicalPoints" => Points(stats.PhysicalAttackPoints),
                    "physicalPercent" => Percent(stats.PhysicalAttackPercent),
                    "magicMin" => Points(stats.BaseMagicAttackMin),
                    "magicMax" => Points(stats.BaseMagicAttackMax),
                    "magicPoints" => Points(stats.MagicAttackPoints),
                    "magicPercent" => Percent(stats.MagicAttackPercent),
                    "meleeReflect" => Percent(stats.MeleeReflectPercent),
                    "accuracy" => Points(stats.Accuracy),
                    "attackSpeed" => Factor(stats.AttackSpeedStat.Value),
                    "critChance" => Percent(stats.CriticalChance),
                    "critDamage" => Factor(stats.CritDamageMultiplierStat.Value),
                    "frontArrows" => Points(stats.FrontArrowsCountStat.Value),
                    "maxHealth" => Points(StatNumber.Health(stats.MaxHPStat.Value)),
                    "maxMana" => Points(stats.MaxMana),
                    "maxStamina" => Points(stats.MaxStamina),
                    "movementSpeed" => stats.MovementSpeedStat.Value.ToString("0.##"),
                    "movementPercent" => Percent(snapshot.MovementBonusPercent),
                    "dodgeRating" => Points(stats.DodgeRating),
                    "dodgeChance" => Percent(stats.DodgeChancePercent),
                    "damageReduction" => Percent((1f - stats.DamageReduction.Value) * 100f),
                    "waveRecovery" => stats.RuneWaveRecoveryFraction > 0f
                        ? $"{Points(stats.HPRecovery)} + {Percent(stats.RuneWaveRecoveryFraction * 100f)} HP"
                        : Points(stats.HPRecovery),
                    "lifeRecovery" => Points(stats.LifeRegeneration),
                    "staminaRecovery" => Points(stats.StaminaRecoveryPerFiveSeconds),
                    "physicalResistance" => Resistance(stats, DamageType.Physical),
                    "fireResistance" => Resistance(stats, DamageType.Burning),
                    "coldResistance" => Resistance(stats, DamageType.Freezing),
                    "poisonResistance" => Resistance(stats, DamageType.Poison),
                    "lightningResistance" => Resistance(stats, DamageType.Shock),
                    "strength" => Attribute(attributes?.Strength),
                    "dexterity" => Attribute(attributes?.Dexterity),
                    "vitality" => Attribute(attributes?.Vitality),
                    "energy" => Attribute(attributes?.Energy),
                    "runeGold" => Percent(stats.RuneGoldBonus * 100f),
                    "runeXp" => Percent(stats.RuneExperienceBonus * 100f),
                    "runeDebuff" => Percent(stats.RuneDebuffDurationBonus * 100f),
                    _ => Unavailable
                };
            }
        }

        private static void BindPeriodicRecovery(StatRow row, Player.PlayerStatsHandler stats, StatType type)
        {
            if (row.recoveryLayout == null) return;

            var values = new List<string>();
            foreach (var recovery in stats.EquipmentRecoveries)
                if (recovery.StatType == type && recovery.Amount > 0f)
                    values.Add(EquipmentDetailBody.FormatRecovery(recovery.Amount, recovery.IntervalSeconds));
            row.recoveryLayout.gameObject.SetActive(values.Count > 0);
            if (values.Count == 0) return;

            row.label.text = EquipmentDetailBody.StatName(type);
            row.value.text = string.Join("\n", values);
            float textHeight = row.value.GetPreferredValues(row.value.text, float.PositiveInfinity, float.PositiveInfinity).y;
            row.recoveryLayout.preferredHeight = Mathf.Max(row.recoveryLayout.minHeight, textHeight + 12f);
        }

        private static string Resistance(Player.PlayerStatsHandler stats, DamageType type) =>
            $"{Points(stats.GetResistancePoints(type))} · {Percent((1f - stats.GetResistanceMultiplier(type)) * 100f)}";

        private static string Attribute(int? value) => value?.ToString() ?? Unavailable;
        private static string Points(float value) => Math.Round(value, MidpointRounding.AwayFromZero).ToString("0");
        private static string Percent(float value) => $"{value:0.##}%";
        private static string Factor(float value) => $"{value:0.##}×";
    }
}
