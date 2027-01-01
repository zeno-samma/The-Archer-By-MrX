using System;
using System.Collections.Generic;
using MrX.Currency;
using MrX.Save;
using MrX.Upgrades;
using UnityEngine;

namespace MrX.Achievements
{
    public struct AchievementCategoryProgress
    {
        public int total;
        public int completed;
        public int claimable;
    }

    public class AchievementsManager : MonoBehaviour
    {
        public AchievementsDatabase Database { get; private set; }
        public AchievementsSave Save { get; private set; }
        public int CompletedCount { get; private set; }
        public int ClaimableCount { get; private set; }
        public bool HasClaimableReward => ClaimableCount > 0 || daily?.HasClaimableReward == true;
        public int ActiveAchievementCount { get; private set; }
        public int CurrentDay => daily?.ActiveDay ?? -1;
        public event Action Changed;
        public event Action DailyChanged;
        public static event Action FeatureUnlocksChanged;
        private ISaveManager saveManager;
        private ICurrenciesManager currencies;
        private DailyAchievementsSave daily;
        private readonly Dictionary<string, AchievementDefinition> byId = new Dictionary<string, AchievementDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, AchievementDefinition> featureRequirements = new Dictionary<string, AchievementDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<AchievementMetric, List<AchievementDefinition>> byMetric = new Dictionary<AchievementMetric, List<AchievementDefinition>>();
        private readonly Dictionary<AchievementCategory, List<AchievementDefinition>> byCategory = new Dictionary<AchievementCategory, List<AchievementDefinition>>();
        private readonly Dictionary<AchievementCategory, AchievementCategoryProgress> summaries = new Dictionary<AchievementCategory, AchievementCategoryProgress>();
        private bool dirty;
        private bool claiming;
        private float nextSave;
        private float nextDayCheck;
        private Func<DateTime> utcNow;

        public void Initialize(AchievementsDatabase database, ISaveManager saves = null, ICurrenciesManager wallets = null,
            Func<DateTime> clock = null)
        {
            enabled = false;
            if (database == null || !database.IsValid(out _)) { Debug.LogError("Achievements: invalid database."); return; }
            Database = database; saveManager = saves ?? GameController.SaveManager; currencies = wallets ?? GameController.CurrenciesManager;
            utcNow = clock ?? (() => TrustedClock.UtcNow);
            Save = saveManager.GetSave<AchievementsSave>("Achievements");
            daily = saveManager.GetSave<DailyAchievementsSave>("Daily Achievements");
            bool existingDailySave = daily.ActiveDay >= 0;
            if (daily.EnsureDay(utcNow()) && existingDailySave) ScheduleSave();
            byId.Clear(); byMetric.Clear(); byCategory.Clear(); summaries.Clear();
            foreach (var category in database.categories) byCategory.Add(category.category, new List<AchievementDefinition>());
            int availableStages = database.CountAvailableStages();
            foreach (var definition in database.achievements)
            {
                byId.Add(definition.id, definition);
                if (definition.metric == AchievementMetric.UniqueStages && definition.target > availableStages) continue;
                byCategory[definition.category].Add(definition);
                if (!byMetric.TryGetValue(definition.metric, out var definitions)) byMetric.Add(definition.metric, definitions = new List<AchievementDefinition>());
                definitions.Add(definition);
            }
            BuildFeatureRequirements();
            RebuildSummaries();
            enabled = true;
            FeatureUnlocksChanged?.Invoke();
        }

        private void BuildFeatureRequirements()
        {
            featureRequirements.Clear();
            if (Database.featureUnlocks == null) return;

            foreach (var rule in Database.featureUnlocks)
            {
                if (rule == null || string.IsNullOrWhiteSpace(rule.featureId) ||
                    string.IsNullOrWhiteSpace(rule.achievementId) ||
                    !byId.TryGetValue(rule.achievementId, out var definition))
                {
                    Debug.LogError("Achievements: a feature unlock has an invalid feature ID or achievement ID.", this);
                    continue;
                }

                if (featureRequirements.ContainsKey(rule.featureId))
                {
                    Debug.LogError($"Achievements: duplicate feature unlock for '{rule.featureId}'.", this);
                    continue;
                }

                featureRequirements.Add(rule.featureId, definition);
            }
        }

        public AchievementDefinition GetFeatureRequirement(string featureId)
        {
            return featureId != null && featureRequirements.TryGetValue(featureId, out var definition)
                ? definition
                : null;
        }

        public bool IsFeatureUnlocked(string featureId)
        {
            var requirement = GetFeatureRequirement(featureId);
            return Save != null && requirement != null && Save.IsComplete(requirement);
        }

