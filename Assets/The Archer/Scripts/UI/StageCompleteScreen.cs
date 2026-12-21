using MrX.Audio;
using MrX.Easing;
using MrX.Extensions;
using MrX.Input;
using MrX.Pool;
using MrX.Rewards;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public class StageCompleteScreen : MonoBehaviour
    {
        [SerializeField] protected Canvas canvas;
        [SerializeField] protected Image backgroundImage;
        [SerializeField] protected RectTransform titleRect;
        [SerializeField] protected Image titleGlow;
        [SerializeField] private TMPro.TMP_Text stageCaption;

        [Space]
        [SerializeField] protected RectTransform rewardsTitle;
        [SerializeField] protected GridLayoutGroup rewardsGrid;
        [SerializeField] private RectTransform remainingHealthFill;
        [SerializeField] private TMPro.TMP_Text remainingHealthLabel;

        [Space]
        [SerializeField] protected Button continueButton;
        [SerializeField] private Button tryNightmareButton;

        [SerializeField] protected SmallRewardCard coinsRewardCard;
        [SerializeField] private SmallRewardCard experienceRewardCard;
        [SerializeField] private TMPro.TMP_Text experienceAmount;
        [SerializeField] private TMPro.TMP_Text totalDamageAmount;
        [SerializeField] private TMPro.TMP_Text dpsAmount;
        [SerializeField] protected GameObject itemRewardCardPrefab;

        [Space]
        [SerializeField] protected AudioData successSound;

        protected PoolComponent<SmallItemRewardCard> cardsPool;
        protected Dictionary<CurrencySave, SmallRewardCard> currencyRewardCards = new Dictionary<CurrencySave, SmallRewardCard>();

        private readonly List<SmallItemRewardCard> displayedLootCards = new List<SmallItemRewardCard>();

        protected RectTransform gridRect;

        protected float buttonPositionDifference;
        protected float glowAlpha;

        protected ContinuePlayingSave ContinuePlayingSave { get; set; }

        public bool IsOpen { get; protected set; } = false;
        protected bool isInitialized;
        private bool isReturningToMenu;

        protected virtual void Init()
        {
            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");

            gridRect = rewardsGrid.GetComponent<RectTransform>();

            CreateCurrencyRewardCards();
            cardsPool = new PoolComponent<SmallItemRewardCard>(itemRewardCardPrefab, 5, gridRect);

            buttonPositionDifference = gridRect.anchoredPosition.y - gridRect.sizeDelta.y - continueButton.image.rectTransform.anchoredPosition.y;

            glowAlpha = titleGlow.color.a;

            continueButton.onClick.AddListener(OnContinueButtonClicked);
            if (tryNightmareButton != null)
                tryNightmareButton.onClick.AddListener(OnTryNightmareButtonClicked);

            isInitialized = true;
        }

        protected virtual void CreateCurrencyRewardCards()
        {
            var currencies = GameController.CurrenciesManager.GetAllCurrencies(true);

            currencyRewardCards.Add(currencies[0], coinsRewardCard);
            coinsRewardCard.SetIcon(currencies[0].Data.Icon);

            for (int i = 1; i < currencies.Count; i++)
            {
                var newCard = Instantiate(coinsRewardCard, coinsRewardCard.transform.parent);
                newCard.transform.localScale = Vector3.one;
                newCard.SetIcon(currencies[i].Data.Icon);
                newCard.gameObject.SetActive(false);

                currencyRewardCards.Add(currencies[i], newCard);
            }

            coinsRewardCard.gameObject.SetActive(false);
        }

        public virtual void Show()
        {
            if (IsOpen) return;
            var player = StageController.Player;
            float remainingHealth = player != null ? Mathf.Clamp01(player.NormalizedHP) : 0f;
            StageController.FinalizeRunRewards();
            if (stageCaption != null) stageCaption.text = StageResultText.StageCaption();
            if (remainingHealthFill != null && remainingHealthLabel != null)
            {
                remainingHealthFill.anchorMax = new Vector2(remainingHealth, 1f);
                remainingHealthFill.gameObject.SetActive(remainingHealth > 0f);
                int percent = Mathf.RoundToInt(remainingHealth * 100f);
                remainingHealthLabel.text = StageResultText.Vietnamese ? $"Máu còn lại {percent}%" : $"HP remaining {percent}%";
            }
            gameObject.SetActive(true);

            if (!isInitialized)
            {
                Init();
            }
            if (tryNightmareButton != null)
                tryNightmareButton.gameObject.SetActive(StageController.ResultUnlockedNightmare);

            GameController.AudioManager.PlayAudio(successSound);

            var pickedUpItems = StageController.DropManager.ResultItems;
            EasingManager.DoTimeScale(0, 0.3f);

            // The tower already shows its floor summary before reaching this screen.
            bool isTower = StageController.IsTowerRun;
            continueButton.enabled = isTower;

            backgroundImage.SetAlpha(0);
            backgroundImage.DoAlpha(1, 0.3f).SetUnscaledTime(true);

            titleRect.localScale = new Vector3(0, 0.9f, 1f);
            titleRect.DoLocalScale(Vector3.one, 0.3f).SetDelay(0.1f).SetUnscaledTime(true).SetEasing(EasingType.SineOut);

            titleGlow.SetAlpha(0);
            titleGlow.DoAlpha(glowAlpha, 0.3f).SetDelay(0.3f).SetUnscaledTime(true).SetEasing(EasingType.SineOut);

            rewardsTitle.localScale = new Vector3(0, 0.9f, 1f);
            rewardsTitle.DoLocalScale(Vector3.one, 0.3f).SetDelay(0.6f).SetUnscaledTime(true).SetEasing(EasingType.SineOut);

            foreach (var card in currencyRewardCards.Values)
            {
                card.SetDoubled(false);
                card.gameObject.SetActive(false);
            }

            var currencies = GameController.CurrenciesManager.GetAllCurrencies(true);
            int counter = 0;
            if (isTower && experienceRewardCard != null)
                experienceRewardCard.gameObject.SetActive(StageController.ResultProfileXp > 0);
            SetExperienceRewards(StageController.ResultProfileXp, 0);
            if (totalDamageAmount != null)
                totalDamageAmount.text = StageResultText.Number(StageController.ResultDamage);
            if (dpsAmount != null)
                dpsAmount.text = StageResultText.Number(StageController.ResultDps);
            for (int i = 0; i < currencies.Count; i++)
            {
                var currency = currencies[i];
                int earned; StageController.DropManager.ResultCurrencies.TryGetValue(currency.Data.ID, out earned);
                if (earned > 0)
                {

                    var card = currencyRewardCards[currency];
                    card.gameObject.SetActive(true);
                    card.SetAmount(earned);
                    if (!isTower) card.Show(0.7f + counter * 0.05f);

                    counter++;
                }
            }

            for (int i = 0; i < pickedUpItems.Count; i++)
            {
                var item = pickedUpItems[i];

                var card = cardsPool.GetEntity();
                card.SetReward(item);
                card.SetDoubled(false);
                displayedLootCards.Add(card);


                if (!isTower) card.Show(0.7f + (counter + i) * 0.05f);
            }

            var buttonRect = continueButton.image.rectTransform;

            EasingManager.DoNextFrame(() =>
            {
                gridRect.SetSizeDeltaY(rewardsGrid.preferredHeight);
                var rewardsScroll = rewardsGrid.GetComponentInParent<ScrollRect>();
                if (rewardsScroll != null)
                {
                    Canvas.ForceUpdateCanvases();
                    rewardsScroll.verticalNormalizedPosition = 1f;
                    return;
                }
                // The grid owns the positions of Claim and the rewarded ad button.
                var buttonGrid = continueButton.transform.parent.GetComponent<GridLayoutGroup>();
                if (buttonGrid == null || !buttonGrid.isActiveAndEnabled)
                    buttonRect.SetAnchoredPositionY(gridRect.anchoredPosition.y - gridRect.sizeDelta.y - buttonPositionDifference);
            });

            if (!isTower)
            {
                buttonRect.localScale = new Vector3(0, 0.9f, 1f);
                buttonRect.DoLocalScale(Vector3.one, 0.3f)
                    .SetDelay(0.7f + pickedUpItems.Count * 0.05f + 0.5f)
                    .SetUnscaledTime(true)
                    .SetEasing(EasingType.SineOut)
                    .SetOnFinish(() => continueButton.enabled = true);
            }

            EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
            GameController.InputManager.onInputChanged += OnInputChanged;



            IsOpen = true;
        }

        internal void ShowDoubledRewards(int awardedXp, IReadOnlyDictionary<string, int> currencyAwarded,
            IReadOnlyDictionary<LuckyGrant, int> lootAwarded)
        {
            SetExperienceRewards(StageController.ResultProfileXp, awardedXp);

            foreach (var entry in currencyRewardCards)
            {
                string id = entry.Key.Data.ID;
                if (StageController.DropManager.ResultCurrencies.TryGetValue(id, out int earned) &&
                    currencyAwarded.TryGetValue(id, out int bonus) && bonus > 0)
                    SetRewardBonus(entry.Value, earned, bonus);
            }

            var loot = StageController.DropManager.ResultItems;
            for (int i = 0; i < displayedLootCards.Count; i++)
            {
                var reward = loot[i];
                if (lootAwarded.TryGetValue(reward, out int bonus) && bonus > 0)
                    SetRewardBonus(displayedLootCards[i], reward.amount, bonus);
            }
        }

        private void SetExperienceRewards(int earned, int bonus)
        {
            if (experienceAmount != null)
                experienceAmount.text = $"+{StageResultText.Number((long)earned + bonus)}";
            if (experienceRewardCard != null)
                experienceRewardCard.SetDoubled(earned > 0 && bonus == earned);
        }

        private static void SetRewardBonus(SmallRewardCard card, int earned, int bonus)
        {
            card.SetAmount((int)System.Math.Min(int.MaxValue, (long)earned + bonus));
            card.SetDoubled(earned > 0 && bonus == earned);
        }

        protected virtual void OnInputChanged(InputType prevInput, InputType newInput)
        {
            if (newInput == InputType.Gamepad)
            {
                EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
            }
        }

        protected virtual void Clear()
        {
            GameController.InputManager.onInputChanged -= OnInputChanged;
        }

        protected virtual void OnContinueButtonClicked()
        {
            ReturnToMenu(false);
        }

        private void OnTryNightmareButtonClicked()
        {
            if (!IsOpen || !StageController.ResultUnlockedNightmare ||
                !continueButton.isActiveAndEnabled || !continueButton.IsInteractable()) return;

            ReturnToMenu(true);
        }

        private void ReturnToMenu(bool selectNightmare)
        {
            if (isReturningToMenu) return;
            isReturningToMenu = true;
            if (selectNightmare)
                GameController.NightmareStageToSelect = StageController.StageData.StageId;

            GameController.AudioManager.PlayButtonClick();

            Clear();

            Time.timeScale = 1f;
            StageController.ReturnToMainMenu();
        }
    }
}
