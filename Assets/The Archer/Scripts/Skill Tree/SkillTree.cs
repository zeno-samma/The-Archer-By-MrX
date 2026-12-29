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

        public static int EarnedPoints
        {
            get
            {
                int level = PlayerProgression.Current.Level;
                var table = GameController.CharacterBaseStats;
                return table != null && table.LevelCount > 0
                    ? table.GetGameplayBase(level, Armory.HeroClass.Unassigned).SkillPoints
                    : Mathf.Max(0, level - 1);
            }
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

        public static int AvailablePoints => Mathf.Max(0, EarnedPoints - SpentPoints);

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
            if (profile == null || Database == null || !MeetsRequirements()) return false;

            profile.Unlocked = true;
            GameController.SaveManager.Save(false);
            Changed?.Invoke();
            return true;
        }

        private static bool MeetsRequirements()
        {
            if (PlayerProgression.Current.Level < Database.RequiredAccountLevel) return false;
            var upgrades = GameController.UpgradesManager;
            if (upgrades == null) return false;

            bool any = false;
            foreach (var upgrade in upgrades.GetAllUpgrades())
            {
                if (upgrade == null || !UpgradesDatabase.IsAvailable(upgrade.UpgradeType)) continue;
                any = true;
                if (upgrades.GetUpgradeLevel(upgrade.UpgradeType) < upgrade.LevelsCount - 1) return false;
            }
            return any;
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
