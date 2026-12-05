using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    // Prefab supplies every graphic and layout value. Only wallet binding lives here.
    public sealed class MenuWalletView : MonoBehaviour
    {
        [SerializeField] private string currencyId = "gem";
        [SerializeField] private TMP_Text amount;
        [SerializeField] private Image icon;
        private CurrencySave wallet;
        private bool started;
        private void Start() { started = true; Bind(); }
        private void OnEnable() { if (started) Bind(); }
        private void Bind()
        {
            Unbind(); wallet = GameController.CurrenciesManager?.GetCurrency(currencyId, false);
            if (wallet == null) return;
            icon.sprite = wallet.Data.Icon; Refresh(wallet); wallet.OnAmountChanged += Refresh;
        }
        private void Refresh(CurrencySave value) { amount.text = FormatAmount(value.Amount); }

        internal static string FormatAmount(long amount)
        {
            decimal magnitude = Math.Abs((decimal)amount);
            if (magnitude < 1_000m) return amount.ToString(CultureInfo.InvariantCulture);

            var (unit, suffix) = magnitude switch
            {
                >= 1_000_000_000m => (1_000_000_000m, "B"),
                >= 1_000_000m => (1_000_000m, "M"),
                _ => (1_000m, "k")
            };
            // Truncate the fractional digit so a balance below the next unit cannot round up to it.
            decimal compact = decimal.Truncate(amount / (unit / 10m)) / 10m;
            return compact.ToString("0.#", CultureInfo.InvariantCulture) + suffix;
        }
        private void Unbind() { if (wallet != null) wallet.OnAmountChanged -= Refresh; wallet = null; }
        private void OnDisable() { Unbind(); }
    }
}
