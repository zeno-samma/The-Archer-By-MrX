using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Currency;
using MrX.Upgrades;
using TMPro;
using UnityEngine;

namespace MrX.Achievements
{
    // Serialized identities. Append values; never reorder existing ones.
    public enum AchievementCategory { [InspectorName("Adventure · Phiêu lưu")] Adventure = 0, [InspectorName("Battle · Chiến đấu")] Battle = 1, [InspectorName("Collection · Sưu tầm")] Collection = 2, [InspectorName("Upgrade · Nâng cấp")] Upgrade = 3 }
    public enum AchievementMetric
    {
        [InspectorName("StagesCleared · Số lần thắng ải")] StagesCleared = 0, [InspectorName("UniqueStages · Số ải khác nhau đã thắng")] UniqueStages = 1, [InspectorName("RoomsCompleted · Số phòng đã qua")] RoomsCompleted = 2,
        [InspectorName("EnemiesDefeated · Số quái đã hạ")] EnemiesDefeated = 3, [InspectorName("BossesDefeated · Số boss đã hạ")] BossesDefeated = 4, [InspectorName("ItemsCollected · Số trang bị đã nhặt")] ItemsCollected = 5,
        [InspectorName("UniqueItems · Số loại trang bị sở hữu")] UniqueItems = 6, [InspectorName("ChestsOpened · Số rương đã mở")] ChestsOpened = 7, [InspectorName("HeroUpgrades · Số lần nâng hero")] HeroUpgrades = 8,
        [InspectorName("ItemUpgrades · Số lần nâng trang bị")] ItemUpgrades = 9, [InspectorName("PermanentUpgrades · Số lần nâng cấp vĩnh viễn")] PermanentUpgrades = 10
    }

    [Serializable]
    public class AchievementDefinition
    {
        [InspectorName("Mã"), Tooltip("Được lưu trong hồ sơ. Đổi mã sẽ thành một mục mới, mất tiến độ cũ.")]
        public string id;
        [InspectorName("Nhóm")]
        public AchievementCategory category;
        [InspectorName("Cách tính tiến độ")]
        public AchievementMetric metric;
        [InspectorName("Tên hiển thị")]
        public string title;
        [InspectorName("Mô tả")]
        [TextArea] public string description;
        [InspectorName("Số cần đạt")]
        [Min(1)] public int target = 1;
        [InspectorName("Phần thưởng")]
        public Price reward = new Price("gold", 30);
        [InspectorName("Biểu tượng")]
        public Sprite icon;
    }

    [Serializable]
    public class AchievementCategoryDefinition
    {
        [InspectorName("Nhóm")]
        public AchievementCategory category;
        [InspectorName("Tên hiển thị")]
        public string title;
        [InspectorName("Biểu tượng")]
        public Sprite icon;
    }

    [Serializable]
    public class AchievementFeatureUnlock
    {
        [InspectorName("Mã tính năng")]
        public string featureId;
        [InspectorName("Mã thành tựu phải đạt")]
        public string achievementId;
    }

