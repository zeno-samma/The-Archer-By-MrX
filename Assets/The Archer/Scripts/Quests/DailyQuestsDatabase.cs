using System;
using System.Collections.Generic;
using MrX.Currency;
using TMPro;
using UnityEngine;

namespace MrX.Quests
{
    // These values are serialized. Append new values; do not reorder existing ones.
    public enum DailyQuestType { [InspectorName("ClearStages · Thắng ải")] ClearStages = 0, [InspectorName("DefeatEnemies · Hạ quái")] DefeatEnemies = 1, [InspectorName("CollectItems · Nhặt trang bị")] CollectItems = 2, [InspectorName("Login · Đăng nhập")] Login = 3, [InspectorName("UpgradeHero · Nâng cấp hero")] UpgradeHero = 4 }

    [Serializable]
    public class DailyQuestDefinition
    {
        [InspectorName("Mã"), Tooltip("Được lưu trong hồ sơ. Đổi mã sẽ thành một mục mới, mất tiến độ cũ.")]
        public string id;
        [InspectorName("Loại nhiệm vụ")]
        public DailyQuestType type;
        [InspectorName("Tên hiển thị")]
        public string title;
        [InspectorName("Mô tả")]
        [TextArea] public string description;
        [InspectorName("Số cần đạt")]
        [Min(1)] public int target = 1;
        [InspectorName("Phần thưởng")]
        public Price reward = new Price("gold", 100);
        [InspectorName("Biểu tượng")]
        public Sprite icon;

        public DailyQuestDefinition(string id, DailyQuestType type, string title, string description, int target, int gold)
        {
            this.id = id; this.type = type; this.title = title; this.description = description;
            this.target = target; reward = new Price("gold", gold);
        }
    }

    [Serializable]
    public class DailyQuestMilestone
    {
        [InspectorName("Mã"), Tooltip("Được lưu trong hồ sơ. Đổi mã sẽ thành một mục mới, mất tiến độ cũ.")]
        public string id;
        [InspectorName("Số nhiệm vụ phải hoàn thành")]
        [Min(1)] public int requiredCompletions = 1;
        [InspectorName("Phần thưởng")]
        public Price reward = new Price("gold", 50);
        [InspectorName("Biểu tượng")]
        public Sprite icon;
        public DailyQuestMilestone(string id, int required, int gold)
        { this.id = id; requiredCompletions = required; reward = new Price("gold", gold); }
    }

    [CreateAssetMenu(menuName = "MrX Studio/Quests/Daily Quests Database", fileName = "Daily Quests Database")]
    public class DailyQuestsDatabase : ScriptableObject
    {
        public const string ResourcePath = "Daily Quests Database";
        internal const int DefaultResetUtcOffsetHours = 7;
        [InspectorName("Múi giờ tính ngày mới (UTC +)"), Tooltip("7 là giờ Việt Nam.")]
        [Range(-12, 14)] public int resetUtcOffsetHours = DefaultResetUtcOffsetHours;
        [Header("Art · Hình ảnh thay được")]
        [InspectorName("Hình ô")]
        public Sprite slotSprite;
        [InspectorName("Hình đồng vàng")]
        public Sprite coinSprite;
        [InspectorName("Biểu tượng nhiệm vụ")]
        public Sprite questIcon;
        [InspectorName("Biểu tượng cài đặt")]
        public Sprite settingsIcon;
        [InspectorName("Hình nút xanh")]
        public Sprite blueButtonSprite;
        [InspectorName("Hình nút nhận thưởng")]
        public Sprite claimButtonSprite;
        [InspectorName("Phông chữ")]
        public TMP_FontAsset font;
        [InspectorName("Các nhiệm vụ")]
        public List<DailyQuestDefinition> quests = new List<DailyQuestDefinition>
        {
            new DailyQuestDefinition("clear_stages", DailyQuestType.ClearStages, "Clear any stage 3 times", "Complete stages in Adventure mode.", 3, 100),
            new DailyQuestDefinition("defeat_enemies", DailyQuestType.DefeatEnemies, "Defeat 50 monsters", "Defeat any monsters in stages.", 50, 150),
            new DailyQuestDefinition("collect_items", DailyQuestType.CollectItems, "Collect 3 item drops", "Pick up equipment dropped by monsters.", 3, 100),
            new DailyQuestDefinition("daily_login", DailyQuestType.Login, "Log in to the game", "Come back and start your adventure!", 1, 100),
            new DailyQuestDefinition("upgrade_hero", DailyQuestType.UpgradeHero, "Upgrade any hero 1 time", "Make your heroes stronger in Armory.", 1, 150)
        };
        [InspectorName("Các mốc rương")]
        public List<DailyQuestMilestone> milestones = new List<DailyQuestMilestone>
        {
            new DailyQuestMilestone("daily_1", 1, 50), new DailyQuestMilestone("daily_2", 2, 100),
            new DailyQuestMilestone("daily_3", 3, 150), new DailyQuestMilestone("daily_4", 4, 200),
            new DailyQuestMilestone("daily_5", 5, 300)
        };

        public bool IsValid(out string error)
        {
            var ids = new HashSet<string>();
            if (quests == null || quests.Count == 0 || milestones == null) { error = "Missing quest or milestone lists."; return false; }
            foreach (var q in quests)
                if (q == null || string.IsNullOrWhiteSpace(q.id) || !ids.Add(q.id) || q.target < 1 || !ValidReward(q.reward))
                { error = "Quest IDs must be unique; targets and rewards must be positive."; return false; }
            foreach (var m in milestones)
                if (m == null || string.IsNullOrWhiteSpace(m.id) || !ids.Add(m.id) || m.requiredCompletions < 1 || m.requiredCompletions > quests.Count || !ValidReward(m.reward))
                { error = "Invalid milestone ID, completion threshold or reward."; return false; }
            error = null; return true;
        }

        private static bool ValidReward(Price price) => price != null && !string.IsNullOrWhiteSpace(price.CurrencyId) && price.Amount > 0;
    }
}
