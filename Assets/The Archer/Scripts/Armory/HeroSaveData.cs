using MrX.Armory;
using UnityEngine;
using UnityEngine.Events;

namespace MrX
{
    [System.Serializable]
    public class HeroSaveData
    {
        [SerializeField] protected string id;
        [SerializeField] protected bool isEquipped;
        [SerializeField] protected bool isUlocked;
        [SerializeField] protected int level;

        [SerializeField, Min(0)] private int shards;
        // Retains the old save field. Equipment sockets are now stored on each item.
        [SerializeField] private string[] equippedRuneIds;

        public string Id => id;
        public int Shards => shards;
        public int ShardsToUpgrade => GetUpgradeCardCost(level);

        public static int GetUpgradeCardCost(int currentLevelIndex) =>
            currentLevelIndex >= HeroData.MaxLevel - 1 ? 0 : 75 * (Mathf.Max(0, currentLevelIndex) + 1);

        public bool TryAddShards(int amount)
        {
            if (amount <= 0 || shards > int.MaxValue - amount) return false;
            shards += amount;
            return true;
        }

        public bool CanUpgradeWithShards(int levelCount) =>
            IsUnlocked && level >= 0 && level < Mathf.Clamp(levelCount, 0, HeroData.MaxLevel) - 1 && shards >= ShardsToUpgrade;

        public bool TryUpgradeWithShards(int levelCount)
        {
            if (!CanUpgradeWithShards(levelCount)) return false;
            shards -= ShardsToUpgrade;
            Level++;
            return true;
        }
        public bool IsEquipped
        {
            get => isEquipped;
            set
            {
                isEquipped = value;
                OnHeroSelected?.Invoke(this);
            }
        }
        public bool IsUnlocked { get => isUlocked; set => isUlocked = value; }
        public int Level
        {
            get => level; 
            set
            {
                var gainedLevels = value - level;
                level = value; 
                if (IsUnlocked && gainedLevels > 0)
                {
                    GameController.DailyQuestsManager?.Record(Quests.DailyQuestType.UpgradeHero, gainedLevels);
                    GameController.AchievementsManager?.Record(Achievements.AchievementMetric.HeroUpgrades, gainedLevels);
                }
                OnHeroLevelChanged?.Invoke(this, level);
            }
        }

        public event UnityAction<HeroSaveData> OnHeroSelected;
        public event UnityAction<HeroSaveData, int> OnHeroLevelChanged;

        // Seeding a test profile is not an upgrade performed by the player.
        internal bool RaiseStartingLevel(int levelIndex)
        {
            if (!IsUnlocked || levelIndex <= level) return false;
            level = levelIndex;
            return true;
        }

        internal void NotifyStartingLevelChanged() => OnHeroLevelChanged?.Invoke(this, level);

        public HeroSaveData(string id)
        {
            this.id = id;
            this.isEquipped = false;
            this.level = 0;
        }
    }
}
