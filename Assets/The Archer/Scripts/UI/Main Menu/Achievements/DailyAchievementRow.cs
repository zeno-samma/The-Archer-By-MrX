using MrX.Achievements;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    [System.Serializable]
    public sealed class AchievementActionView
    {
        public Button go;
        public GameObject received, highlight;

        public void Bind(Button claim, bool claimed)
        {
            if (!go) return;
            go.gameObject.SetActive(!claimed && !claim.interactable);
            claim.gameObject.SetActive(claim.interactable);
            received.SetActive(claimed);
            highlight.SetActive(claim.interactable);
        }
    }

    public sealed class DailyAchievementRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text descriptionText, progressText, rewardText, claimText;
        [SerializeField] private Image progressBar, rewardIcon;
        [SerializeField] private Button claimButton;
        [SerializeField] private AchievementActionView actions = new AchievementActionView();
        internal Button Go => actions.go;
        [SerializeField] private Image objectiveIcon;
        [SerializeField] private Sprite basicRunIcon, enemyKillsIcon, rewardedAdsIcon, equipmentUpgradesIcon;

        internal Button ClaimButton => claimButton;
        internal DailyAchievementType Type { get; private set; }
        internal int Day { get; private set; }
        private Sprite defaultObjectiveIcon;
        private bool hasBound;
        private bool shownClaimed;

        internal void Bind(DailyAchievementType type, DailyAchievementStatus status, Sprite gem)
        {
            if (!hasBound || Type != type)
            {
                descriptionText.text = type switch
                {
                    DailyAchievementType.BasicRunsPlayed => "Play 1 Basic stage.",
                    DailyAchievementType.EnemiesKilled => "Defeat 500 enemies.",
                    DailyAchievementType.RewardedAds => "Watch 3 rewarded ads.",
                    DailyAchievementType.EquipmentUpgrades => "Upgrade equipment once.",
                    _ => string.Empty
                };
                if (objectiveIcon != null)
                {
                    if (!hasBound) defaultObjectiveIcon = objectiveIcon.sprite;
                    var icon = type switch
                    {
                        DailyAchievementType.BasicRunsPlayed => basicRunIcon,
                        DailyAchievementType.EnemiesKilled => enemyKillsIcon,
                        DailyAchievementType.RewardedAds => rewardedAdsIcon,
                        DailyAchievementType.EquipmentUpgrades => equipmentUpgradesIcon,
                        _ => null
                    };
                    objectiveIcon.sprite = icon != null ? icon : defaultObjectiveIcon;
                }
            }
            if (!hasBound || shownClaimed != status.IsClaimed)
            {
                shownClaimed = status.IsClaimed;
                claimText.text = shownClaimed ? "CLAIMED" : "CLAIM";
            }

            hasBound = true;
            Type = type;
            Day = status.Day;
            progressText.text = $"{status.Progress:N0} / {status.Target:N0}";
            if (progressBar && progressBar.isActiveAndEnabled)
                progressBar.fillAmount = status.Target > 0 ? status.Progress / (float)status.Target : 0;
            rewardText.text = (actions.go ? "+" : "") + status.GemReward.ToString("N0");
            if (gem != null) rewardIcon.sprite = gem;
            claimButton.interactable = status.CanClaim;
            actions.Bind(claimButton, status.IsClaimed);
        }
    }
}