    [CreateAssetMenu(menuName = "MrX Studio/Achievements/Database", fileName = "Achievements Database")]
    public class AchievementsDatabase : ScriptableObject
    {
        public const string ResourcePath = "Achievements Database";
        [Header("Presentation · Hình ảnh thay được")]
        [InspectorName("Hình ô")]
        public Sprite slotSprite;
        [InspectorName("Vật liệu của ô")]
        public Material slotMaterial;
        [InspectorName("Hình cúp")]
        public Sprite trophySprite;
        [InspectorName("Hình đồng vàng")]
        public Sprite coinSprite;
        [InspectorName("Hình cài đặt")]
        public Sprite settingsSprite;
        [InspectorName("Hình tròn")]
        public Sprite circleSprite;
        [InspectorName("Hình nút nhận thưởng")]
        public Sprite claimButtonSprite;
        [InspectorName("Hình nút bị khóa")]
        public Sprite disabledButtonSprite;
        [InspectorName("Phông chữ")]
        public TMP_FontAsset font;
        [Header("Legacy Progress · Đối chiếu tiến độ hồ sơ cũ")]
        [InspectorName("Dữ liệu ải"), Tooltip("Dùng để đối chiếu tiến độ của hồ sơ cũ.")]
        public StageDatabase stages;
        [InspectorName("Dữ liệu trang bị"), Tooltip("Dùng để đối chiếu tiến độ của hồ sơ cũ.")]
        public ArmoryDatabase armory;
        [InspectorName("Dữ liệu nâng cấp"), Tooltip("Dùng để đối chiếu tiến độ của hồ sơ cũ.")]
        public UpgradesDatabase upgrades;
        [InspectorName("Các nhóm thành tựu")]
        public List<AchievementCategoryDefinition> categories = new List<AchievementCategoryDefinition>
        {
            new AchievementCategoryDefinition { category = AchievementCategory.Adventure, title = "Adventure" },
            new AchievementCategoryDefinition { category = AchievementCategory.Battle, title = "Battle" },
            new AchievementCategoryDefinition { category = AchievementCategory.Collection, title = "Collection" },
            new AchievementCategoryDefinition { category = AchievementCategory.Upgrade, title = "Upgrade" }
        };
        [InspectorName("Các thành tựu")]
        public List<AchievementDefinition> achievements = CreateDefaults();
        [Header("Feature Unlocks · Tính năng mở khóa")]
        [InspectorName("Tính năng mở bằng thành tựu")]
        public List<AchievementFeatureUnlock> featureUnlocks = new List<AchievementFeatureUnlock>
        {
            new AchievementFeatureUnlock { featureId = "Pets", achievementId = "stage_clears_1" }
        };

