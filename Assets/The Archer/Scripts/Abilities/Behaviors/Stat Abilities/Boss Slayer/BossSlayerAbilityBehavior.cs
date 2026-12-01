namespace MrX.Abilities
{
    public class BossSlayerAbilityBehavior : AbilityBehavior<BossSlayerAbilityData, BossSlayerAbilityLevel>
    {
        protected StatMultiplier damageToBossesMultiplier = 1;

        public override void Init(AbilityData data, int levelId)
        {
            base.Init(data, levelId);
            StageController.Player.Stats.DamageToBossesMultiplierStat.AddMultiplier(damageToBossesMultiplier);
        }

        protected override void SetAbilityLevel(int levelId)
        {
            base.SetAbilityLevel(levelId);

            damageToBossesMultiplier.Value = AbilityLevel.DamageToBossesMultiplier;
        }

        public override void Clear()
        {
            StageController.Player.Stats.DamageToBossesMultiplierStat.RemoveMultiplier(damageToBossesMultiplier);
            base.Clear();
        }
    }
}