        public IReadOnlyList<AchievementDefinition> GetCategory(AchievementCategory category) => byCategory[category];
        public AchievementCategoryProgress GetSummary(AchievementCategory category) => summaries[category];
        public long GetProgress(AchievementMetric metric) => daily?.TierProgress.Get(metric) ?? 0;
        public bool IsComplete(AchievementDefinition definition) => definition != null && GetProgress(definition.metric) >= definition.target;
        public bool IsClaimed(string id) => daily?.TierProgress.IsClaimed(id) == true;
        public bool CanClaim(AchievementDefinition definition) => IsComplete(definition) && !IsClaimed(definition.id);

        public void Record(AchievementMetric metric, long amount = 1, bool countForDay = true)
        {
            if (Save == null || amount <= 0 || metric == AchievementMetric.UniqueItems || metric == AchievementMetric.UniqueStages) return;
            var before = Save.Get(metric);
            if (Save.Add(metric, amount))
            {
                ScheduleSave();
                CheckFeatureUnlocks(metric, before);
            }
            if (countForDay) RecordTierProgress(metric, amount);
        }

        public void RecordStageClear(string stageId, bool countForDay = true)
        {
            Record(AchievementMetric.StagesCleared, countForDay: countForDay);
            RecordUnique(AchievementMetric.UniqueStages, stageId);
            if (countForDay) RecordTierUnique(AchievementMetric.UniqueStages, stageId);
        }

        internal void RecordTierProgress(AchievementMetric metric, long amount = 1)
        {
            if (daily == null || amount <= 0 || metric == AchievementMetric.UniqueItems || metric == AchievementMetric.UniqueStages) return;
            RefreshDaily();
            var before = GetProgress(metric);
            if (!daily.TierProgress.Add(metric, amount)) return;
            ScheduleSave();
            UpdateMetric(metric, before);
        }

        public DailyAchievementStatus GetDailyAchievement(DailyAchievementType type) =>
            daily?.GetStatus(type) ?? default;

        public TimeSpan TimeUntilDailyReset => daily?.TimeUntilReset(utcNow()) ?? TimeSpan.Zero;

        public void RefreshDaily()
        {
            if (daily?.EnsureDay(utcNow()) != true) return;
            RebuildSummaries();
            PublishDailyChange();
            Changed?.Invoke();
        }

        public void RecordDaily(DailyAchievementType type, int amount = 1)
        {
            if (daily == null || amount <= 0 || daily.GetStatus(type).Target == 0) return;

            RefreshDaily();
            if (daily.AddProgress(type, amount)) PublishDailyChange();
        }

        public bool TryClaimDaily(DailyAchievementType type, int expectedDay)
        {
            if (daily == null || claiming || (saveManager as SaveManager)?.IsGameplayWriteDeferred == true)
                return false;

            claiming = true;
            bool granted = false;
            try
            {
                RefreshDaily();
                var status = daily.GetStatus(type);
                if (status.Day != expectedDay || !status.CanClaim) return false;

                var gems = currencies?.GetCurrency("gem", false);
                if (gems == null) return false;

                granted = CurrencySave.TryDepositRewards(
                    new Dictionary<CurrencySave, int> { { gems, status.GemReward } },
                    () => daily.TryMarkClaimed(type, expectedDay));
                return granted;
            }
            finally
            {
                try
                {
                    if (granted)
                    {
                        ScheduleSave();
                        FlushPending();
                        DailyChanged?.Invoke();
                    }
                }
                finally { claiming = false; }
            }
        }

        private void PublishDailyChange()
        {
            ScheduleSave();
            DailyChanged?.Invoke();
        }

        public void RecordItemOwned(string itemId) => RecordUnique(AchievementMetric.UniqueItems, itemId);
        internal void RecordEquipmentCollected(string itemId) => RecordTierUnique(AchievementMetric.UniqueItems, itemId);

        private void RecordUnique(AchievementMetric metric, string id)
        {
            if (Save == null) return;
            var before = Save.Get(metric);
            if (!Save.RecordUnique(metric, id)) return;
            ScheduleSave();
            CheckFeatureUnlocks(metric, before);
        }

        private void RecordTierUnique(AchievementMetric metric, string id)
        {
            if (daily == null) return;
            RefreshDaily();
            var before = GetProgress(metric);
            if (!daily.TierProgress.RecordUnique(metric, id)) return;
            ScheduleSave();
            UpdateMetric(metric, before);
        }

        private void CheckFeatureUnlocks(AchievementMetric metric, long before)
        {
            foreach (var requirement in featureRequirements.Values)
            {
                if (requirement.metric != metric || before >= requirement.target || !Save.IsComplete(requirement)) continue;
                FeatureUnlocksChanged?.Invoke();
                return;
            }
        }

