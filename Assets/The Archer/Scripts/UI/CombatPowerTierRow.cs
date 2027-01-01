using MrX.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>One tier in the combat power popup. The prefab draws every state; this only turns them on.</summary>
    public sealed class CombatPowerTierRow : MonoBehaviour
    {
        [SerializeField] private Image badge;
        [SerializeField] private TMP_Text title, hint, minimum;
        [SerializeField, InspectorName("Đã qua")] private GameObject passed;
        [SerializeField, InspectorName("Đang ở bậc này")] private GameObject current;
        [SerializeField, InspectorName("Chưa tới")] private GameObject upcoming;

        public void Show(CombatPowerTier tier, int distance, string minimumText, bool vi)
        {
            badge.sprite = tier.Badge;
            title.text = tier.GetName(vi);
            string text = tier.GetHint(vi);
            hint.text = distance == 0 ? (vi ? "Bậc của bạn · " : "Your tier · ") + LowerFirst(text) : text;
            minimum.text = minimumText;
            minimum.gameObject.SetActive(distance >= 0);
            passed.SetActive(distance < 0);
            current.SetActive(distance == 0);
            upcoming.SetActive(distance > 0);
        }

        private static string LowerFirst(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);
    }
}
