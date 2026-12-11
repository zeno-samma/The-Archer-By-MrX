using MrX.Armory;
using MrX.Rewards;
using MrX.Save;
using System;
using System.Collections.Generic;

namespace MrX.Development
{
    // Uses the existing reward delivery path for currency, equipment, hero cards, runes and materials.
    public sealed class DeveloperGrantService
    {
        private readonly DeveloperToolsSettings settings;
        private readonly ILuckyRewardDelivery delivery;
        private readonly ISaveManager saves;
        private readonly bool editor, developmentBuild;
        private bool busy;
        public DeveloperGrantService(DeveloperToolsSettings settings, ILuckyRewardDelivery delivery,
            ISaveManager saves, bool editor, bool developmentBuild)
        { this.settings = settings; this.delivery = delivery; this.saves = saves; this.editor = editor; this.developmentBuild = developmentBuild; }
        public bool GrantCurrency(string id, int amount, out string message)
        {
            if (id != "gold" && id != "gem" && id != EquipmentRuneSockets.HammerCurrencyId)
            { message = "Unsupported currency."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.Currency, currencyId = id }, amount, out message);
        }

        public bool GrantRune(RuneData rune, int amount, out string message)
        {
            if (!rune || RuneAvailabilitySettings.IsBanned(rune) || RuneInventory.Find(rune.Id) != rune)
            { message = "Select registered rune."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.Rune, rune = rune }, amount, out message);
        }

        public bool GrantEnhancementStones(int amount, out string message) =>
            Grant(new LuckyPrize
            {
                kind = LuckyRewardKind.Material,
                material = EquipmentForge.StoneMaterial,
                title = "Enhancement Stone"
            }, amount, out message);

        public bool GrantHeroCards(HeroShardDefinition shard, int amount, out string message)
        {
            var hero = shard ? shard.Hero : null;
            if (!settings || !settings.armory || !hero || hero.Shard != shard ||
                string.IsNullOrEmpty(hero.Id) || settings.armory.GetHero(hero.Id) != hero)
            { message = "Cannot grant Hero Cards."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.HeroShard, heroShard = shard }, amount, out message);
        }

        public bool GrantItem(ItemData item, out string message)
        {
            if (!settings || !settings.armory || !item || settings.armory.GetItem(item.Id) != item)
            { message = "Select registered equipment."; return false; }
            return Grant(new LuckyPrize { kind = LuckyRewardKind.Equipment, item = item }, 1, out message);
        }

        internal bool SetStageUnlockedForTesting(StageDatabase database, StageData stage, bool unlocked, out string message)
        {
            message = "Developer tools disabled.";
            if (!settings || !settings.Allows(editor, developmentBuild) || saves == null || busy) return false;
            if (settings.IsAlphaTest && settings.alphaUnlockAllStages)
            {
                message = "All stages are unlocked by the Alpha Test settings.";
                return false;
            }
            if (stage == null || string.IsNullOrEmpty(stage.StageId) || database?.Stages == null ||
                Array.IndexOf(database.Stages, stage) < 0)
            {
                message = "Select a registered stage.";
                return false;
            }

            var run = saves.GetSave<ContinuePlayingSave>("Continue Playing");
            if (run.HasUnfinishedStageData)
            {
                message = "Finish the current run before changing stage unlocks.";
                return false;
            }

            busy = true;
            try
            {
                var progress = saves.GetSave<StageSave>("Stage");
                if (progress.IsDeveloperStageUnlocked(stage) != unlocked)
                {
                    if (!progress.SetDeveloperStageUnlocked(stage, unlocked)) return false;
                    saves.Save();
                }
                message = unlocked ? "Stage unlocked for testing." : "Stage test unlock removed.";
                return true;
            }
            finally { busy = false; }
        }

        internal bool SetAllStagesUnlockedForTesting(StageDatabase database, bool unlocked, out string message)
        {
            message = "Developer tools disabled.";
            if (!settings || !settings.Allows(editor, developmentBuild) || saves == null || busy) return false;
            if (settings.IsAlphaTest && settings.alphaUnlockAllStages)
            {
                message = "All stages are unlocked by the Alpha Test settings.";
                return false;
            }
            var stages = database?.Stages;
            if (stages == null || stages.Length == 0)
            {
                message = "No stages are registered for testing.";
                return false;
            }

            if (saves.GetSave<ContinuePlayingSave>("Continue Playing").HasUnfinishedStageData)
            {
                message = "Finish the current run before changing stage unlocks.";
                return false;
            }

            var progress = saves.GetSave<StageSave>("Stage");
            var changed = new List<StageData>();
            bool hasRegisteredStage = false;
            bool saved = false;
            busy = true;
            message = "Could not change stage test unlocks.";
            try
            {
                foreach (var stage in stages)
                {
                    if (!stage || string.IsNullOrEmpty(stage.StageId)) continue;
                    hasRegisteredStage = true;
                    if (progress.IsDeveloperStageUnlocked(stage) == unlocked) continue;
                    if (!progress.SetDeveloperStageUnlocked(stage, unlocked)) return false;
                    changed.Add(stage);
                }

                if (!hasRegisteredStage)
                {
                    message = "No stages are registered for testing.";
                    return false;
                }
                if (changed.Count == 0)
                {
                    message = unlocked ? "All stages are already unlocked for testing." : "No stage test unlocks to remove.";
                    return false;
                }

                saves.Save();
                saved = true;
                message = unlocked ? "All stages unlocked for testing." : "All stage test unlocks removed.";
                return true;
            }
            catch (Exception error)
            {
                UnityEngine.Debug.LogException(error);
                return false;
            }
            finally
            {
                if (!saved)
                    foreach (var stage in changed)
                        progress.SetDeveloperStageUnlocked(stage, !unlocked);
                busy = false;
            }
        }

        private bool Grant(LuckyPrize prize, int amount, out string message)
        {
            message = "Developer tools disabled.";
            if (!settings || !settings.Allows(editor, developmentBuild) || busy) return false;
            if (amount <= 0 || saves == null || delivery == null ||
                !delivery.Resolve(prize, amount, 0, out var grant))
            { message = "Cannot grant: invalid amount, full balance or unavailable reward."; return false; }
            busy = true;
            try
            {
                try { delivery.Grant(grant); }
                finally { saves.Save(); }
                string title = string.IsNullOrEmpty(prize.title) ? grant.title : Localization.MenuLanguage.Text(prize.title);
                message = "+" + grant.amount.ToString("N0") + " " + title +
                    (grant.queuedEquipment ? " (queued: bag full)" : " (saved)");
                return true;
            }
            finally { busy = false; }
        }
    }
}