        private void UpdateMetric(AchievementMetric metric, long before)
        {
            if (!byMetric.TryGetValue(metric, out var definitions)) return;
            var after = GetProgress(metric); bool visibleProgressChanged = false;
            foreach (var definition in definitions)
            {
                if (before < definition.target) visibleProgressChanged = true;
                if (before >= definition.target || after < definition.target) continue;
                var summary = summaries[definition.category]; summary.completed++; CompletedCount++;
                if (!IsClaimed(definition.id)) { summary.claimable++; ClaimableCount++; }
                summaries[definition.category] = summary;
            }
            if (visibleProgressChanged) Changed?.Invoke();
        }

        private void RebuildSummaries()
        {
            CompletedCount = 0; ClaimableCount = 0; ActiveAchievementCount = 0;
            foreach (var pair in byCategory)
            {
                var summary = new AchievementCategoryProgress { total = pair.Value.Count };
                foreach (var definition in pair.Value)
                    if (IsComplete(definition)) { summary.completed++; if (!IsClaimed(definition.id)) summary.claimable++; }
                summaries[pair.Key] = summary; CompletedCount += summary.completed; ClaimableCount += summary.claimable;
                ActiveAchievementCount += summary.total;
            }
        }

        public bool TryClaim(string id) => TryClaim(id, CurrentDay);

        public bool TryClaim(string id, int expectedDay)
        {
            if (daily == null || claiming || string.IsNullOrWhiteSpace(id) ||
                (saveManager as SaveManager)?.IsGameplayWriteDeferred == true || !byId.TryGetValue(id, out var definition) ||
                !byCategory[definition.category].Contains(definition)) return false;
            claiming = true;
            bool marked = false;
            try
            {
                RefreshDaily();
                if (expectedDay != CurrentDay || !CanClaim(definition)) return false;
                var wallet = currencies?.GetCurrency(definition.reward.CurrencyId, false);
                if (wallet == null) return false;
                return CurrencySave.TryDepositRewards(new Dictionary<CurrencySave, int> { { wallet, definition.reward.Amount } }, () =>
                {
                    if (!daily.TierProgress.TryClaim(definition)) return false;
                    marked = true;
                    ScheduleSave();
                    var summary = summaries[definition.category];
                    summary.claimable--;
                    summaries[definition.category] = summary;
                    ClaimableCount--;
                    return true;
                });
            }
            finally
            {
                try { if (marked) { FlushPending(); Changed?.Invoke(); } }
                finally { claiming = false; }
            }
        }

        private void ScheduleSave() { dirty = true; }
        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (now >= nextDayCheck)
            {
                nextDayCheck = now + 1f;
                RefreshDaily();
            }
            if (dirty && now >= nextSave) FlushPending();
        }
        public void FlushPending()
        {
            if (!dirty) return;
            dirty = false; nextSave = Time.unscaledTime + 2;
            saveManager.Save(false);
        }

        // Reconcile only facts present in the old save. Never invent historical kill,
        // chest, room or loot-drop totals; those start when tracking is introduced.
        public void RestoreKnownProgress(StageSave stageSave, ArmorySave armorySave, UpgradesSave upgradesSave)
        {
            if (Save == null) return;
            bool changed = false;
            if (stageSave != null && Database.stages != null)
                foreach (var stage in Database.stages.Stages)
                    if (stage != null && stageSave.IsStageCompleted(stage)) changed |= Save.RecordUnique(AchievementMetric.UniqueStages, stage.StageId);
            changed |= Save.SetMinimum(AchievementMetric.StagesCleared, Save.Get(AchievementMetric.UniqueStages));
            if (armorySave != null && armorySave.IsInitialized)
            {
                long itemLevels = 0, heroLevels = 0;
                foreach (var item in armorySave.GetItems())
                { changed |= Save.RecordUnique(AchievementMetric.UniqueItems, item.Id); itemLevels += Math.Max(0, item.Level); }
                foreach (var hero in armorySave.GetHeroes()) if (hero.IsUnlocked) heroLevels += Math.Max(0, hero.Level);
                changed |= Save.SetMinimum(AchievementMetric.ItemUpgrades, itemLevels);
                changed |= Save.SetMinimum(AchievementMetric.HeroUpgrades, heroLevels);
            }
            if (upgradesSave != null && Database.upgrades != null)
            {
                long levels = 0;
                for (var i = 0; i < Database.upgrades.UpgradesCount; i++) levels += Math.Max(0L, (long)upgradesSave.GetUpgradeLevel(Database.upgrades.GetUpgrade(i).UpgradeType) + 1);
                changed |= Save.SetMinimum(AchievementMetric.PermanentUpgrades, levels);
            }
            if (changed)
            {
                ScheduleSave();
                FeatureUnlocksChanged?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFeatureUnlockListeners()
        {
            FeatureUnlocksChanged = null;
        }
    }
}
