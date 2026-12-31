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
        private int campaignNumber;

        private void OnEnable()
        {
            var stages = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            if (stages?.Stages == null) return;
            foreach (var stage in stages.Stages)
            {
                if (stage == null || stage.CampaignNumber <= 0) continue;
                for (int room = 0; room < stage.RoomsCount; room++)
                {
                    var waves = stage.GetRoom(room)?.Waves;
                    if (waves == null) continue;
                    foreach (var wave in waves)
                        if (wave?.EnemySpawns?.Any(spawn => spawn?.OverrideData?.BossChestRewards == target) == true)
                        {
                            campaignNumber = stage.CampaignNumber;
                            return;
                        }
                }
            }
        }

        public override void OnInspectorGUI()
        {
            using var labelColumn = BilingualFields.WideLabels();
            serializedObject.Update();
            DrawField("dropChance", "Tỷ lệ rơi trang bị (%)");
            DrawField("enhancementStoneDropChance", "Tỷ lệ rơi Đá cường hoá cấp 1 (%)");
            DrawField("rollStoneIndependently", "Quay Đá cường hoá riêng");
            DrawField("overrideLegacyItemDrops", "Ưu tiên bảng thưởng boss");
            DrawField("bonusHammers", "Số búa đục lỗ");
            var byDifficulty = serializedObject.FindProperty("useDifficultyPools");
            bool campaign = byDifficulty.boolValue && serializedObject.FindProperty("overrideLegacyItemDrops").boolValue;
            if (campaign) DrawField("useCampaignRuneSettings", "Theo quy tắc rune chiến dịch");
            if (campaign && serializedObject.FindProperty("useCampaignRuneSettings").boolValue && campaignNumber > 0)
                EditorGUILayout.HelpBox($"Màn {campaignNumber} • Boss thưởng rune từ màn {RuneBalanceSettings.FirstBossRuneStage} theo Rune Balance Settings.", MessageType.Info);
            else
            {
                DrawField("randomBonusRuneByDifficulty", "Quay rune theo bậc độ khó");
                if (!serializedObject.FindProperty("randomBonusRuneByDifficulty").boolValue)
                    DrawField("bonusRune", "Rune thưởng cố định");
            }
            DrawField(byDifficulty.name, "Dùng bảng theo độ khó");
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
                DrawChances(table, StageDifficulty.Basic, "Basic Chances · Tỷ lệ ở X-1 Cơ bản");
                DrawChances(table, StageDifficulty.Intermediate, "Intermediate Chances · Tỷ lệ ở X-2 Trung bình");
                DrawChances(table, StageDifficulty.Hard, "Hard Chances · Tỷ lệ ở X-3 Khó");
            }
            else DrawChances(table, StageDifficulty.Basic, "Chances · Tỷ lệ rơi");

            EditorGUILayout.HelpBox(table.useDifficultyPools
                ? "Ở ba độ khó này, búa và rune đã cấu hình vẫn nằm trong rương khi trang bị không rơi."
                : "Búa và rune đã cấu hình đi kèm phần thưởng khi rương rơi.", MessageType.Info);
        }

        private void DrawField(string name, string caption)
        {
            var property = serializedObject.FindProperty(name);
            BilingualFields.Field(property, WithCode(caption, property.name, property.tooltip));
        }

        private void DrawChances(BossChestRewards table, StageDifficulty difficulty, string title)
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
                EditorGUILayout.LabelField($"Enhancement Stone · Đá cường hoá cấp 1 {quantity}", stone.ChancePercent.ToString("0.###") + "%");
            }
            double noRewardChance = table.rollStoneIndependently
                ? (100d - table.dropChance) * (1d - stone.ChancePercent / 100d)
                : 100d - table.dropChance - stone.ChancePercent;
            EditorGUILayout.LabelField("No Reward · Không trúng trang bị hay Đá", noRewardChance.ToString("0.###") + "%");
            if (table.GetRandomBonusRuneQuality(difficulty, campaignNumber) is RuneQuality quality)
            {
                var effects = BossChestRewards.GetRandomBonusRunes(quality).GroupBy(rune => rune.BonusType).ToArray();
                int sum = effects.Sum(group => RuneBalanceSettings.DropWeight(group.Key));
                if (sum <= 0)
                {
                    EditorGUILayout.HelpBox($"Không có rune đủ điều kiện rơi ở bậc {quality.DisplayName()}.", MessageType.Warning);
                    return;
                }
                EditorGUILayout.LabelField($"Khi nhận {quality.DisplayName()}", "Theo chỉ số • mỗi vị trí");
                foreach (var effect in effects)
                {
                    double chance = 100d * RuneBalanceSettings.DropWeight(effect.Key) / sum;
                    int slots = effect.Select(r => r.TargetSlot).Distinct().Count();
                    EditorGUILayout.LabelField(effect.Key.ToString(), $"{chance:0.##}% • {chance / slots:0.##}%");
                }
            }
        }
    }
}
