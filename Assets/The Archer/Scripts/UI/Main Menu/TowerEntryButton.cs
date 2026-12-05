using System;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class TowerEntryButton : MonoBehaviour
    {
        [SerializeField] private MainMenuStagesPageBehavior stagesPage;
        [SerializeField] private Button entryButton;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text status;
        [SerializeField] private GameObject countdownRoot;
        [SerializeField] private TMP_Text countdown;

        private float nextRefresh;

        private void OnEnable()
        {
            entryButton.onClick.AddListener(Enter);
            Refresh();
        }

        private void OnDisable() => entryButton.onClick.RemoveListener(Enter);

        private void Update()
        {
            if (Time.unscaledTime >= nextRefresh) Refresh();
        }

        private void Enter()
        {
            if (GameController.TryStartTower(stagesPage.StageDatabase.TowerStage))
                GameController.AudioManager?.PlayButtonClick();

            Refresh();
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + 1f;
            var utcNow = DateTime.UtcNow;
            var stage = stagesPage.StageDatabase.TowerStage;
            var availability = GameController.GetTowerEntryStatus(stage);
            entryButton.interactable = availability == TowerEntryStatus.Available && !GameController.IsChangingScene;
            title.text = MenuLanguage.Text("Heavenly Tower");
            status.text = availability switch
            {
                TowerEntryStatus.Available => MenuLanguage.Text("1/1 entry · 00:00 UTC reset"),
                TowerEntryStatus.DailyLimitReached => string.Format(MenuLanguage.Text("0/1 entries · next in {0}"),
                    FormatResetCountdown(utcNow)),
                TowerEntryStatus.UnfinishedRun => MenuLanguage.Text("Finish your current run first"),
                TowerEntryStatus.NoWeapon => MenuLanguage.Text("Equip a weapon to enter"),
                _ => MenuLanguage.Text("Tower unavailable")
            };

            if (countdownRoot == null || countdown == null) return;

            var towerEntry = GameController.SaveManager?.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey);
            bool showCountdown = !GameController.IsChangingScene && towerEntry?.CanEnter(utcNow) == true;
            if (showCountdown) countdown.text = FormatResetCountdown(utcNow);
            countdownRoot.SetActive(showCountdown);
        }

        private static string FormatResetCountdown(DateTime utcNow)
        {
            int seconds = (int)Math.Ceiling(TowerEntrySave.TimeUntilReset(utcNow).TotalSeconds);
            return $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";
        }
    }
}
