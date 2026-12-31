using System;
using MrX.Armory;
using MrX.Enemy;
using MrX.Player;
using MrX.Rewards;
using MrX.UI;
using UnityEngine;

namespace MrX
{
    [CreateAssetMenu(menuName = "MrX Studio/Stage/Heavenly Tower Balance Settings")]
    public sealed class HeavenlyTowerBalanceSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Floor
        {
            [InspectorName("Hệ số máu boss (×)"), Tooltip("So với máu boss tầng đầu.")]
            [Min(.1f)]
            public float hp = 1f;
            [InspectorName("Hệ số sát thương boss (×)"), Tooltip("So với sát thương gốc. Đòn phạt theo % máu tối đa không nhân thêm.")]
            [Min(.1f)]
            public float damage = 1f;
            [InspectorName("Thời gian giới hạn (giây)")]
            [Min(1), Tooltip("Giới hạn giây chiến đấu của riêng tầng này (time limit).")]
            public int seconds = 180;
            [InspectorName("Đá cường hóa cấp 1 thưởng thêm")]
            [Min(0), Tooltip("Số Đá cường hoá cấp 1 nhận thêm khi hạ boss tầng này. Đặt 0 để tắt thưởng đá.")]
            public int enhancementStones;
        }

        [Serializable]
        public sealed class RewardBand
        {
            [InspectorName("Cấp tài khoản cao nhất")]
            [Range(1, 100), Tooltip("Cấp tài khoản cuối cùng nhận bộ này. Xếp các bộ theo cấp tăng dần.")]
            public int maxLevel;
            [InspectorName("Bảng trang bị")]
            [Tooltip("Dùng riêng trọng số trang bị của màn. Tầng 1 / 2 / 3 lần lượt lấy Common / Uncommon / Rare.")]
            public BossChestRewards equipment;
        }

        [Header("Level 1 Baseline · Mốc chuẩn cấp 1")]
        [InspectorName("Máu boss gốc"), Tooltip("Máu boss tầng đầu khi người chơi có sức mạnh đúng chuẩn cấp 1.")]
        [SerializeField, Min(1)] private int baseHp = 10000;
        [InspectorName("Sát thương boss gốc"), Tooltip("Sát thương boss tầng đầu khi người chơi có sức mạnh đúng chuẩn cấp 1.")]
        [SerializeField, Min(1)] private int baseDamage = 42;
        [InspectorName("Sát thương chuẩn của người chơi mỗi giây (cấp 1)"), Tooltip("Mốc so sánh để tính máu boss.")]
        [SerializeField, Min(1)] private float basePlayerDps = 170f;
        [InspectorName("Máu chuẩn của người chơi (cấp 1)"), Tooltip("Mốc so sánh để tính sát thương boss.")]
        [SerializeField, Min(1)] private float basePlayerHealth = 500f;

        [Header("Scaling · Cân theo sức người chơi")]
        [InspectorName("Máu boss tăng theo sức đánh (số mũ)")]
        [SerializeField, Range(0, 1), Tooltip("Máu boss tăng theo sát thương kỳ vọng mỗi giây khi vào Tháp. Số mũ dưới 1 giúp nâng đồ vẫn rút ngắn trận.")]
        private float offenseExponent = .8f;
        [InspectorName("Sát thương boss tăng theo độ trâu (số mũ)")]
        [SerializeField, Range(0, 1), Tooltip("Công boss tăng theo máu hiệu dụng của người chơi, đã tính giảm sát thương.")]
        private float defenseExponent = .75f;
        [InspectorName("Sàn sức mạnh theo cấp")]
        [SerializeField, Range(0, 1), Tooltip("Sàn sức mạnh theo chuẩn cùng cấp. Đặt 0 để dùng cả chỉ số thấp hơn chuẩn.")]
        private float levelFloor = 0f;
        [InspectorName("Sàn sức mạnh cao nhất từng đạt")]
        [SerializeField, Range(0, 1), Tooltip("Sàn theo sức mạnh cao nhất của hero. Đặt 0 để chỉ xét bộ đồ hiện tại.")]
        private float peakFloor = 0f;

        [Header("Fixed Floors · Ba tầng cố định")]
        [InspectorName("Ba tầng của tháp")]
        [SerializeField] private Floor[] floors =
        {
            new() { enhancementStones = 3 },
            new() { hp = 1.35f, damage = 1.3f, enhancementStones = 5 },
            new() { hp = 1.75f, damage = 1.65f, enhancementStones = 7 }
        };
        [InspectorName("Nhịp ra đòn của Vật Tổ (×)")]
        [SerializeField, Range(1f, 1.4f), Tooltip("Nhịp niệm phép Totem. Thay hệ số cũ, không nhân thêm.")]
        private float totemTempo = 1.1f;
        [InspectorName("Nhịp ra đòn của Golem (×)")]
        [SerializeField, Range(1f, 1.4f), Tooltip("Nhịp hoạt ảnh và sát thương của Golem. Catus giữ nhịp chuẩn 1x.")]
        private float golemTempo = 1.2f;

        [Header("Equipment by Level · Mười bộ theo cấp tài khoản")]
        [InspectorName("Bộ trang bị thưởng theo cấp")]
        [SerializeField] private RewardBand[] sets = new RewardBand[10];

        internal int BandIndex(int level)
        {
            if (sets == null || sets.Length != 10) return -1;
            int previous = 0, index = -1;
            level = Mathf.Clamp(level, 1, 100);
            for (int i = 0; i < sets.Length; ++i)
            {
                if (sets[i] == null || sets[i].maxLevel <= previous) return -1;
                previous = sets[i].maxLevel;
                if (index < 0 && level <= previous) index = i;
            }
            return previous == 100 ? index : -1;
        }

