using System;
using MrX.Armory;
using UnityEngine;

namespace MrX.Combat
{
    [CreateAssetMenu(menuName = "MrX Studio/Combat/PC Character Base Stats")]
    public sealed class PcCharacterBaseStats : ScriptableObject
    {
        internal const float DefaultCounteringDamagePercent = 50f;
        internal const float DefaultCounteredDamagePercent = -25f;
        private const int PcPotentialPointsPerLevel = 10;
        private const int PcSkillPointsPerLevel = 1;
        public const int UseDefaultLevelUpReward = -1;

        [InspectorName("Sát thương khi khắc hệ (%)"), Tooltip("Phần trăm sát thương gây ra lên quái bị hệ của mình khắc.")]
        [SerializeField, Min(0f)] private float counteringDamagePercent = DefaultCounteringDamagePercent;
        [InspectorName("Sát thương khi bị khắc hệ (%)"), Tooltip("Phần trăm sát thương gây ra lên quái có hệ khắc mình.")]
        [SerializeField, Range(-100f, 0f)] private float counteredDamagePercent = DefaultCounteredDamagePercent;
        [InspectorName("Điểm tiềm năng tự cộng: Chưa gán lớp")]
        [SerializeField] private PotentialPreset unassignedPotential = new(2, 3, 3, 2);
        [InspectorName("Điểm tiềm năng tự cộng: Cung thủ")]
        [SerializeField] private PotentialPreset rangerPotential = new(6, 2, 2, 0);
        [InspectorName("Điểm tiềm năng tự cộng: Pháp sư")]
        [SerializeField] private PotentialPreset magePotential = new(0, 0, 1, 9);
        [InspectorName("Điểm tiềm năng tự cộng: Đạo tặc")]
        [SerializeField] private PotentialPreset thiefPotential = new(4, 2, 4, 0);
        [InspectorName("Điểm tiềm năng tự cộng: Hiệp sĩ")]
        [SerializeField] private PotentialPreset knightPotential = new(4, 1, 5, 0);
        [InspectorName("Điểm tiềm năng tự cộng: Hộ pháp")]
        [SerializeField] private PotentialPreset guardianPotential = new(4, 2, 4, 0);
        [InspectorName("Điểm tiềm năng mỗi cấp")]
        [SerializeField, Min(0)] private int potentialPointsPerLevel = PcPotentialPointsPerLevel;
        [InspectorName("Điểm kỹ năng mỗi cấp")]
        [SerializeField, Min(0)] private int skillPointsPerLevel = PcSkillPointsPerLevel;
        // The skill tree opens late. Points handed out before that level would all land on the same day.
        [InspectorName("Bắt đầu cộng điểm cây kỹ năng từ cấp"), Tooltip("Tính cả cấp này. Nên bằng cấp tài khoản cần để mở cây trong Skill Tree Database.")]
        [SerializeField, Min(2)] private int treeSkillPointsFromLevel = 50;
        [InspectorName("Điểm cây kỹ năng mỗi cấp")]
        [SerializeField, Min(0)] private int treeSkillPointsPerLevel = 2;
        [InspectorName("Chỉ số theo cấp tài khoản")]
        [SerializeField] private LevelStats[] levels = Array.Empty<LevelStats>();

        public float CounteringDamagePercent => counteringDamagePercent;
        public float CounteredDamagePercent => counteredDamagePercent;
        public int PotentialPointsPerLevel => Mathf.Max(0, potentialPointsPerLevel);
        public int TreeSkillPointsFromLevel => Mathf.Max(2, treeSkillPointsFromLevel);
        public int LevelCount => levels.Length;

        /// <summary>Skill points for reaching this level, unless its row sets its own amount.</summary>
        public int GetSkillPointReward(int level) =>
            Mathf.Max(0, level >= TreeSkillPointsFromLevel ? treeSkillPointsPerLevel : skillPointsPerLevel);

        public LevelStats GetLevel(int level)
        {
            if (level < 1 || level > LevelCount) throw new ArgumentOutOfRangeException(nameof(level));
            var row = levels[level - 1];
            if (level > 1)
            {
                if (row.PotentialPoints == UseDefaultLevelUpReward) row.PotentialPoints = PotentialPointsPerLevel;
                if (row.SkillPoints == UseDefaultLevelUpReward) row.SkillPoints = GetSkillPointReward(level);
            }
            return row;
        }

