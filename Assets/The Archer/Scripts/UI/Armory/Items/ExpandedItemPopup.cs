using MrX.Abilities;
using MrX.Armory;
using MrX.Crafting;
using MrX.Extensions;
using MrX.Localization;
using MrX.Progression;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace MrX.UI.Armory
{
    public class ExpandedItemPopup : ExpandedArmoryPopup
    {
        [Space]
        [SerializeField] protected ItemCardBehavior itemCard;

        [Header("Delete Item")]
        [SerializeField] private Button deleteButton;
        [SerializeField] private TMP_Text deleteLabel;
        [SerializeField] private GameObject deleteConfirmation;
        [SerializeField] private TMP_Text deletePrompt;
        [SerializeField] private Button cancelDeleteButton;
        [SerializeField] private Button confirmDeleteButton;
        private EquipmentRuneSocketPanel sockets;
        private CraftingManager crafting;
        private ArmoryManager equipmentArmory;
        private CurrencySave upgradeWallet;

        private void OnEnable()
        {
            PlayerProgression.Changed += RefreshEquipmentButton;
            MenuLanguage.Changed += RefreshEquipmentButton;
        }

        private void OnDisable()
        {
            PlayerProgression.Changed -= RefreshEquipmentButton;
            MenuLanguage.Changed -= RefreshEquipmentButton;
            MenuLanguage.Changed -= RefreshUpgradeAvailability;
            if (equipmentArmory != null) equipmentArmory.OnSelectedHeroChanged -= RefreshEquipmentButton;
            equipmentArmory = null;
            if (crafting != null) crafting.Changed -= RefreshUpgradeAvailability;
            crafting = null;
            WatchUpgradeWallet(null);
        }

        protected override void Awake()
        {
            base.Awake();
            sockets = panelRect.GetComponentInChildren<EquipmentRuneSocketPanel>(true);
            if (useAuthoredPresentation) upgradeButton.UseAuthoredArtwork();
            if (deleteButton == null) return;
            deleteButton.onClick.AddListener(ShowDeleteConfirmation);
            cancelDeleteButton.onClick.AddListener(CancelDeletion);
            confirmDeleteButton.onClick.AddListener(ConfirmDeletion);
        }

        private void ShowDeleteConfirmation()
        {
            RefreshDeleteButton();
            if (!deleteButton.interactable) return;

            var rarity = Data.GetItemLevel(SaveData.Level).ItemRarity;
            deletePrompt.text = $"Delete {Data.ItemName}?\n{rarity} · Lv. {SaveData.Level + 1}\nThe item and its upgrades will be lost.\nA queued reward may fill the freed slot.";
            deleteConfirmation.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(cancelDeleteButton.gameObject);
        }

        private void CancelDeletion()
        {
            deleteConfirmation.SetActive(false);
            RefreshDeleteButton();
            if (deleteButton.interactable)
                EventSystem.current?.SetSelectedGameObject(deleteButton.gameObject);
            else
                SelectButtonsGamepad();
        }

        private void ConfirmDeletion()
        {
            if (!deleteConfirmation.activeSelf) return;
            if (GameController.ArmoryManager.TryDeleteItem(Data.Id))
            {
                deleteConfirmation.SetActive(false);
                OnCloseButtonClicked();
            }
            else
            {
                CancelDeletion();
            }
        }

        private void RefreshDeleteButton()
        {
            if (deleteButton == null) return;
            bool canDeleteFromBag = !SaveData.IsEquipped;
            deleteButton.gameObject.SetActive(canDeleteFromBag);
            if (!canDeleteFromBag)
            {
                deleteButton.interactable = false;
                return;
            }

            string reason = GameController.ArmoryManager.GetItemDeletionBlockReason(Data.Id);
            deleteButton.interactable = reason == null;
            deleteLabel.text = useAuthoredPresentation
                ? reason == "Starter item protected" ? "Protected"
                    : reason == "Last weapon protected" ? "Last weapon" : reason ?? "Delete"
                : reason ?? "Delete item";
        }

        protected override void SelectButtonsGamepad()
        {
            if (sockets != null && sockets.IsPickerOpen) return;

            if (deleteConfirmation != null && deleteConfirmation.activeSelf)
                EventSystem.current?.SetSelectedGameObject(cancelDeleteButton.gameObject);
            else if (!selectButton.IsInteractable())
            {
                var fallback = upgradeButton.ButtonEnabled && upgradeButton.Button.IsInteractable() ? upgradeButton.Button : closeButton;
                EventSystem.current?.SetSelectedGameObject(fallback.gameObject);
            }
            else
                base.SelectButtonsGamepad();
        }

        protected override void OnCancelButtonPressed(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (sockets != null && sockets.TryClosePicker()) return;

            if (deleteConfirmation != null && deleteConfirmation.activeSelf)
                CancelDeletion();
            else
                base.OnCancelButtonPressed(context);
        }

        protected override void OnCloseButtonClicked()
        {
            if (sockets != null) sockets.Clear();
            if (deleteConfirmation != null) deleteConfirmation.SetActive(false);
            base.OnCloseButtonClicked();
        }

        public ItemData Data { get; protected set; }
        public ItemSaveData SaveData { get; protected set; }
        [SerializeField] private bool useAuthoredPresentation;
        private float nextUpgradeTime;

        public virtual void Show(ItemData data, ItemSaveData saveData)
        {
            if (GameController.MainMenuScreenBehavior?.IsDockEnabled == false) return;
            gameObject.SetActive(true);

            Data = data;
            SaveData = saveData;
            if (equipmentArmory != null) equipmentArmory.OnSelectedHeroChanged -= RefreshEquipmentButton;
            equipmentArmory = GameController.ArmoryManager;
            equipmentArmory.OnSelectedHeroChanged += RefreshEquipmentButton;
            crafting = equipmentArmory.Crafting;
            if (crafting != null) crafting.Changed += RefreshUpgradeAvailability;
            MenuLanguage.Changed += RefreshUpgradeAvailability;
            if (deleteConfirmation != null) deleteConfirmation.SetActive(false);

            InitVisuals();

            StartCoroutine(ShowCoroutine());

            SubscribeToEvents();

            SelectButtonsGamepad();

        }

        protected override IEnumerator HideCoroutine()
        {
            yield return base.HideCoroutine();

            itemCard.Clear();
            gameObject.SetActive(false);
        }

        protected override void InitVisuals()
        {
            nameText.text = Data.ItemName;

            InitText();

            itemCard.Clear();
            itemCard.SetData(Data, SaveData);

            statsGrid.Init(Data, true, SaveData.Level);

            InitAbilities();
            if (sockets != null)
            {
                sockets.gameObject.SetActive(SaveData.IsEquipped);
                if (SaveData.IsEquipped) sockets.Bind(Data.RuneTargetSlot, (RectTransform)transform);
            }

            if (!useAuthoredPresentation)
            {
                var height = heightDifference + statsGrid.Height + abilitiesRect.sizeDelta.y;
                panelRect.SetSizeDeltaY(height);

                var closeButtonPosition = defaultCloseButtonPosition + (height - defaultHeight) / 2f;
                closeButtonRect.SetAnchoredPositionY(closeButtonPosition);
            }

            if (SaveData.Level == Data.ItemLevelCount - 1)
            {
                InitButtonsMaxLevel();
            }
            else
            {
                InitButtonsUpgradable();
            }

            RefreshEquipmentButton();
            RefreshDeleteButton();
        }

        private void RefreshEquipmentButton()
        {
            var armory = GameController.ArmoryManager;
            if (SaveData == null || Data == null || armory == null) return;
            bool equipped = SaveData.IsEquipped;
            string blockReason = equipped ? armory.GetItemUnequipBlockReason(Data.Id) : armory.GetItemEquipBlockReason(Data.Id);
            selectButtonText.text = MenuLanguage.Text(blockReason ?? (equipped ? "Unequip" : "Equip"));
            selectButton.interactable = blockReason == null;
            if (!useAuthoredPresentation)
                selectButton.image.sprite = selectButton.interactable ? selectButtonSprite : disabledButtonSprite;
        }

        protected virtual void InitButtonsUpgradable()
        {
            var quote = GameController.ArmoryManager.Forge.GetQuote(Data.Id);

            upgradeButtonLabel.gameObject.SetActive(quote.wallet != null);
            upgradeButtonText.gameObject.SetActive(true);
            maxLvlButtonText.gameObject.SetActive(false);

            if (quote.wallet != null)
            {
                upgradeButton.SetCurrency(quote.wallet);
                upgradeButton.SetCost(quote.price.Amount);
            }
            WatchUpgradeWallet(quote.wallet);
            BindUpgradeAvailability(quote);
        }

        private void WatchUpgradeWallet(CurrencySave wallet)
        {
            if (upgradeWallet == wallet) return;
            if (upgradeWallet != null) upgradeWallet.OnAmountChanged -= RefreshUpgradeAvailability;
            upgradeWallet = wallet;
            if (upgradeWallet != null) upgradeWallet.OnAmountChanged += RefreshUpgradeAvailability;
        }

        private void RefreshUpgradeAvailability(CurrencySave _) => RefreshUpgradeAvailability();

        private void RefreshUpgradeAvailability()
        {
            if (Data != null && GameController.ArmoryManager?.Forge is EquipmentForge forge)
                BindUpgradeAvailability(forge.GetQuote(Data.Id));
        }

        private void BindUpgradeAvailability(ForgeQuote quote)
        {
            bool ready = quote.result == ForgeResult.Ready;
            upgradeButton.Button.interactable = ready;
            costText.color = ready ? enabledCostTextColor : disabledCostTextColor;
            upgradeButtonText.text = quote.requiredStones > 0
                ? string.Format(MenuLanguage.Text("Stones {0}/{1}"), quote.ownedStones, quote.requiredStones)
                : MenuLanguage.Text("Item unavailable");
        }

        protected virtual void InitButtonsMaxLevel()
        {
            WatchUpgradeWallet(null);
            upgradeButtonLabel.gameObject.SetActive(false);
            upgradeButtonText.gameObject.SetActive(false);
            maxLvlButtonText.gameObject.SetActive(true);

            upgradeButton.DisableButton();
        }

        protected virtual void InitAbilities()
        {
            cardsPool.DisableAllEntities();

            var abilities = new List<AbilityType>();
            var cards = new List<ArmoryAbilityCard>();

            for (int i = 0; i < Data.ItemLevelCount; i++)
            {
                var heroLevel = Data.GetItemLevel(i);
                if (heroLevel.AttachedAbilities != null && heroLevel.AttachedAbilities.Count > 0)
                {
                    foreach (var abilityType in heroLevel.AttachedAbilities)
                    {
                        if (!abilities.Contains(abilityType))
                        {
                            abilities.Add(abilityType);
                            cards.Add(SpawnAbilityCard(abilityType, i));
                        }
                    }
                }
            }

            if (useAuthoredPresentation) return;

            var spacing = abilitieLayout.spacing;

            if (abilities.Count > 0)
            {
                var height = cards[0].Height * abilities.Count + spacing * (abilities.Count - 1);
                abilitiesRect.SetSizeDeltaY(height);
            }
            else
            {
                abilitiesRect.SetSizeDeltaY(0f);
            }
        }

        protected override bool IsLevelReached(int level)
        {
            return SaveData.Level >= level;
        }

        protected virtual void InitText()
        {
            levelText.text = Data.EquipmentSet != null ? $"Enhancement +{SaveData.Level}" : $"Level {SaveData.Level + 1}";

            var itemLevel = Data.GetItemLevel(SaveData.Level);
            var rarityData = GameController.ArmoryManager.GetItemRarityData(itemLevel.ItemRarity);

            rarityText.color = rarityData.MainColor;
            rarityText.text = itemLevel.ItemRarity.ToString();
        }

        protected override void OnSelectButtonClicked()
        {
            if (GameController.ArmoryManager.TrySetItemEquipped(Data.Id, !SaveData.IsEquipped))
                GameController.AudioManager.PlayButtonClick();

            InitVisuals();
            SelectButtonsGamepad();
        }

        protected override void OnUpgradeButtonClicked()
        {
            if (Time.unscaledTime < nextUpgradeTime) return;
            var result = GameController.ArmoryManager.Forge.TryUpgrade(Data.Id, SaveData.Level);
            if (result != ForgeResult.Success) { InitVisuals(); return; }
            nextUpgradeTime = Time.unscaledTime + .35f;
            GameController.AudioManager.PlayButtonClick();

            InitVisuals();

            if (!upgradeButton.ButtonEnabled || !upgradeButton.Button.IsInteractable()) SelectButtonsGamepad();
        }
    }
}