        internal BossChestRewards Table(int band) => sets[band].equipment;

        internal bool ValidForLevel(int level, ArmoryManager armory)
        {
            int index = BandIndex(level);
            if (index < 0 || floors == null || floors.Length != 3 || armory == null) return false;
            var table = Table(index);
            if (!table || !table.useDifficultyPools) return false;
            for (int i = 0; i < floors.Length; ++i)
            {
                var floor = floors[i];
                if (floor == null || floor.seconds < 1 || !(floor.hp > 0f && floor.damage > 0f)) return false;
                var difficulty = (StageDifficulty)i;
                if (!table.IsValid(difficulty, out _)) return false;
                int count = 0;
                foreach (var prize in table.GetPrizes(difficulty))
                {
                    if (prize == null || !prize.enabled || prize.weight <= 0) continue;
                    var item = prize.item;
                    if (prize.kind != LuckyRewardKind.Equipment || !item || item.ItemLevelCount < 1 ||
                        armory.GetItemData(item.Id) != item || item.ItemLevels[0]?.ItemRarity != (ItemRarityType)i)
                        return false;
                    count++;
                }
                if (count == 0) return false;
            }
            return true;
        }

        // Interpolate the campaign's ten DPS/health benchmarks across account levels.
        // Compute in two axes so HP upgrades never inflate the boss's HP.
        internal TowerFloorStats Calculate(int index, int level, Vector2 power, Vector2 peak)
        {
            float step = (Mathf.Clamp(level, 1, 100) - 1) / 11f;
            float dps = basePlayerDps + 100f * step + 11f * step * step;
            float health = basePlayerHealth + 160f * step;
            float offense = Mathf.Max(power.x, peak.x * peakFloor);
            float defense = Mathf.Max(power.y, peak.y * peakFloor);
            var floor = floors[index];
            float hp = baseHp * floor.hp * (dps / basePlayerDps) * Mathf.Pow(Mathf.Max(levelFloor, offense / dps), offenseExponent);
            float damage = baseDamage * floor.damage * (health / basePlayerHealth) *
                Mathf.Pow(Mathf.Max(levelFloor, defense / health), defenseExponent);
            float tempo = index == 1 ? totemTempo : index == 2 ? golemTempo : 1f;
            return new TowerFloorStats(Mathf.Max(1, Mathf.RoundToInt(hp)), Mathf.Max(1, Mathf.RoundToInt(damage)),
                floor.seconds, tempo, floor.enhancementStones);
        }
    }

    internal readonly struct TowerFloorStats
    {
        public readonly int Hp, Damage, Seconds, EnhancementStones;
        public readonly float Tempo;
        public TowerFloorStats(int hp, int damage, int seconds, float tempo, int enhancementStones)
        {
            Hp = hp;
            Damage = damage;
            Seconds = seconds;
            EnhancementStones = Mathf.Max(0, enhancementStones);
            Tempo = tempo;
        }
    }

    // One immutable pre-run snapshot. Preview builds the same values without recording a peak or consuming an entry.
    internal sealed class TowerRunProfile
    {
        internal readonly int SetLevel;
        internal readonly BossChestRewards Equipment;
        internal readonly Vector2 Power;
        internal readonly string HeroId;
        private readonly TowerFloorStats[] floors = new TowerFloorStats[3];
        private readonly EnemyType[] bosses = new EnemyType[3];

        internal static Vector2 Measure(PlayerStatsHandler stats)
        {
            float crit = Mathf.Clamp01(stats.CriticalChance * .01f);
            float dps = stats.AttackDamageStat.Value * stats.AttackSpeedStat.Value *
                Mathf.Lerp(1f, stats.CritDamageMultiplierStat.Value, crit);
            float health = stats.MaxHPStat.Value / Mathf.Clamp(stats.DamageReduction.Value, .5f, 1f);
            return new Vector2(float.IsFinite(dps) ? Mathf.Max(1, dps) : 1f,
                float.IsFinite(health) ? Mathf.Max(1, health) : 1f);
        }

        internal static TowerRunProfile Capture(StageData stage)
        {
            var settings = stage.TowerBalance;
            var hero = GameController.ArmoryManager?.EquippedHero;
            int level = Progression.PlayerProgression.Current.Level;
            if (!settings || !hero || stage.GetRoom(0).Waves.Length != 3 ||
                !settings.ValidForLevel(level, GameController.ArmoryManager)) return null;
            var save = GameController.SaveManager.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey);
            return new TowerRunProfile(stage, hero.Id, level, Measure(ArmoryStatsSnapshot.Current().Total), save.GetPeak(hero.Id));
        }

        private TowerRunProfile(StageData stage, string heroId, int level, Vector2 power, Vector2 peak)
        {
            HeroId = heroId;
            Power = power;
            var settings = stage.TowerBalance;
            SetLevel = settings.BandIndex(level) + 1;
            Equipment = settings.Table(SetLevel - 1);
            for (int i = 0; i < floors.Length; ++i)
            {
                bosses[i] = stage.GetRoom(0).Waves[i].EnemySpawns[0].EnemyType;
                floors[i] = settings.Calculate(i, level, power, peak);
            }
        }

        internal TowerFloorStats this[int index] => floors[index];
        // Single-boss Editor previews may isolate a boss into the first wave.
        internal int IndexOf(EnemyType type) => Array.IndexOf(bosses, type);
    }
}
