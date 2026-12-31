#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace MrX
{
    // An opt-in overlay on the real campaign. No copied layouts, unlock rules or loot tables.
    public sealed class CampaignPacingSettings : ScriptableObject
    {
        public const string SessionKey = "MrX.StageDifficultyTrial.CampaignCountdown";
        public const string AssetPath = "Assets/Stage Balance Playtest/Editor/Content/Campaign Pacing.asset";
        public const int LimitSeconds = StageController.CampaignLimitSeconds;

        [Serializable]
        public class StageFactors
        {
            [InspectorName("Số thứ tự ải")]
            [Min(1)] public int stage;
            [InspectorName("Hệ số máu quái (×)")]
            [Tooltip("Hệ số HP quái theo thứ tự Dễ, Trung bình, Khó. Nhân sau hệ số gốc của màn.")]
            public Vector3 enemyHealth = Vector3.one;
            [InspectorName("Hệ số máu boss (×)")]
            [Tooltip("Hệ số HP boss theo thứ tự Dễ, Trung bình, Khó.")]
            public Vector3 bossHealth = Vector3.one;
        }

        [Header("X = Dễ, Y = Trung bình, Z = Khó")]
        [InspectorName("Hệ số sát thương quái (×)")]
        [SerializeField] private Vector3 enemyDamage = Vector3.one;
        [InspectorName("Hệ số sát thương boss (×)")]
        [SerializeField] private Vector3 bossDamage = Vector3.one;
        [InspectorName("Giới hạn hồi máu của quái (%)")]
        [SerializeField, Range(0, 100)] private float maxEnemyRecoveryPercent = 1f;
        [InspectorName("Hệ số từng ải")]
        [SerializeField] private StageFactors[] stages = Array.Empty<StageFactors>();
        [Header("Nhịp HP và sát thương quái theo đợt, lặp từ đầu")]
        [InspectorName("Nhịp mạnh yếu theo đợt (×)"), Tooltip("Mỗi số là hệ số của một đợt, hết danh sách thì lặp lại. Giới hạn từ 0.5 đến 1.5.")]
        [SerializeField] private float[] wavePattern = { 0.85f, 1f, 1.12f, 0.78f };

        internal float RecoveryLimit => Mathf.Clamp01(maxEnemyRecoveryPercent / 100f);

        internal static CampaignPacingSettings ForRun(StageData stage, StageDifficulty difficulty, bool tower)
        {
            if (tower || stage.CampaignNumber <= 0 || difficulty == StageDifficulty.Nightmare ||
                !StageDifficultyTrial.IsActive || !SessionState.GetBool(SessionKey, false)) return null;
            return AssetDatabase.LoadAssetAtPath<CampaignPacingSettings>(AssetPath);
        }

        internal void GetFactors(int stage, StageDifficulty difficulty, int wave, int waveCount,
            out Vector2 enemy, out Vector2 boss)
        {
            enemy = boss = Vector2.one;
            int tier = (int)difficulty;
            if (tier < 0 || tier > 2) return;
            foreach (var row in stages)
            {
                if (row == null || row.stage != stage) continue;
                // A short recovery encounter before the finale, even when the pattern is truncated.
                float beat = wavePattern.Length == 0 || wave < 0 ? 1f :
                    wavePattern[wave == waveCount - 2 ? wavePattern.Length - 1 : wave % wavePattern.Length];
                beat = Mathf.Clamp(beat, 0.5f, 1.5f);
                enemy = new Vector2(Mathf.Max(0.01f, enemyDamage[tier]), Mathf.Max(0.01f, row.enemyHealth[tier])) * beat;
                boss = new Vector2(Mathf.Max(0.01f, bossDamage[tier]), Mathf.Max(0.01f, row.bossHealth[tier]));
                return;
            }
        }
    }
}
#endif
