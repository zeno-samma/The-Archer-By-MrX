using System;
using MrX.Progression;
using MrX.Upgrades;
using UnityEngine;

namespace MrX.Skills
{
    public enum SkillUpgradeResult { Ready, Success, Maximum, NeedsPrerequisite, NotEnoughPoints, Stale, Locked, Invalid }

    /// <summary>Second upgrade tier. Points come from account levels, ranks live in their own save cell.</summary>
    public static class SkillTree
    {
        public const string SaveKey = "Skill Tree";

        private static SkillTreeDatabase database;

        public static event Action Changed;

        public static SkillTreeDatabase Database =>
            database != null ? database : database = Resources.Load<SkillTreeDatabase>(SkillTreeDatabase.ResourcePath);

        private static SkillTreeSave Profile => GameController.SaveManager?.GetSave<SkillTreeSave>(SaveKey);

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
                if (Database == null) return 0;
                int spent = 0;
                foreach (var node in Database.Nodes) spent += GetRank(node) * node.PointsPerRank;
                return spent;
            }
        }

        public static bool IsComplete
        {
            get
            {
                if (Database == null) return false;
                foreach (var node in Database.Nodes)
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
                foreach (var node in Database.Nodes)
                    if (Quote(node) == SkillUpgradeResult.Ready) return true;
                return false;
            }
        }

        public static int GetRank(SkillTreeNode node) =>
            node == null || Profile == null ? 0 : Mathf.Min(Profile.GetRank(node.Id), node.MaxRank);

        public static bool HasPrerequisite(SkillTreeNode node)
        {
            var required = Database.Find(node.PrerequisiteId);
            return required == null || GetRank(required) >= required.MaxRank;
        }

        /// <summary>Total of one effect. Zero while the tree is locked, so callers need no extra check.</summary>
        public static float GetBonus(SkillNodeEffect effect)
        {
            if (!IsUnlocked) return 0f;
            float total = 0f;
            foreach (var node in Database.Nodes)
                if (node.Effect == effect) total += GetRank(node) * node.ValuePerRank;
            return total;
        }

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

            Profile.SetRank(node.Id, rank + 1);
            Commit();
            return SkillUpgradeResult.Success;
        }

        /// <summary>
        /// Gives every point back when a balance change left the player with more spent than earned.
        /// Runs once the profile is loaded, before a saved run can use the old bonuses.
        /// </summary>
        internal static void RefundOverspentPoints()
        {
            if (IsUnlocked && SpentPoints > EarnedPoints) ResetPoints();
        }

        public static bool ResetPoints()
        {
            if (!IsUnlocked || SpentPoints == 0) return false;
            Profile.ClearRanks();
            Commit();
            return true;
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
