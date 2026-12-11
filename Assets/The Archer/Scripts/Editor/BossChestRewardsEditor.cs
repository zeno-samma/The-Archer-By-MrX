using System.Linq;
using MrX.Armory;
using MrX.Rewards;
using UnityEditor;
using UnityEngine;
using static MrX.EditorTools.EquipmentInspectorLabels;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(BossChestRewards))]
    public sealed class BossChestRewardsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawField("dropChance", "Tỷ lệ rơi trang bị (%)");
            DrawField("enhancementStoneDropChance", "Tỷ lệ rơi Đá cường hoá cấp 1 (%)");
            DrawField("rollStoneIndependently", "Quay Đá cường hoá riêng");
            DrawField("overrideLegacyItemDrops", "Ưu tiên bảng thưởng boss");
            DrawField("bonusHammers", "Số búa đục lỗ");
            DrawField("randomBonusRuneByDifficulty", "Quay rune theo bậc độ khó");
            if (!serializedObject.FindProperty("randomBonusRuneByDifficulty").boolValue)
                DrawField("bonusRune", "Rune thưởng cố định");
            var byDifficulty = serializedObject.FindProperty("useDifficultyPools");
            EditorGUILayout.PropertyField(byDifficulty, WithCode("Dùng bảng theo độ khó", byDifficulty.name));
            if (byDifficulty.boolValue)
            {
                DrawField("prizes", "Bảng trang bị dùng chung");
                DrawField("basicPrizes", "Trang bị Cơ bản");
                DrawField("basicStoneQuantity", "Số lượng Đá cường hoá Cơ bản");
                DrawField("intermediatePrizes", "Trang bị Trung bình");
                DrawField("intermediateStoneQuantity", "Số lượng Đá cường hoá Trung bình");
                DrawField("hardPrizes", "Trang bị Khó");
                DrawField("hardStoneQuantity", "Số lượng Đá cường hoá Khó");
                DrawField("nightmarePrizes", "Trang bị Ác Mộng (tùy chọn)");
            }
            else
            {
                DrawField("prizes", "Trang bị và mảnh");
                DrawField("enhancementStoneQuantity", "Số lượng Đá cường hoá");
            }
            serializedObject.ApplyModifiedProperties();

            var table = (BossChestRewards)target;
            if (!table.IsValid(out _))
            {
                EditorGUILayout.HelpBox("Tỷ lệ phải trong khoảng 0–100%. Nếu quay chung, tổng tỷ lệ trang bị và Đá cường hoá tối đa là 100%. Kiểm tra trọng số, mã thưởng, số lượng và đăng ký rune.", MessageType.Error);
                return;
            }

            EditorGUILayout.Space();
            if (table.useDifficultyPools)
            {
                DrawChances(table, StageDifficulty.Basic, "Tỷ lệ ở Cơ bản");
                DrawChances(table, StageDifficulty.Intermediate, "Tỷ lệ ở Trung bình");
                DrawChances(table, StageDifficulty.Hard, "Tỷ lệ ở Khó");
            }
            else DrawChances(table, StageDifficulty.Basic, "Tỷ lệ rơi");

            EditorGUILayout.HelpBox(table.useDifficultyPools
                ? "Ở ba độ khó này, búa và rune đã cấu hình vẫn nằm trong rương khi trang bị không rơi."
                : "Búa và rune đã cấu hình đi kèm phần thưởng khi rương rơi.", MessageType.Info);
        }

        private void DrawField(string name, string caption)
        {
            var property = serializedObject.FindProperty(name);
            EditorGUILayout.PropertyField(property, WithCode(caption, property.name, property.tooltip), true);
        }

        private static void DrawChances(BossChestRewards table, StageDifficulty difficulty, string title)
        {
            if (!table.IsValid(difficulty, out var total)) return;
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            foreach (var prize in table.GetPrizes(difficulty))
                if (prize != null && prize.enabled && prize.weight > 0)
                    EditorGUILayout.LabelField(prize.item.ItemName, (prize.weight / total * table.dropChance).ToString("0.###") + "%");
            var stone = table.GetStoneReward(difficulty);
            if (stone.ChancePercent > 0)
            {
                int min = stone.Quantity.Min;
                int max = stone.Quantity.Max;
                string quantity = min == max ? $"×{min}" : $"×{min}–{max}";
                EditorGUILayout.LabelField($"Đá cường hoá cấp 1 {quantity}", stone.ChancePercent.ToString("0.###") + "%");
            }
            double noRewardChance = table.rollStoneIndependently
                ? (100d - table.dropChance) * (1d - stone.ChancePercent / 100d)
                : 100d - table.dropChance - stone.ChancePercent;
            EditorGUILayout.LabelField("Không trúng trang bị hay Đá cường hoá", noRewardChance.ToString("0.###") + "%");
            if (table.GetRandomBonusRuneQuality(difficulty) is RuneQuality quality)
            {
                int count = BossChestRewards.GetRandomBonusRunes(quality).Count();
                if (count > 0)
                    EditorGUILayout.LabelField("Rune ngẫu nhiên", $"{quality.DisplayName()} · {count} loại");
                else
                    EditorGUILayout.HelpBox($"Danh mục đang thiếu rune cho bậc {quality.DisplayName()}.", MessageType.Warning);
            }
        }
    }
}
