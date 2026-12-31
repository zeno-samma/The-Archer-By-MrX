using MrX.Audio;
using MrX.Easing;
using MrX.Extensions;
using MrX.Pool;
using MrX.UI;
using MrX.Localization;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.Abilities.UI
{
    public class AbilitySelectorBehavior : MonoBehaviour
    {
        [SerializeField] protected AbilitiesDatabase abilitiesDatabase;

        [Space]
        [SerializeField] protected Canvas canvas;

        [Space]
        [SerializeField] protected Image backgroundImage;
        [SerializeField] protected Button skipButton;
        [SerializeField] protected CostButtonBehavior rerollButton;
        [SerializeField] protected RectTransform goldIndicator;
        [SerializeField] private GameObject campaignCountdownPanel;
        [SerializeField] private TMP_Text campaignCountdown;
        [SerializeField] private GameObject availableRoll, lockedRoll;
        [SerializeField] private TMP_Text availablePrice, lockedPrice, missingGold;
        [SerializeField] private AbilityChoiceDetails details = new AbilityChoiceDetails();
        private int displayedCost;

        [Space]
        [SerializeField] AnimatedTitleUI title;
        [Space]

        [SerializeField] protected CanvasGroup rarityCanvasGroup;
        [SerializeField] protected Image rarityBackgroundImage;
        [SerializeField] protected RectTransform rarityRect;
        [SerializeField] protected TMP_Text rarityText;
        [SerializeField] protected AnimationCurve rarityScaleCurve;

        [Space]
        [SerializeField] protected GameObject abilitySlotPrefab;
        [SerializeField] protected Transform slotsHolder;

        [Space]
        [SerializeField] protected List<RarityData> rarityData;
        [Header("Performance")]
        [SerializeField] private bool enableAnimations = false;
        [Header("Animation Settings")]
        [SerializeField] protected float timescaleStopDuration = 0.25f;
        [SerializeField] protected float backgroundFadeInDuration = 0.25f;

        [Space]
        [SerializeField] protected float slotInitialDelay = 0.6f;
        [SerializeField] protected float slotStepDelay = 0.13f;

        [Space]
        [SerializeField] protected float flashInitialDelay = 1.5f;
        [SerializeField] protected float flashStepDelay = 1f;

        [SerializeField] protected float stopScrollingDelay = 1f;
        [SerializeField] protected float stopScrollingStepDelay = 0.5f;

        [Space]
        [SerializeField] protected float rarityScaleInDuration = 0.1f;
        [SerializeField] protected float rarityScaleOutDuration = 0.3f;
        [SerializeField] protected float rarityFlashScale = 1.5f;
        [SerializeField] protected float rarityAnimationScale = 1.2f;

        [Header("Hide Animation Settings")]
        [SerializeField] protected float rarityScaleHideDelay = 0.6f;
        [SerializeField] protected float rarityScaleHideDuration = 0.5f;

        [SerializeField] protected float backgroundFadeHideDelay = 0.8f;
        [SerializeField] protected float backgroundFadeHideDuration = 0.3f;

        [SerializeField] protected float timescaleHideDuration = 0.25f;
        [SerializeField] protected float timescaleHideDelay = 0.8f;

        [Header("Audio · Âm thanh")]
        [SerializeField] protected AudioData popupSound;
        [SerializeField] protected AudioData rarityJumpSound;
        [SerializeField] protected AudioData ambientSound;
        [SerializeField] protected float ambientSoundFadeOutDuration;
        [SerializeField] protected float ambientSoundStartDelay;
        [Tooltip("Ambient Sound will stop playing when the stots are starting stopping + this delay")]
        [SerializeField] protected float ambiendSoundEndDelay;

        protected IEasingCoroutine ambientSoundDelayEasingCoroutine;
        protected AudioSource ambientSoundAudioSource;

        protected PoolComponent<AbilitySelectorSlotBehavior> slotsPool;

        public bool IsOpen { get; protected set; } = false;

        protected List<AbilitySelectorSlotBehavior> slots = new List<AbilitySelectorSlotBehavior>();

        protected IEasingCoroutine timeScaleEasingCoroutine;
        protected IEasingCoroutine backgroundAlphaEasingCoroutine;

        protected IEasingCoroutine rarityAlphaEasingCoroutine;
        protected IEasingCoroutine rarityScaleEasingCoroutine;

        protected Coroutine showCoroutine;
        protected AbilityRarity Rarity { get; set; }

        public UnityAction onClosed;
        private UnityAction onChestClosed;
        private UnityAction onChestDecisionCommitted;
        private bool usesRunRollSettings;
        private int pendingLevelUps;
        private Coroutine levelUpCoroutine;

        // Level-ups that still have to show their ability choice.
        internal bool HasPendingLevelUp => pendingLevelUps > 0;

        protected ContinuePlayingSave ContinuePlayingSave { get; set; }

        internal void SetCampaignCountdown(string time)
        {
            if (campaignCountdownPanel) campaignCountdownPanel.SetActive(time != null);
            if (time != null && campaignCountdown) campaignCountdown.text = time;
        }

        public virtual void Init()
        {
            details.Init();
            if (campaignCountdownPanel) campaignCountdownPanel.SetActive(false);
            slotsPool = new PoolComponent<AbilitySelectorSlotBehavior>(abilitySlotPrefab, 3, slotsHolder, true);
            skipButton.onClick.AddListener(OnSkipButtonClicked);

            StageController.ExperienceManager.onXpLevelChanged += OnXpLevelChanged;
        }

        protected virtual void Start()
        {
            // Debug.LogError("MRX_LOGCAT_TEST_123");
            
            InitializeContinuePlayingSave();
            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");

            rerollButton.SetOnClick(OnRerollButtonClicked);
            if (availableRoll) rerollButton.UseAuthoredArtwork();

            // The first instant selection may already be open before Start runs.
            if (!IsOpen) ResetUI();
        }
        protected virtual void InitializeContinuePlayingSave()
        {
            if (ContinuePlayingSave == null)
            {
                ContinuePlayingSave =
                    GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            }
        }
        public virtual void Open()
        {
            var selectorAbilities = StageController.AbilitiesManager.GetAbilitiesForSelector();
            if (selectorAbilities.Count == 0)
            {
                gameObject.SetActive(false);
                NotifyClosed();
                return;
            }

            usesRunRollSettings = true;
            gameObject.SetActive(true);
            title.RestoreText();
            showCoroutine = StartCoroutine(ShowCoroutine(selectorAbilities, selectorAbilities[0].Rarity));
        }

        public virtual void Show(AbilityRarity rarity, string titleText, UnityAction onClosed) =>
            Show(rarity, titleText, onClosed, null);

        public virtual void Show(AbilityRarity rarity, string titleText, UnityAction onClosed, UnityAction onDecisionCommitted)
        {
            var selectorAbilities = StageController.AbilitiesManager.GetAbilitiesForSelector(rarity);
            if (selectorAbilities.Count == 0)
            {
                onDecisionCommitted?.Invoke();
                onClosed?.Invoke();
                return;
            }

            usesRunRollSettings = false;
            onChestClosed = onClosed;
            onChestDecisionCommitted = onDecisionCommitted;
            gameObject.SetActive(true);
            title.SetText(titleText);
            showCoroutine = StartCoroutine(ShowCoroutine(selectorAbilities, selectorAbilities[0].Rarity));
        }

        protected virtual void OnXpLevelChanged(int level)
        {
            if (StageController.IsResultFinalized) return;
            pendingLevelUps++;
            OpenNextLevelUp();
        }

        // Closing the selector disables this object and stops its coroutines, so waiting level-ups are counted.
        private void OpenNextLevelUp()
        {
            if (pendingLevelUps == 0 || IsOpen || StageController.IsResultFinalized) return;
            gameObject.SetActive(true);
            if (levelUpCoroutine != null) StopCoroutine(levelUpCoroutine);
            levelUpCoroutine = StartCoroutine(WaitForDrop(OpenLevelUp));
        }

        private void OpenLevelUp()
        {
            if (IsOpen || pendingLevelUps == 0) return;
            pendingLevelUps--;
            Open();
        }

        protected virtual IEnumerator WaitForDrop(UnityAction action)
        {
            if (!StageController.DropManager.AllWaveDropPickedUp())
            {
                yield return new WaitUntil(() => StageController.DropManager.AllWaveDropPickedUp());
            }

            if (StageController.DropManager.HasAliveIndicators)
            {
                yield return new WaitUntil(() => !StageController.DropManager.HasAliveIndicators);
            }

            action?.Invoke();
        }

        public virtual IEnumerator ShowCoroutine(List<AbilityData> abilities, AbilityRarity rarity)
        {
            if (!enableAnimations)
            {
                yield return ShowInstantCoroutine(abilities, rarity);
                yield break;
            }
            IsOpen = true;
            Rarity = rarity;

            StageController.GameScreen.HideSideUI();

            InitAudio();
            ResetUI();

            timeScaleEasingCoroutine = EasingManager.DoTimeScale(0, timescaleStopDuration);

            backgroundAlphaEasingCoroutine =
                backgroundImage.DoAlpha(1, backgroundFadeInDuration)
                .SetUnscaledTime(true);

            title.Show();

            yield return new WaitForSecondsRealtime(slotInitialDelay);

            InitSlots(abilities);
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();
            // DebugSlotsHolder();
            skipButton.gameObject.SetActive(true);

            yield return new WaitForSecondsRealtime(flashInitialDelay);

            rarityAlphaEasingCoroutine =
                rarityCanvasGroup.DoAlpha(1, 0.5f)
                .SetUnscaledTime(true);

            var rarityIndex = (int)rarity;
            for (int i = 0; i <= rarityIndex; i++)
            {
                var data = rarityData[i];

                DoRarityFlash(data);

                if (i != rarityIndex) yield return new WaitForSecondsRealtime(flashStepDelay);
            }

            yield return new WaitForSecondsRealtime(stopScrollingDelay);
            yield return CompleteShowCoroutine();
        }
        protected virtual IEnumerator ShowInstantCoroutine(
            List<AbilityData> abilities,
            AbilityRarity rarity)
        {
            InitializeContinuePlayingSave();
            IsOpen = true;
            Rarity = rarity;

            StageController.GameScreen.HideSideUI();

            ResetUI();

            // Dừng gameplay ngay lập tức
            Time.timeScale = 0f;

            // Hiển thị UI không animation
            backgroundImage.SetAlpha(1f);

            title.Skip();

            InitSlots(abilities);
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();

            // DebugSlotsHolder();

            skipButton.gameObject.SetActive(false);

            // Hiển thị Rarity
            var rarityDataItem = rarityData[(int)rarity];
            InitRarityData(rarityDataItem);

            rarityCanvasGroup.alpha = 1f;
            rarityRect.localScale = Vector3.one;

            // Kích hoạt lựa chọn
            foreach (var slot in slots)
            {
                slot.MainCard.onAbilitySelected += OnAbilitySelected;
                slot.MainCard.EnableButton();
            }

            InitRerollButton();
            // Debug.Log("6 - Before InitNavigation");
            InitNavigation();
            // Debug.Log("7 - After InitNavigation");
            rerollButton.transform.localScale = Vector3.one;
            // Debug.Log("8 - After RerollButton Scale");
            goldIndicator.localScale = Vector3.one;
            // Debug.Log("9 - ShowInstantCoroutine completed");
            rerollButton.ButtonEnabled = false;
            rerollButton.RecalculateVisuals();

            showCoroutine = null;

            yield break;
        }
        protected virtual IEnumerator CompleteShowCoroutine()
        {
            yield return new WaitUntil(CardsInRightOrder);

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.StopScrolling();
            }

            skipButton.gameObject.SetActive(false);

            ambientSoundDelayEasingCoroutine.StopIfExists();
            EasingManager.DoAfter(ambiendSoundEndDelay, StopAmbientSound).SetUnscaledTime(true);

            yield return new WaitUntil(AllCardsEndedAnimations);

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.MainCard.onAbilitySelected += OnAbilitySelected;
                slot.MainCard.EnableButton();
            }

            InitRerollButton();
            InitNavigation();

            rarityScaleEasingCoroutine =
                rarityRect.DoLocalScale(Vector3.one, 0.25f)
                .SetEasing(EasingType.SineInOut)
                .SetUnscaledTime(true);

            showCoroutine = null;

            rerollButton.ButtonEnabled = false;
            rerollButton.transform
                .DoLocalScale(Vector3.one, 0.3f)
                .SetUnscaledTime(true)
                .SetEasing(EasingType.CubicOut)
                .SetOnFinish(() => rerollButton.RecalculateVisuals());

            goldIndicator.transform.DoLocalScale(Vector3.one, 0.3f).SetUnscaledTime(true).SetEasing(EasingType.CubicOut);

            ambientSoundDelayEasingCoroutine.StopIfExists();
            StopAmbientSound();
        }

        protected virtual void OnSkipButtonClicked()
        {
            skipButton.gameObject.SetActive(false);

            DisableCoroutines();

            Time.timeScale = 0f;
            backgroundImage.SetAlpha(1);

            title.Skip();

            var data = rarityData[(int)Rarity];

            InitRarityData(data);

            rarityCanvasGroup.alpha = 1;
            rarityRect.localScale = Vector3.one;

            StartCoroutine(CompleteShowCoroutine());
        }

        protected virtual void OnRerollButtonClicked()
        {
            if (details.IsOpen) return;
            if (rerollButton.WithdrawCost())
            {
                GameController.AudioManager.PlayButtonClick();
                EventSystem.current.SetSelectedGameObject(null);

                var manager = StageController.AbilitiesManager;
                var newAbilities = usesRunRollSettings ? manager.GetRunAbilitiesForSelector(Rarity) :
                    manager.GetAbilitiesForSelector(Rarity);

                if (!enableAnimations)
                {
                    for (int i = 0; i < slots.Count; i++)
                    {
                        var card = slots[i].MainCard;
                        var ability = i < newAbilities.Count ? newAbilities[i] : null;

                        card.ChangeAbilityInstant(ability);
                    }

                    ContinuePlayingSave.RerollsCount++;
                    InitRerollButton();
                    FinishReroll();
                    return;
                }

                // Giữ nguyên luồng animation
                for (int i = 0; i < slots.Count; i++)
                {
                    var card = slots[i].MainCard;
                    var ability = i >= newAbilities.Count ? null : newAbilities[i];

                    card.ChangeAbility(ability, i * 0.3f);
                }

                rerollButton.ButtonEnabled = false;
                rerollButton.transform
                    .DoLocalScale(new Vector3(0, 0.6f, 1f), 0.4f)
                    .SetUnscaledTime(true)
                    .SetEasing(EasingType.CubicIn);

                EasingManager.DoAfter(AllCardsEndedAnimations)
                    .SetOnFinish(FinishReroll)
                    .SetUnscaledTime(true);

                ContinuePlayingSave.RerollsCount++;
            }
        }

        protected virtual void FinishReroll()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].MainCard.EnableButton();
            }

            InitNavigation();
        }

        protected virtual void DisableCoroutines()
        {
            if (showCoroutine != null) StopCoroutine(showCoroutine);

            timeScaleEasingCoroutine.StopIfExists();
            backgroundAlphaEasingCoroutine.StopIfExists();

            rarityAlphaEasingCoroutine.StopIfExists();
            rarityScaleEasingCoroutine.StopIfExists();
        }

        protected virtual void InitSlots(List<AbilityData> abilities)
        {
            details.UpdateStats();
            for (int i = 0; i < abilities.Count; i++)
            {
                var abilityData = abilities[i];

                var slot = slotsPool.GetEntity();

                if (enableAnimations)
                    slot.StartScrolling(abilityData, i);
                else
                    slot.ShowInstant(abilityData, i);

                slots.Add(slot);
            }
        }

        protected virtual void InitRerollButton()
        {
            if (rerollButton.Currency != null)
                rerollButton.Currency.OnAmountChanged -= OnGoldAmountChanged;
            // var currencyId = StageController.StageData.AbilityRerollPrice.CurrencyId;
            // var currency = GameController.CurrenciesManager.GetCurrency(currencyId, true);

            // if (currency == null)
            // {
            //     currency = GameController.CurrenciesManager.GetDefaultCurrency(true);
            // }
            // rerollButton.SetCurrency(currency);

            // var cost = StageController.StageData.AbilityRerollPrice.Amount;
            // for (int i = 0; i < ContinuePlayingSave.RerollsCount; i++)
            // {
            //     cost = Mathf.RoundToInt(cost * StageController.StageData.NextAbilityRerollMultiplier);
            // }

            // rerollButton.SetCost(cost);

            // rerollButton.Currency.OnAmountChanged += OnGoldAmountChanged;

            var currencyId = StageController.StageData.AbilityRerollPrice.CurrencyId;
            var currency = GameController.CurrenciesManager.GetCurrency(currencyId, true);


            if (currency == null)
                currency = GameController.CurrenciesManager.GetDefaultCurrency(true);
            rerollButton.SetCurrency(currency);
            var cost = StageController.StageData.AbilityRerollPrice.Amount;
            // Debug.Log($"Currency property null: {rerollButton.Currency == null}");
            // Debug.Log($"ContinuePlayingSave null: {ContinuePlayingSave == null}");
            // Debug.Log($"RerollsCount: {ContinuePlayingSave.RerollsCount}");
            // Debug.Log($"StageData null: {StageController.StageData == null}");
            // Debug.Log($"Multiplier: {StageController.StageData.NextAbilityRerollMultiplier}");
            for (int i = 0; i < ContinuePlayingSave.RerollsCount; i++)
                cost = Mathf.RoundToInt(cost * StageController.StageData.NextAbilityRerollMultiplier);

            rerollButton.SetCost(cost);
            displayedCost = cost;
            UpdateRerollQuote();

            // Debug.Log($"RerollButton.Currency: {rerollButton.Currency}");

            rerollButton.Currency.OnAmountChanged += OnGoldAmountChanged;
            // Debug.Log("5 - InitRerollButton completed");
        }
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        private void DebugSlotsHolder()
        {
            if (!Debug.isDebugBuild) return;
            RectTransform holder = slotsHolder as RectTransform;

            Canvas canvas = slotsHolder.GetComponentInParent<Canvas>();
            Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;

            CanvasScaler scaler = rootCanvas != null
                ? rootCanvas.GetComponent<CanvasScaler>()
                : null;

            Debug.Log(
                $"SCREEN: {Screen.width}x{Screen.height}" +
                $"\nSAFE AREA: {Screen.safeArea}" +
                $"\nORIENTATION: {Screen.orientation}" +
                $"\nCANVAS MODE: {rootCanvas.renderMode}" +
                $"\nREFERENCE RESOLUTION: {scaler.referenceResolution}" +
                $"\nMATCH: {scaler.matchWidthOrHeight}" +
                $"\nCANVAS SIZE: {rootCanvas.GetComponent<RectTransform>().rect}" +
                $"\nHOLDER ANCHOR MIN: {holder.anchorMin}" +
                $"\nHOLDER ANCHOR MAX: {holder.anchorMax}" +
                $"\nHOLDER PIVOT: {holder.pivot}" +
                $"\nHOLDER ANCHORED POSITION: {holder.anchoredPosition}" +
                $"\nHOLDER WORLD POSITION: {holder.position}"
            );
        }
