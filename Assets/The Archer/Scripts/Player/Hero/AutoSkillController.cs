using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.Player
{
    /// <summary>The Auto button in the run. While it is on, hero skills cast by themselves. Dash always stays manual.</summary>
    public sealed class AutoSkillController : MonoBehaviour
    {
        // A short stop while steering is not standing still.
        private const float StandingTime = 0.2f;

        [SerializeField] private HeroSkillController heroSkill;
        [SerializeField] private HeroKitController kitSkills;
        [SerializeField] private RunSkillController sharedSkills;

        [Header("Cách tự dùng")]
        [SerializeField, Range(0f, 1f), InspectorName("Tự hồi máu khi còn từ"), Tooltip("0.6 = máu còn từ 60% trở xuống.")] private float healBelow = 0.6f;
        [SerializeField, Min(0f), InspectorName("Giãn cách giữa hai chiêu (giây)")] private float spacing = 0.8f;

        [Header("Nút")]
        [SerializeField] private GameObject card;
        [SerializeField] private Button button;
        [SerializeField, InspectorName("Hình lúc bật")] private GameObject onView;
        [SerializeField, InspectorName("Hình lúc tắt")] private GameObject offView;
        [SerializeField, InspectorName("Chữ trên nút")] private TMP_Text[] labels;
        [SerializeField, InspectorName("Dòng trạng thái lúc bật")] private TMP_Text onStatus;
        [SerializeField, InspectorName("Dòng trạng thái lúc tắt")] private TMP_Text offStatus;

        [Header("Ghi chú sau khi bấm")]
        [SerializeField, InspectorName("Khung ghi chú")] private CanvasGroup note;
        [SerializeField, InspectorName("Dòng trên")] private TMP_Text noteTitle;
        [SerializeField, InspectorName("Dòng dưới")] private TMP_Text noteDetail;
        [SerializeField, Min(0f), InspectorName("Thời gian hiện (giây)")] private float noteTime = 3f;
        [SerializeField, Min(0.01f), InspectorName("Thời gian mờ dần (giây)")] private float noteFade = 0.25f;

        private readonly List<string> names = new List<string>(3);
        private PlayerBehavior player;
        private float standing, noteLeft;

        internal void Begin(PlayerBehavior runPlayer)
        {
            End();
            player = runPlayer;
            if (button != null) button.onClick.AddListener(Toggle);
            foreach (var label in labels) label.text = T("Tự động", "Auto");
            if (onStatus != null) onStatus.text = T("Đang bật", "On");
            if (offStatus != null) offStatus.text = T("Đang tắt", "Off");
            ShowState();
            if (card != null) card.SetActive(true);
        }

        internal void End()
        {
            if (button != null) button.onClick.RemoveListener(Toggle);
            HideNote();
            if (card != null) card.SetActive(false);
            player = null;
            standing = 0f;
        }

        private void Toggle()
        {
            GameController.AudioManager?.PlayButtonClick();
            AutoSkillSettings.Set(!AutoSkillSettings.IsOn);
            ShowState();
            ShowNote();
        }

        private static string T(string vi, string en) => Localization.MenuLanguage.Code == "vi" ? vi : en;

        /// <summary>Says what the button just changed, with the skills this hero really has in the run.</summary>
        private void ShowNote()
        {
            if (note == null) return;
            names.Clear();
            if (kitSkills != null) kitSkills.AddSkillNames(names);
            if (heroSkill != null && heroSkill.SkillName != null) names.Add(heroSkill.SkillName);
            if (sharedSkills != null && sharedSkills.AutoSkillName != null) names.Add(sharedSkills.AutoSkillName);

            bool on = AutoSkillSettings.IsOn;
            if (noteTitle != null) noteTitle.text = on ? T("Tự dùng: ", "Casts: ") + string.Join(", ", names) : T("Bạn tự bấm mọi kỹ năng", "You cast every skill");
            if (noteDetail != null) noteDetail.text = on ? T("Lướt vẫn do bạn bấm", "Dash is still up to you") : T("Chạm lại để bật tự động", "Tap again to turn Auto on");
            noteLeft = noteTime;
            note.alpha = 1f;
            note.gameObject.SetActive(true);
        }

        private void HideNote()
        {
            noteLeft = 0f;
            if (note != null) note.gameObject.SetActive(false);
        }

        private void FadeNote()
        {
            if (noteLeft <= 0f) return;
            noteLeft -= Time.unscaledDeltaTime;
            if (noteLeft <= 0f) HideNote();
            else note.alpha = Mathf.Clamp01(noteLeft / noteFade);
        }

        private void ShowState()
        {
            if (onView != null) onView.SetActive(AutoSkillSettings.IsOn);
            if (offView != null) offView.SetActive(!AutoSkillSettings.IsOn);
        }

        private void LateUpdate()
        {
            if (player == null) return;
            FadeNote();

            bool controls = HeroSkillController.CanUseControls(player);
            // Same rule as the skill buttons: an opened page gets the touches first.
            if (button != null && button.targetGraphic.raycastTarget != controls) button.targetGraphic.raycastTarget = controls;

            standing = player.MovedThisFrame ? 0f : standing + Time.deltaTime;
            if (!controls || !AutoSkillSettings.IsOn || player.IsDashing || Time.time < player.LastSkillTime + spacing) return;

            // One skill at a time. The spacing also counts from skills the player casts by hand.
            if (kitSkills != null && kitSkills.TryAutoCast(healBelow)) return;
            if (heroSkill != null && heroSkill.TryAutoCast(standing >= StandingTime)) return;
            if (sharedSkills != null) sharedSkills.TryAutoCast();
        }

        private void OnDisable() => End();
    }
}
