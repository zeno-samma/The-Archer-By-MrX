using MrX.Easing;
using MrX.Input;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX
{
    public class ContinuePlayingPopup : MonoBehaviour
    {
        [SerializeField] protected RectTransform panelRect;
        [SerializeField] protected RectTransform titleRect;
        [SerializeField] protected Image backgroundImage;

        [Space]
        [SerializeField] protected Button yesButton;
        [SerializeField] protected Button noButton;

        [Header("Saved journey")]
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text location;
        [SerializeField] private Image landscape;
        [SerializeField] private Sprite[] chapterBanners = System.Array.Empty<Sprite>();

        protected ContinuePlayingSave ContinuePlayingSave { get; set; }
        private StageDatabase stageDatabase;

        public bool IsOpen { get; protected set; }
        public UnityAction onPopupClosed;

        protected virtual void Start()
        {
            ContinuePlayingSave ??= GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
        }

        public virtual void Show()
        {
            // Show can run before Start on this initially inactive popup.
            ContinuePlayingSave ??= GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            BindCheckpoint();
            gameObject.SetActive(true);

            EventSystem.current.SetSelectedGameObject(yesButton.interactable ? yesButton.gameObject : noButton.gameObject);

            IsOpen = true;
        }

        private void BindCheckpoint()
        {
            // The mobile preview has chapter art. Other menu variants can keep their own layout.
            if (!stageName || !location || !stageDatabase) return;
            var run = ContinuePlayingSave;
            if (run.HP <= 0f || float.IsNaN(run.HP) || float.IsInfinity(run.HP) ||
                !stageDatabase.TryGetResumeLayout(run, out int index, out var layout))
            {
                stageName.text = "Checkpoint unavailable";
                location.text = "End this run to collect your loot.";
                if (landscape) landscape.gameObject.SetActive(false);
                // ResumeRun would settle an invalid checkpoint instead of loading it.
                yesButton.interactable = false;
                return;
            }

            // The registered stage supplies the chapter name and number. Saved layouts
            // can predate the current room count, especially for mixed Nightmare runs.
            var stage = stageDatabase.GetStageData(index);
            var code = stage.CampaignNumber > 0 ? stage.GetCampaignCode(run.Difficulty) : (index + 1).ToString();
            int total = run.NightmareRooms?.Count ?? layout.RoomsCount;
            stageName.text = stage.StageName;
            location.text = $"Stage {code} · Room {run.ActiveRoomId + 1}/{total}";
            if (landscape)
            {
                int art = stage.CampaignNumber - 1;
                var banner = art >= 0 && art < chapterBanners.Length ? chapterBanners[art] : null;
                landscape.gameObject.SetActive(banner != null);
                if (banner) landscape.sprite = banner;
            }
        }

        internal void Show(StageDatabase database)
        {
            stageDatabase = database;
            Show();
        }

        public virtual void Hide()
        {
            yesButton.enabled = false;
            noButton.enabled = false;

            panelRect.DoLocalScale(new Vector3(0, 1, 1), 0.3f).SetEasing(EasingType.CubicIn);
            titleRect.DoLocalScale(new Vector3(0, 1, 1), 0.3f).SetEasing(EasingType.CubicIn).SetDelay(0.1f);
            backgroundImage.DoAlpha(0, 0.3f).SetDelay(0.2f).SetOnFinish(OnPopupHidden);
        }

        protected virtual void OnPopupHidden()
        {
            gameObject.SetActive(false);

            IsOpen = false;

            onPopupClosed?.Invoke();
        }

        protected virtual void OnEnable()
        {
            yesButton.onClick.AddListener(OnYesButtonClicked);
            noButton.onClick.AddListener(OnNoButtonClicked);

            GameController.InputManager.onInputChanged += OnInputChanged;
        }

        private void OnInputChanged(InputType prevInput, InputType newInput)
        {
            if (newInput == InputType.Gamepad)
            {
                EventSystem.current.SetSelectedGameObject(yesButton.interactable ? yesButton.gameObject : noButton.gameObject);
            }
        }

        protected virtual void OnDisable()
        {
            yesButton.onClick.RemoveListener(OnYesButtonClicked);
            noButton.onClick.RemoveListener(OnNoButtonClicked);

            GameController.InputManager.onInputChanged -= OnInputChanged;
        }

        protected virtual void OnYesButtonClicked()
        {
            GameController.AudioManager.PlayButtonClick();
            if (!GameController.ArmoryManager.HasEquippedWeapon)
            {
                Hide();
                return;
            }

            GameController.ResumeRun(stageDatabase);
            if (!ContinuePlayingSave.HasUnfinishedStageData) Hide();
        }

        protected virtual void OnNoButtonClicked()
        {
            if (!ContinuePlayingSave.HasUnfinishedStageData) return;
            GameController.DiscardUnfinishedRun(ContinuePlayingSave);

            GameController.AudioManager.PlayButtonClick();

            Hide();
        }
    }
}
