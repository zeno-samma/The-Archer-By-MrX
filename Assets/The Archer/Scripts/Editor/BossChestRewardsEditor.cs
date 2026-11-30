using MrX.Rewards;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(BossChestRewards))]
    public sealed class BossChestRewardsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var table = (BossChestRewards)target;
            if (!table.IsValid(out var total))
            { EditorGUILayout.HelpBox("Use a drop chance from 0 to 100, equipment or fragments, unique IDs, valid quantities and a positive total weight.", MessageType.Error); return; }
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Chances per boss", EditorStyles.boldLabel);
            foreach (var prize in table.prizes)
                if (prize != null && prize.enabled && prize.weight > 0) EditorGUILayout.LabelField(prize.id, (prize.weight / total * table.dropChance).ToString("0.###") + "%");
            EditorGUILayout.LabelField("No chest", (100 - table.dropChance).ToString("0.###") + "%");
            EditorGUILayout.HelpBox("Up to one chest per boss. Materials belong in Lucky Wheel / Gem Chest tables.", MessageType.Info);
        }
    }
}
