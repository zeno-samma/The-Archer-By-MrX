using MrX.Rewards;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(LuckyRewardTable))]
    public sealed class LuckyRewardTableEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            BilingualFields.DrawAll(serializedObject);
            var table = (LuckyRewardTable)target;
            EditorGUILayout.Space();
            if (!table.IsValid(out var total))
            { EditorGUILayout.HelpBox("Kiểm tra ID, trọng số và số lượng thưởng. Mốc vòng quay cần số lượt tăng dần và số lượng thưởng cố định.", MessageType.Error); return; }
            if (table.IsAdOnly)
            {
                EditorGUILayout.LabelField("Ad Spins · Lượt quay qua quảng cáo", $"{table.wheelEvent.adSpinsPerDay:N0} lượt/ngày");
                var milestones = table.wheelEvent.milestones;
                long gold = milestones.Where(row => row.prize.kind == LuckyRewardKind.Currency && row.prize.currencyId == "gold")
                    .Sum(row => (long)row.prize.minimumAmount);
                string last = milestones.Count == 0 ? "Chưa có mốc" : $"{milestones.Last().spins:N0} lượt";
                EditorGUILayout.LabelField("Last Milestone · Mốc cuối mùa", last);
                EditorGUILayout.LabelField("Season Gold · Tổng vàng từ mốc mỗi mùa", $"{gold:N0} vàng");
            }
            else
                EditorGUILayout.LabelField("Paid Price · Giá mỗi lượt trả phí", $"{table.price.Amount:N0} ngọc");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Normalized chances", EditorStyles.boldLabel);
            foreach (var prize in table.prizes)
                if (prize != null && prize.enabled && prize.weight > 0) EditorGUILayout.LabelField(prize.id, (prize.weight / total * 100).ToString("0.###") + "%");
        }
    }
}
