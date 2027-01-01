using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Currency;
using MrX.Progression;
using MrX.Upgrades;
using UnityEngine;

namespace MrX.Skills
{
    public enum SkillUpgradeResult { Ready, Success, Maximum, NeedsPrerequisite, NotEnoughPoints, Stale, Locked, Invalid }
    public enum SkillResetResult { Ready, Success, NothingSpent, NotEnoughMoney, Invalid }

    /// <summary>
    /// Second upgrade tier. Points come from account levels, ranks live in their own save cell.
    /// Every hero has its own tree and spends the full amount of points on it. Reads follow the hero in use.
    /// </summary>
    public static class SkillTree
    {
        public const string SaveKey = "Skill Tree";

        private static SkillTreeDatabase database;

        public static event Action Changed;

        public static SkillTreeDatabase Database =>
            database != null ? database : database = Resources.Load<SkillTreeDatabase>(SkillTreeDatabase.ResourcePath);

        private static SkillTreeSave Profile => GameController.SaveManager?.GetSave<SkillTreeSave>(SaveKey);

        /// <summary>The hero whose tree is in effect.</summary>
        public static HeroData Hero => GameController.ArmoryManager != null ? GameController.ArmoryManager.EquippedHero : null;

        /// <summary>The tree of the hero in use, in page order.</summary>
        public static IReadOnlyList<SkillTreeNode> Nodes => Database.GetNodes(Hero);

