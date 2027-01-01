using System;
using MrX.Player;
using MrX.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX
{
    public sealed class StageCharacterHud : MonoBehaviour
    {
        [Serializable]
        private struct ResourceBar
        {
            [SerializeField] private TMP_Text valueLabel;
            [SerializeField] private Image fill;
            private int shownAmount;
            private int shownCapacity;
            private bool hasValue;

            internal void Show(float value, float capacity)
            {
                float amount = Mathf.Clamp(value, 0f, capacity);
                if (fill != null)
                    fill.fillAmount = capacity > 0f ? amount / capacity : 0f;

                int roundedAmount = Mathf.CeilToInt(amount);
                int roundedCapacity = Mathf.CeilToInt(capacity);
                if (hasValue && shownAmount == roundedAmount && shownCapacity == roundedCapacity) return;

                hasValue = true;
                shownAmount = roundedAmount;
                shownCapacity = roundedCapacity;
                if (valueLabel != null)
                    valueLabel.SetText("{0}/{1}", (float)shownAmount, shownCapacity);
            }
        }

        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private Image heroPortrait;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private TMP_Text xpLabel;
        [SerializeField] private Image xpFill;
        [SerializeField] private ResourceBar health;
        [SerializeField] private ResourceBar mana;
        [SerializeField] private ResourceBar stamina;
        [SerializeField] private bool showLiveRun;
        [SerializeField] private GameObject walkingIndicator;
        [SerializeField] private UI.CombatPowerBadge combatPower;
        private ArmoryManager boundArmory;

        private void OnEnable()
        {
            if (showLiveRun) return;
            PlayerProgression.Changed += RefreshJourney;
            RefreshJourney();
        }

        private void OnDisable()
        {
            if (!showLiveRun) PlayerProgression.Changed -= RefreshJourney;
            if (boundArmory != null) boundArmory.OnSelectedHeroChanged -= RefreshJourney;
            boundArmory = null;
        }

        private void LateUpdate()
        {
            if (!showLiveRun) return;

            var player = StageController.Player;
            if (player == null || !player.IsPlaying) return;

            ShowResources(player.HP, player.MaxHP, player.Mana, player.MaxMana,
                player.Stamina, player.MaxStamina, player.IsExhausted);
        }

        public void RefreshJourney()
        {
            var armory = GameController.ArmoryManager;
            if (showLiveRun || armory?.EquippedHero == null || GameController.SaveManager == null) return;

            if (isActiveAndEnabled && boundArmory != armory)
            {
                if (boundArmory != null) boundArmory.OnSelectedHeroChanged -= RefreshJourney;
                boundArmory = armory;
                boundArmory.OnSelectedHeroChanged += RefreshJourney;
            }

            var progress = PlayerProgression.Current;
            var equippedHero = armory.EquippedHero;
            if (nameLabel != null && string.IsNullOrEmpty(nameLabel.text))
                nameLabel.text = equippedHero.Name;
            if (heroPortrait != null)
            {
                heroPortrait.sprite = equippedHero.Icon;
                heroPortrait.enabled = heroPortrait.sprite != null;
            }
            if (levelLabel != null)
                levelLabel.text = $"Lv. {progress.Level}";
            int xpToNext = Mathf.Max(1, progress.XpToNextLevel);
            if (xpLabel != null)
                xpLabel.text = progress.IsMaxLevel ? "XP MAX" : $"XP {100L * progress.XpIntoLevel / xpToNext}%";
            if (xpFill != null)
                xpFill.fillAmount = progress.IsMaxLevel ? 1f : (float)progress.XpIntoLevel / xpToNext;

            var save = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            var stats = UI.ArmoryStatsSnapshot.Current().Total;
            if (combatPower != null) combatPower.Show(stats);
            float maxHealth = save.HasUnfinishedStageData && save.HeroMaxHP > 0f
                ? save.HeroMaxHP : stats.MaxHPStat.Value;
            float currentHealth = save.HasUnfinishedStageData ? save.HP : maxHealth;
            var resources = save.HeroResources;
            bool useCheckpoint = save.HasUnfinishedStageData && resources.initialized;

            ShowResources(currentHealth, maxHealth, useCheckpoint ? resources.mana : stats.MaxMana, stats.MaxMana,
                useCheckpoint ? resources.stamina : stats.MaxStamina, stats.MaxStamina, useCheckpoint && resources.exhausted);
        }

        private void ShowResources(float currentHealth, float maxHealth, float currentMana, float maxMana,
            float currentStamina, float maxStamina, bool exhausted)
        {
            health.Show(currentHealth, maxHealth);
            mana.Show(currentMana, maxMana);
            stamina.Show(currentStamina, maxStamina);
            if (walkingIndicator != null && walkingIndicator.activeSelf != exhausted)
                walkingIndicator.SetActive(exhausted);
        }
    }
}
