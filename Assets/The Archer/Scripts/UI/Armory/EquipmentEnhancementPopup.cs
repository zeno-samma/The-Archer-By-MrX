using MrX.Armory;
using MrX.Localization;
using MrX.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class EquipmentEnhancementPopup : MonoBehaviour
    {
        public const string ResourcePath = "Equipment/Equipment Enhancement";

        [SerializeField] private RectTransform panel;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private EquipmentDetailBody details;
        [SerializeField] private Button backdrop, closeButton, confirmButton;
        [SerializeField] private Image walletIcon, stoneIcon;
        [SerializeField] private TMP_Text walletName, walletCounts, stoneCounts, status;

        private MainMenuScreenBehavior menu;
        private ArmoryManager armory;
        private EquipmentSlot slot;
        private ItemData item;
        private ItemSaveData owned;
        private Button opener;
        private CurrencySave wallet;
        private InputAction cancel;
        private int displayedLevel;
        private int? enhancedLevel;
        private bool applying;

        private void Awake()
        {
            backdrop.onClick.AddListener(Close);
            closeButton.onClick.AddListener(Close);
            confirmButton.onClick.AddListener(Enhance);
        }

        public void Open(EquipmentSlot position, Button source)
        {
            var screen = GameController.MainMenuScreenBehavior;
            var manager = GameController.ArmoryManager;
            if (gameObject.activeSelf || screen == null || !screen.IsDockEnabled || manager == null) return;

            var data = manager.GetEquippedItemData(position);
            var saved = manager.GetEquippedItemSave(position);
            if (data == null || saved == null) return;

            menu = screen;
            armory = manager;
            slot = position;
            item = data;
            owned = saved;
            opener = source;
            enhancedLevel = null;
            transform.SetAsLastSibling();
            menu.DisableDock();
            gameObject.SetActive(true);
            armory.OnItemEquipmentChanged += Refresh;
            armory.OnInventoryChanged += Refresh;
            if (armory.Crafting != null) armory.Crafting.Changed += Refresh;
            owned.OnItemLevelChanged += ItemLevelChanged;
            MenuLanguage.Changed += Refresh;
            PlayerProgression.Changed += Refresh;
            cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed += Cancel;

            Refresh();
            if (!gameObject.activeSelf) return;
            Canvas.ForceUpdateCanvases();
            FitPanel();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            EventSystem.current?.SetSelectedGameObject((confirmButton.interactable ? confirmButton : closeButton).gameObject);
        }

        public void Close() => gameObject.SetActive(false);

        private void OnDisable()
        {
            if (cancel != null) cancel.performed -= Cancel;
            cancel = null;
            PlayerProgression.Changed -= Refresh;
            MenuLanguage.Changed -= Refresh;
            if (owned != null) owned.OnItemLevelChanged -= ItemLevelChanged;
            if (armory != null)
            {
                armory.OnItemEquipmentChanged -= Refresh;
                armory.OnInventoryChanged -= Refresh;
                if (armory.Crafting != null) armory.Crafting.Changed -= Refresh;
            }
            WatchWallet(null);
            if (menu != null)
            {
                menu.EnableDock();
                if (opener != null && opener.IsActive() && opener.IsInteractable())
                    EventSystem.current?.SetSelectedGameObject(opener.gameObject);
            }
            menu = null;
            armory = null;
            item = null;
            owned = null;
            opener = null;
        }

        private void Cancel(InputAction.CallbackContext _) => Close();
        private void ItemLevelChanged(ItemSaveData _, int __) => Refresh();
        private void WalletChanged(CurrencySave _) => Refresh();

        private void WatchWallet(CurrencySave value)
        {
            if (wallet == value) return;
            if (wallet != null) wallet.OnAmountChanged -= WalletChanged;
            wallet = value;
            if (wallet != null) wallet.OnAmountChanged += WalletChanged;
        }

        private void Refresh()
        {
            if (applying || armory == null) return;
            if (armory.GetEquippedItemSave(slot) != owned)
            {
                Close();
                return;
            }

            var quote = armory.Forge.GetQuote(item.Id);
            displayedLevel = quote.level;
            WatchWallet(quote.wallet);
            details.gameObject.SetActive(details.BindUpgrade(item, owned, armory, quote.current, quote.next));

            var displayWallet = quote.wallet ?? GameController.CurrenciesManager?.GetCurrency("gold", false);
            walletIcon.sprite = displayWallet?.Data?.Icon;
            walletIcon.enabled = walletIcon.sprite != null;
            stoneIcon.sprite = armory.GetSalvageMaterialIcon();
            stoneIcon.enabled = stoneIcon.sprite != null;
            walletName.text = MenuLanguage.Text(displayWallet?.Data?.Name ?? "Gold");
            BindCost(walletCounts, displayWallet?.Amount ?? 0, quote.price?.Amount ?? 0);
            BindCost(stoneCounts, quote.ownedStones, quote.requiredStones);

            string reason = quote.BlockReason;
            string result = enhancedLevel.HasValue
                ? string.Format(MenuLanguage.Text("Enhanced to {0}"), "+" + enhancedLevel.Value)
                : string.Empty;
            status.text = string.IsNullOrEmpty(result) ? MenuLanguage.Text(reason ?? string.Empty)
                : string.IsNullOrEmpty(reason) ? result : result + " · " + MenuLanguage.Text(reason);
            status.color = string.IsNullOrEmpty(reason) ? new Color32(168, 236, 202, 255) : new Color32(255, 199, 127, 255);

            confirmButton.interactable = quote.result == ForgeResult.Ready;
            if (!confirmButton.interactable && EventSystem.current?.currentSelectedGameObject == confirmButton.gameObject)
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
            FitPanel();
        }

        private static void BindCost(TMP_Text label, long available, int required)
        {
            label.text = string.Format(MenuLanguage.Text("Owned {0} · Required {1}"), available.ToString("N0"), required.ToString("N0"));
            label.color = available >= required ? new Color32(237, 246, 255, 255) : new Color32(255, 149, 139, 255);
        }

        private void Enhance()
        {
            if (applying || !confirmButton.interactable || armory == null || armory.GetEquippedItemSave(slot) != owned) return;

            applying = true;
            try
            {
                if (armory.Forge.TryUpgrade(item.Id, displayedLevel) == ForgeResult.Success)
                {
                    enhancedLevel = owned.Level;
                    GameController.AudioManager?.PlayButtonClick();
                }
            }
            finally
            {
                applying = false;
                Refresh();
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && armory != null) FitPanel();
        }

        private void FitPanel()
        {
            var bounds = ((RectTransform)transform).rect.size;
            if (bounds.x <= 36f || bounds.y <= 36f) return;

            const float width = 704f;
            const float chrome = 248f;
            float scale = Mathf.Min(1.42f, (bounds.x - 36f) / width, (bounds.y - 36f) / 420f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            float height = Mathf.Min(LayoutUtility.GetPreferredHeight(scroll.content) + chrome, (bounds.y - 36f) / scale, 1070f);
            panel.localScale = new Vector3(scale, scale, 1f);
            panel.sizeDelta = new Vector2(width, height);
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);

            var bar = scroll.verticalScrollbar;
            bool canScroll = details.gameObject.activeSelf && scroll.content.rect.height > scroll.viewport.rect.height + .01f;
            if (!canScroll && EventSystem.current?.currentSelectedGameObject == bar.gameObject)
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
            bar.interactable = canScroll;
            bar.gameObject.SetActive(canScroll);
            var bottom = confirmButton.interactable ? confirmButton : closeButton;
            closeButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = canScroll ? bar : bottom };
            bar.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = closeButton, selectOnRight = bottom };
            confirmButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = canScroll ? bar : closeButton };
        }
    }
}
