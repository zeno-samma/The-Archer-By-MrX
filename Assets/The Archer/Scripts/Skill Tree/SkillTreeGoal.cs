namespace MrX.Skills
{
    /// <summary>What the player still has to do before the skill tree opens.</summary>
    public readonly struct SkillTreeGoal
    {
        public readonly int Level, RequiredLevel, Upgrades, RequiredUpgrades, Stats;
        public readonly long GoldLeft;

        public SkillTreeGoal(int level, int requiredLevel, int upgrades, int requiredUpgrades, int stats, long goldLeft)
        {
            Level = level;
            RequiredLevel = requiredLevel;
            Upgrades = upgrades;
            RequiredUpgrades = requiredUpgrades;
            Stats = stats;
            GoldLeft = goldLeft;
        }

        public bool LevelDone => Level >= RequiredLevel;
        public bool UpgradesDone => RequiredUpgrades > 0 && Upgrades >= RequiredUpgrades;
        public bool IsReached => LevelDone && UpgradesDone;
        private int LevelsLeft => RequiredLevel - Level;
        private int UpgradesLeft => RequiredUpgrades - Upgrades;

        /// <summary>The next step in one sentence.</summary>
        public string GetHint(bool vi)
        {
            if (IsReached) return "";
            if (LevelDone)
            {
                // Written like the prices next to it on the Upgrades page.
                return vi ? $"Còn {UpgradesLeft} lần nâng, cần {GoldLeft:N0} vàng"
                    : $"{Count(UpgradesLeft, "upgrade")} left, {GoldLeft:N0} gold needed";
            }
            if (UpgradesDone)
                return vi ? $"Còn {LevelsLeft} cấp tài khoản nữa. Diệt quái để nhận XP."
                    : $"{Count(LevelsLeft, "account level")} left. Defeat enemies for XP.";
            return vi ? $"Đạt cấp {RequiredLevel} và nâng tối đa {Stats} chỉ số để mở"
                : $"Reach level {RequiredLevel} and max all {Stats} stats to open";
        }

        /// <summary>Short form for the locked button.</summary>
        public string GetLockLabel(bool vi)
        {
            if (LevelDone) return vi ? $"Còn {UpgradesLeft} lần nâng để mở" : Count(UpgradesLeft, "upgrade") + " to go";
            if (UpgradesDone) return vi ? $"Còn {LevelsLeft} cấp tài khoản để mở" : Count(LevelsLeft, "account level") + " to go";
            return vi ? "Cần đủ hai điều kiện" : "Complete both goals";
        }

        private static string Count(int amount, string noun) => amount + " " + noun + (amount == 1 ? "" : "s");
    }

    public enum SkillTreeNotice { None, LevelReached, UpgradesMaxed, Unlocked }
}