        public LevelStats GetGameplayBase(int playerLevel, HeroClass heroClass)
        {
            var total = new LevelStats();
            int count = Mathf.Clamp(playerLevel, 0, LevelCount);
            for (int i = 0; i < count; i++)
            {
                // Starting values are on row 1. Later rows contribute only their level's increases.
                var row = GetLevel(i + 1);
                total.PotentialPoints += Mathf.Max(0, row.PotentialPoints);
                total.SkillPoints += Mathf.Max(0, row.SkillPoints);
                total.Strength += row.Strength;
                total.Dexterity += row.Dexterity;
                total.Vitality += row.Vitality;
                total.Energy += row.Energy;
                total.HitPoints += row.HitPoints;
                total.Mana += row.Mana;
                total.Stamina += row.Stamina;
                total.Accuracy += row.Accuracy;
                total.Defence += row.Defence;
                total.PhysicalDamage += row.PhysicalDamage;
                total.MagicDamage += row.MagicDamage;
                total.MoveSpeedAddPercent += row.MoveSpeedAddPercent;
            }

            // Evaluate from earned points so existing profiles and multi-level XP awards use the same allocation.
            var preset = heroClass switch
            {
                HeroClass.Ranger => rangerPotential,
                HeroClass.Mage => magePotential,
                HeroClass.Thief => thiefPotential,
                HeroClass.Knight => knightPotential,
                HeroClass.Guardian => guardianPotential,
                _ => unassignedPotential,
            };
            var allocated = preset.Allocate(total.PotentialPoints);
            total.Strength += allocated.strength;
            total.Dexterity += allocated.dexterity;
            total.Vitality += allocated.vitality;
            total.Energy += allocated.energy;
            total.PhysicalDamage += allocated.dexterity * preset.PhysicalAttackPerAllocatedDexterity;

            total.PhysicalDamage += total.Strength;
            total.Accuracy += total.Dexterity * 2;
            total.Defence += total.Dexterity;
            total.HitPoints += total.Vitality * 5;
            total.MagicDamage += total.Energy;
            total.Mana += total.Energy;

            return total;
        }

        [Serializable]
        internal struct PotentialPreset
        {
            [InspectorName("Sức")]
            [SerializeField, Min(0)] private int strength;
            [InspectorName("Thân pháp")]
            [SerializeField, Min(0)] private int dexterity;
            [InspectorName("Ngoại công")]
            [SerializeField, Min(0)] private int vitality;
            [InspectorName("Nội công")]
            [SerializeField, Min(0)] private int energy;
            [InspectorName("Vật công cộng cho mỗi điểm Thân tự cộng")]
            [SerializeField, Min(0)]
            private int physicalAttackPerAllocatedDexterity;

            public PotentialPreset(int strength, int dexterity, int vitality, int energy,
                int physicalAttackPerAllocatedDexterity = 0)
            {
                this.strength = strength;
                this.dexterity = dexterity;
                this.vitality = vitality;
                this.energy = energy;
                this.physicalAttackPerAllocatedDexterity = physicalAttackPerAllocatedDexterity;
            }

            public int PhysicalAttackPerAllocatedDexterity => Mathf.Max(0, physicalAttackPerAllocatedDexterity);

            public (int strength, int dexterity, int vitality, int energy) Allocate(int earned) =>
                PcPlayerTables.AllocatePotential(earned, Mathf.Max(0, strength), Mathf.Max(0, dexterity),
                    Mathf.Max(0, vitality), Mathf.Max(0, energy));
        }

#if UNITY_EDITOR
        public void ImportTable(string levelText)
        {
            var source = PcPlayerTables.ReadLevels(levelText);
            var imported = new LevelStats[source.Count];
            for (int i = 0; i < imported.Length; i++)
            {
                if (!source.TryGetValue(i + 1, out var row))
                    throw new FormatException($"attrib_level.txt thiếu cấp {i + 1}.");

                imported[i] = new LevelStats(row);
                if (i > 0)
                {
                    if (row.PotentialPoints == PcPotentialPointsPerLevel)
                        imported[i].PotentialPoints = UseDefaultLevelUpReward;
                    if (row.SkillPoints == PcSkillPointsPerLevel)
                        imported[i].SkillPoints = UseDefaultLevelUpReward;
                }
            }

            levels = imported;
        }
#endif

        [Serializable]
        public struct LevelStats
        {
            [HideInInspector] public int Level;

            [Header("Attributes · Thuộc tính và tài nguyên")]
            [InspectorName("Sức")]
            [Tooltip("Mỗi điểm cộng 1 Vật công ngoại, dùng cho hero đánh vật lý như Ranger.")]
            public int Strength;
            [InspectorName("Thân pháp")]
            [Tooltip("Mỗi điểm cộng 2 điểm đánh trúng và 1 điểm né tránh.")]
            public int Dexterity;
            [InspectorName("Ngoại công")]
            [Tooltip("Mỗi điểm cộng 5 sinh lực tối đa.")]
            public int Vitality;
            [InspectorName("Nội công")]
            [Tooltip("Mỗi điểm cộng 1 Pháp công cho hero đánh phép như Mage và 1 nội lực tối đa.")]
            public int Energy;
            [InspectorName("Sinh lực")] public int HitPoints;
            [InspectorName("Nội lực")] public int Mana;
            [InspectorName("Thể lực")] public int Stamina;

