using MrX.Audio;
using MrX.Easing;
using MrX.Extensions;
using MrX.Input;
using MrX.Pool;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public class StageFailedScreen : MonoBehaviour
    {
        [SerializeField] protected Canvas canvas;
        [SerializeField] protected Image backgroundImage;
        [SerializeField] protected RectTransform titleRect;
        [SerializeField] protected Image titleGlow;
        [SerializeField] private TMPro.TMP_Text resultTitle;
        [SerializeField] private TMPro.TMP_Text resultDescription;
        [SerializeField] private TMPro.TMP_Text nightmareKillsLabel;
        [SerializeField] private TMPro.TMP_Text roomCaption;
        [SerializeField] private Image roomFill;
        [SerializeField] private GameObject roomProgress;
        [SerializeField] private TMPro.TMP_Text collectedCaption;
        [SerializeField] private TMPro.TMP_Text returnCaption;

        [Space]
        [SerializeField] protected RectTransform rewardsTitle;
        [SerializeField] protected GridLayoutGroup rewardsGrid;

        [Space]
        [SerializeField] protected Button continueButton;

        [SerializeField] protected SmallRewardCard coinsRewardCard;
        [SerializeField] private TMPro.TMP_Text experienceAmount;
        [SerializeField] private TMPro.TMP_Text totalDamageAmount;
        [SerializeField] private TMPro.TMP_Text dpsAmount;
        [SerializeField] protected GameObject itemRewardCardPrefab;

        [Space]
        [SerializeField] protected AudioData failSound;

        protected PoolComponent<SmallItemRewardCard> cardsPool;
        protected Dictionary<CurrencySave, SmallRewardCard> currencyRewardCards = new Dictionary<CurrencySave, SmallRewardCard>();

        protected RectTransform gridRect;

        protected float buttonPositionDifference;
        protected float glowAlpha;

        protected ContinuePlayingSave ContinuePlayingSave { get; set; }

        public bool IsOpen { get; protected set; } = false;

        protected bool isInitialized = false;

        protected virtual void Init()
        {
            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");

            gridRect = rewardsGrid.GetComponent<RectTransform>();

            CreateCurrencyRewardCards();
            cardsPool = new PoolComponent<SmallItemRewardCard>(itemRewardCardPrefab, 5, gridRect);

            buttonPositionDifference = gridRect.anchoredPosition.y - gridRect.sizeDelta.y - continueButton.image.rectTransform.anchoredPosition.y;

            glowAlpha = titleGlow.color.a;

            continueButton.onClick.AddListener(OnContinueButtonClicked);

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
            StageController.FinalizeRunRewards();
            gameObject.SetActive(true);
            if (resultDescription != null) resultDescription.text = StageResultText.StageCaption();
            if (collectedCaption != null && StageResultText.Vietnamese) collectedCaption.text = "Đã thu thập";
            if (returnCaption != null && StageResultText.Vietnamese) returnCaption.text = "Về sảnh";
            BindRoomProgress();

            if (StageController.ResultTimedOut)
            {
                bool vietnamese = MrX.Localization.MenuLanguage.Code == "vi";
                if (resultTitle != null) resultTitle.text = vietnamese ? "Hết giờ" : "Time's up";
                if (resultDescription != null)
                    resultDescription.text = vietnamese ? "Cần hạ boss trong 3 phút" : "Defeat the boss within 3 minutes";
            }
            if (StageController.ResultWasEndless)
            {
                if (resultTitle != null)
                    resultTitle.text = "Nightmare";
                if (resultDescription != null)
                {
                    string bestWave = StageController.ResultNightmareBestWave.ToString("N0");
                    if (StageController.ResultWasDeveloperStageTest) bestWave += " · DEV";
                    resultDescription.text = $"Waves cleared: {StageController.ResultEndlessWaves:N0} • Best wave: {bestWave}";
                }
            }

            if (nightmareKillsLabel != null && StageController.CurrentDifficulty == StageDifficulty.Nightmare)
            {
                nightmareKillsLabel.text = $"Enemies defeated: {StageController.ResultNightmareKills:N0}";
                nightmareKillsLabel.gameObject.SetActive(true);
            }

            if (!isInitialized)
            {
                Init();
            }

            GameController.AudioManager.PlayAudio(failSound);

            var pickedUpItems = StageController.DropManager.ResultItems;
            EasingManager.DoTimeScale(0, 0.3f);

            canvas.enabled = true;
            continueButton.enabled = false;

            backgroundImage.SetAlpha(0);
            backgroundImage.DoAlpha(1, 0.3f).SetUnscaledTime(true);

            titleRect.localScale = new Vector3(0, 0.9f, 1f);
            titleRect.DoLocalScale(Vector3.one, 0.3f).SetDelay(0.1f).SetUnscaledTime(true).SetEasing(EasingType.SineOut);

            titleGlow.SetAlpha(0);
            titleGlow.DoAlpha(glowAlpha, 0.3f).SetDelay(0.3f).SetUnscaledTime(true).SetEasing(EasingType.SineOut);

            rewardsTitle.localScale = new Vector3(0, 0.9f, 1f);
            rewardsTitle.DoLocalScale(Vector3.one, 0.3f).SetDelay(0.6f).SetUnscaledTime(true).SetEasing(EasingType.SineOut);

            foreach(var card in currencyRewardCards.Values)
            {
                card.gameObject.SetActive(false);
            }

            var currencies = GameController.CurrenciesManager.GetAllCurrencies(true);
            int counter = 0;
            if (experienceAmount != null)
                experienceAmount.text = $"+{StageResultText.Number(StageController.ResultProfileXp)}";
            if (totalDamageAmount != null)
                totalDamageAmount.text = StageResultText.Number(StageController.ResultDamage);
            if (dpsAmount != null)
                dpsAmount.text = StageResultText.Number(StageController.ResultDps);
            for(int i = 0; i < currencies.Count; i++)
            {
                var currency = currencies[i];
                int earned; StageController.DropManager.ResultCurrencies.TryGetValue(currency.Data.ID, out earned);
                if (earned > 0)
                {
                    
                    var card = currencyRewardCards[currency];
                    card.gameObject.SetActive(true);
                    card.SetAmount(earned);
                    card.Show(0.7f + counter * 0.05f);

                    counter++;
                }
            }

            for (int i = 0; i < pickedUpItems.Count; i++)
            {
                var item = pickedUpItems[i];

                var card = cardsPool.GetEntity();
                card.SetReward(item);


                card.Show(0.7f + (counter + i) * 0.05f);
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
                buttonRect.SetAnchoredPositionY(gridRect.anchoredPosition.y - gridRect.sizeDelta.y - buttonPositionDifference);
            });

            buttonRect.localScale = new Vector3(0, 0.9f, 1f);
            buttonRect.DoLocalScale(Vector3.one, 0.3f)
                .SetDelay(0.7f + pickedUpItems.Count * 0.05f + 0.5f)
                .SetUnscaledTime(true)
                .SetEasing(EasingType.SineOut)
                .SetOnFinish(() => continueButton.enabled = true);

            EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
            GameController.InputManager.onInputChanged += OnInputChanged;



            IsOpen = true;
        }

        private void BindRoomProgress()
        {
            if (roomProgress == null || roomCaption == null || roomFill == null) return;
            // Settlement clears the save's active index. The loaded room still belongs to this run's shuffled order.
            var rooms = StageController.RoomsShuffler;
            var current = StageController.Room != null ? StageController.Room.RoomData : null;
            int index = rooms != null && current != null ? rooms.GetRoomIndex(current) : -1;
            bool visible = index >= 0 && !StageController.ResultWasEndless &&
                StageController.CurrentDifficulty != StageDifficulty.Nightmare;
            roomProgress.SetActive(visible);
            if (!visible) return;
            if (StageController.ResultProgress is RunProgress reached)
            {
                roomCaption.text = reached.Label(StageResultText.Vietnamese);
                roomFill.fillAmount = reached.Step / (float)reached.Total;
                return;
            }
            int count = rooms.RoomOrder.Count;
            string progress = $"{index + 1}/{count}";
            roomCaption.text = StageResultText.Vietnamese ? $"Phòng {progress}" : $"Room {progress}";
            roomFill.fillAmount = (index + 1f) / count;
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
            GameController.AudioManager.PlayButtonClick();
            Clear();
            Time.timeScale = 1f;
            StageController.ReturnToMainMenu();
        }
    }
}
