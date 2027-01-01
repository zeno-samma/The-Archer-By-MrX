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

        [SerializeField] private MayaTowerView map;
        private float nextRefresh;

        private void OnEnable()
        {
            entryButton.onClick.AddListener(Enter);
            Refresh();
        }

        private void OnDisable()
        {
            entryButton.onClick.RemoveListener(Enter);
            if(map && map.gameObject.activeSelf)map.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextRefresh) Refresh();
        }

        private void Enter()
        {
            if(map){map.Open(stagesPage.StageDatabase.TowerStage,entryButton);return;}
            if (GameController.TryStartTower(stagesPage.StageDatabase.TowerStage))
                GameController.AudioManager?.PlayButtonClick();

            Refresh();
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + 1f;
            var utcNow = TrustedClock.UtcNow;
            var stage = stagesPage.StageDatabase.TowerStage;
            var availability = GameController.GetTowerEntryStatus(stage);
            if(map)
            {
                entryButton.interactable = availability!=TowerEntryStatus.Unavailable && !GameController.IsChangingScene;
                title.text=MayaCaption.L("Heavenly\nTower","Thiên Tầng\nTháp");
                status.text=!TrustedClock.IsConfirmed?"--":GameController.SaveManager?.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey)?.CanEnter(utcNow)==true?"1/1":"0/1";
                return;
            }
            entryButton.interactable = availability == TowerEntryStatus.Available && !GameController.IsChangingScene;
            title.text = MenuLanguage.Text("Heavenly Tower");
            status.text = availability switch
            {
                TowerEntryStatus.Available => MenuLanguage.Text("1/1 entry · 00:00 UTC reset"),
                TowerEntryStatus.DailyLimitReached => string.Format(MenuLanguage.Text("0/1 entries · next in {0}"),
                    FormatResetCountdown(utcNow)),
                TowerEntryStatus.UnfinishedRun => MenuLanguage.Text("Finish your current run first"),
                TowerEntryStatus.NoWeapon => MenuLanguage.Text("Equip a weapon to enter"),
                TowerEntryStatus.TimeUnconfirmed => MenuLanguage.Text("Go online to confirm today's date."),
                _ => MenuLanguage.Text("Tower unavailable")
            };

            if (countdownRoot == null || countdown == null) return;

            var towerEntry = GameController.SaveManager?.GetSave<TowerEntrySave>(TowerEntrySave.SaveKey);
            bool showCountdown = TrustedClock.IsConfirmed && !GameController.IsChangingScene && towerEntry?.CanEnter(utcNow) == true;
            if (showCountdown) countdown.text = FormatResetCountdown(utcNow);
            countdownRoot.SetActive(showCountdown);
        }

        internal static string FormatResetCountdown(DateTime utcNow)
        {
            if (!TrustedClock.IsReal(utcNow)) return "--:--:--";
            int seconds = (int)Math.Ceiling(TowerEntrySave.TimeUntilReset(utcNow).TotalSeconds);
            return $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";
        }
    }
}
