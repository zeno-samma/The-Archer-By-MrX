using MrX.Abilities;
using MrX.Abilities.UI;
using MrX.Easing;
using MrX.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public class EvilChestUI : MonoBehaviour
    {
        [SerializeField] protected Canvas canvas;
        [SerializeField] protected Image backgroundImage;

        [Header("Title")]
        [SerializeField] protected AnimatedTitleUI title;

        [Header("Ability")]
        [SerializeField] protected AbilityCardBehavior abilityCard;

        [Header("Description")]
        [SerializeField] protected TMP_Text descriptionText;
        [SerializeField] protected string descriptionTextFormat = "Take your reward but <color=#FA5152F)>lose</color> {0} hp";
        [SerializeField, Range(0, 1)] protected float maxHPLossProportion = 0.2f;

        [Header("Buttons")]
        [SerializeField] protected Button acceptButton;
        [SerializeField] protected Button rejectButton;

        [Header("Timings")]
        [SerializeField] protected float timescaleStopDuration = 0.25f;
        [SerializeField] protected float backgroundFadeInDuration = 0.25f;

        [Space]
        [SerializeField] protected float backgroundFadeHideDelay = 0.8f;
        [SerializeField] protected float backgroundFadeHideDuration = 0.3f;

        [SerializeField] protected float timescaleHideDuration = 0.25f;
        [SerializeField] protected float timescaleHideDelay = 0.8f;

        protected Vector2 titleLinePosition;

        protected UnityAction onClosed;
        private UnityAction onDecisionCommitted;
        private bool decisionCommitted;

        protected AbilityData abilityData;
        private int currentHealthCost;

        public bool IsOpen { get; protected set; } = false;

        protected virtual void Awake()
        {
            acceptButton.onClick.AddListener(OnAcceptButtonClicked);
            rejectButton.onClick.AddListener(OnRejectButtonClicked);
        }

        public virtual void Show(AbilityData abilityData, UnityAction onClosed) =>
            Show(abilityData, onClosed, null);

        public virtual void Show(AbilityData abilityData, UnityAction onClosed, UnityAction onDecisionCommitted)
        {
            this.onClosed = onClosed;
            this.onDecisionCommitted = onDecisionCommitted;
            decisionCommitted = false;
            this.abilityData = abilityData;
            ResetUI();

            EasingManager.DoFloat(1, 0, timescaleStopDuration, SetTimeScale)
                .SetUnscaledTime(true);
            backgroundImage.DoAlpha(1, backgroundFadeInDuration)
                .SetUnscaledTime(true);

            title.Show();

            abilityCard.ShowHidden(0, false);
            abilityCard.CanvasGroup.DoAlpha(1, 0.2f).SetUnscaledTime(true);

            abilityCard.Init(abilityData, 0.5f);

            descriptionText.DoAlpha(1, 0.3f)
                .SetDelay(0.2f)
                .SetUnscaledTime(true);

            acceptButton.transform.DoLocalScale(Vector3.one, 0.3f)
                .SetDelay(0.6f)
                .SetUnscaledTime(true)
                .SetEasing(EasingType.SineOut)
                .SetOnFinish(() => acceptButton.enabled = true);

            rejectButton.transform.DoLocalScale(Vector3.one, 0.3f)
                .SetDelay(0.7f)
                .SetUnscaledTime(true)
                .SetEasing(EasingType.SineOut)
                .SetOnFinish(() =>
                {
                    rejectButton.enabled = true;
                    abilityCard.EnableButton();

                    if (GameController.InputManager.ActiveInput == Input.InputType.Gamepad)
                    {
                        SelectAvailableButton();
                    }
                });

            IsOpen = true;
        }

        protected virtual void Hide()
        {
            abilityCard.Hide(0, 0.3f);

            title.Hide();

            backgroundImage.DoAlpha(0, backgroundFadeHideDuration)
                .SetDelay(backgroundFadeHideDelay)
                .SetUnscaledTime(true)
                .SetOnFinish(OnBackgroundHidden);

            EasingManager.DoFloat(0, 1, timescaleHideDuration, SetTimeScale)
                .SetDelay(timescaleHideDelay)
                .SetUnscaledTime(true);

            acceptButton.transform.DoLocalScale(Vector3.zero, 0.3f)
                .SetDelay(0.0f)
                .SetUnscaledTime(true)
                .SetEasing(EasingType.SineIn);

            rejectButton.transform.DoLocalScale(Vector3.zero, 0.3f)
                .SetDelay(0.1f)
                .SetUnscaledTime(true)
                .SetEasing(EasingType.SineIn);

            descriptionText.DoAlpha(0, 0.3f)
                .SetUnscaledTime(true);

            acceptButton.enabled = false;
            rejectButton.enabled = false;
        }

        protected virtual void ResetUI()
        {
            gameObject.SetActive(true);
            abilityCard.gameObject.SetActive(true);
            backgroundImage.SetAlpha(0);

            title.ResetUI();

            descriptionText.alpha = 0;
            var player = StageController.Player;
            float proportion = StageController.StageData.EvilChestCurrentHpCost;
            currentHealthCost = proportion > 0f ? Mathf.CeilToInt(player.MaxHP * proportion) : 0;
            acceptButton.interactable = currentHealthCost == 0 || player.HP > currentHealthCost;
            descriptionText.text = currentHealthCost > 0
                ? (acceptButton.interactable
                    ? $"Take the ability and lose {currentHealthCost} current HP."
                    : $"You need more than {currentHealthCost} HP to take this ability.")
                : string.Format(descriptionTextFormat, Mathf.RoundToInt(player.MaxHP * maxHPLossProportion));

            acceptButton.transform.localScale = Vector3.zero;
            rejectButton.transform.localScale = Vector3.zero;

            acceptButton.enabled = false;
            rejectButton.enabled = false;
        }

        protected virtual void SetTimeScale(float value)
        {
            if (StageController.IsResultFinalized) return;
            if (value < 0) value = 0;
            Time.timeScale = value;
        }

        protected virtual void OnBackgroundHidden()
        {
            gameObject.SetActive(false);

            IsOpen = false;
            var close = onClosed;
            onClosed = null;
            onDecisionCommitted = null;
            close?.Invoke();
        }

        protected virtual void OnAcceptButtonClicked()
        {
            if (!IsOpen || decisionCommitted || !acceptButton.isActiveAndEnabled || !acceptButton.IsInteractable()) return;
            if (currentHealthCost > 0 && !StageController.Player.TryPayHealthCost(currentHealthCost)) return;
            decisionCommitted = true;

            GameController.AudioManager.PlayButtonClick();

            if (StageController.AbilitiesManager.IsAbilityAquired(abilityData.AbilityType))
            {
                StageController.AbilitiesManager.IncreaseAbilityLevel(abilityData);
            }
            else
            {
                StageController.AbilitiesManager.AddAbility(abilityData);
            }

            if (currentHealthCost == 0)
            {
                StageController.Player.ApplyEvilChestMaxHpPenalty(maxHPLossProportion);
            }

            onDecisionCommitted?.Invoke();
            Hide();
        }

        protected virtual void OnRejectButtonClicked()
        {
            if (!IsOpen || decisionCommitted || !rejectButton.isActiveAndEnabled || !rejectButton.IsInteractable()) return;
            decisionCommitted = true;
            GameController.AudioManager.PlayButtonClick();

            onDecisionCommitted?.Invoke();
            Hide();
        }

        protected virtual void OnEnable()
        {
            GameController.InputManager.onInputChanged += OnInputChanged;
        }

        protected virtual void OnDisable()
        {
            GameController.InputManager.onInputChanged -= OnInputChanged;
        }

        protected virtual void OnInputChanged(Input.InputType prevInput, Input.InputType newInput)
        {
            if (newInput == Input.InputType.Gamepad)
            {
                SelectAvailableButton();
            }
        }

        private void SelectAvailableButton()
        {
            EventSystem.current.SetSelectedGameObject(acceptButton.IsInteractable() ? acceptButton.gameObject : rejectButton.gameObject);
        }
    }
}
