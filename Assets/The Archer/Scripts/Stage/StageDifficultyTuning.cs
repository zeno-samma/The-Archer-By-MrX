using System;
using UnityEngine;

namespace MrX
{
    /// <summary>Factors for one campaign map, applied on top of the stage, room, wave and difficulty multipliers.</summary>
    [Serializable]
    public sealed class StageDifficultyTuning
    {
        private const float MinFactor = 0.1f;
        internal static readonly StageDifficultyTuning None = new StageDifficultyTuning();

        [SerializeField, Min(MinFactor), InspectorName("Máu quái ×")] private float enemyHp = 1f;
        [SerializeField, Min(MinFactor), InspectorName("Máu boss ×")] private float bossHp = 1f;
        [SerializeField, Min(MinFactor), InspectorName("Sát thương quái ×")] private float enemyDamage = 1f;
        [SerializeField, Min(MinFactor), InspectorName("Sát thương boss ×")] private float bossDamage = 1f;
        [SerializeField, InspectorName("Đánh trúng cộng thêm")]
        [Tooltip("Điểm càng cao, người chơi càng khó né đòn của quái và boss.")]
        private int accuracyBonus;
        [SerializeField, InspectorName("Phòng thủ cộng thêm")]
        [Tooltip("Điểm càng cao, quái và boss càng hay né đòn đánh thường của người chơi.")]
        private int defenceBonus;

        public float EnemyHp => Mathf.Max(MinFactor, enemyHp);
        public float BossHp => Mathf.Max(MinFactor, bossHp);
        public float EnemyDamage => Mathf.Max(MinFactor, enemyDamage);
        public float BossDamage => Mathf.Max(MinFactor, bossDamage);
        public int AccuracyBonus => accuracyBonus;
        public int DefenceBonus => defenceBonus;
    }
}
