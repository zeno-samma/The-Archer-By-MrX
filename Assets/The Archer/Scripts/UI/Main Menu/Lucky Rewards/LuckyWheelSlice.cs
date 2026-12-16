using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class LuckyWheelSlice : MonoBehaviour
    {
        public Image sector, icon;
        public TMP_Text label;
        [SerializeField] private TMP_Text amount;
        [Tooltip("Các nền ô xen kẽ khi số phần thưởng chẵn. Để trống để giữ nền gốc.")]
        [SerializeField] private Sprite[] evenCountSectors;
        [Tooltip("Góc từ mép ảnh đến vạch vàng, tính theo độ.")]
        [SerializeField] private float dividerInset;
        [Tooltip("Khoảng cách từ tâm đến phần thưởng theo chiều rộng đĩa.")]
        [SerializeField, Range(0, .5f)] private float prizeRadius = .31f;

        public void Bind(float start, float fraction, Sprite sprite, string text, int index)
        {
            sector.fillAmount = fraction;
            sector.rectTransform.localEulerAngles = new Vector3(0, 0, dividerInset - start);
            bool evenCount = fraction > 0 && Mathf.RoundToInt(1f / fraction) % 2 == 0;
            sector.overrideSprite = evenCount && evenCountSectors != null && evenCountSectors.Length > 0
                ? evenCountSectors[index % evenCountSectors.Length] : null;

            float angle = (start + fraction * 180) * Mathf.Deg2Rad;
            var position = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            icon.sprite = sprite;
            icon.enabled = sprite;
            // Move the pivot of the upright icon + amount, retaining the authored size and offset.
            var rect = icon.rectTransform;
            var span = rect.anchorMax - rect.anchorMin;
            rect.anchorMin = Vector2.one * .5f + position * prizeRadius - Vector2.Scale(rect.pivot, span);
            rect.anchorMax = rect.anchorMin + span;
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