        public bool IsValid(out string error)
        {
            var groups = new HashSet<AchievementCategory>();
            if (categories == null || achievements == null || achievements.Count == 0)
            { error = "Missing categories or achievements."; return false; }
            foreach (var group in categories)
                if (group == null || !Enum.IsDefined(typeof(AchievementCategory), group.category) || !groups.Add(group.category) || string.IsNullOrWhiteSpace(group.title))
                { error = "Invalid or duplicate category."; return false; }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in achievements)
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || !ids.Add(entry.id) || !groups.Contains(entry.category)
                    || !Enum.IsDefined(typeof(AchievementMetric), entry.metric) || string.IsNullOrWhiteSpace(entry.title) || entry.target < 1
                    || entry.reward == null || string.IsNullOrWhiteSpace(entry.reward.CurrencyId) || entry.reward.Amount < 1)
                { error = "Achievement IDs must be unique; category, metric, target and reward must be valid."; return false; }
            error = null; return true;
        }

        public static List<AchievementDefinition> CreateDefaults()
        {
            var list = new List<AchievementDefinition>(48);
            AddTiers(list, AchievementCategory.Adventure, AchievementMetric.StagesCleared, "stage_clears", "A New Journey", "Adventure Veteran", "Complete {0} stages.", new[] { 1, 3, 10, 25 });
            AddTiers(list, AchievementCategory.Adventure, AchievementMetric.UniqueStages, "unique_stages", "Explorer", "World Explorer", "Complete {0} different stages.", new[] { 1, 2, 3, 4 });
            AddTiers(list, AchievementCategory.Adventure, AchievementMetric.RoomsCompleted, "rooms", "Pathfinder", "Dungeon Pathfinder", "Complete {0} rooms.", new[] { 5, 20, 50, 100 });
            AddTiers(list, AchievementCategory.Battle, AchievementMetric.EnemiesDefeated, "enemies", "First Victory", "Monster Hunter", "Defeat {0} monsters.", new[] { 10, 50, 100, 250, 500, 1000 });
            AddTiers(list, AchievementCategory.Battle, AchievementMetric.BossesDefeated, "bosses", "Boss Challenger", "Boss Slayer", "Defeat {0} bosses.", new[] { 1, 5, 10, 25, 50, 100 });
            AddTiers(list, AchievementCategory.Collection, AchievementMetric.ItemsCollected, "item_drops", "Finder's Fortune", "Loot Collector", "Pick up {0} equipment drops.", new[] { 3, 10, 25, 50 });
            AddTiers(list, AchievementCategory.Collection, AchievementMetric.UniqueItems, "unique_items", "First Collection", "Armory Collector", "Collect {0} different types of equipment.", new[] { 1, 5, 10, 14 });
            AddTiers(list, AchievementCategory.Collection, AchievementMetric.ChestsOpened, "chests", "Treasure Hunter", "Treasure Seeker", "Open {0} stage treasure chests.", new[] { 1, 5, 10, 20 });
            AddTiers(list, AchievementCategory.Upgrade, AchievementMetric.HeroUpgrades, "hero_levels", "Growing Stronger", "Hero Training", "Gain {0} hero levels through upgrades.", new[] { 1, 3, 5, 8 });
            // Keep the claim ID already written to player saves for this tier.
            list[list.Count - 1].id = "hero_levels_10";
            AddTiers(list, AchievementCategory.Upgrade, AchievementMetric.ItemUpgrades, "item_levels", "Better Equipment", "Equipment Master", "Gain {0} equipment levels.", new[] { 1, 5, 10, 25 });
            AddTiers(list, AchievementCategory.Upgrade, AchievementMetric.PermanentUpgrades, "permanent_levels", "Lasting Power", "Permanent Power", "Purchase {0} permanent upgrade levels.", new[] { 1, 5, 10, 25 });
            // Show different challenges together; later tiers remain further down
            // the category instead of occupying the entire first viewport.
            var ordered = new List<AchievementDefinition>(list.Count);
            foreach (AchievementCategory category in Enum.GetValues(typeof(AchievementCategory)))
            {
                var series = new Dictionary<AchievementMetric, List<AchievementDefinition>>();
                foreach (var entry in list)
                    if (entry.category == category)
                    {
                        if (!series.TryGetValue(entry.metric, out var tiers)) series.Add(entry.metric, tiers = new List<AchievementDefinition>());
                        tiers.Add(entry);
                    }
                for (var tier = 0; tier < 6; tier++)
                    foreach (var metric in new[] { AchievementMetric.StagesCleared, AchievementMetric.UniqueStages, AchievementMetric.RoomsCompleted,
                        AchievementMetric.EnemiesDefeated, AchievementMetric.BossesDefeated, AchievementMetric.ItemsCollected, AchievementMetric.UniqueItems,
                        AchievementMetric.ChestsOpened, AchievementMetric.HeroUpgrades, AchievementMetric.ItemUpgrades, AchievementMetric.PermanentUpgrades })
                        if (series.TryGetValue(metric, out var tiers) && tier < tiers.Count) ordered.Add(tiers[tier]);
            }
            return ordered;
        }

        private static void AddTiers(List<AchievementDefinition> list, AchievementCategory category, AchievementMetric metric, string prefix, string firstTitle, string tierTitle, string format, int[] targets)
        {
            for (var i = 0; i < targets.Length; i++) list.Add(new AchievementDefinition
            {
                id = prefix + "_" + targets[i], category = category, metric = metric,
                title = i == 0 ? firstTitle : tierTitle + " " + (i + 1),
                description = string.Format(format, targets[i]), target = targets[i], reward = new Price("gold", 30 + i * 25)
            });
        }

        public int CountAvailableStages()
        {
            if (stages == null) return int.MaxValue;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stage in stages.Stages)
                if (stage != null && !string.IsNullOrWhiteSpace(stage.StageId)) ids.Add(stage.StageId);
            return ids.Count;
        }
    }
}
