using MrX.Easing;
using MrX.Extensions;
using MrX.Input;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    public class MainMenuSettingsPopup : MonoBehaviour
    {
        [SerializeField] protected Canvas canvas;
        [SerializeField] protected Image backgroundImage;
        [SerializeField] protected RectTransform panelRect;

        [Space]
        [SerializeField] protected ToggleBehavior soundToggle;
        [SerializeField] protected ToggleBehavior musicToggle;
        [SerializeField] protected ToggleBehavior vibrationToggle;
        [SerializeField] private ToggleBehavior graphicsToggle;

        [Space]
        [SerializeField] protected Button closeButton;
        [SerializeField] protected Button quitButton;
        [SerializeField] private PrivacySettingsPanel privacy;

        [Header("Gift Code")]
        [SerializeField] private Button giftCodeButton;
        [SerializeField] private GiftCodePanel giftCodes;

        [Header("Reset Data")]
        [SerializeField] private Button resetDataButton;
        [SerializeField] private CanvasGroup settingsControls;
        [SerializeField] private GameObject resetConfirmation;
        [SerializeField] private Button cancelResetButton;
        [SerializeField] private Button confirmResetButton;
        [SerializeField] private GameObject resetWarning;
        [SerializeField] private GameObject resetError;

        private bool ResetOpen => resetConfirmation && resetConfirmation.activeSelf;
        private bool resetCommitted;
        private IInputManager subscribedInput;

        public UnityAction onPopupClosed;

        protected virtual void Start()
        {
            BindInput();
            soundToggle.SetToggleWithoutNotify(GameController.AudioManager.SoundVolume > 0.1f);
            musicToggle.SetToggleWithoutNotify(GameController.AudioManager.MusicVolume > 0.1f);
            vibrationToggle.SetToggleWithoutNotify(GameController.VibrationManager.IsVibrationEnabled);
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);

            backgroundImage.SetAlpha(0);
            backgroundImage.DoAlpha(1, 0.3f);

            panelRect.localScale = new Vector3(0, 1, 1);
            panelRect.DoLocalScale(Vector3.one, 0.3f).SetDelay(0.1f).SetEasing(EasingType.CubicOut);

            closeButton.enabled = false;
            quitButton.enabled = false;

            closeButton.transform.localScale = Vector3.zero;
            closeButton.transform.DoLocalScale(Vector3.one, 0.3f).SetDelay(0.2f).SetEasing(EasingType.CubicOut).SetOnFinish(() =>
            {
                closeButton.enabled = true;
                quitButton.enabled = true;
            });

            EventSystem.current.SetSelectedGameObject(soundToggle.gameObject);
        }

        public virtual void Hide()
        {
            closeButton.enabled = false;
            quitButton.enabled = false;

            closeButton.transform.DoLocalScale(Vector3.zero, 0.3f).SetEasing(EasingType.CubicIn);

            panelRect.DoLocalScale(new Vector3(0, 1, 1), 0.3f).SetEasing(EasingType.CubicIn).SetDelay(0.1f);

            backgroundImage.DoAlpha(0, 0.3f).SetDelay(0.2f).SetOnFinish(() =>
            {
                gameObject.SetActive(false);
                onPopupClosed?.Invoke();
            });
        }

        protected virtual void OnEnable()
        {
            soundToggle.onChanged += OnSoundToggleChanged;
            musicToggle.onChanged += OnMusicToggleChanged;
            vibrationToggle.onChanged += OnVibrationToggleChanged;

            closeButton.onClick.AddListener(OnCloseButtonClicked);
            quitButton.onClick.AddListener(OnQuitButtonClicked);
            if (resetDataButton)
            {
                resetDataButton.onClick.AddListener(OpenReset);
                cancelResetButton.onClick.AddListener(CancelReset);
                confirmResetButton.onClick.AddListener(ConfirmReset);
            }
            if (giftCodeButton)
            {
                giftCodeButton.gameObject.SetActive(GiftCodes.GiftCodeRedeemer.IsOpen);
                giftCodeButton.onClick.AddListener(OpenGiftCodes);
            }
            if (graphicsToggle != null)
            {
                graphicsToggle.SetToggleWithoutNotify(GraphicsEffectsSettings.ReduceEffects);
                graphicsToggle.onChanged += GraphicsEffectsSettings.SetReduceEffects;
            }

            BindInput();
        }

        private void BindInput()
        {
            // OnEnable can precede input registration when the Editor reloads scripts.
            var input = GameController.InputManager;
            if (subscribedInput != null || input?.InputAsset == null) return;

            subscribedInput = input;
            subscribedInput.onInputChanged += OnInputChanged;
            subscribedInput.InputAsset.UI.Cancel.performed += OnCancelButtonPressed;
        }

        private void OnInputChanged(InputType prevInput, InputType newInput)
        {
            if (newInput == InputType.Gamepad && ResetOpen)
            {
                if (!resetCommitted) cancelResetButton.Select();
                return;
            }
            if (giftCodes && giftCodes.IsShowing) return;
            if (newInput == InputType.Gamepad && (privacy == null || !privacy.Reading))
            {
                EventSystem.current.SetSelectedGameObject(musicToggle.gameObject);
            }
        }

        protected virtual void OnCancelButtonPressed(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            OnCloseButtonClicked();
        }

        protected virtual void OnDisable()
        {
            soundToggle.onChanged -= OnSoundToggleChanged;
            musicToggle.onChanged -= OnMusicToggleChanged;
            vibrationToggle.onChanged -= OnVibrationToggleChanged;

            closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            quitButton.onClick.RemoveListener(OnQuitButtonClicked);
            if (resetDataButton)
            {
                resetDataButton.onClick.RemoveListener(OpenReset);
                cancelResetButton.onClick.RemoveListener(CancelReset);
                confirmResetButton.onClick.RemoveListener(ConfirmReset);
                if (ResetOpen && !resetCommitted) SetResetOpen(false);
            }
            if (giftCodeButton)
            {
                giftCodeButton.onClick.RemoveListener(OpenGiftCodes);
                if (giftCodes.IsShowing) giftCodes.gameObject.SetActive(false);
            }
            if (graphicsToggle != null)
                graphicsToggle.onChanged -= GraphicsEffectsSettings.SetReduceEffects;

            if (subscribedInput != null)
            {
                subscribedInput.onInputChanged -= OnInputChanged;
                subscribedInput.InputAsset.UI.Cancel.performed -= OnCancelButtonPressed;
                subscribedInput = null;
            }
        }

        protected virtual void OnSoundToggleChanged(bool value)
        {
            GameController.AudioManager.SoundVolume = value ? 1 : 0;
        }

        protected virtual void OnMusicToggleChanged(bool value)
        {
            GameController.AudioManager.MusicVolume = value ? 1 : 0;
        }

        protected virtual void OnVibrationToggleChanged(bool value)
        {
            GameController.VibrationManager.IsVibrationEnabled = value;
        }

        private void OpenGiftCodes()
        {
            if (ResetOpen || !quitButton.enabled || (privacy && privacy.Reading) || GameController.IsChangingScene) return;
            GameController.AudioManager.PlayButtonClick();
            settingsControls.interactable = settingsControls.blocksRaycasts = false;
            giftCodes.Open(() =>
            {
                settingsControls.interactable = settingsControls.blocksRaycasts = true;
                if (isActiveAndEnabled) giftCodeButton.Select();
            });
        }

        protected virtual void OnCloseButtonClicked()
        {
            if (giftCodes && giftCodes.IsShowing)
            {
                giftCodes.Close();
                return;
            }
            GameController.AudioManager.PlayButtonClick();

            if (ResetOpen)
            {
                CancelReset();
                return;
            }
            if (privacy != null && privacy.Reading)
            {
                privacy.Close();
                return;
            }
            Hide();
        }

        private void SetResetOpen(bool open)
        {
            settingsControls.interactable = settingsControls.blocksRaycasts = !open;
            resetConfirmation.SetActive(open);
        }

        private void OpenReset()
        {
            if (ResetOpen || !quitButton.enabled || (privacy && privacy.Reading) ||
                GameController.IsChangingScene) return;

            bool ready = !Rewards.AdPrivacy.Busy &&
                GameController.SaveManager is Save.SaveManager saves && saves.CanResetLocalProfile;
            resetWarning.SetActive(ready);
            resetError.SetActive(!ready);
            confirmResetButton.interactable = ready;
            SetResetOpen(true);
            cancelResetButton.Select();
        }

        private void CancelReset()
        {
            if (!ResetOpen || resetCommitted) return;
            SetResetOpen(false);
            resetDataButton.Select();
        }

        private void ConfirmReset()
        {
            if (!ResetOpen || resetCommitted || !confirmResetButton.IsInteractable()) return;
            confirmResetButton.interactable = false;
            if (GameController.IsChangingScene || Rewards.AdPrivacy.Busy ||
                !(GameController.SaveManager is Save.SaveManager saves) || !saves.TryResetPlayerProgress())
            {
                resetWarning.SetActive(false);
                resetError.SetActive(true);
                cancelResetButton.Select();
                return;
            }

            // The persistent managers still hold the previous profile until a fresh launch.
            resetCommitted = true;
            cancelResetButton.interactable = false;
            ExitGame();
        }

        protected virtual void OnQuitButtonClicked()
        {
            if (!ResetOpen) ExitGame();
        }

        private static void ExitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