#endif
        internal void OpenDetails(AbilityCardBehavior target)
        {
            if (!IsOpen || !details.Ready || details.IsOpen || !AllCardsEndedAnimations()
                || !slots.Exists(slot => slot.MainCard == target)) return;

            details.Open(target, MenuLanguage.Text(rarityText.text));
        }

        protected virtual void InitNavigation()
        {
            if (details.IsOpen || slots.Count == 0) return;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];

                var navigation = new Navigation();
                navigation.mode = Navigation.Mode.Explicit;

                if (i != 0)
                {
                    navigation.selectOnLeft = slots[i - 1].MainCard.Selectable;
                }

                if (i != slots.Count - 1)
                {
                    navigation.selectOnRight = slots[i + 1].MainCard.Selectable;
                }

                if (rerollButton.HasEnoughMoney)
                {
                    navigation.selectOnDown = rerollButton.Selectable;
                }

                var info = slot.MainCard.Info;
                if (info && info.gameObject.activeSelf)
                {
                    var infoNavigation = navigation;
                    infoNavigation.selectOnUp = slot.MainCard.Selectable;
                    if (i > 0 && slots[i - 1].MainCard.Preview != null)
                        infoNavigation.selectOnLeft = slots[i - 1].MainCard.Info;
                    if (i + 1 < slots.Count && slots[i + 1].MainCard.Preview != null)
                        infoNavigation.selectOnRight = slots[i + 1].MainCard.Info;
                    info.navigation = infoNavigation;
                    navigation.selectOnDown = info;
                }
                slot.MainCard.Selectable.navigation = navigation;
            }

            var buttonNavigation = new Navigation();
            buttonNavigation.mode = Navigation.Mode.Explicit;
            if (slots.Count > 1)
            {
                buttonNavigation.selectOnUp = slots[1].MainCard.Selectable;
            }
            else
            {
                buttonNavigation.selectOnUp = slots[0].MainCard.Selectable;
            }

            rerollButton.Selectable.navigation = buttonNavigation;

            if (slots.Count > 1)
            {
                EventSystem.current.SetSelectedGameObject(slots[1].MainCard.Selectable.gameObject);
            }
            else
            {
                EventSystem.current.SetSelectedGameObject(slots[0].MainCard.Selectable.gameObject);
            }
        }

        protected virtual void InitRarityData(RarityData data)
        {
            rarityText.text = data.RarityName;
            rarityText.color = data.RarityTextColor;

            rarityBackgroundImage.color = data.RarityBackgroundColor;
            rarityBackgroundImage.rectTransform.sizeDelta = new Vector2(data.RarityBackgroundWidth, rarityBackgroundImage.rectTransform.sizeDelta.y);
        }

        protected virtual void DoRarityFlash(RarityData data)
        {
            slots.ForEach(slot => slot.DoFlash(data.Rarity));

            InitRarityData(data);

            rarityScaleEasingCoroutine =
                rarityRect.DoLocalScale(Vector3.one * rarityFlashScale, rarityScaleInDuration)
                .SetEasingCurve(rarityScaleCurve)
                .SetUnscaledTime(true)
                .SetOnFinish(OnRarityFlashScaleFinished);

            GameController.AudioManager.PlayAudio(rarityJumpSound);
        }

        protected virtual void OnRarityFlashScaleFinished()
        {
            rarityScaleEasingCoroutine =
                rarityRect.DoLocalScale(Vector3.one * rarityAnimationScale, rarityScaleOutDuration)
                .SetEasing(EasingType.SineOut)
                .SetUnscaledTime(true);
        }

        protected virtual void InitAudio()
        {
            GameController.AudioManager.PlayAudio(popupSound);

            ambientSoundDelayEasingCoroutine = EasingManager.DoAfter(ambientSoundStartDelay, () =>
            {
                ambientSoundAudioSource = GameController.AudioManager.PlayAudio(ambientSound);
                if (ambientSoundAudioSource != null)
                {
                    ambientSoundAudioSource.loop = true;
                }
            }).SetUnscaledTime(true);
        }

        protected virtual void StopAmbientSound()
        {
            var source = ambientSoundAudioSource;
            ambientSoundAudioSource = null;
            if (source != null)
            {
                source.DoVolume(0, ambientSoundFadeOutDuration).SetUnscaledTime(true).SetOnFinish(() =>
                {
                    if (source == null) return;
                    source.loop = false;
                    source.Stop();
                });
            }
        }

        protected virtual bool AllCardsEndedAnimations()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var card = slot.MainCard;

                if (card == null) return false;

                if (card.IsAnimationActive) return false;
            }

            return true;
        }

        protected virtual bool CardsInRightOrder()
        {
            for (int i = 0; i < slots.Count - 1; i++)
            {
                if (slots[i + 1].LastCardSpawnTime <= slots[i].LastCardSpawnTime) return false;
            }

            return true;
        }

        protected virtual void OnAbilitySelected(AbilityData abilityData)
        {
            if (details.IsOpen) return;
            if (StageController.AbilitiesManager.IsAbilityAquired(abilityData.AbilityType))
            {
                StageController.AbilitiesManager.IncreaseAbilityLevel(abilityData);
            }
            else
            {
                StageController.AbilitiesManager.AddAbility(abilityData);
            }

            onChestDecisionCommitted?.Invoke();
            onChestDecisionCommitted = null;

            var index = slots.FindIndex(x => x.MainCard.AbilityData.AbilityType == abilityData.AbilityType);
            var card = slots[index];

            slots.RemoveAt(index);
            slots.Insert(0, card);

            var text = StageController.GameScreen.WorldSpaceTextManager.SpawnText(StageController.Player.transform, Vector3.zero, abilityData.Title, WorldSpaceTextType.AbiltiySelect);

            if (text is AbilitySelectedIndicatorBehavior indicator)
            {
                indicator.SetAbilityType(abilityData.AbilityType);
            }

            Hide();
        }

        protected virtual void Hide()
        {
            if (!enableAnimations)
            {
                HideInstant();
                return;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var card = slot.MainCard;
                card.onAbilitySelected -= OnAbilitySelected;
                card.Hide(0.1f * i, (slots.Count - i - 1) * 0.1f);
            }

            title.Hide();

            rarityAlphaEasingCoroutine =
                rarityCanvasGroup.DoAlpha(0, rarityScaleHideDuration)
                .SetDelay(rarityScaleHideDelay)
                .SetUnscaledTime(true);

            backgroundAlphaEasingCoroutine =
                backgroundImage.DoAlpha(0, backgroundFadeHideDuration)
                .SetDelay(backgroundFadeHideDelay)
                .SetUnscaledTime(true)
                .SetOnFinish(OnBackgroundHidden);

            rerollButton.ButtonEnabled = false;
            rerollButton.transform.DoLocalScale(new Vector3(0, 0.6f, 1f), 0.4f).SetUnscaledTime(true).SetEasing(EasingType.CubicIn);

            goldIndicator.transform.DoLocalScale(new Vector3(0, 0.6f, 1f), 0.3f).SetUnscaledTime(true).SetEasing(EasingType.CubicOut);

            StageController.GameScreen.ShowSideUI();

            timeScaleEasingCoroutine =
                EasingManager.DoTimeScale(1, timescaleHideDuration)
                .SetDelay(timescaleHideDelay);

            rerollButton.Currency.OnAmountChanged -= OnGoldAmountChanged;
        }
        protected virtual void HideInstant()
        {
            foreach (var slot in slots)
            {
                slot.MainCard.onAbilitySelected -= OnAbilitySelected;
                slot.MainCard.HideInstant();
                slot.gameObject.SetActive(false);
            }

            slots.Clear();

            if (rerollButton.Currency != null)
                rerollButton.Currency.OnAmountChanged -= OnGoldAmountChanged;

            StageController.GameScreen.ShowSideUI();

            Time.timeScale = 1f;

            IsOpen = false;
            gameObject.SetActive(false);

            NotifyClosed();
        }
        protected virtual void OnBackgroundHidden()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.gameObject.SetActive(false);
            }

            slots.Clear();

            gameObject.SetActive(false);

            IsOpen = false;

            NotifyClosed();
        }

        private void NotifyClosed()
        {
            var chestClosed = onChestClosed;
            onChestClosed = null;
            onChestDecisionCommitted = null;
            chestClosed?.Invoke();
            onClosed?.Invoke();
            OpenNextLevelUp();
        }

        protected virtual void ResetUI()
        {
            gameObject.SetActive(true);

            backgroundImage.SetAlpha(0);

            title.ResetUI();

            rarityCanvasGroup.alpha = 0;

            rerollButton.transform.localScale = new Vector3(0, 0.6f, 1);
            rerollButton.ButtonEnabled = false;

            goldIndicator.transform.localScale = new Vector3(0, 0.6f, 1f);

            skipButton.gameObject.SetActive(false);
        }

        protected virtual void OnEnable()
        {
            GameController.InputManager.onInputChanged += OnInputChanged;
            GameController.InputManager.InputAsset.UI.Submit.performed += GamepadSkipClicked;
            GameController.InputManager.InputAsset.UI.Cancel.performed += GamepadSkipClicked;
        }

        protected virtual void OnDisable()
        {
            details.Hide();
            GameController.InputManager.onInputChanged -= OnInputChanged;

            GameController.InputManager.InputAsset.UI.Submit.performed -= GamepadSkipClicked;
            GameController.InputManager.InputAsset.UI.Cancel.performed -= GamepadSkipClicked;
        }

        public void CancelForResult()
        {
            DisableCoroutines(); StopAllCoroutines(); StopAmbientSound();
            ambientSoundDelayEasingCoroutine.StopIfExists();
            foreach (var slot in slots)
            {
                if (slot.MainCard != null) slot.MainCard.onAbilitySelected -= OnAbilitySelected;
                slot.gameObject.SetActive(false);
            }
            slots.Clear();
            if (rerollButton.Currency != null) rerollButton.Currency.OnAmountChanged -= OnGoldAmountChanged;
            onChestClosed = null;
            onChestDecisionCommitted = null;
            pendingLevelUps = 0;
            onClosed = null; IsOpen = false; gameObject.SetActive(false);
        }

        protected virtual void OnGoldAmountChanged(CurrencySave currency)
        {
            UpdateRerollQuote();
            EasingManager.DoNextFrame(() => {
                if (this && IsOpen && isActiveAndEnabled && slots.Count > 0 && AllCardsEndedAnimations())
                    InitNavigation();
            });
        }

        private void UpdateRerollQuote()
        {
            if (!availableRoll || !lockedRoll || rerollButton.Currency == null) return;
            int shortfall = Mathf.Max(0, displayedCost - rerollButton.Currency.Amount);
            availableRoll.SetActive(shortfall == 0);
            lockedRoll.SetActive(shortfall > 0);
            availablePrice.text = lockedPrice.text = displayedCost.ToString("N0");
            missingGold.text = MenuLanguage.Code == "vi" ? $"Thiếu {shortfall:N0} vàng" :
                string.Format(MenuLanguage.Text("Need {0} more gold"), shortfall.ToString("N0"));
        }

        protected virtual void GamepadSkipClicked(UnityEngine.InputSystem.InputAction.CallbackContext obj)
        {
            if (details.IsOpen)
            {
                if (obj.action == GameController.InputManager.InputAsset.UI.Cancel) details.Hide(true);
                return;
            }
            if (skipButton.gameObject.activeSelf)
            {
                OnSkipButtonClicked();
            }
        }

        protected virtual void OnInputChanged(Input.InputType prevInput, Input.InputType newInput)
        {
            if (details.IsOpen)
            {
                details.Focus();
                return;
            }
            if (newInput == Input.InputType.Gamepad)
            {
                if (slots.Count > 0 && AllCardsEndedAnimations())
                {
                    if (slots.Count > 1)
                    {
                        EventSystem.current.SetSelectedGameObject(slots[1].MainCard.Selectable.gameObject);
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(slots[0].MainCard.Selectable.gameObject);
                    }
                }
            }
        }

        protected virtual void OnDestroy()
        {
            StageController.ExperienceManager.onXpLevelChanged -= OnXpLevelChanged;
        }

        [System.Serializable]
        protected class RarityData
        {
            [SerializeField] protected AbilityRarity rarity;
            [SerializeField] protected string rarityName;
            [SerializeField] protected Color rarityTextColor;
            [SerializeField] protected Color rarityBackgroundColor;
            [SerializeField] protected float rarityBackgroundWidth;

            public AbilityRarity Rarity => rarity;
            public string RarityName => rarityName;

            public Color RarityTextColor => rarityTextColor;
            public Color RarityBackgroundColor => rarityBackgroundColor;
            public float RarityBackgroundWidth => rarityBackgroundWidth;
        }
    }
}
