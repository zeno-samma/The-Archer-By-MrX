using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class LuckyWheelSlice : MonoBehaviour
    {
        private static readonly Color32[] SectorColors =
        {
            new Color32(32, 103, 170, 255),
            new Color32(24, 69, 128, 255),
            new Color32(38, 112, 152, 255),
            new Color32(39, 72, 141, 255),
            new Color32(26, 85, 127, 255),
            new Color32(40, 93, 159, 255),
            new Color32(29, 76, 112, 255),
            new Color32(47, 89, 153, 255),
            new Color32(22, 96, 133, 255),
            new Color32(54, 87, 124, 255)
        };

        public Image sector, icon;
        public TMP_Text label;
        [SerializeField] private TMP_Text amount;

        public void Bind(float start, float fraction, Sprite sprite, string text, int index)
        {
            sector.fillAmount = fraction; sector.rectTransform.localEulerAngles = new Vector3(0, 0, -start);
            sector.color = SectorColors[index % SectorColors.Length];
            float angle = (start + fraction * 180) * Mathf.Deg2Rad;
            var position = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            icon.sprite = sprite;
            icon.enabled = sprite;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = Vector2.one * .5f + position * .31f;
            icon.rectTransform.anchoredPosition = Vector2.zero;
            if (label) label.gameObject.SetActive(false);
            if (amount)
            {
                amount.text = text;
                amount.gameObject.SetActive(!string.IsNullOrWhiteSpace(text));
            }
        }

        public void SetWheelRotation(float angle) => icon.rectTransform.localEulerAngles = new Vector3(0, 0, -angle);
    }
}
