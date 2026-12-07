using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Achievements;
using MrX.Armory;
using MrX.Currency;
using MrX.Enemy;
using MrX.Progression;
using MrX.UI;
using MrX.Upgrades;
using UnityEditor;

namespace MrX.EditorTools
{
    internal static class ProgressionBalanceModel
    {
        internal sealed class Budget
        {
            public long Gold;
            public long Gems;
            public readonly Dictionary<string, long> OtherCurrencies = new Dictionary<string, long>(StringComparer.Ordinal);
            public readonly HashSet<string> Unknown = new HashSet<string>();

            public void Add(Price price)
            {
                if (price == null || price.Amount < 0 || string.IsNullOrWhiteSpace(price.CurrencyId))
                    Unknown.Add("Giá chưa cấu hình");
                else if (price.Amount > 0)
                {
                    if (price.CurrencyId == "gold") Gold += price.Amount;
                    else if (price.CurrencyId == "gem") Gems += price.Amount;
                    else AddOtherCurrency(price.CurrencyId, price.Amount);
                }
            }

            public void Add(Budget budget)
            {
                Gold += budget.Gold;
                Gems += budget.Gems;
                foreach (var currency in budget.OtherCurrencies) AddOtherCurrency(currency.Key, currency.Value);
                Unknown.UnionWith(budget.Unknown);
            }

            private void AddOtherCurrency(string id, long amount)
            {
                OtherCurrencies.TryGetValue(id, out long previous);
                OtherCurrencies[id] = previous + amount;
            }

            public string Format()
            {
                string value = $"{Gold:N0} vàng";
                if (Gems > 0) value += $" + {Gems:N0} ngọc";
                foreach (var currency in OtherCurrencies.OrderBy(entry => entry.Key, StringComparer.Ordinal))
                    value += $" + {currency.Value:N0} {currency.Key}";
                if (Unknown.Count > 0) value += " · " + string.Join(", ", Unknown.OrderBy(message => message, StringComparer.Ordinal));
                return value;
            }

            public double? Attempts(double goldPerAttempt, double gemsPerAttempt)
            {
                if (Unknown.Count > 0 || OtherCurrencies.Count > 0 || (Gold > 0 && goldPerAttempt <= 0) || (Gems > 0 && gemsPerAttempt <= 0))
                    return null;
                return Math.Max(Gold == 0 ? 0 : Math.Ceiling(Gold / goldPerAttempt),
                    Gems == 0 ? 0 : Math.Ceiling(Gems / gemsPerAttempt));
            }
        }

        internal sealed class BossPlan
        {
            public int Room;
            public int Wave;
            public string Types;
            public double HpFactor;
            public double DamageFactor;
        }

        internal sealed class ClearRewards
        {
            public long Gold;
            public long Gems;
            public double Xp;
            public readonly Dictionary<string, long> OtherCurrencies = new Dictionary<string, long>(StringComparer.Ordinal);
            public readonly Dictionary<string, int> Shards = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        internal static ClearRewards ConfiguredClear(StageData stage, StageDifficulty difficulty, AbstractEnemiesDatabase enemies)
        {
            var clear = new ClearRewards();
            if (!stage || stage.Rooms == null) return clear;
            foreach (var room in stage.Rooms)
            {
                var waves = room?.Waves;
                if (waves == null) continue;
                for (int index = 0; index < waves.Length; index++)
                {
                    var wave = waves[index];
                    if (wave == null) continue;
                    // RoomBehavior skips empty interior waves when advancing from a previous wave.
                    if (index > 0 && index < waves.Length - 1 &&
                        (wave.EnemySpawns?.Count ?? 0) + (wave.ChestSpawns?.Count ?? 0) == 0)
                        continue;
                    if (wave.Rewards != null)
                    {
                        foreach (var reward in wave.Rewards)
                        {
                            if (reward == null || reward.Amount == 0 || string.IsNullOrEmpty(reward.CurrencyId)) continue;
                            if (reward.CurrencyId == "gold") clear.Gold += reward.Amount;
                            else if (reward.CurrencyId == "gem") clear.Gems += reward.Amount;
                            else
                            {
                                clear.OtherCurrencies.TryGetValue(reward.CurrencyId, out long previous);
                                clear.OtherCurrencies[reward.CurrencyId] = previous + reward.Amount;
                            }
                        }
                    }
                    clear.Xp += wave.WaveDropExperience;
                    if (!enemies || stage.IsEndless(difficulty) || wave.EnemySpawns == null) continue;
                    foreach (var spawn in wave.EnemySpawns)
                    {
                        var drop = spawn?.OverrideData?.HeroShardDrop;
                        var hero = drop?.Shard?.Hero;
                        int amount = drop?.GetAmount(difficulty) ?? 0;
                        if (!hero || string.IsNullOrEmpty(hero.Id) || amount <= 0 || enemies.GetEnemy(spawn.EnemyType)?.IsBoss != true)
                            continue;
                        clear.Shards.TryGetValue(hero.Id, out int previous);
                        clear.Shards[hero.Id] = previous + amount;
                    }
                }
            }
            return clear;
        }

        internal static Budget ItemBudget(ItemData item, int currentLevel)
        {
            var budget = new Budget();
            if (!item || item.ItemLevelCount < 1)
            {
                budget.Unknown.Add("Thiếu trang bị hoặc cấp");
                return budget;
            }
            int cap = EquipmentEnhancementRules.MaximumLevel(item);
            for (int index = Math.Max(1, currentLevel); index <= cap; index++)
                budget.Add(item.GetItemLevel(index) != null ? EquipmentEnhancementRules.GetPrice(item.ItemType, index) : null);
            return budget;
        }

