using System;
using System.Collections.Generic;
using System.Globalization;
using MrX.Localization;
using MrX.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class ShopPageBehavior : MainMenuPageBehavior
    {
        [SerializeField] private ShopCatalog catalog;
        [SerializeField] private MayaShopView maya;
        private float messageUntil;
        [SerializeField] private Button closeButton, previousButton, nextButton;
        [SerializeField] private Button[] currencyTabs, categoryTabs;
        [SerializeField] private Image[] currencyIcons;
        [SerializeField] private TMP_Text[] balances;
        [SerializeField] private TMP_Text pageNumber, emptyState, feedback;
        [SerializeField] private ProductCard[] products;

        private static readonly string[] CurrencyIds = { "gold", "gem" };
        private static readonly ShopCategory[] Categories =
        {
            ShopCategory.New, ShopCategory.Promotion, ShopCategory.LimitedTime, ShopCategory.Common
        };
        private static readonly Color ActiveTab = new Color32(30, 112, 111, 255);
        private static readonly Color IdleTab = new Color32(29, 61, 79, 255);
        private static readonly Color Notice = new Color32(255, 195, 126, 255);
        private static readonly Color Success = new Color32(155, 233, 193, 255);
        private static readonly Color PriceInk = new Color32(255, 226, 155, 255);
        private static readonly Color Unaffordable = new Color32(245, 169, 157, 255);

        private readonly List<ShopOffer> matches = new();
        private ShopPurchaseService service;
        private InputAction cancel;
        private int selectedCurrency, selectedCategory, pageIndex, pageCount;
        private float nextRefresh;

        [Serializable]
        private sealed class ProductCard
        {
            public GameObject root;
            public Image icon, currencyIcon;
            public TMP_Text title, quantity, price, originalPrice, availability, packCount;
            public Button buyButton, decreaseButton, increaseButton;
            [NonSerialized] public ShopOffer offer;
            [NonSerialized] public int packs = 1;
        }

        protected override void Start()
        {
            base.Start();
            closeButton.onClick.AddListener(Close);
            previousButton.onClick.AddListener(() => ChangePage(-1));
            nextButton.onClick.AddListener(() => ChangePage(1));
            for (int i = 0; i < currencyTabs.Length; i++)
            {
                int choice = i;
                currencyTabs[i].onClick.AddListener(() => SelectCurrency(choice));
            }
            for (int i = 0; i < categoryTabs.Length; i++)
            {
                int choice = i;
                categoryTabs[i].onClick.AddListener(() => SelectCategory(choice));
            }
            foreach (var card in products)
            {
                card.buyButton.onClick.AddListener(() => Purchase(card));
                card.decreaseButton.onClick.AddListener(() => ChangeQuantity(card, -1));
                card.increaseButton.onClick.AddListener(() => ChangeQuantity(card, 1));
            }

            if (canvas.enabled) ActivateShop();
        }

        public override void MoveCenter()
        {
            base.MoveCenter();
            ActivateShop();
        }

        private void ActivateShop()
        {
            BindCancel();
            feedback.text = string.Empty;
            Refresh();
        }

        public override void MoveLeft()
        {
            UnbindCancel();
            base.MoveLeft();
        }

        public override void MoveRight()
        {
            UnbindCancel();
            base.MoveRight();
        }

        protected override void OnMoveCenterFinished()
        {
            if (CanInteract() && EventSystem.current != null && GameController.InputManager?.ActiveInput != Input.InputType.UIJoystick)
                EventSystem.current.SetSelectedGameObject(currencyTabs[selectedCurrency].gameObject);
        }

        private void Update()
        {
            if (canvas.enabled && canvasGroup.blocksRaycasts && Time.unscaledTime >= nextRefresh)
                Refresh();
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + 1f;
            if (catalog == null) catalog = Resources.Load<ShopCatalog>(ShopCatalog.ResourcePath);
            if (catalog != null && service == null && GameController.ArmoryManager != null &&
                GameController.CurrenciesManager != null && GameController.SaveManager != null)
                service = new ShopPurchaseService(catalog, GameController.ArmoryManager, GameController.CurrenciesManager, GameController.SaveManager);

            for (int i = 0; i < currencyTabs.Length; i++)
            {
                if(!maya) currencyTabs[i].targetGraphic.color = i == selectedCurrency ? ActiveTab : IdleTab;
                if(!maya) balances[i].text = FormatAmount(service?.Balance(CurrencyIds[i]) ?? 0);
                if(!maya) SetIcon(currencyIcons[i], service?.CurrencyIcon(CurrencyIds[i]));
            }
            for (int i = 0; i < categoryTabs.Length; i++)
                if(!maya) categoryTabs[i].targetGraphic.color = i == selectedCategory ? ActiveTab : IdleTab;

            matches.Clear();
            if (service != null && catalog.Offers != null)
                foreach (var offer in catalog.Offers)
                    if (offer != null && offer.Category == Categories[selectedCategory] &&
                        offer.CurrencyId == CurrencyIds[selectedCurrency] && service.IsVisible(offer))
                        matches.Add(offer);

            if(maya)maya.SetTabs(selectedCurrency,selectedCategory, matches.Count==0?null:matches[0].EndUtc,
                Time.unscaledTime<messageUntil?feedback.text:"");
            pageCount = Mathf.Max(1, Mathf.CeilToInt((float)matches.Count / products.Length));
            pageIndex = Mathf.Clamp(pageIndex, 0, pageCount - 1);
            bool showPagination = pageCount > 1;
            previousButton.gameObject.SetActive(showPagination);
            nextButton.gameObject.SetActive(showPagination);
            pageNumber.gameObject.SetActive(showPagination);
            pageNumber.text = $"{pageIndex + 1} / {pageCount}";
            previousButton.interactable = pageIndex > 0;
            nextButton.interactable = pageIndex + 1 < pageCount;
            emptyState.gameObject.SetActive(matches.Count == 0);

            for (int i = 0; i < products.Length; i++)
            {
                int index = pageIndex * products.Length + i;
                BindProduct(products[i], index < matches.Count ? matches[index] : null);
            }
        }

        private void BindProduct(ProductCard card, ShopOffer offer)
        {
            if (card.offer != offer) card.packs = 1;
            card.offer = offer;
            card.root.SetActive(offer != null);
            if (offer == null) return;

            int maximum = service.GetMaxPacks(offer);
            card.packs = Mathf.Clamp(card.packs, 1, Mathf.Max(1, maximum));
            var state = maximum > 0 ? ShopPurchaseResult.Ready : service.GetState(offer);
            card.title.text = offer.Title;
            SetIcon(card.icon, offer.Icon);
            SetIcon(card.currencyIcon, service.CurrencyIcon(offer.CurrencyId));
            card.quantity.text = "×" + FormatAmount((long)offer.Quantity * card.packs);
            card.packCount.text = FormatAmount(card.packs);
            card.decreaseButton.interactable = card.packs > 1;
            card.increaseButton.interactable = card.packs < maximum;
            if(maya)
            {
                maya.Bind(Array.IndexOf(products,card),offer,card.packs,state,service,card.title);
                card.buyButton.interactable=state==ShopPurchaseResult.Ready;
                return;
            }
            card.price.text = FormatAmount((long)offer.PriceAmount * card.packs);
            card.price.color = state == ShopPurchaseResult.InsufficientFunds ? Unaffordable : PriceInk;
            card.originalPrice.text = offer.ComparisonPrice > offer.PriceAmount
                ? string.Format(MenuLanguage.Text("Regular total {0}"), FormatAmount((long)offer.ComparisonPrice * card.packs))
                : string.Empty;
            card.availability.text = state switch
            {
                ShopPurchaseResult.Unavailable => "Offer unavailable.",
                _ when offer.EndUtc.HasValue => FormatTimeLeft(offer.EndUtc.Value),
                ShopPurchaseResult.InsufficientFunds => "Not enough currency.",
                _ => string.Empty
            };
            card.buyButton.interactable = state == ShopPurchaseResult.Ready;
        }

        private static void SetIcon(Image icon, Sprite sprite)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }

        private static string FormatAmount(long amount) => amount.ToString("N0", CultureInfo.CurrentCulture);

        private static string FormatTimeLeft(DateTime end)
        {
            var remaining = end - TrustedClock.UtcNow;
            if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
            if (remaining.Days > 0)
                return string.Format(MenuLanguage.Text("Time left: {0}d {1}"), remaining.Days, remaining.ToString(@"hh\:mm\:ss"));
            string duration = remaining.TotalHours >= 1
                ? $"{(int)remaining.TotalHours}:{remaining.Minutes:00}:{remaining.Seconds:00}"
                : $"{remaining.Minutes:00}:{remaining.Seconds:00}";
            return string.Format(MenuLanguage.Text("Time left: {0}"), duration);
        }

        private bool CanInteract()
        {
            var screen = GameController.MainMenuScreenBehavior;
            return canvas.enabled && canvasGroup.blocksRaycasts && screen != null && screen.IsDockEnabled && screen.CurrentPage == this;
        }

        private void SelectCurrency(int choice)
        {
            if (!CanInteract() || selectedCurrency == choice) return;
            selectedCurrency = choice;
            ResetPage();
        }

        private void SelectCategory(int choice)
        {
            if (!CanInteract() || selectedCategory == choice) return;
            selectedCategory = choice;
            ResetPage();
        }

        private void ResetPage()
        {
            pageIndex = 0;
            feedback.text = string.Empty;
            Refresh();
        }

        private void ChangePage(int delta)
        {
            if (!CanInteract()) return;
            pageIndex = Mathf.Clamp(pageIndex + delta, 0, pageCount - 1);
            feedback.text = string.Empty;
            Refresh();
        }

        private void ChangeQuantity(ProductCard card, int delta)
        {
            if (!CanInteract() || card.offer == null || service == null) return;
            card.packs = Mathf.Max(1, card.packs + delta);
            feedback.text = string.Empty;
            BindProduct(card, card.offer);
        }

        private void Purchase(ProductCard card)
        {
            if (!CanInteract() || service == null || card.offer == null) return;
            var result = service.TryPurchase(card.offer, card.packs);
            if (result == ShopPurchaseResult.Success) card.packs = 1;
            feedback.text = result switch
            {
                ShopPurchaseResult.Success => "Purchase complete!",
                ShopPurchaseResult.InsufficientFunds => "Not enough currency.",
                ShopPurchaseResult.Expired => "Offer expired.",
                _ => "Offer unavailable."
            };
            messageUntil=Time.unscaledTime+2.6f;
            if(!maya) feedback.color = result == ShopPurchaseResult.Success ? Success : Notice;
            Refresh();
            if (!card.buyButton.interactable && EventSystem.current?.currentSelectedGameObject == card.buyButton.gameObject)
                EventSystem.current.SetSelectedGameObject(categoryTabs[selectedCategory].gameObject);
        }

        private void Close()
        {
            if (CanInteract()) GameController.MainMenuScreenBehavior.ReturnToPreviousPage();
        }

        private void BindCancel()
        {
            if (cancel != null) return;
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += OnCancel;
        }

        private void UnbindCancel()
        {
            if (cancel == null) return;
            cancel.performed -= OnCancel;
            cancel = null;
        }

        private void OnCancel(InputAction.CallbackContext _) => Close();
        private void OnDisable() => UnbindCancel();

        private void OnDestroy()
        {
            UnbindCancel();
            moveEasingCoroutine?.Stop();
            alphaEasingCoroutine?.Stop();
        }
    }
}