            [Header("Progression · Tiến trình")]
            [InspectorName("XP theo bảng gốc")] public long ExperienceToNextLevel;
            [Min(0), InspectorName("Điểm tiềm năng")] public int PotentialPoints;
            [Min(0), InspectorName("Điểm kỹ năng")] public int SkillPoints;
            [InspectorName("XP thưởng cơ sở")] public int BaseAwardExperience;

            [Header("Combat · Chiến đấu và tốc độ")]
            [InspectorName("Điểm đánh trúng")] public int Accuracy;
            [InspectorName("Điểm né tránh")]
            public int Defence;
            [InspectorName("Vật công")] public int PhysicalDamage;
            [InspectorName("Pháp công")] public int MagicDamage;
            [InspectorName("Tốc độ đánh")] public int AttackSpeed;
            [InspectorName("Tốc độ thi triển")] public int CastSpeed;
            [InspectorName("Tốc độ đi")] public int WalkSpeed;
            [InspectorName("Tốc độ chạy")] public int RunSpeed;
            [InspectorName("Tốc di chuyển cộng (%)")] public int MoveSpeedAddPercent;
            [InspectorName("Sát thương cơ sở của chiêu Nộ khí")]
            [Tooltip("BASE_ANGERATK là giá trị đầu vào liên quan đến sát thương chiêu Nộ khí của PC. Cấp 1 ghi 60. Lượng sinh lực thực tế bị trừ phụ thuộc công thức GameServer.")]
            public int BaseAngerAttack;

            [Header("Resistances · Kháng Ngũ Hành")]
            [InspectorName("Kháng Kim")] public int MetalResistance;
            [InspectorName("Kháng Mộc")] public int WoodResistance;
            [InspectorName("Kháng Thủy")] public int WaterResistance;
            [InspectorName("Kháng Hỏa")] public int FireResistance;
            [InspectorName("Kháng Thổ")] public int EarthResistance;
            [HideInInspector] public float ResistConquer;
            [HideInInspector] public float ResistBeConquer;

            [Header("Other · Chỉ số khác")]
            [InspectorName("May mắn")] public int Luck;
            [InspectorName("Thu thập")] public int Gather;
            [InspectorName("Chế tạo")] public int Make;
            [InspectorName("Năng suất")] public int Productivity;
            [InspectorName("Tiền mang tối đa")] public long MaxCarryMoney;

#if UNITY_EDITOR
            internal LevelStats(PcPlayerTables.LevelRow row)
            {
                Level = row.Level;
                Strength = row.Strength;
                Dexterity = row.Dexterity;
                Vitality = row.Vitality;
                Energy = row.Energy;
                HitPoints = row.HitPoints;
                Mana = row.Mana;
                Stamina = row.Stamina;
                ExperienceToNextLevel = row.ExperienceToNextLevel;
                PotentialPoints = row.PotentialPoints;
                SkillPoints = row.SkillPoints;
                Accuracy = row.Accuracy;
                Defence = row.Defence;
                PhysicalDamage = row.PhysicalDamage;
                MagicDamage = row.MagicDamage;

                var values = row.RawValues;
                BaseAwardExperience = (int)values["BASE_AWARD_EXP"];
                AttackSpeed = (int)values["ATTACK_SPEED"];
                CastSpeed = (int)values["CAST_SPEED"];
                WalkSpeed = (int)values["SPEED_WALK"];
                RunSpeed = (int)values["SPEED_RUN"];
                MoveSpeedAddPercent = (int)values["MOVESPEED_ADDP"];
                BaseAngerAttack = (int)values["BASE_ANGERATK"];
                MetalResistance = (int)values["RESIST_METAL"];
                WoodResistance = (int)values["RESIST_WOOD"];
                WaterResistance = (int)values["RESIST_WATER"];
                FireResistance = (int)values["RESIST_FIRE"];
                EarthResistance = (int)values["RESIST_EARTH"];
                ResistConquer = (float)values["RESIST_CONQUER"];
                ResistBeConquer = (float)values["RESIST_BE_CONQUER"];
                Luck = (int)values["LUCK"];
                Gather = (int)values["GATHER"];
                Make = (int)values["MAKE"];
                Productivity = (int)values["PRODUCTIVITY"];
                MaxCarryMoney = (long)values["MAX_CARRY_MONEY"];
            }
#endif
        }
    }
}
