using MrX.Currency;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class MayaDailyEnergy : UIBehaviour
    {
        [SerializeField] private TMP_Text amount;
        [SerializeField] private Button add;

        private AchievementsPageBehavior page;
        private CanvasGroup group;
        private MenuEconomyService economy;

        protected override void Awake()
        {
            page = GetComponentInParent<AchievementsPageBehavior>();
            if (page) group = page.GetComponent<CanvasGroup>();
        }

        // Menu pages stay active while sliding off screen. Their CanvasGroup owns input.
        protected override void OnEnable() => SyncBinding();
        protected override void Start() => SyncBinding();
        protected override void OnCanvasGroupChanged() => SyncBinding();
        protected override void OnDisable() => Unbind();

        private void SyncBinding()
        {
            var service = GameController.MenuEconomy;
            if (!isActiveAndEnabled || !group || !group.interactable || !group.blocksRaycasts ||
                !amount || service?.Ready != true)
            {
                Unbind();
                return;
            }

            if (economy == service) return;
            Unbind();
            economy = service;
            economy.Energy.OnAmountChanged += Refresh;
            if (add)
            {
                add.gameObject.SetActive(economy.EnergyPurchasesEnabled);
                if (economy.EnergyPurchasesEnabled) add.onClick.AddListener(OpenOffer);
            }
            Refresh(economy.Energy);
        }

        private void Refresh(CurrencySave energy)
        {
            amount.text = $"{energy.Amount}/{economy.Settings.maximumEnergy}";
        }

        private void OpenOffer()
        {
            var menu = GameController.MainMenuScreenBehavior;
            if (!menu || !page || menu.CurrentPage != page || !menu.IsDockEnabled || !add.IsInteractable()) return;
            var panel = menu.GetSharedEconomyPanel();
            if (panel && panel.isActiveAndEnabled) panel.ShowEnergyOffer();
        }

        private void Unbind()
        {
            if (economy == null) return;
            economy.Energy.OnAmountChanged -= Refresh;
            if (add) add.onClick.RemoveListener(OpenOffer);
            economy = null;
        }
    }
}
