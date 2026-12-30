using System.Collections;
using MrX.Easing;
using MrX.Input;
using MrX.Localization;
using MrX.UI.Armory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace MrX.UI
{
    public class MainMenuStagesPageBehavior : MainMenuPageBehavior
    {
        [Space]
        [SerializeField] protected StageDatabase stageDatabase;
        [SerializeField] protected ArmoryHeroPanel heroPanel;
        private StageCharacterHud stageCharacterHud;
        [SerializeField] protected ArmoryTabsPanel tabsPanel;
        [SerializeField] protected ItemsGridBehavior itemsGrid;
        [SerializeField] protected HeroesGridBehavior heroesGrid;
        [SerializeField] protected ArmoryTabBehavior itemsTab;
        [SerializeField] protected ArmoryTabBehavior heroesTab;

        public StageDatabase StageDatabase => stageDatabase;

        [Header("Stage Data")]
        [SerializeField] protected MainMenuStageSelector stageSelector;
        [SerializeField] private Button quickSelectButton;
        [SerializeField] private StageQuickSelectPopup quickSelectPopup;
        [SerializeField] private GameObject difficultySelector;
        [SerializeField] private Button difficultyPicker;
        [SerializeField] private TMP_Text difficultyPickerLabel;
        [SerializeField] private GameObject difficultyOptions;
        [SerializeField] private Button[] difficultyButtons;
        [SerializeField] private TMP_Text[] difficultyLabels;
        [SerializeField] private GameObject nightmareRecord;
        [SerializeField] private TMP_Text nightmareRecordLabel;
        [SerializeField] private TMP_Text nightmareRecordKillsLabel;
        private StageDifficulty selectedDifficulty;
        private StageDifficulty? nextEntryDifficulty;
        internal StageDifficulty SelectedDifficulty => selectedDifficulty;
        internal bool CanNavigateEntries => GameController.MainMenuScreenBehavior is { IsDockEnabled: true } screen &&
            screen.CurrentPage == this && !ContinuePlayingSave.HasUnfinishedStageData;
        [SerializeField] private Color selectedDifficultyColor = new Color(0.19f, 0.35f, 0.49f);
        [SerializeField] private Color difficultyOptionColor = new Color(0.09f, 0.18f, 0.28f);
        [FormerlySerializedAs("lockedChestColor")]
        [SerializeField] private Color lockedDifficultyLabelColor = new Color(0.46f, 0.50f, 0.58f);

        [Header("Stage Reward Chests")]
        [SerializeField] private Button starRewardButton;
        [SerializeField] private Image starRewardIcon;
        [SerializeField] private TMP_Text starRewardCaption;
        [SerializeField] private GameObject starRewardReadyIndicator;
        [SerializeField] private RewardChestIcons[] starRewardChestIcons;
        [SerializeField] private Sprite nightmareBossLootChestIcon;
        [SerializeField] private GameObject starRewardPopup;
        [SerializeField] private TMP_Text starRewardTitle;
        [SerializeField] private TMP_Text starRewardRequirement;
        [Tooltip("Amount labels for hero cards, gold, gems, and socket hammers, in that order. Each label is a direct child of its tile.")]
        [SerializeField] private TMP_Text[] starRewardAmounts;
        [SerializeField] private TMP_Text starRewardStatus;
        [SerializeField] private Button starRewardClaim;
        [SerializeField] private TMP_Text starRewardClaimLabel;
        [SerializeField] private Button starRewardClose;
        private StageDifficulty openStarDifficulty;
        private int openStarNumber;

        [Header("Boss Loot Preview")]
        [SerializeField] private Button bossLootButton;
        [SerializeField] private StageBossLootPopup bossLootPopup;
        [SerializeField] private GameObject bossLootNotice;
        [SerializeField, Min(0.25f)] private float bossLootBlinkInterval = 0.45f;
        private Coroutine bossLootBlink;
        private Button bossLootReturnButton;

        [System.Serializable]
        private struct RewardChestIcons
        {
            public Sprite closed;
            public Sprite opened;
        }

        [Header("Buttons")]
        [SerializeField] protected Button playButton;
        [SerializeField] private GameObject playButtonLabel;
        [SerializeField] private TMP_Text stageLockText;
        [SerializeField] protected RectTransform playButtonShineLine;
        [SerializeField] protected Sprite playButtonEnabledSprite;
        [SerializeField] protected Sprite playButtonDisabledSprite;

        [Space]
        [SerializeField] protected CostButtonBehavior purchaseButton;

        [Space]
        [SerializeField] protected Button settingsButton;
        // [SerializeField] protected GameObject settingsGamepadIndicator;

        [Space]
        [SerializeField] protected Button infoButton;
        [SerializeField] protected GameObject infoGamepadIndicator;

        [Space]
        [SerializeField] protected TMP_Text attemptsText;
        [SerializeField] protected string attemptsFormat = "Attempts Made {0}";

        public StageSave StageSave { get; protected set; }
        public ContinuePlayingSave ContinuePlayingSave { get; protected set; }

        protected PurchasedCondition PurchaseCondition { get; set; }

        protected override void Start()// bắt đầu khi trang được hiển thị
        {

            base.Start();

            InitSaves();

            CheckFirstStageUnlockStatus();
            int initialStageIndex = StageDifficultyTrial.GetInitialStageIndex(stageDatabase, StageSave);
            TryUnlockStages();

            StageSave.onSelectedStageChanged += InitStage;

            if (!ContinuePlayingSave.HasUnfinishedStageData)
            {
                if (StageDifficultyTrial.IsActive)
                    StageSave.SetSelectedStageId(initialStageIndex);
                else
                    SelectHighestUnlockedEntry();
            }

            CheckContinuePlayingPopup();
            ApplyNightmareSelection();

            OnMoveCenterFinished();

            stageSelector.Init(this);

            AddListenersToButtons();
            // heroPanel.gameObject.SetActive(false);
        }

        protected virtual void InitSaves()
        {
            StageSave = GameController.SaveManager.GetSave<StageSave>("Stage");
            ContinuePlayingSave = GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing");
            if (ContinuePlayingSave.IsTowerRun)
            {
                if (ContinuePlayingSave.HasUnfinishedStageData) GameController.DiscardUnfinishedRun(ContinuePlayingSave);
                else ContinuePlayingSave.Disable();
            }
            // Legacy checkpoints stored their stage in the menu selection.
            if (string.IsNullOrEmpty(ContinuePlayingSave.StageContentId) &&
                StageDatabase.TryGetResumeLayout(ContinuePlayingSave, out int stageIndex, out _, StageSave.SelectedStageId))
                ContinuePlayingSave.RememberStage(StageDatabase.GetStageData(stageIndex).StageId);
        }

        protected virtual void AddListenersToButtons()
        {
            settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            playButton.onClick.AddListener(OnPlayerButtonClicked);
            if (difficultyPicker != null)
                difficultyPicker.onClick.AddListener(ToggleDifficultyOptions);

            if (quickSelectButton != null && quickSelectPopup != null)
            {
                quickSelectButton.onClick.AddListener(OpenQuickSelect);
                quickSelectPopup.Closed += CloseQuickSelect;
                quickSelectPopup.EntrySelected += SelectQuickEntry;
            }

            if (starRewardPopup != null && starRewardButton != null)
            {
                starRewardButton.onClick.AddListener(OpenStarReward);
                starRewardClaim.onClick.AddListener(ClaimStarReward);
                starRewardClose.onClick.AddListener(CloseStarReward);
            }

            if (bossLootButton != null && bossLootPopup != null)
            {
                bossLootButton.onClick.AddListener(OpenBossLoot);
                bossLootPopup.CloseRequested += OnBossLootCloseRequested;
            }

            if (purchaseButton != null)
            {
                purchaseButton.SetOnClick(OnPurchaseButtonClicked);
            }

            if (infoButton != null)
            {
                infoButton.onClick.AddListener(OnInfoButtonClicked);
            }
        }

        protected virtual void CheckContinuePlayingPopup()
        {
            if (!ContinuePlayingSave.HasUnfinishedStageData || ContinuePlayingSave.HP <= 0)
            {
                if (ContinuePlayingSave.HasUnfinishedStageData)
                    StageSave.SetSelectedStageId(0);

                SubscribeToInputEvents();
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
            }
            else
            {
                if (stageDatabase.TryGetResumeLayout(ContinuePlayingSave, out int index, out _))
                    SelectStageEntry(index, ContinuePlayingSave.Difficulty);
                else
                    StageSave.SetSelectedStageId(0);
                GameController.MainMenuScreenBehavior.ContinuePlayingPopup.Show(stageDatabase);
                GameController.MainMenuScreenBehavior.ContinuePlayingPopup.onPopupClosed += OnContinuePlayingPopupClosed;

                GameController.MainMenuScreenBehavior.DisableDock();
            }
        }

        protected virtual void CheckFirstStageUnlockStatus()
        {
            var firstStage = StageDatabase.GetStageData(0);

            if (!StageSave.IsCampaignStageUnlocked(firstStage))
            {
                StageSave.UnlockStage(firstStage);
            }
        }

        protected virtual int GetLastUnlockedStageId()
        {
            int highestCampaignNumber = 0;
            int highestCampaignIndex = -1;
            int lastUnlockedIndex = -1;
            for (int i = StageDatabase.StagesAmount - 1; i >= 0; i--)
            {
                var stageData = StageDatabase.GetStageData(i);
                if (!StageSave.CanPlayDifficulty(stageData, StageDifficulty.Basic)) continue;

                if (lastUnlockedIndex < 0) lastUnlockedIndex = i;
                if (stageData.CampaignNumber <= highestCampaignNumber) continue;

                highestCampaignNumber = stageData.CampaignNumber;
                highestCampaignIndex = i;
            }

            return highestCampaignIndex >= 0 ? highestCampaignIndex : Mathf.Max(0, lastUnlockedIndex);
        }

        private void SelectHighestUnlockedEntry()
        {
            int index = GetLastUnlockedStageId();
            var stage = stageDatabase.GetStageData(index);
            if (stage == null || stage.CampaignNumber <= 0)
            {
                StageSave.SetSelectedStageId(index);
                return;
            }

            var difficulty = StageDifficulty.Nightmare;
            while (difficulty > StageDifficulty.Basic && !StageSave.CanPlayDifficulty(stage, difficulty))
                difficulty--;

            SelectStageEntry(index, difficulty);
        }

        protected virtual void TryUnlockStages()
        {
            var unlocked = false;

            for (int i = 1; i < StageDatabase.StagesAmount; i++)
            {
                var stageData = StageDatabase.GetStageData(i);

                if (CheckStageUnlockStatus(stageData, i))
                {
                    unlocked = true;
                }
            }

            // Unlocking a stage might have fulfilled a condition for other stage
            if (unlocked) TryUnlockStages();
        }

        protected virtual bool CheckStageUnlockStatus(StageData stageData, int stageIndex)
        {
            if (StageSave.IsCampaignStageUnlocked(stageData)) return false;

            if (stageData.UsesDifficulties)
            {
                var gate = stageData.GetDifficultyUnlock(stageIndex);
                if (gate == null || !gate.IsMet(stageDatabase, stageIndex, StageSave)) return false;
                StageSave.UnlockStage(stageData);
                return true;
            }

            bool hasRegularCondition = false;
            foreach (var condition in stageData.UnlockConditions)
            {
                if (condition == null || condition is ClearStageThroughDifficultyCondition) continue;
                hasRegularCondition = true;
                if (condition.IsMet(stageDatabase, stageIndex, StageSave))
                {
                    StageSave.UnlockStage(stageData);
                    return true;
                }
            }

            // If the stage does not have conditions, we use default PreviousStageCompletedCondition
            if (!hasRegularCondition)
            {
                if (new PreviousStageCompletedCondition().IsMet(stageDatabase, stageIndex, StageSave))
                {
                    StageSave.UnlockStage(stageData);
                    return true;
                }
            }

            return false;
        }

        public virtual void SelectPlayButton()
        {
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        public virtual void SelectPurchaseButton()
        {
            EventSystem.current.SetSelectedGameObject(purchaseButton.gameObject);
        }

        protected virtual void InitStage(int stageId)
        {
            var stage = stageDatabase.GetStageData(stageId);
            var requestedDifficulty = nextEntryDifficulty;
            nextEntryDifficulty = null;

            selectedDifficulty = requestedDifficulty ?? StageDifficulty.Basic;
            if (stage != null && !requestedDifficulty.HasValue && stage.UsesDifficulties && StageSave.IsStageUnlocked(stage))
            {
                if (stage.CampaignNumber == 0)
                {
                    while (selectedDifficulty < StageDifficulty.Hard &&
                           StageSave.CanPlayDifficulty(stage, selectedDifficulty + 1))
                        selectedDifficulty++;
                }

                selectedDifficulty = StageDifficultyTrial.GetPreferredDifficulty(stage, StageSave, selectedDifficulty);
            }

            RefreshStageSelection(stage, stageId);
        }

        internal void SelectStageEntry(int stageId, StageDifficulty? difficulty)
        {
            if (stageId == StageSave.SelectedStageId && difficulty.HasValue)
            {
                selectedDifficulty = difficulty.Value;
                RefreshStageSelection(stageDatabase.GetStageData(stageId), stageId);
                return;
            }

            nextEntryDifficulty = difficulty;
            StageSave.SetSelectedStageId(stageId);
        }

        private void OpenQuickSelect()
        {
            if (!CanNavigateEntries) return;

            CloseDifficultyOptions();
            GameController.AudioManager.PlayButtonClick();
            UnsubscribeFromInputEvents();
            GameController.MainMenuScreenBehavior.DisableDock();
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnQuickSelectCancel;
            quickSelectPopup.Show(stageDatabase, StageSave, selectedDifficulty);
        }

        private void SelectQuickEntry(int index, StageDifficulty difficulty)
        {
            if (ContinuePlayingSave.HasUnfinishedStageData ||
                !StageSave.IsJourneyDifficultyVisible(stageDatabase.GetStageData(index), difficulty)) return;

            CloseQuickSelect();
            SelectStageEntry(index, difficulty);
        }

        private void OnQuickSelectCancel(InputAction.CallbackContext _) => CloseQuickSelect();

        private void CloseQuickSelect() => CloseQuickSelect(true);

        private void CloseQuickSelect(bool restoreFocus)
        {
            if (quickSelectPopup == null || !quickSelectPopup.gameObject.activeSelf) return;
            quickSelectPopup.gameObject.SetActive(false);
            var cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed -= OnQuickSelectCancel;

            var screen = GameController.MainMenuScreenBehavior;
            if (screen == null) return;
            screen.EnableDock();
            if (!restoreFocus || screen.CurrentPage != this) return;

            GameController.AudioManager.PlayButtonClick();
            SubscribeToInputEvents();
            EventSystem.current?.SetSelectedGameObject(quickSelectButton.gameObject);
        }

        private void RefreshStageSelection(StageData stageData, int stageId)
        {
            CloseDifficultyOptions();
            CloseStarReward();
            CloseBossLoot(false);
            if (stageData == null)
            {
                Debug.LogError($"Stage with ID {StageSave.SelectedStageId} not found in the database.");
                return;
            }

            if (stageData.CampaignNumber > 0)
            {
                if (purchaseButton != null) purchaseButton.gameObject.SetActive(false);
                bool canPlay = ContinuePlayingSave.HasUnfinishedStageData ||
                    StageSave.CanPlayDifficulty(stageData, selectedDifficulty);
                playButton.gameObject.SetActive(true);
                playButton.interactable = canPlay;
                playButton.image.sprite = canPlay ? playButtonEnabledSprite : playButtonDisabledSprite;
                if (canPlay) SelectPlayButton();
            }
            else if (purchaseButton != null)
            {
                InitButtonsWithPurchaseButton(stageData);
            }
            else
            {
                InitButtonsWithoutPurchaseButton(stageData);
            }

            RefreshPlayButtonLabels(stageData, stageId);
            InitInfoButton(stageData);
            stageSelector?.RefreshStageNumber(stageData, stageId, selectedDifficulty);
            RefreshDifficultySelector(stageData);
            RefreshStarReward(stageData);
        }

        internal void RefreshDeveloperStageAccess()
        {
            if (StageSave == null || stageSelector == null) return;
            int index = StageSave.SelectedStageId;
            var stage = stageDatabase.GetStageData(index);
            if (stage == null) return;

            if (stage.CampaignNumber > 0)
            {
                if (!ContinuePlayingSave.HasUnfinishedStageData &&
                    !StageSave.IsJourneyDifficultyVisible(stage, selectedDifficulty))
                    selectedDifficulty = StageDifficulty.Hard;

                RefreshStageSelection(stage, index);
            }
            else
            {
                var previousDifficulty = selectedDifficulty;
                InitStage(index);
                if (previousDifficulty != selectedDifficulty && StageSave.CanPlayDifficulty(stage, previousDifficulty))
                    SelectStageEntry(index, previousDifficulty);
            }
            stageSelector.InitStage(index);
        }

        private void RefreshPlayButtonLabels(StageData stage, int stageIndex)
        {
            string requirement = playButton.interactable ? null : GetStageLockRequirement(stage, stageIndex);
            bool showRequirement = stageLockText != null && requirement != null;

            if (playButtonLabel != null)
                playButtonLabel.SetActive(!showRequirement);

            if (showRequirement)
            {
                stageLockText.text = requirement;
                if (attemptsText != null) attemptsText.gameObject.SetActive(false);
            }
            else
            {
                InitAttemptsText(stage);
            }

            if (stageLockText != null)
                stageLockText.gameObject.SetActive(showRequirement);
        }

        private string GetStageLockRequirement(StageData stage, int stageIndex)
        {
            if (ContinuePlayingSave.HasUnfinishedStageData) return null;
            var gate = StageSave.IsStageUnlocked(stage) ? null : stage.GetDifficultyUnlock(stageIndex);
            string requirement = gate?.GetDescription(stageDatabase, stageIndex);
            if (requirement == null && stage.CampaignNumber > 0 && selectedDifficulty > StageDifficulty.Basic &&
                !StageSave.CanPlayDifficulty(stage, selectedDifficulty))
                requirement = $"Clear {stage.GetCampaignCode(selectedDifficulty - 1)} to unlock.";

            return requirement;
        }

        public void SelectDifficulty(int value)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (!screen.IsDockEnabled || screen.CurrentPage != this) return;
            var stage = stageDatabase.GetStageData(StageSave.SelectedStageId);
            var difficulty = (StageDifficulty)value;
            if (stage.CampaignNumber > 0 || !StageSave.CanPlayDifficulty(stage, difficulty)) return;

            selectedDifficulty = difficulty;
            CloseDifficultyOptions(restoreFocus: true);
            GameController.AudioManager.PlayButtonClick();
            stageSelector?.RefreshStageNumber(stage, StageSave.SelectedStageId, selectedDifficulty);
            RefreshDifficultySelector(stage);
            RefreshStarReward(stage);
        }

        private void ToggleDifficultyOptions()
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (!screen.IsDockEnabled || screen.CurrentPage != this || difficultyOptions == null ||
                difficultySelector == null || !difficultySelector.activeInHierarchy) return;

            GameController.AudioManager.PlayButtonClick();
            if (difficultyOptions.activeSelf)
            {
                CloseDifficultyOptions(restoreFocus: true);
                return;
            }

            difficultyOptions.SetActive(true);
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnDifficultyCancel;
            EventSystem.current?.SetSelectedGameObject(difficultyButtons[(int)selectedDifficulty].gameObject);
        }

        private void OnDifficultyCancel(InputAction.CallbackContext _) => CloseDifficultyOptions(restoreFocus: true);

        private void CloseDifficultyOptions(bool restoreFocus = false)
        {
            if (difficultyOptions == null || !difficultyOptions.activeSelf) return;
            difficultyOptions.SetActive(false);
            var cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed -= OnDifficultyCancel;
            if (restoreFocus && difficultyPicker != null && difficultyPicker.isActiveAndEnabled)
                EventSystem.current?.SetSelectedGameObject(difficultyPicker.gameObject);
        }

        private void ApplyNightmareSelection()
        {
            string stageId = GameController.NightmareStageToSelect;
            GameController.NightmareStageToSelect = null;
            if (string.IsNullOrEmpty(stageId) || ContinuePlayingSave.HasUnfinishedStageData) return;

            int index = System.Array.FindIndex(stageDatabase.Stages, stage => stage.StageId == stageId);
            if (index < 0) return;
            var stage = stageDatabase.GetStageData(index);
            if (!StageSave.CanPlayDifficulty(stage, StageDifficulty.Nightmare)) return;

            SelectStageEntry(index, StageDifficulty.Nightmare);
        }

        private void RefreshDifficultySelector(StageData stage)
        {
            if (nightmareRecord != null) nightmareRecord.SetActive(stage.IsEndless(selectedDifficulty));
            if (difficultySelector == null) return;
            bool showDifficulties = stage.CampaignNumber == 0 && stage.UsesDifficulties && StageSave.IsStageUnlocked(stage);
            if (!showDifficulties) CloseDifficultyOptions();
            difficultySelector.SetActive(showDifficulties);
            if (!showDifficulties) return;
            if (difficultyPickerLabel != null)
                difficultyPickerLabel.text = selectedDifficulty.ToString();

            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                var difficulty = (StageDifficulty)i;
                bool isNightmare = difficulty == StageDifficulty.Nightmare;
                bool available = StageSave.CanPlayDifficulty(stage, difficulty);
                bool visible = !isNightmare || available;
                var button = difficultyButtons[i];
                button.gameObject.SetActive(visible);
                if (!visible) continue;

                button.interactable = available;
                bool selected = available && selectedDifficulty == difficulty;
                button.image.color = selected ? selectedDifficultyColor : difficultyOptionColor;
                difficultyLabels[i].color = available ? Color.white : lockedDifficultyLabelColor;
                string label = difficulty.ToString();
                if (!available)
                    label += "\n" + MenuLanguage.Text("Locked");
                else if (!stage.IsEndless(difficulty) && StageSave.IsDifficultyCompleted(stage, difficulty))
                    label += "\n" + MenuLanguage.Text("Cleared");

                difficultyLabels[i].text = label;
                if (isNightmare && stage.IsEndless(difficulty) && nightmareRecordLabel != null)
                {
                    bool developerStageTest = StageSave.IsDeveloperStageRun(stage, difficulty, stageDatabase);
                    int bestWave = StageSave.GetNightmareBestWave(stage, developerStageTest);
                    int? recordKills = StageSave.GetNightmareRecordKills(stage, developerStageTest);
                    string waveText = bestWave > 0 || recordKills.HasValue ? bestWave.ToString("N0") : "—";
                    if (developerStageTest) waveText += " · DEV";
                    nightmareRecordLabel.text = $"Best wave: {waveText}";
                    if (nightmareRecordKillsLabel != null)
                        nightmareRecordKillsLabel.text = recordKills?.ToString("N0") ?? "—";
                }
            }
        }

        // The chest slot stands in for the boss loot button only in menus that have no such button.
        private bool ShowsNightmareBossLoot => bossLootButton == null &&
            selectedDifficulty == StageDifficulty.Nightmare && nightmareBossLootChestIcon != null && bossLootPopup != null;

        private void RefreshStarReward(StageData stage)
        {
            if (starRewardButton == null || starRewardIcon == null) return;
            bool supported = StageStarRewards.Supports(selectedDifficulty);
            bool showBossLoot = ShowsNightmareBossLoot;
            starRewardButton.gameObject.SetActive(supported || showBossLoot);
            if (starRewardCaption) starRewardCaption.text = showBossLoot ? "Boss loot" : "Stage chest";
            if (showBossLoot)
            {
                starRewardIcon.sprite = nightmareBossLootChestIcon;
                if (starRewardReadyIndicator != null) starRewardReadyIndicator.SetActive(false);
                return;
            }
            if (!supported) return;

            int star = StageStarRewards.GetClearChestTier(selectedDifficulty);
            bool claimed = StageSave.IsStarRewardClaimed(stage, selectedDifficulty, star);
            bool claimable = !claimed && StageSave.IsDifficultyCompleted(stage, selectedDifficulty) &&
                stage.GetStarReward(selectedDifficulty, star)?.HasRewards == true;
            var icons = starRewardChestIcons[star - 1];
            starRewardIcon.sprite = claimed ? icons.opened : icons.closed;
            if (starRewardReadyIndicator != null)
                starRewardReadyIndicator.SetActive(claimable);
        }

        private void OpenStarReward()
        {
            if (ShowsNightmareBossLoot)
            {
                OpenBossLoot(starRewardButton);
                return;
            }

            var screen = GameController.MainMenuScreenBehavior;
            if (!screen.IsDockEnabled || screen.CurrentPage != this || !StageStarRewards.Supports(selectedDifficulty)) return;

            CloseDifficultyOptions();
            openStarDifficulty = selectedDifficulty;
            openStarNumber = StageStarRewards.GetClearChestTier(openStarDifficulty);
            GameController.AudioManager.PlayButtonClick();
            UnsubscribeFromInputEvents();
            screen.DisableDock();
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnStarRewardCancel;
            starRewardPopup.SetActive(true);
            RefreshStarRewardPopup();
            EventSystem.current?.SetSelectedGameObject((starRewardClaim.interactable ? starRewardClaim : starRewardClose).gameObject);
        }

        private void RefreshStarRewardPopup(string message = null)
        {
            var stage = stageDatabase.GetStageData(StageSave.SelectedStageId);
            var reward = stage.GetStarReward(openStarDifficulty, openStarNumber);
            bool achieved = StageSave.IsDifficultyCompleted(stage, openStarDifficulty);
            bool claimed = StageSave.IsStarRewardClaimed(stage, openStarDifficulty, openStarNumber);
            bool hasRewards = reward != null && reward.HasRewards;

            starRewardTitle.text = string.Format(MenuLanguage.Text("{0} · Chest {1}"),
                MenuLanguage.Text(openStarDifficulty.ToString()), openStarNumber);
            starRewardRequirement.text = MenuLanguage.Text("Clear this stage.");
            var armory = GameController.ArmoryManager;
            bool canReceiveCards = armory != null && armory.GetAllHeroDataList().Exists(hero => armory.CanDropHeroCards(hero));
            SetStarRewardAmount(starRewardAmounts[0], canReceiveCards ? reward?.HeroCards ?? 0 : 0);
            SetStarRewardAmount(starRewardAmounts[1], reward?.Gold ?? 0);
            SetStarRewardAmount(starRewardAmounts[2], reward?.Gems ?? 0);
            SetStarRewardAmount(starRewardAmounts[3], reward?.Hammers ?? 0);
            SetStarRewardAmount(starRewardAmounts[4], reward?.SilverKeys ?? 0);
            SetStarRewardAmount(starRewardAmounts[5], reward?.GoldKeys ?? 0);
            starRewardClaim.interactable = achieved && hasRewards && !claimed;
            var closeNavigation = starRewardClose.navigation;
            closeNavigation.mode = starRewardClaim.interactable ? Navigation.Mode.Explicit : Navigation.Mode.None;
            starRewardClose.navigation = closeNavigation;
            starRewardClaimLabel.text = MenuLanguage.Text("Claim reward");
            starRewardStatus.text = MenuLanguage.Text(message ?? (claimed ? "Reward claimed." :
                !hasRewards ? "Reward configuration unavailable." :
                achieved ? "Reward available." : "Chest locked."));
        }

        private static void SetStarRewardAmount(TMP_Text label, int amount)
        {
            if (amount > 0) label.text = $"×{amount:N0}";
            label.transform.parent.gameObject.SetActive(amount > 0);
        }

        private void ClaimStarReward()
        {
            var stage = stageDatabase.GetStageData(StageSave.SelectedStageId);
            if (!StageStarRewards.TryClaim(stage, openStarDifficulty, openStarNumber))
            {
                RefreshStarRewardPopup("Reward unavailable. Please try again.");
                return;
            }

            GameController.AudioManager.PlayButtonClick();
            RefreshStarReward(stage);
            CloseStarReward();
        }

        private void OnStarRewardCancel(InputAction.CallbackContext _) => CloseStarReward();

        private void CloseStarReward() => CloseStarReward(true);

        private void CloseStarReward(bool restoreFocus)
        {
            if (starRewardPopup == null || !starRewardPopup.activeSelf) return;
            starRewardPopup.SetActive(false);
            var cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed -= OnStarRewardCancel;
            var screen = GameController.MainMenuScreenBehavior;
            if (screen != null) screen.EnableDock();
            if (restoreFocus && screen != null && screen.CurrentPage == this)
            {
                SubscribeToInputEvents();
                EventSystem.current?.SetSelectedGameObject(starRewardButton.gameObject);
            }
        }

        private void OpenBossLoot() => OpenBossLoot(bossLootButton);

        private void OpenBossLoot(Button returnButton)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (!screen.IsDockEnabled || screen.CurrentPage != this) return;

            int index = StageSave.SelectedStageId;
            var stage = stageDatabase.GetStageData(index);
            if (stage == null) return;
            bossLootReturnButton = returnButton;
            StopBossLootNotice();
            CloseDifficultyOptions();
            GameController.AudioManager.PlayButtonClick();
            UnsubscribeFromInputEvents();
            screen.DisableDock();
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnBossLootCancel;
            bossLootPopup.Show(stage, index + 1, selectedDifficulty, StageSave);
        }

        internal void RestartBossLootNotice()
        {
            if (bossLootNotice == null || bossLootPopup == null || bossLootPopup.gameObject.activeSelf ||
                !isActiveAndEnabled || GameController.MainMenuScreenBehavior?.CurrentPage != this) return;

            StopBossLootNotice();
            bossLootBlink = StartCoroutine(BlinkBossLootNotice());
        }

        private IEnumerator BlinkBossLootNotice()
        {
            var delay = new WaitForSecondsRealtime(0f);
            while (true)
            {
                bossLootNotice.SetActive(!bossLootNotice.activeSelf);
                delay.waitTime = Mathf.Max(0.25f, bossLootBlinkInterval);
                yield return delay;
            }
        }

        private void StopBossLootNotice()
        {
            if (bossLootBlink != null)
            {
                StopCoroutine(bossLootBlink);
                bossLootBlink = null;
            }
            if (bossLootNotice != null) bossLootNotice.SetActive(false);
        }

        private void OnBossLootCancel(InputAction.CallbackContext _)
        {
            if (bossLootPopup == null || !bossLootPopup.TryCloseItemDetails()) CloseBossLoot(true);
        }
        private void OnBossLootCloseRequested() => CloseBossLoot(true);

        private void CloseBossLoot(bool restoreFocus)
        {
            if (bossLootPopup == null || !bossLootPopup.gameObject.activeSelf) return;
            var returnButton = bossLootReturnButton;
            bossLootReturnButton = null;
            bossLootPopup.gameObject.SetActive(false);
            var cancel = GameController.InputManager?.InputAsset.UI.Cancel;
            if (cancel != null) cancel.performed -= OnBossLootCancel;
            var screen = GameController.MainMenuScreenBehavior;
            if (screen == null) return;
            screen.EnableDock();
            if (!restoreFocus || screen.CurrentPage != this) return;
            SubscribeToInputEvents();
            if (returnButton != null)
                EventSystem.current?.SetSelectedGameObject(returnButton.gameObject);
        }

        protected virtual void InitAttemptsText(StageData stageData)
        {
            if (attemptsText == null) return;

            var attemptsCount = StageSave.GetStageAttempts(stageData);
            if (attemptsCount > 0)
            {
                attemptsText.gameObject.SetActive(true);
                attemptsText.text = string.Format(attemptsFormat, attemptsCount);
            }
            else
            {
                attemptsText.gameObject.SetActive(false);
            }
        }

        protected virtual void InitInfoButton(StageData stageData)
        {
            if (infoButton == null) return;

            if (StageSave.IsStageUnlocked(stageData))
            {
                infoButton.gameObject.SetActive(false);
            }
            else
            {
                infoButton.gameObject.SetActive(true);
                infoGamepadIndicator.gameObject.SetActive(GameController.InputManager.ActiveInput == InputType.Gamepad);
            }
        }

        protected virtual void InitButtonsWithPurchaseButton(StageData stageData)
        {
            if (!StageSave.IsStageUnlocked(stageData))
            {
                PurchaseCondition = stageData.UsesDifficulties ? null : stageData.GetPurchaseUnlockCondition();
                if (PurchaseCondition == null)
                {
                    purchaseButton.gameObject.SetActive(false);

                    playButton.gameObject.SetActive(true);
                    playButton.interactable = false;
                    playButton.image.sprite = playButtonDisabledSprite;
                }
                else
                {
                    purchaseButton.SetCurrency(PurchaseCondition.Currency);
                    purchaseButton.SetCost(PurchaseCondition.Cost);

                    playButton.gameObject.SetActive(false);

                    purchaseButton.gameObject.SetActive(true);

                    if (purchaseButton.ButtonEnabled)
                    {
                        SelectPurchaseButton();
                    }
                }
            }
            else
            {
                purchaseButton.gameObject.SetActive(false);

                playButton.gameObject.SetActive(true);
                playButton.interactable = true;
                playButton.image.sprite = playButtonEnabledSprite;

                SelectPlayButton();
            }
        }

        protected virtual void InitButtonsWithoutPurchaseButton(StageData stageData)
        {
            playButton.gameObject.SetActive(true);

            if (!StageSave.IsStageUnlocked(stageData))
            {
                playButton.interactable = false;
                playButton.image.sprite = playButtonDisabledSprite;
            }
            else
            {
                playButton.interactable = true;
                playButton.image.sprite = playButtonEnabledSprite;

                SelectPlayButton();
            }
        }

        protected override void OnMoveCenterFinished()
        {
            base.OnMoveCenterFinished();
            RestartBossLootNotice();

            // Debug.Log("Click stage");
            if (!GameController.MainMenuScreenBehavior.ContinuePlayingPopup.IsOpen)
            {
                SubscribeToInputEvents();
                SelectPlayButton();
            }
            // Debug.Log("[STAGE] Init Hero Panel");
            heroPanel.Init();
            if (stageCharacterHud == null) stageCharacterHud = GetComponentInChildren<StageCharacterHud>(true);
            stageCharacterHud?.RefreshJourney();
            // itemsTab.Init(true);
            // heroesTab.Init(false);

            // heroPanel.Init();
            // itemsGrid.Init();
            // heroesGrid.Init();

            // itemsGrid.SpawnCenter();

            // itemsGrid.gameObject.SetActive(true);
            // heroesGrid.gameObject.SetActive(false);
        }

        public override void OnMoveFinished()
        {
            StopBossLootNotice();
            CloseDifficultyOptions();
            CloseQuickSelect(false);
            CloseStarReward();
            CloseBossLoot(false);
            // Debug.Log("[STAGE] Clear Hero Panel");
            heroPanel.Clear();
            // heroPanel.Clear();
            // itemsGrid.Clear();
            // heroesGrid.Clear();
            // tabsPanel.Clear();
            base.OnMoveFinished();
            UnsubscribeFromInputEvents();
        }

        public virtual void OnSettingsPopupClosed()
        {
            GameController.MainMenuScreenBehavior.SettingsPopup.onPopupClosed -= OnSettingsPopupClosed;
            SubscribeToInputEvents();

            GameController.MainMenuScreenBehavior.EnableDock();

            if (GameController.InputManager.ActiveInput == InputType.Gamepad)
            {
                if (purchaseButton != null && purchaseButton.gameObject.activeSelf)
                {
                    if (purchaseButton.ButtonEnabled) SelectPurchaseButton();
                }
                else
                {
                    if (playButton.interactable) SelectPlayButton();
                }
            }
        }

        public virtual void OnInfoPopupClosed()
        {
            GameController.MainMenuScreenBehavior.InfoPopup.onPopupClosed -= OnInfoPopupClosed;
            SubscribeToInputEvents();

            GameController.MainMenuScreenBehavior.EnableDock();

            if (GameController.InputManager.ActiveInput == InputType.Gamepad)
            {
                if (purchaseButton != null && purchaseButton.gameObject.activeSelf)
                {
                    if (purchaseButton.ButtonEnabled) SelectPurchaseButton();
                }
                else
                {
                    if (playButton.interactable) SelectPlayButton();
                }
            }
        }

        public virtual void OnContinuePlayingPopupClosed()
        {
            var screen = GameController.MainMenuScreenBehavior;
            screen.ContinuePlayingPopup.onPopupClosed -= OnContinuePlayingPopupClosed;
            stageCharacterHud?.RefreshJourney();
            SubscribeToInputEvents();

            screen.EnableDock();
            if (ContinuePlayingSave.HasUnfinishedStageData && !GameController.ArmoryManager.HasEquippedWeapon &&
                screen.OpenPage(MainMenuPageType.Armory)) return;

            if (!ContinuePlayingSave.HasUnfinishedStageData && !StageDifficultyTrial.IsActive)
            {
                SelectHighestUnlockedEntry();
                return;
            }

            int index = StageSave.SelectedStageId;
            RefreshStageSelection(stageDatabase.GetStageData(index), index);
        }

        protected virtual void SubscribeToInputEvents()
        {
            UnsubscribeFromInputEvents();

            GameController.InputManager.onInputChanged += OnInputChanged;
            GameController.InputManager.InputAsset.UI.Settings.performed += OnSettingsInputClicked;
            GameController.InputManager.InputAsset.UI.Y.performed += OnInfoInputClicked;

            stageSelector.SubscribeToInputEvents();
        }

        public void SetLanguageModalInput(bool blocked)
        {
            if (blocked)
            {
                CloseDifficultyOptions();
                UnsubscribeFromInputEvents();
            }
            else if (GameController.MainMenuScreenBehavior.CurrentPage == this) SubscribeToInputEvents();
        }

        protected virtual void UnsubscribeFromInputEvents()
        {
            if (GameController.InputManager == null) return;
            GameController.InputManager.onInputChanged -= OnInputChanged;
            GameController.InputManager.InputAsset.UI.Settings.performed -= OnSettingsInputClicked;
            GameController.InputManager.InputAsset.UI.Y.performed -= OnInfoInputClicked;

            stageSelector.UnsubscribeFromInputEvents();
        }

        protected virtual void OnPlayerButtonClicked()
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (!screen.IsDockEnabled || screen.CurrentPage != this) return;
            CloseDifficultyOptions();
            GameController.AudioManager.PlayButtonClick();
            bool resume = ContinuePlayingSave.HasUnfinishedStageData;
            var stage = StageDatabase.GetStageData(StageSave.SelectedStageId);
            if (!resume && !StageSave.CanPlayDifficulty(stage, selectedDifficulty)) return;
            if (!GameController.ArmoryManager.HasEquippedWeapon)
            {
                screen.InfoPopup.Show("Equip a weapon before starting.");
                ListenForInfoPopupClose();
                return;
            }
            if (resume)
            {
                GameController.ResumeRun(stageDatabase);
                return;
            }
            if (!GameController.TryStartNewRun(stage, selectedDifficulty) &&
                GameController.MenuEconomy?.Energy?.CanAfford(stage.EnergyCost) == false)
            {
                var panel = screen.GetEconomyPanel();
                if (GameController.MenuEconomy.EnergyPurchasesEnabled && panel)
                    panel.ShowEnergyOffer();
                else
                {
                    screen.InfoPopup.Show(MenuLanguage.Text("Not enough energy. Wait for recovery."));
                    ListenForInfoPopupClose();
                }
            }
        }

        protected virtual void OnPurchaseButtonClicked()
        {
            if (PurchaseCondition == null) return;
            var stageData = StageDatabase.GetStageData(StageSave.SelectedStageId);
            if (stageData.UsesDifficulties) return;

            PurchaseCondition.Currency.Withdraw(PurchaseCondition.Cost);

            StageSave.UnlockStage(stageData);

            purchaseButton.gameObject.SetActive(false);

            playButton.gameObject.SetActive(true);
            playButton.interactable = true;
            playButton.image.sprite = playButtonEnabledSprite;

            InitStage(StageSave.SelectedStageId);
            stageSelector.InitStage(StageSave.SelectedStageId);
        }

        protected virtual void OnSettingsInputClicked(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            OnSettingsButtonClicked();
        }

        protected virtual void OnSettingsButtonClicked()
        {
            CloseDifficultyOptions();
            GameController.AudioManager.PlayButtonClick();

            GameController.MainMenuScreenBehavior.SettingsPopup.Show();
            GameController.MainMenuScreenBehavior.SettingsPopup.onPopupClosed += OnSettingsPopupClosed;

            UnsubscribeFromInputEvents();

            GameController.MainMenuScreenBehavior.DisableDock();
        }

        protected virtual void OnInfoInputClicked(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            OnInfoButtonClicked();
        }

        protected virtual void OnInfoButtonClicked()
        {
            CloseDifficultyOptions();
            GameController.AudioManager.PlayButtonClick();

            GameController.MainMenuScreenBehavior.InfoPopup.Show();
            ListenForInfoPopupClose();
        }

        private void ListenForInfoPopupClose()
        {
            GameController.MainMenuScreenBehavior.InfoPopup.onPopupClosed += OnInfoPopupClosed;

            UnsubscribeFromInputEvents();

            GameController.MainMenuScreenBehavior.DisableDock();
        }

        protected virtual void OnInputChanged(InputType prevInputType, InputType inputType)
        {
            if (prevInputType == InputType.UIJoystick)
            {
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
            }

            // settingsGamepadIndicator.SetActive(inputType == InputType.Gamepad);

            if (infoButton != null && infoButton.gameObject.activeSelf)
            {
                infoGamepadIndicator.SetActive(inputType == InputType.Gamepad);
            }
        }

        protected virtual void OnDisable()
        {
            StopBossLootNotice();
            CloseDifficultyOptions();
            CloseQuickSelect(false);
            CloseStarReward(false);
            CloseBossLoot(false);
            UnsubscribeFromInputEvents();

            if (StageSave != null) StageSave.onSelectedStageChanged -= InitStage;
        }

        protected virtual void OnDestroy()
        {
            if (quickSelectButton != null) quickSelectButton.onClick.RemoveListener(OpenQuickSelect);
            if (quickSelectPopup != null)
            {
                quickSelectPopup.Closed -= CloseQuickSelect;
                quickSelectPopup.EntrySelected -= SelectQuickEntry;
            }
            if (bossLootButton != null) bossLootButton.onClick.RemoveListener(OpenBossLoot);
            if (bossLootPopup != null) bossLootPopup.CloseRequested -= OnBossLootCloseRequested;
        }
    }
}