        public static SkillTreeNode Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var node in Nodes)
                if (node.Id == id) return node;
            return null;
        }

        public static SkillTreeNode FindCell(string cell)
        {
            if (string.IsNullOrEmpty(cell)) return null;
            foreach (var node in Nodes)
                if (node.Cell == cell) return node;
            return null;
        }

        private static string SaveId(HeroData hero) => hero == null || hero.IsDefaultHero ? "" : hero.Id;

        public static bool IsUnlocked => Database != null && Profile?.Unlocked == true;

        public static int EarnedPoints => PointsAtLevel(PlayerProgression.Current.Level);

        /// <summary>What the player will have to spend on the day the tree opens.</summary>
        public static int PointsAtUnlock => Database == null ? 0
            : PointsAtLevel(Mathf.Max(PlayerProgression.Current.Level, Database.RequiredAccountLevel));

        /// <summary>The next account level that hands out points. False once no level is left.</summary>
        public static bool TryGetNextPoints(out int level, out int points)
        {
            int earned = EarnedPoints, last = PlayerXpCurve.Evaluate(PlayerXpCurve.MaxTotalXp).Level;
            for (level = PlayerProgression.Current.Level + 1; level <= last; level++)
            {
                points = PointsAtLevel(level) - earned;
                if (points > 0) return true;
            }
            points = 0;
            return false;
        }

        private static int PointsAtLevel(int level)
        {
            var table = GameController.CharacterBaseStats;
            return table != null && table.LevelCount > 0
                ? table.GetGameplayBase(level, Armory.HeroClass.Unassigned).SkillPoints
                : Mathf.Max(0, level - 1);
        }

        public static int SpentPoints
        {
            get
            {
                return Database == null ? 0 : GetSpentPoints(Hero);
            }
        }

        private static int GetSpentPoints(HeroData hero)
        {
            int spent = 0;
            foreach (var node in Database.GetNodes(hero)) spent += GetRank(node, hero) * node.PointsPerRank;
            return spent;
        }

        public static bool IsComplete
        {
            get
            {
                if (Database == null) return false;
                foreach (var node in Nodes)
                    if (GetRank(node) < node.MaxRank) return false;
                return true;
            }
        }

        public static int AvailablePoints => Mathf.Max(0, EarnedPoints - SpentPoints);

        /// <summary>True while at least one square can be raised with the points in hand.</summary>
        public static bool CanSpendPoints
        {
            get
            {
                if (!IsUnlocked) return false;
                foreach (var node in Nodes)
                    if (Quote(node) == SkillUpgradeResult.Ready) return true;
                return false;
            }
        }

        public static int GetRank(SkillTreeNode node) => GetRank(node, Hero);

        private static int GetRank(SkillTreeNode node, HeroData hero) =>
            node == null || Profile == null ? 0 : Mathf.Min(Profile.GetRank(SaveId(hero), node.Id), node.MaxRank);

        public static bool HasPrerequisite(SkillTreeNode node)
        {
            var required = Find(node.PrerequisiteId);
            return required == null || GetRank(required) >= required.MaxRank;
        }

        /// <summary>Total of one effect. Zero while the tree is locked, so callers need no extra check.</summary>
        public static float GetBonus(SkillNodeEffect effect)
        {
            if (!IsUnlocked) return 0f;
            float total = 0f;
            foreach (var node in Nodes)
                if (node.Effect == effect) total += GetRank(node) * node.ValuePerRank;
            return total;
        }

        /// <summary>Total of one Kit effect on one of the hero's own skills.</summary>
        public static float GetBonus(SkillNodeEffect effect, HeroSkillSlot slot)
        {
            if (!IsUnlocked) return 0f;
            float total = 0f;
            foreach (var node in Nodes)
                if (node.Effect == effect && node.Affects(slot)) total += GetRank(node) * node.ValuePerRank;
            return total;
        }

        /// <summary>Mana for one use of a hero's skill: its own cost plus a fixed amount for every rank that improves it.</summary>
        public static float GetManaCost(HeroData hero, HeroSkillSlot slot)
        {
            var skill = SkillIn(hero, slot);
            float cost = IsArrowRain(hero, slot) ? Database.ArrowRain.ManaCost : skill != null ? skill.ManaCost : 0f;
            if (!IsUnlocked) return cost;

            float perRank = GetManaCostPerRank(hero, slot);
            foreach (var node in Database.GetNodes(hero))
                if (RaisesManaCost(node, hero, slot)) cost += GetRank(node, hero) * perRank;
            return cost;
        }

        public static float GetManaCostPerRank(HeroData hero, HeroSkillSlot slot)
        {
            var skill = SkillIn(hero, slot);
            return IsArrowRain(hero, slot) ? Database.ArrowRain.ManaCostPerRank : skill != null ? skill.ManaCostPerRank : 0f;
        }

        public static float GetManaCost(HeroSkillSlot slot) => GetManaCost(Hero, slot);

        /// <summary>Learning Arrow Rain is free: its first rank is the skill itself.</summary>
        public static bool RaisesManaCost(SkillTreeNode node, HeroData hero, HeroSkillSlot slot) => node.Effect switch
        {
            SkillNodeEffect.SkillCooldown or SkillNodeEffect.SkillDamage => true,
            SkillNodeEffect.ArrowRainRadius or SkillNodeEffect.ArrowRainDamage or SkillNodeEffect.ArrowRainCooldown
                or SkillNodeEffect.ArrowRainPin => slot == HeroSkillSlot.Second,
            SkillNodeEffect.ArrowRainGuard => HasOwnSecondSkill(hero) || slot == HeroSkillSlot.Second,
            SkillNodeEffect.KitTargets or SkillNodeEffect.KitRadius or SkillNodeEffect.KitDamage or SkillNodeEffect.KitCooldown
                or SkillNodeEffect.KitStun or SkillNodeEffect.KitDuration or SkillNodeEffect.KitHeal
                or SkillNodeEffect.KitAttackBonus => node.Affects(slot),
            _ => false
        };

        private static bool IsArrowRain(HeroData hero, HeroSkillSlot slot) => slot == HeroSkillSlot.Second && !HasOwnSecondSkill(hero);

        private static Player.HeroSkillData SkillIn(HeroData hero, HeroSkillSlot slot) =>
            hero == null ? null : slot == HeroSkillSlot.Second ? hero.SecondSkill : hero.ActiveSkill;

        private static bool HasOwnSecondSkill(HeroData hero) => hero != null && hero.SecondSkill != null;

        /// <summary>A hero's own second skill comes with the tree and costs no point. The Ranger learns Arrow Rain instead.</summary>
        public static bool IsSecondSkillOpen(HeroData hero) => HasOwnSecondSkill(hero) && IsUnlocked;

        public static bool HasArrowRain => GetBonus(SkillNodeEffect.ArrowRainUnlock) > 0f;
        public static float SkillCooldownMultiplier => 1f - Mathf.Clamp(GetBonus(SkillNodeEffect.SkillCooldown), 0f, 0.9f);
        public static float SkillDamageMultiplier => 1f + GetBonus(SkillNodeEffect.SkillDamage);

        /// <summary>Opens the tree once the account level and every permanent upgrade are ready. It never closes again.</summary>
        public static bool RefreshUnlock()
        {
            if (IsUnlocked) return true;
            var profile = Profile;
            if (profile == null || Database == null || !Goal.IsReached) return false;

            profile.Unlocked = true;
            profile.UnlockNoticePending = true;
            GameController.SaveManager.Save(false);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Progress toward opening the tree. Every screen that shows the goal reads it from here.</summary>
        public static SkillTreeGoal Goal
        {
            get
            {
                int done = 0, total = 0, stats = 0;
                long gold = 0;
                var upgrades = GameController.UpgradesManager;
                if (upgrades != null)
                {
                    foreach (var upgrade in upgrades.GetAllUpgrades())
                    {
                        if (upgrade == null || !UpgradesDatabase.IsAvailable(upgrade.UpgradeType)) continue;
                        int owned = Mathf.Clamp(upgrades.GetUpgradeLevel(upgrade.UpgradeType) + 1, 0, upgrade.LevelsCount);
                        stats++;
                        done += owned;
                        total += upgrade.LevelsCount;
                        for (int i = owned; i < upgrade.LevelsCount; i++)
                            if (upgrade.GetLevel(i).Price != null) gold += upgrade.GetLevel(i).Price.Amount;
                    }
                }
                return new SkillTreeGoal(PlayerProgression.Current.Level, Database != null ? Database.RequiredAccountLevel : int.MaxValue,
                    done, total, stats, gold);
            }
        }

        /// <summary>
        /// Opens the tree when it is due and returns the message the menu still owes the player.
        /// The halfway message is given once, for whichever goal is finished first.
        /// </summary>
        public static SkillTreeNotice CheckNotice()
        {
            RefreshUnlock();
            var profile = Profile;
            if (profile == null || Database == null) return SkillTreeNotice.None;
            if (profile.Unlocked) return profile.UnlockNoticePending ? SkillTreeNotice.Unlocked : SkillTreeNotice.None;
            if (profile.HalfwayNoticeSeen) return SkillTreeNotice.None;

            var goal = Goal;
            return goal.LevelDone ? SkillTreeNotice.LevelReached
                : goal.UpgradesDone ? SkillTreeNotice.UpgradesMaxed : SkillTreeNotice.None;
        }

        public static void MarkNoticeSeen(SkillTreeNotice notice)
        {
            var profile = Profile;
            if (profile == null || notice == SkillTreeNotice.None) return;
            if (notice == SkillTreeNotice.Unlocked) profile.UnlockNoticePending = false;
            else profile.HalfwayNoticeSeen = true;
            GameController.SaveManager.Save(false);
        }

        public static SkillUpgradeResult Quote(SkillTreeNode node)
        {
            if (node == null) return SkillUpgradeResult.Invalid;
            if (!IsUnlocked) return SkillUpgradeResult.Locked;
            if (GetRank(node) >= node.MaxRank) return SkillUpgradeResult.Maximum;
            if (!HasPrerequisite(node)) return SkillUpgradeResult.NeedsPrerequisite;
            return AvailablePoints >= node.PointsPerRank ? SkillUpgradeResult.Ready : SkillUpgradeResult.NotEnoughPoints;
        }

        public static SkillUpgradeResult TryUpgrade(SkillTreeNode node, int expectedRank)
        {
            var state = Quote(node);
            if (state != SkillUpgradeResult.Ready) return state;
            int rank = GetRank(node);
            if (rank != expectedRank) return SkillUpgradeResult.Stale;

            Profile.SetRank(SaveId(Hero), node.Id, rank + 1);
            Commit();
            return SkillUpgradeResult.Success;
        }

        /// <summary>
        /// Gives every point back when a balance change left the player with more spent than earned.
        /// Runs once the profile is loaded, before a saved run can use the old bonuses.
        /// </summary>
        internal static void RefundOverspentPoints()
        {
            if (!IsUnlocked) return;
            bool changed = Refund(null);
            foreach (var branch in Database.HeroBranches) changed |= Refund(branch.Hero);
            if (changed) Commit();
        }

        private static bool Refund(HeroData hero)
        {
            if (GetSpentPoints(hero) <= EarnedPoints) return false;
            Profile.ClearRanks(SaveId(hero));
            return true;
        }

        /// <summary>The wallet that pays for a reset. Null when the reset is free.</summary>
        public static CurrencySave ResetWallet =>
            Database == null || Database.ResetPrice.Amount <= 0 ? null
                : GameController.CurrenciesManager?.GetCurrency(Database.ResetPrice.CurrencyId, false);

        /// <summary>Tells whether the hero in use can take its points back, and how much money is still missing.</summary>
        public static SkillResetResult QuoteReset(out int missing)
        {
            missing = 0;
            if (!IsUnlocked || SpentPoints == 0) return SkillResetResult.NothingSpent;
            if (Database.ResetPrice.Amount <= 0) return SkillResetResult.Ready;
            var wallet = ResetWallet;
            if (wallet == null) return SkillResetResult.Invalid;
            missing = Mathf.Max(0, Database.ResetPrice.Amount - wallet.Amount);
            return missing == 0 ? SkillResetResult.Ready : SkillResetResult.NotEnoughMoney;
        }

        /// <summary>Takes the price and gives the hero in use its points back. Other heroes keep theirs.</summary>
        public static SkillResetResult ResetPoints()
        {
            var state = QuoteReset(out _);
            if (state != SkillResetResult.Ready) return state;

            string hero = SaveId(Hero);
            var wallet = ResetWallet;
            if (wallet == null)
            {
                Profile.ClearRanks(hero);
                Commit();
                return SkillResetResult.Success;
            }

            // Money and points change together, so one save holds both.
            bool cleared = false;
            try
            {
                wallet.TryWithdrawAndCommit(Database.ResetPrice.Amount, () =>
                {
                    Profile.ClearRanks(hero);
                    cleared = true;
                });
            }
            finally
            {
                if (cleared) Commit();
            }
            return cleared ? SkillResetResult.Success : SkillResetResult.NotEnoughMoney;
        }

        private static void Commit()
        {
            GameController.SaveManager.Save(false);
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            database = null;
            Changed = null;
        }
    }
}
