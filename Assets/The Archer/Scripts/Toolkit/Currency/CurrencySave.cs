using MrX.Currency;
using MrX.Save;
using UnityEngine;
using UnityEngine.Events;

namespace MrX
{
    public class CurrencySave: ISave
    {
        [SerializeField] protected int amount;
        public int Amount => amount;

        public event UnityAction<CurrencySave> OnAmountChanged;

        public CurrencyData Data { get; protected set; }
        public string Id => Data.ID;

        public virtual void Init(CurrencyData data)
        {
            Data = data;
        }

        public virtual void Deposit(int depositedAmount)
        {
            amount += depositedAmount;

            OnAmountChanged?.Invoke(this);
        }

        internal static bool TryDepositRewards(System.Collections.Generic.IReadOnlyDictionary<CurrencySave, int> rewards,
            System.Func<bool> commit)
        {
            foreach (var reward in rewards)
                if (reward.Value <= 0 || reward.Key.amount > int.MaxValue - reward.Value) return false;

            if (!commit()) return false;

            // Credit every wallet before publishing any observer notification or save.
            foreach (var reward in rewards)
                reward.Key.amount += reward.Value;

            foreach (var reward in rewards)
            {
                try { reward.Key.OnAmountChanged?.Invoke(reward.Key); }
                catch (System.Exception exception) { Debug.LogException(exception); }
            }
            return true;
        }

        public virtual void Withdraw(int withdrawnAmount)
        {
            amount -= withdrawnAmount;
            if (amount < 0) amount = 0;

            OnAmountChanged?.Invoke(this);
        }

        public virtual bool TryWithdraw(int withdrawnAmount)
        {
            var canAfford = CanAfford(withdrawnAmount);

            if(canAfford) 
            {
                amount -= withdrawnAmount;

                OnAmountChanged?.Invoke(this);
            }

            return canAfford;
        }

        // Commit the purchased state before publishing the wallet notification.
        // Observers therefore see both the new balance and the purchased level.
        public bool TryWithdrawAndCommit(int requiredAmount, System.Action commit)
        {
            if (requiredAmount < 0 || commit == null || !CanAfford(requiredAmount)) return false;
            amount -= requiredAmount;
            try { commit(); }
            finally { OnAmountChanged?.Invoke(this); }
            return true;
        }

        internal bool TryWithdrawAndCommit(int requiredAmount, CurrencySave other, int otherAmount, System.Action commit)
        {
            if (commit == null || requiredAmount < 0 || otherAmount < 0 || !CanAfford(requiredAmount)) return false;
            if (otherAmount > 0 && (other == null || ReferenceEquals(other, this) || !other.CanAfford(otherAmount))) return false;

            // Debit both wallets before committing and publish only once observers can read the final state.
            amount -= requiredAmount;
            if (otherAmount > 0) other.amount -= otherAmount;
            try { commit(); }
            finally
            {
                try { if (requiredAmount > 0) OnAmountChanged?.Invoke(this); }
                finally { if (otherAmount > 0) other.OnAmountChanged?.Invoke(other); }
            }
            return true;
        }

        public virtual bool CanAfford(int requiredAmount)
        {
            return amount >= requiredAmount;
        }

        public virtual void Clear()
        {
            amount = 0;
        }

        public virtual void Flush()
        {

        }
    }
}
