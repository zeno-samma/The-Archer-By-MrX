using System;
using MrX.Enemy;
using UnityEngine;

namespace MrX.Combat
{
    [CreateAssetMenu(menuName = "MrX Studio/Combat/PC PvE Profile")]
    public sealed class PcPveProfile : ScriptableObject
    {
        [InspectorName("Bảng chỉ số người chơi theo cấp")]
        [SerializeField] private TextAsset playerLevels;
        [InspectorName("Bảng hệ phái")]
        [SerializeField] private TextAsset playerRoutes;
        [InspectorName("Bảng NPC")]
        [SerializeField] private TextAsset npcs;
        [InspectorName("Bảng kỹ năng")]
        [SerializeField] private TextAsset skills;
        [InspectorName("Mã môn phái")]
        [SerializeField] private int faction;
        [InspectorName("Mã hướng luyện")]
        [SerializeField] private int route;
        [InspectorName("Mã kỹ năng của hero")]
        [SerializeField, Min(1)] private int heroSkillId = 9;
        [InspectorName("Mã NPC đối thủ")]
        [SerializeField, Min(1)] private int npcId = 668;
        [InspectorName("Cấp NPC đối thủ")]
        [SerializeField, Min(1)] private int npcLevel = 10;
        [InspectorName("Hệ Ngũ Hành của NPC")]
        [SerializeField] private WuxingElement npcSeries;
        [InspectorName("Quái đại diện trong game")]
        [SerializeField] private EnemyType enemyPrefabType = EnemyType.Spike;

        public PcPveCombat CreateCombat()
        {
            if (playerLevels == null || playerRoutes == null || npcs == null || skills == null)
                throw new InvalidOperationException("Assign the PC player, NPC, and skill tables to the combat profile.");

            var player = PcPlayerTables.Parse(playerLevels.text, playerRoutes.text);
            var npcTable = JsonUtility.FromJson<PcNpcTables>(npcs.text);
            if (!npcTable.TryEvaluate(npcId, npcLevel, npcSeries, out var npc) || npc.Life <= 0 || npc.PhysicalDamageBase <= 0)
                throw new InvalidOperationException($"No usable PC NPC {npcId} at level {npcLevel}.");

            var skillTable = JsonUtility.FromJson<PcSkillTable>(skills.text);
            var limits = skillTable.Limits;
            if (limits == null || limits.HitPercentMin < 0 || limits.HitPercentMax > 100 ||
                limits.HitPercentMin > limits.HitPercentMax || limits.DeadlyStrikeDamagePercent < 100)
                throw new InvalidOperationException("Invalid PC hit or critical damage limits.");

            return new PcPveCombat(player.GetLevel(1), player.GetRoute(faction, route), npc, enemyPrefabType, limits,
                GetBasicAttack(skillTable, heroSkillId, 1), GetBasicAttack(skillTable, npc.SkillId, npc.SkillLevel));
        }

        private static PcSkillRow GetBasicAttack(PcSkillTable skills, int id, int level)
        {
            if (!skills.TryGet(id, out var skill) || !skill.IsDamage || !skill.IsPhysical || skill.Relation != "enemy" ||
                skill.CostValue != 0 || skill.TimePerCast != 0 || skill.HasAppendDamagePercent ||
                !skill.TryGetAttribute("physicsenhance_p", 1, level, out var modifier) || modifier != 0d || skill.Curves.Length != 1)
                throw new InvalidOperationException($"PC skill {id} requires more than the supported basic physical attack.");

            return skill;
        }
    }

    public sealed class PcPveCombat
    {
        public PcNpcStats Npc { get; }
        public PcSkillRow HeroAttack { get; }
        public PcSkillRow NpcAttack { get; }
        public int HeroHealth { get; }
        public int HeroPhysicalAttack { get; }
        public int HeroAccuracy { get; }
        public int HeroDefence { get; }
        public float CritMultiplier => limits.DeadlyStrikeDamagePercent / 100f;

        private readonly EnemyType enemyType;
        private readonly PcCombatLimits limits;

        internal PcPveCombat(PcPlayerTables.LevelRow hero, PcPlayerTables.RouteRow route, PcNpcStats npc, EnemyType enemyType,
            PcCombatLimits limits, PcSkillRow heroAttack, PcSkillRow npcAttack)
        {
            Npc = npc;
            HeroAttack = heroAttack;
            NpcAttack = npcAttack;
            this.enemyType = enemyType;
            this.limits = limits;

            // The tables give the coefficients. Their combination here is the Unity trial's linear model.
            HeroHealth = hero.HitPoints + hero.Vitality * route.VitalityToHitPoints;
            HeroPhysicalAttack = hero.PhysicalDamage + hero.Strength * route.StrengthToPhysicalDamage +
                hero.Dexterity * route.DexterityToPhysicalDamage;
            HeroAccuracy = hero.Accuracy + hero.Dexterity * route.DexterityToAccuracy;
            HeroDefence = hero.Defence + hero.Dexterity * route.DexterityToDefence;
        }

        internal bool AppliesTo(EnemyData enemy) => enemy != null && enemy.EnemyType == enemyType;
        public float HeroHitPercent => GetHitPercent(HeroAttack, HeroAccuracy, Npc.Defense);
        public float NpcHitPercent => GetHitPercent(NpcAttack, Npc.Accuracy, HeroDefence);

        internal bool HeroHits() => PassesHitRoll(HeroHitPercent);
        internal bool NpcHits() => PassesHitRoll(NpcHitPercent);

        private float GetHitPercent(PcSkillRow skill, int accuracy, int defence)
        {
            if (!skill.UsesAttackRating) return 100f;

            // The PC files define the bounds; the rating formula is supplied by Unity for this trial.
            float attack = Mathf.Max(0, accuracy);
            float total = attack + Mathf.Max(0, defence);
            float trialPercent = total > 0f ? 100f * attack / total : 50f;
            return Mathf.Clamp(trialPercent, limits.HitPercentMin, limits.HitPercentMax);
        }

        private static bool PassesHitRoll(float percent) => percent >= 100f || UnityEngine.Random.value * 100f < percent;
    }
}
