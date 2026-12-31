using MrX.Currency;
using UnityEngine;

namespace MrX
{
    [System.Serializable]
    [UnlockCondition("Purchased")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "OctoberStudio", "Assembly-CSharp", "PurchasedCondition")]
    public class PurchasedCondition : StageUnlockCondition
    {
        [InspectorName("Loại tiền phải trả")]
        [SerializeField] protected CurrencyId currency = "gold";
        [InspectorName("Số tiền phải trả")]
        [SerializeField] protected int cost;

        public CurrencySave Currency => GameController.CurrenciesManager.GetCurrency(currency, false);
        public int Cost => cost;

        public override bool IsMet(StageDatabase database, int stageIndex, StageSave stageSave)
        {
            return false;
        }
    }
}
