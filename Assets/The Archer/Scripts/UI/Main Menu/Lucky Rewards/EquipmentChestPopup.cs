using System;
using System.Collections.Generic;
using MrX.Armory;
using MrX.Localization;
using MrX.Rewards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    [RequireComponent(typeof(Canvas))]
    public sealed class EquipmentChestPopup : MonoBehaviour
    {
        [Serializable]
        private sealed class ChestCard
        {
            public EquipmentChestData data;
            public TMP_Text title, guarantee, status, singleLabel, tenLabel, singlePrice, tenPrice, walletAmount, keyWalletAmount;
            public TMP_Text singleShortage, tenShortage;
            public Image singleCurrency, tenCurrency, walletCurrency, keyWalletIcon, guaranteeProgress;
            public Button single, ten, details;
            public PaymentSplit singlePayment, tenPayment;
            public CurrencySave Wallet { get; set; }
            public CurrencySave KeyWallet { get; set; }
        }

        [Serializable]
        private sealed class PaymentSplit
        {
            public GameObject root;
            public Image keyIcon, currencyIcon;
            public TMP_Text keyAmount, currencyAmount;
        }

        [Serializable]
        private sealed class OddsRow
        {
            public ItemRarityType rarity;
            public TMP_Text name, percent;
        }

        [Serializable]
        private sealed class RewardTile
        {
            public GameObject root;
            public Image icon;
            public TMP_Text title, rarity, note;
        }

        [SerializeField] private GameObject chestList, oddsPanel, resultPanel, batchRewards;
        [SerializeField] private TMP_Text heading, oddsTitle, oddsHeading, oddsGuarantee, oddsReset, resultTitle, continueLabel;
        [SerializeField] private Button close, closeOdds, continueButton;
        [SerializeField] private ChestCard[] cards;
        [SerializeField] private OddsRow[] oddsRows;
        [SerializeField] private RewardTile singleReward;
        [SerializeField] private RewardTile[] rewardTiles;

        private readonly HashSet<CurrencySave> subscribedWallets = new HashSet<CurrencySave>();
        private EquipmentChestService service;
        private EquipmentChestReceipt receipt;
        private ChestCard detailsCard;
        private GameObject previousSelection;
        private InputAction cancelAction;
        private bool ownsDock;
        private bool opening;
        private bool showingBonusRunes;

        private void Awake()
        {
            close.onClick.AddListener(Hide);
            closeOdds.onClick.AddListener(CloseOdds);
            continueButton.onClick.AddListener(Continue);
            foreach (var card in cards)
            {
                card.single.onClick.AddListener(() => Purchase(card, 1));
                card.ten.onClick.AddListener(() => Purchase(card, 10));
                card.details.onClick.AddListener(() => OpenOdds(card));
            }
        }

        public void Show(EquipmentChestService rewards)
        {
            if (ownsDock) return;

            service = rewards;
            previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            GetComponent<Canvas>().overrideSorting = true;
            ownsDock = true;
            GameController.MainMenuScreenBehavior.DisableDock();
            cancelAction = GameController.InputManager.InputAsset.UI.Cancel;
            cancelAction.performed += Cancel;
            service.Changed += Refresh;
            MenuLanguage.Changed += Refresh;

            foreach (var card in cards)
            {
                card.Wallet = GameController.CurrenciesManager.GetCurrency(card.data.CurrencyId, false);
                card.KeyWallet = !string.IsNullOrEmpty(card.data.KeyCurrencyId)
                    ? GameController.CurrenciesManager.GetCurrency(card.data.KeyCurrencyId, false)
                    : null;
                SubscribeWallet(card.Wallet);
                SubscribeWallet(card.KeyWallet);
            }

            receipt = service.UnseenReceipt;
            Refresh();
            Focus(receipt != null ? continueButton : cards[0].details);
        }

        public void Hide() => gameObject.SetActive(false);

        private void SubscribeWallet(CurrencySave wallet)
        {
            if (wallet != null && subscribedWallets.Add(wallet))
                wallet.OnAmountChanged += OnWalletChanged;
        }

        private void OnDisable()
        {
            if (!ownsDock) return;

            foreach (var wallet in subscribedWallets)
                wallet.OnAmountChanged -= OnWalletChanged;
            subscribedWallets.Clear();
            service.Changed -= Refresh;
            MenuLanguage.Changed -= Refresh;
            cancelAction.performed -= Cancel;
            cancelAction = null;
            service = null;
            receipt = null;
            showingBonusRunes = false;
            detailsCard = null;
            ownsDock = false;

            if (GameController.MainMenuScreenBehavior != null)
                GameController.MainMenuScreenBehavior.EnableDock();
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousSelection);
            previousSelection = null;
        }

        private void OnWalletChanged(CurrencySave wallet) => Refresh();

        private void Refresh()
        {
            if (service == null) return;

            heading.text = Text("Rune Chests");
            foreach (var card in cards) RefreshCard(card);

            chestList.SetActive(detailsCard == null && receipt == null);
            oddsPanel.SetActive(detailsCard != null);
            resultPanel.SetActive(receipt != null);
            if (detailsCard != null) RenderOdds(detailsCard.data);
            if (receipt != null) RenderReceipt();
        }

        private void RefreshCard(ChestCard card)
        {
            var data = card.data;
            int remaining = service.RemainingUntilGuarantee(data);
            card.title.text = Text(data.Title);
            card.guarantee.text = Format("{0} draws until {1}+", remaining, Rarity(data.GuaranteeRarity));
            card.guaranteeProgress.fillAmount = (EquipmentChestData.GuaranteeDraws - remaining) / (float)EquipmentChestData.GuaranteeDraws;
            card.singleLabel.text = Text("Open ×1");
            card.tenLabel.text = Text("Open ×10");
            card.walletAmount.text = (card.Wallet?.Amount ?? 0).ToString("N0");
            var currencyIcon = card.Wallet?.Data?.Icon;
            var keyIcon = card.KeyWallet?.Data?.Icon;
            card.walletCurrency.sprite = currencyIcon;
            if (card.keyWalletAmount) card.keyWalletAmount.text = (card.KeyWallet?.Amount ?? 0).ToString("N0");
            if (card.keyWalletIcon && keyIcon) card.keyWalletIcon.sprite = keyIcon;
            var oneState = service.State(data, 1);
            var tenState = service.State(data, 10);
            BindPayment(card, 1, card.singlePrice, card.singleCurrency, card.singlePayment, oneState, card.singleShortage);
            BindPayment(card, 10, card.tenPrice, card.tenCurrency, card.tenPayment, tenState, card.tenShortage);
            card.single.interactable = !opening && oneState == EquipmentChestPurchaseResult.Ready;
            card.ten.interactable = !opening && tenState == EquipmentChestPurchaseResult.Ready;
            card.status.text = oneState switch
            {
                EquipmentChestPurchaseResult.InsufficientFunds when !card.singleShortage => Format("Not enough {0}.", CurrencyName(card)),
                EquipmentChestPurchaseResult.InvalidConfiguration => Text("Chest unavailable."),
                _ => string.Empty
            };
        }

        private void BindPayment(ChestCard card, int count, TMP_Text price, Image icon, PaymentSplit split,
            EquipmentChestPurchaseResult state, TMP_Text shortage)
        {
            var payment = service.GetPayment(card.data, count);
            if (shortage)
            {
                // CurrencyAmount already includes the batch discount and available keys.
                shortage.text = state == EquipmentChestPurchaseResult.InsufficientFunds
                    ? Format("Missing {0} {1}", (payment.CurrencyAmount - card.Wallet.Amount).ToString("N0"),
                        CurrencyName(card).ToLowerInvariant())
                    : string.Empty;
            }
            bool useKeys = payment.Keys > 0;
            bool mixed = useKeys && payment.CurrencyAmount > 0 && split != null && split.root;
            var keyIcon = card.KeyWallet?.Data?.Icon ?? card.keyWalletIcon?.sprite;
            var currencyIcon = card.Wallet?.Data?.Icon;
            price.gameObject.SetActive(!mixed);
            icon.gameObject.SetActive(!mixed);
            if (split != null && split.root) split.root.SetActive(mixed);
            if (mixed)
            {
                split.keyIcon.sprite = keyIcon;
                split.currencyIcon.sprite = currencyIcon;
                split.keyAmount.text = payment.Keys.ToString("N0");
                split.currencyAmount.text = payment.CurrencyAmount.ToString("N0");
            }
            else
            {
                bool allKeys = useKeys && payment.CurrencyAmount == 0;
                icon.sprite = allKeys ? keyIcon : currencyIcon;
                price.text = (allKeys ? payment.Keys : payment.CurrencyAmount).ToString("N0");
            }
        }

        private void OpenOdds(ChestCard card)
        {
            if (receipt != null || opening) return;
            detailsCard = card;
            Refresh();
            Focus(closeOdds);
        }

        private void CloseOdds()
        {
            if (detailsCard == null) return;
            var returnButton = detailsCard.details;
            detailsCard = null;
            Refresh();
            Focus(returnButton);
        }

        private void RenderOdds(EquipmentChestData data)
        {
            string threshold = Rarity(data.GuaranteeRarity);
            oddsTitle.text = Text(data.Title);
            oddsHeading.text = Text("Rune drop rates");
            oddsGuarantee.text = Format("Guaranteed draws award a rune at {0} or higher.",
                data.GetRuneQuality(data.GuaranteeRarity) is RuneQuality guaranteed ? RuneName(guaranteed) : threshold);
            oddsReset.text = Format("A {0}+ draw resets the guarantee to {1} draws.", threshold, EquipmentChestData.GuaranteeDraws);
            foreach (var row in oddsRows)
            {
                var probability = data.Probability(row.rarity);
                // The chest roll rarity determines pity. Several rarities award the same rune tier.
                row.name.text = data.GetRuneQuality(row.rarity) is RuneQuality tier
                    ? $"{Rarity(row.rarity)} → {RuneName(tier)}" : Rarity(row.rarity);
                row.name.color = TierColor(row.rarity);
                row.percent.text = probability.ToString("0.00") + "%";
                row.percent.color = probability > 0
                    ? new Color32(161, 201, 238, 255)
                    : new Color32(118, 145, 177, 255);
            }
        }

        private void Purchase(ChestCard card, int count)
        {
            if (service == null || detailsCard != null || receipt != null || opening) return;
            opening = true;
            EquipmentChestPurchaseResult result;
            try
            {
                result = service.TryPurchase(card.data, count, out receipt);
                receipt ??= service.UnseenReceipt;
            }
            finally
            {
                opening = false;
                Refresh();
            }

            if (receipt != null)
            {
                Focus(continueButton);
            }
            else if (result == EquipmentChestPurchaseResult.InsufficientFunds)
            {
                if (!(count == 1 ? card.singleShortage : card.tenShortage))
                    card.status.text = Format("Not enough {0}.", CurrencyName(card));
                Focus(card.details);
            }
            else if (result == EquipmentChestPurchaseResult.RewardUnavailable
                || result == EquipmentChestPurchaseResult.InvalidConfiguration)
            {
                card.status.text = Text("Chest unavailable.");
                Focus(card.details);
            }
        }

        private void RenderReceipt()
        {
            var rewards = showingBonusRunes ? receipt.BonusRunes : receipt.Rewards;
            resultTitle.text = Text(showingBonusRunes ? "Bonus Runes" : "Rewards Received");
            continueLabel.text = Text(!showingBonusRunes && receipt.BonusRunes.Count > 0 ? "Bonus Runes" : "Continue");
            bool isSingle = rewards.Count == 1;
            singleReward.root.SetActive(isSingle);
            batchRewards.SetActive(!isSingle);
            if (isSingle)
            {
                BindReward(singleReward, rewards[0]);
                return;
            }

            for (int i = 0; i < rewardTiles.Length; i++)
            {
                bool hasReward = i < rewards.Count;
                rewardTiles[i].root.SetActive(hasReward);
                if (hasReward) BindReward(rewardTiles[i], rewards[i]);
            }
        }

        private void BindReward(RewardTile tile, EquipmentChestReward reward)
        {
            tile.icon.sprite = service.Icon(reward);
            tile.icon.enabled = tile.icon.sprite != null;
            tile.title.text = Text(reward.Title);
            tile.rarity.text = showingBonusRunes ? RuneName(reward.RuneQuality) : Rarity(reward.Rarity);
            tile.rarity.color = TierColor(reward.Rarity);
            tile.note.text = reward.IsRune ? $"{RuneName(reward.RuneQuality)} ×{reward.RuneAmount:N0}" : reward.CompensationGold > 0
                ? Format("{0} Gold", reward.CompensationGold.ToString("N0"))
                : reward.Queued ? Text("Queued for your bag") : Format("Lv. {0}", reward.Level + 1);
        }

        private void Continue()
        {
            if (receipt == null) return;
            if (!showingBonusRunes && receipt.BonusRunes.Count > 0)
            {
                showingBonusRunes = true;
                Refresh();
                Focus(continueButton);
                return;
            }
            if (!service.Acknowledge(receipt.Sequence)) return;
            var tableId = receipt.TableId;
            receipt = null;
            showingBonusRunes = false;
            Refresh();
            foreach (var card in cards)
            {
                if (card.data.Id != tableId) continue;
                Focus(card.single.interactable ? card.single : card.details);
                return;
            }
            Focus(close);
        }

        private void Cancel(InputAction.CallbackContext context)
        {
            if (detailsCard != null) CloseOdds();
            else Hide();
        }

        private static string CurrencyName(ChestCard card) =>
            Text(card.data.CurrencyId == "gem" ? "Gems" : card.Wallet?.Data?.Name ?? card.data.CurrencyId);

        private static string Rarity(ItemRarityType rarity) => Text(rarity.ToString());
        private static string RuneName(RuneQuality quality) => Text(quality.DisplayName());
        private static string Text(string value) => MenuLanguage.Text(value);
        private static string Format(string value, params object[] arguments) => string.Format(Text(value), arguments);

        private static Color TierColor(ItemRarityType rarity) => rarity switch
        {
            ItemRarityType.Uncommon => new Color32(125, 234, 158, 255),
            ItemRarityType.Rare => new Color32(95, 219, 255, 255),
            ItemRarityType.Mystic => new Color32(204, 164, 255, 255),
            ItemRarityType.Legendary => new Color32(255, 206, 108, 255),
            ItemRarityType.Mythic => new Color32(255, 146, 176, 255),
            _ => new Color32(210, 226, 245, 255)
        };

        private static void Focus(Button button)
        {
            if (EventSystem.current && button)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
