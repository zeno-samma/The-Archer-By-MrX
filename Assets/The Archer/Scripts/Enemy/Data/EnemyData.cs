using System.Collections.Generic;
using UnityEngine;

namespace MrX.Enemy
{
    [System.Serializable]
    public class EnemyData
    {
        [InspectorName("Tên")]
        [SerializeField] string name;
        public string Name => name;

        [InspectorName("Mô hình quái")]
        [SerializeField] GameObject prefab;
        public GameObject Prefab => prefab;

        [InspectorName("Loại quái"), Tooltip("Mã được lưu trong dữ liệu ải, mỗi loại chỉ khai báo một lần.")]
        [SerializeField] EnemyType enemyType;
        public EnemyType EnemyType => enemyType;

        [InspectorName("Là boss")]
        [SerializeField] bool isBoss;
        public bool IsBoss => isBoss;
        [InspectorName("Bảng thưởng boss"), Tooltip("Dùng khi điểm xuất hiện trong ải không có bảng riêng.")]
        [SerializeField] protected Rewards.BossChestRewards bossChestRewards;
        public Rewards.BossChestRewards BossChestRewards => bossChestRewards;

        [InspectorName("Vật phẩm rơi")]
        [SerializeField] protected List<EnemyDropData> drops;
        public List<EnemyDropData> Drops => drops;

        [SerializeField, InspectorName("Chỉ số riêng")] private EnemyStatBonuses statBonuses = new();
        public EnemyStatBonuses StatBonuses => statBonuses;
    }

    [System.Serializable]
    public sealed class EnemyStatBonuses
    {
        [SerializeField, InspectorName("Sinh lực tối đa")] private Float maxHealth = 0f;
        [SerializeField, InspectorName("Sát thương cơ sở")] private Float damage = 0f;
        [SerializeField, InspectorName("Hồi sinh lực mỗi nhịp")] private float recoveryPerTick;
        [SerializeField, InspectorName("Điểm đánh trúng")] private int accuracy;
        [SerializeField, InspectorName("Điểm né tránh")] private int defence;
        [SerializeField, InspectorName("Kháng vật lý")] private int physicalResistance;
        [SerializeField, InspectorName("Kháng độc")] private int poisonResistance;
        [SerializeField, InspectorName("Kháng băng")] private int coldResistance;
        [SerializeField, InspectorName("Kháng hỏa")] private int fireResistance;
        [SerializeField, InspectorName("Kháng lôi")] private int shockResistance;

        public Float MaxHealth => maxHealth;
        public Float Damage => damage;
        public float RecoveryPerTick => recoveryPerTick;
        public int Accuracy => accuracy;
        public int Defence => defence;

        public Float ApplyHealth(float baseline) => ApplyAmount(baseline, maxHealth, 1f);
        public Float ApplyDamage(float baseline) => ApplyAmount(baseline, damage, 0f);

        public int GetResistance(DamageType channel) => channel switch
        {
            DamageType.Physical => physicalResistance,
            DamageType.Poison => poisonResistance,
            DamageType.Freezing => coldResistance,
            DamageType.Burning => fireResistance,
            DamageType.Shock => shockResistance,
            _ => 0
        };

        private static Float ApplyAmount(float baseline, Float bonus, float minimum)
        {
            float min = Mathf.Max(minimum, baseline + (bonus?.Min ?? 0f));
            float max = Mathf.Max(minimum, baseline + (bonus?.Max ?? 0f));
            if (min == max) return min;
            return (Mathf.Min(min, max), Mathf.Max(min, max));
        }
    }
}
