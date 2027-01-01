using System;
using MrX.Combat;
using MrX.Easing;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>
    /// Current tier, distance to the next one and where the points come from.
    /// Stays active in the menu; only the panel is turned on and off.
    /// </summary>
    public sealed class CombatPowerPopup : MonoBehaviour
    {
        [Serializable]
        private sealed class Part
        {
            public TMP_Text label, amount;
            [InspectorName("Phần đã đầy, co theo chiều ngang")] public RectTransform fill;

            public void Show(string name, int value, int total)
            {
                label.text = name;
                amount.text = Number(value, MenuLanguage.Code == "vi");
                SetFill(fill, total > 0 ? (float)value / total : 0f);
            }
        }

        [SerializeField, InspectorName("Toàn bộ bảng, tắt sẵn")] private GameObject panel;
        [SerializeField] private RectTransform dialog;
        [SerializeField, Min(0f), InspectorName("Chừa trên dưới khi màn hình thấp")] private float verticalMargin = 240f;
        [SerializeField] private Button close;
        [SerializeField] private TMP_Text title, amount;
        [SerializeField] private Image tierBadge;

        [Header("Đường lên bậc kế")]
        [SerializeField] private Image fromBadge;
        [SerializeField] private Image toBadge;
        [SerializeField, InspectorName("Phần đã đầy, co theo chiều ngang")] private RectTransform progress;
        [SerializeField] private TMP_Text remaining;

        [Header("Lực chiến đến từ đâu")]
        [SerializeField, InspectorName("Sức đánh")] private Part attack;
        [SerializeField, InspectorName("Độ trâu")] private Part toughness;
        [SerializeField, InspectorName("Chỉ số khác")] private Part other;
        [SerializeField] private TMP_Text note;

        [Header("Các bậc")]
        [SerializeField] private TMP_Text tiersTitle;
        [SerializeField] private CombatPowerTierRow[] rows = Array.Empty<CombatPowerTierRow>();

        private MainMenuScreenBehavior menu;
        private GameObject previousFocus;
        private IEasingCoroutine opening;

        public static string Number(int value, bool vi) => value.ToString("N0", vi ? Vietnamese : English);
        private static readonly System.Globalization.CultureInfo Vietnamese = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
        private static readonly System.Globalization.CultureInfo English = System.Globalization.CultureInfo.GetCultureInfo("en-US");

        private void Awake() => close.onClick.AddListener(Dismiss);

        public void Open(CombatPowerScore score)
        {
            var screen = GameController.MainMenuScreenBehavior;
            if (menu != null || screen == null || !screen.IsDockEnabled) return;

            menu = screen;
            Fill(score, MenuLanguage.Code == "vi");
            previousFocus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            menu.DisableDock();
            (menu.CurrentPage as MainMenuStagesPageBehavior)?.SetLanguageModalInput(true);
            panel.SetActive(true);
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnCancel;

            // A tablet leaves less height than a phone, so the whole dialog shrinks instead of being cut.
            var room = ((RectTransform)panel.transform).rect.size;
            float scale = Mathf.Min((room.y - verticalMargin) / dialog.rect.height, room.x / dialog.rect.width);
            var fit = Vector3.one * Mathf.Clamp(scale, 0.5f, 1f);
            opening.StopIfExists();
            dialog.localScale = fit * 0.85f;
            opening = dialog.DoLocalScale(fit, 0.22f).SetEasing(EasingType.BackOut).SetUnscaledTime(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        private void Fill(CombatPowerScore score, bool vi)
        {
            var tiers = CombatPower.Database.Tiers;
            int index = CombatPower.Database.GetTierIndex(score.Total);
            var tier = tiers[index];
            var next = index + 1 < tiers.Count ? tiers[index + 1] : null;

            title.text = vi ? "LỰC CHIẾN" : "COMBAT POWER";
            amount.text = Number(score.Total, vi);
            tierBadge.sprite = fromBadge.sprite = tier.Badge;
            toBadge.gameObject.SetActive(next != null);
            if (next != null)
            {
                toBadge.sprite = next.Badge;
                SetFill(progress, (float)(score.Total - tier.MinimumPower) / (next.MinimumPower - tier.MinimumPower));
                string missing = Number(next.MinimumPower - score.Total, vi);
                remaining.text = vi ? $"Còn {missing} để lên bậc {next.GetName(true)}" : $"{missing} more to reach {next.GetName(false)}";
            }
            else
            {
                SetFill(progress, 1f);
                remaining.text = vi ? "Bạn đang ở bậc cao nhất" : "You are at the highest tier";
            }

            attack.Show(vi ? "Sức đánh" : "Attack", score.Attack, score.Total);
            toughness.Show(vi ? "Độ trâu" : "Toughness", score.Toughness, score.Total);
            other.Show(vi ? "Chỉ số khác" : "Other stats", score.Other, score.Total);
            note.text = vi ? "Mạnh lên bằng trang bị, cường hóa, rune,\nnâng cấp và cây kỹ năng."
                : "Grow with gear, enhancement, runes,\nupgrades and the skill tree.";

            tiersTitle.text = vi ? "CÁC BẬC" : "TIERS";
            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < tiers.Count;
                rows[i].gameObject.SetActive(used);
                if (used) rows[i].Show(tiers[i], i - index, Number(tiers[i].MinimumPower, vi), vi);
            }
        }

        private static void SetFill(RectTransform fill, float ratio) =>
            fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), fill.anchorMax.y);

        private void OnCancel(InputAction.CallbackContext _) => Dismiss();

        private void Dismiss()
        {
            if (menu == null) return;
            GameController.AudioManager.PlayButtonClick();
            var focus = previousFocus;
            Close();
            if (focus != null && focus.activeInHierarchy && EventSystem.current) EventSystem.current.SetSelectedGameObject(focus);
        }

        private void Close()
        {
            opening.StopIfExists();
            panel.SetActive(false);
            if (GameController.InputManager != null) GameController.InputManager.InputAsset.UI.Cancel.performed -= OnCancel;
            if (menu != null)
            {
                menu.EnableDock();
                (menu.CurrentPage as MainMenuStagesPageBehavior)?.SetLanguageModalInput(false);
            }
            menu = null;
            previousFocus = null;
        }

        private void OnDisable()
        {
            if (menu != null) Close();
        }
    }
}
