using MrX.Combat;
using MrX.Localization;
using MrX.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>
    /// The small combat power plate on a menu page. The page hands over the stats it already built;
    /// tapping the plate opens the details.
    /// </summary>
    public sealed class CombatPowerBadge : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image tierBadge;
        [SerializeField] private TMP_Text title, amount;
        [SerializeField, InspectorName("Bảng chi tiết")] private CombatPowerPopup popup;

        [Header("Số tăng giảm, có thể để trống")]
        [SerializeField, InspectorName("Khi tăng")] private GameObject increase;
        [SerializeField] private TMP_Text increaseAmount;
        [SerializeField, InspectorName("Khi giảm")] private GameObject decrease;
        [SerializeField] private TMP_Text decreaseAmount;
        [SerializeField, Min(0.5f), InspectorName("Thời gian hiện (giây)")] private float changeTime = 4f;

        private CombatPowerScore score;
        private bool hasScore;
        private int baseline;
        private float changeLeft;

        private void Awake()
        {
            button.onClick.AddListener(Open);
            ShowChange(0);
        }

        private void OnEnable()
        {
            MenuLanguage.Changed += Render;
            if (hasScore) Render();
        }

        private void OnDisable() => MenuLanguage.Changed -= Render;

        public void Show(PlayerStatsHandler stats)
        {
            var fresh = CombatPower.Current(stats);
            bool changed = !hasScore || fresh.Total != score.Total;
            // A number the player has already started to read is finished; the next change starts from here.
            if (changed && changeLeft < changeTime) baseline = hasScore ? score.Total : fresh.Total;
            score = fresh;
            hasScore = true;
            Render();
            if (!changed) return;
            changeLeft = changeTime;
            ShowChange(score.Total - baseline);
        }

        // The countdown waits behind popups, so a few enhancements in a row add up to one number
        // that the player still sees after closing the popup.
        private void Update()
        {
            if (score.Total == baseline || GameController.MainMenuScreenBehavior?.IsDockEnabled != true) return;
            changeLeft -= Time.unscaledDeltaTime;
            if (changeLeft > 0f) return;
            baseline = score.Total;
            ShowChange(0);
        }

        private void Render()
        {
            if (!hasScore) return;
            bool vi = MenuLanguage.Code == "vi";
            title.text = vi ? "LỰC CHIẾN" : "POWER";
            amount.text = CombatPowerPopup.Number(score.Total, vi);
            tierBadge.sprite = CombatPower.Database.Tiers[CombatPower.Database.GetTierIndex(score.Total)].Badge;
            if (score.Total != baseline) ShowChange(score.Total - baseline);
        }

        private void ShowChange(int change)
        {
            if (increase == null || decrease == null) return;
            increase.SetActive(change > 0);
            decrease.SetActive(change < 0);
            string text = CombatPowerPopup.Number(Mathf.Abs(change), MenuLanguage.Code == "vi");
            increaseAmount.text = "+" + text;
            decreaseAmount.text = "-" + text;
        }

        private void Open()
        {
            if (!hasScore) return;
            GameController.AudioManager.PlayButtonClick();
            popup.Open(score);
        }
    }
}