        internal static Budget UpgradeBudget(UpgradeData upgrade, bool includeStartingTiers = false)
        {
            var budget = new Budget();
            if (!upgrade || upgrade.LevelsCount < 1)
            {
                budget.Unknown.Add("Thiếu nâng cấp hoặc cấp");
                return budget;
            }

            int startingLevel = includeStartingTiers ? -1 : upgrade.DevStartLevel;
            if (startingLevel >= upgrade.LevelsCount)
            {
                budget.Unknown.Add("Dev Start Level vượt cấp tối đa");
                return budget;
            }
            for (int level = Math.Max(0, startingLevel + 1); level < upgrade.LevelsCount; level++)
                budget.Add(upgrade.GetLevel(level)?.Price);
            return budget;
        }

        internal static Budget PermanentBudget(AchievementsDatabase database)
        {
            var budget = new Budget();
            if (!database.upgrades)
            {
                budget.Unknown.Add("Thiếu Upgrades Database");
                return budget;
            }
            foreach (var upgrade in database.upgrades.GetAvailableUpgrades())
                budget.Add(UpgradeBudget(upgrade));
            return budget;
        }

        internal static Budget HeroUpgradeBudget(HeroData hero)
        {
            var budget = new Budget();
            if (!hero || hero.HeroLevelCount < 1)
            {
                budget.Unknown.Add("Thiếu hero hoặc cấp");
                return budget;
            }
            for (int level = 1; level < hero.AuthoredLevelCount; level++)
                budget.Add(hero.GetHeroLevel(level)?.Price);
            return budget;
        }

        internal static Budget HeroUnlockBudget(HeroData hero)
        {
            var budget = new Budget();
            if (!hero || hero.HeroLevelCount < 1)
                budget.Unknown.Add("Thiếu hero hoặc cấp");
            else if (!hero.IsDefaultHero && !hero.IsUnlockedByDefault)
                budget.Add(hero.GetHeroLevel(0)?.Price);
            return budget;
        }

        internal static Budget HeroBudget(HeroData hero)
        {
            var budget = HeroUpgradeBudget(hero);
            budget.Add(HeroUnlockBudget(hero));
            return budget;
        }

        internal static int HeroShardBudget(HeroData hero)
        {
            int total = 0;
            for (int level = 0; level < hero.HeroLevelCount - 1; level++)
                total += HeroSaveData.GetUpgradeCardCost(level);
            return total;
        }

        internal static IEnumerable<(string Page, long Xp)> AccountGates(out long maxXp) =>
            AccountGates(UnityEngine.Resources.Load<AccountProgressionConfig>("Account Progression"), out maxXp);

        internal static IEnumerable<(string Page, long Xp)> AccountGates(AccountProgressionConfig config, out long maxXp)
        {
            var gates = new List<(string, long)>();
            long xp = 0;
            if (config)
            {
                var levels = new SerializedObject(config).FindProperty("levels");
                for (int i = 0; i < levels.arraySize; i++)
                {
                    var level = levels.GetArrayElementAtIndex(i);
                    var unlocks = level.FindPropertyRelative("unlocks");
                    for (int j = 0; j < unlocks.arraySize; j++)
                        gates.Add((((MainMenuPageType)unlocks.GetArrayElementAtIndex(j).intValue).ToString(), xp));
                    if (i + 1 < levels.arraySize) xp += Math.Max(1, level.FindPropertyRelative("xpToNextLevel").intValue);
                }
            }
            maxXp = config ? xp : -1;
            return gates;
        }

        internal static IEnumerable<string> ImpossibleAchievements(AchievementsDatabase database)
        {
            int items = database.armory.Items.Count(item => item);
            int heroLevels = database.armory.Heroes.Where(hero => hero).Sum(hero => Math.Max(0, hero.HeroLevelCount - 1));
            foreach (var achievement in database.achievements)
            {
                int? limit = achievement.metric switch
                {
                    AchievementMetric.UniqueItems => items,
                    AchievementMetric.HeroUpgrades => heroLevels,
                    _ => null
                };
                if (limit.HasValue && limit.Value < achievement.target)
                    yield return $"{achievement.title} cần {achievement.target}, cấu hình tối đa {limit.Value}.";
            }
        }

        internal static List<BossPlan> Bosses(StageData stage, AbstractEnemiesDatabase enemies, StageDifficulty difficulty, int cycle)
        {
            var rows = new List<BossPlan>();
            if (!stage || !enemies) return rows;
            var bossFactors = stage.GetBossMultipliers(difficulty);
            for (int room = 0; room < stage.RoomsCount; room++)
            {
                var waves = stage.GetRoom(room).Waves;
                for (int wave = 0; wave < waves.Length; wave++)
                {
                    var types = waves[wave].EnemySpawns.Where(spawn => enemies.GetEnemy(spawn.EnemyType)?.IsBoss == true)
                        .Select(spawn => spawn.EnemyType.ToString()).ToArray();
                    if (types.Length == 0) continue;
                    var factors = stage.GetEnemyMultipliers(difficulty, room, wave, cycle);
                    rows.Add(new BossPlan { Room = room + 1, Wave = wave + 1, Types = BalanceTelemetryReader.BossKey(types),
                        HpFactor = factors.y * bossFactors.y, DamageFactor = factors.x * bossFactors.x });
                }
            }
            return rows;
        }
    }
}
