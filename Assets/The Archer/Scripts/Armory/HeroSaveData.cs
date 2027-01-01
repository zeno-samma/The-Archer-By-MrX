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
        // Kept apart from isUlocked, which old saves and Editor testing also set.
        [SerializeField] private bool unlockedWithCards;
        // Retains the old save field. Equipment sockets are now stored on each item.
        [SerializeField] private string[] equippedRuneIds;

        public string Id => id;
        public int Shards => shards;
        public int ShardsToUpgrade => GetUpgradeCardCost(level);

        public bool CanReceiveCardDrop(HeroData hero) =>
            hero != null && hero.Id == id && IsUnlocked && level >= 0 && level < hero.HeroLevelCount - 1;

        public bool CanCollectUnlockCards(HeroData hero) =>
            hero != null && hero.Id == id && !IsUnlocked && hero.UnlockCards > 0;

        public bool CanUnlockWithCards(HeroData hero) => CanCollectUnlockCards(hero) && shards >= hero.UnlockCards;

        internal bool TryUnlockWithCards(HeroData hero)
        {
            if (!CanUnlockWithCards(hero)) return false;
            shards -= hero.UnlockCards;
            unlockedWithCards = isUlocked = true;
            IsAccessLocked = false;
            return true;
        }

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
        // A temporary restriction must not erase ownership, levels or cards from an old save.
        [field: System.NonSerialized] internal bool IsAccessLocked { get; private set; }
        public bool IsUnlocked { get => isUlocked && !IsAccessLocked; set => isUlocked = value; }

        internal void RefreshAccess(HeroData hero, int accountLevel)
        {
            bool openedWithCards = unlockedWithCards && hero.UnlockCards > 0;
            IsAccessLocked = !openedWithCards && hero.IsLockedForAccount(accountLevel);
            if (!IsAccessLocked && (openedWithCards || hero.IsDefaultHero || hero.IsUnlockedByDefault || hero.UnlockAccountLevel > 0 || hero.IsOpenForTesting))
                isUlocked = true;
        }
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
