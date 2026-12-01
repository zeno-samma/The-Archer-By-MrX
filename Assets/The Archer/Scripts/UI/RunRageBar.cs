using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class RunRageBar : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color chargingColor = Color.white;
        [SerializeField] private Color activeColor = new Color(1f, 0.65f, 0.3f);
        [SerializeField] private Color chargingFillColor = new Color(0.68f, 0.30f, 0.035f);
        [SerializeField] private Color activeFillColor = new Color(0.73f, 0.23f, 0.11f);
        private bool showingActive;
        private int displayedValue = -1;

        public void ShowCharge(int percent)
        {
            gameObject.SetActive(true);
            SetFill(percent / 100f);
            if (!showingActive && displayedValue == percent) return;

            showingActive = false;
            displayedValue = percent;
            fill.color = chargingFillColor;
            icon.color = chargingColor;
            label.text = $"Rage {percent}%";
        }

        public void ShowActive(float remaining, float duration)
        {
            SetFill(remaining / duration);
            int tenths = Mathf.CeilToInt(remaining * 10f);
            if (showingActive && displayedValue == tenths) return;

            showingActive = true;
            displayedValue = tenths;
            fill.color = activeFillColor;
            icon.color = activeColor;
            label.text = $"Rage! {tenths / 10f:0.0}s";
        }

        private void SetFill(float amount)
        {
            amount = Mathf.Clamp01(amount);
            fill.rectTransform.anchorMax = new Vector2(amount, 1f);
            fill.enabled = amount > 0f;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
