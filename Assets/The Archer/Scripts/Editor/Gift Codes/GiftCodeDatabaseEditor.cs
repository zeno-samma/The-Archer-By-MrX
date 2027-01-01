using System;
using System.Collections.Generic;
using System.Linq;
using MrX.Armory;
using MrX.GiftCodes;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    /// <summary>Lists which codes run today and every mistake that would stop a code from working.</summary>
    [CustomEditor(typeof(GiftCodeDatabase))]
    internal sealed class GiftCodeDatabaseEditor : Editor
    {
        private const int LargestAmount = 1000000;

        public override void OnInspectorGUI()
        {
            BilingualFields.DrawAll(serializedObject);
            var database = (GiftCodeDatabase)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Status · Tình trạng hôm nay", EditorStyles.boldLabel);
            foreach (var gift in database.Codes)
                EditorGUILayout.LabelField(gift.Code.Length > 0 ? gift.Code : "(chưa có mã)", Describe(gift, DateTime.UtcNow));
            EditorGUILayout.LabelField("Tính theo giờ của máy tính này. Trong game, giờ luôn lấy từ mạng.", EditorStyles.wordWrappedMiniLabel);

            var problems = FindProblems(database);
            if (problems.Count > 0) EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Error);
        }

        internal static string Describe(GiftCode gift, DateTime utcNow)
        {
            if (!gift.IsEnabled) return "Đang tắt";
            DateTime start = default, end = default;
            if ((gift.HasStart && !gift.StartsAt.TryGetUtc(out start)) || (gift.HasEnd && !gift.EndsAt.TryGetUtc(out end))) return "Sai ngày giờ";
            if (gift.HasStart && utcNow < start) return $"Chưa mở, bắt đầu lúc {start.ToLocalTime():HH:mm dd/MM/yyyy}";
            if (!gift.HasEnd) return "Đang dùng được, không có hạn";
            return utcNow >= end ? $"Đã hết hạn lúc {end.ToLocalTime():HH:mm dd/MM/yyyy}" : $"Đang dùng được đến {end.ToLocalTime():HH:mm dd/MM/yyyy}";
        }

        internal static List<string> FindProblems(GiftCodeDatabase database)
        {
            var problems = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var currencies = CurrencyIds();
            var armory = AssetDatabase.LoadAssetAtPath<ArmoryDatabase>("Assets/The Archer/Scriptables/Armory/Armory Database.asset");

            for (int i = 0; i < database.Codes.Count; i++)
            {
                var gift = database.Codes[i];
                string code = gift.Code, name = code.Length > 0 ? code : $"Mã số {i}";
                void Report(string problem) => problems.Add($"{name}: {problem}");

                if (code.Length < GiftCodeDatabase.ShortestCode || code.Length > GiftCodeDatabase.LongestCode)
                    Report($"mã cần từ {GiftCodeDatabase.ShortestCode} đến {GiftCodeDatabase.LongestCode} ký tự.");
                if (code.Any(letter => !(letter >= 'A' && letter <= 'Z') && !(letter >= '0' && letter <= '9'))) Report("mã chỉ gồm chữ không dấu và số.");
                if (code.Length > 0 && !seen.Add(code)) Report("bị trùng, chỉ mã đứng trước có tác dụng.");

                DateTime start = default, end = default;
                bool startValid = !gift.HasStart || gift.StartsAt.TryGetUtc(out start), endValid = !gift.HasEnd || gift.EndsAt.TryGetUtc(out end);
                if (!startValid) Report("ngày bắt đầu không tồn tại.");
                if (!endValid) Report("ngày hết hạn không tồn tại.");
                if (gift.HasStart && gift.HasEnd && startValid && endValid && end <= start) Report("ngày hết hạn phải sau ngày bắt đầu.");
                if (gift.MaximumAccountLevel > 0 && gift.MaximumAccountLevel < gift.MinimumAccountLevel) Report("cấp cao nhất nhỏ hơn cấp thấp nhất.");

                if (gift.Rewards.Count == 0) Report("chưa có món quà nào.");
                int slots = 0;
                for (int r = 0; r < gift.Rewards.Count; r++)
                {
                    var reward = gift.Rewards[r];
                    slots += reward.Kind == GiftCodeRewardKind.RandomHeroCards && armory ? armory.Heroes.Count() : 1;
                    string problem = FindProblem(reward, currencies, armory);
                    if (problem != null) Report($"món quà {r}: {problem}");
                }
                if (slots > GiftCodeDatabase.RewardSlots) Report($"quà cần {slots} ô, bảng nhận quà chỉ có {GiftCodeDatabase.RewardSlots} ô.");
            }
            return problems;
        }

        private static string FindProblem(GiftCodeReward reward, HashSet<string> currencies, ArmoryDatabase armory)
        {
            if (reward.Amount < 1 || reward.Amount > LargestAmount) return $"số lượng cần từ 1 đến {LargestAmount}.";
            switch (reward.Kind)
            {
                case GiftCodeRewardKind.Currency: return currencies.Contains(reward.CurrencyId) ? null : $"không có loại tiền \"{reward.CurrencyId}\".";
                case GiftCodeRewardKind.Equipment:
                    return reward.Item && armory.GetItem(reward.Item.Id) == reward.Item && reward.Item.ItemLevelCount > 0 ? null : "chưa chọn trang bị có trong Armory Database.";
                case GiftCodeRewardKind.Rune: return !reward.Rune ? "chưa chọn rune." : RuneAvailabilitySettings.IsBanned(reward.Rune) ? "rune này đang bị cấm phát." : null;
                case GiftCodeRewardKind.HeroCards:
                    return reward.Hero && reward.Hero.Shard && reward.Hero.Shard.Hero == reward.Hero && armory.Heroes.Contains(reward.Hero)
                        ? null : "chưa chọn hero có thẻ và có trong Armory Database.";
                default: return null;
            }
        }

        private static HashSet<string> CurrencyIds()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:CurrenciesDatabase"))
            {
                var list = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
                for (var property = list.GetIterator(); property.Next(true);)
                    if (property.propertyType == SerializedPropertyType.String && property.name == "id") ids.Add(property.stringValue);
            }
            return ids;
        }
    }
}
