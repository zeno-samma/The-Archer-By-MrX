namespace MrX.Abilities
{
    public class LegendaryCoinsAbilityBehavior : AbilityBehavior<LegendaryCoinsAbilityData, LegendaryCoinsAbilityLevel>
    {
        protected CurrencySave goldCurrency;

        public override void Init(AbilityData data, int levelId)
        {
            goldCurrency = GameController.CurrenciesManager.GetCurrency("gold", true);

            base.Init(data, levelId);
        }

        protected override void SetAbilityLevel(int levelId)
        {
            base.SetAbilityLevel(levelId);

            if (goldCurrency != null && StageController.AbilitiesManager?.IsRestoringSavedAbilities != true)
            {
                goldCurrency.Deposit(AbilityLevel.AmountOfCoins);
            }
        }
    }
}
