using System;
using System.Globalization;
using MrX.Easing;
using MrX.Localization;
using MrX.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>
    /// Tells the player once when half of the goal is done, and once when the skill tree opens.
    /// Stays active in the menu and waits until no other popup is using the screen.
    /// </summary>
    public sealed class SkillTreeNoticePopup : MonoBehaviour
    {
        [Serializable]
        private sealed class Dialog
        {
            public RectTransform root;
            public TMP_Text title, message, actionLabel;
            public Button close, action;
        }

        [SerializeField, InspectorName("Toàn bộ bảng, tắt sẵn")] private GameObject panel;
        [SerializeField, Min(0.1f), InspectorName("Chờ màn hình trống (giây)")] private float quietTime = 0.6f;
        [SerializeField, InspectorName("Xong một điều kiện")] private Dialog halfway;
        [SerializeField] private SkillGoalView goal;
        [SerializeField, InspectorName("Đã mở khóa")] private Dialog unlocked;
        [SerializeField] private TMP_Text pointsBefore, pointsAmount, pointsAfter, pointsNote;
        [SerializeField, InspectorName("Tên nhánh: Lướt, Mưa Tên, Bị động")] private TMP_Text[] branchNames = new TMP_Text[3];
        [SerializeField, InspectorName("Ảnh nhánh giữa, đổi theo hero")] private Image heroBranchIcon;

        private MainMenuScreenBehavior menu;
        private SkillTreeNotice shown;
        private GameObject previousFocus;
        private IEasingCoroutine opening;
        private float nextCheck;

        private void Awake()
        {
            foreach (var dialog in new[] { halfway, unlocked })
            {
                dialog.close.onClick.AddListener(Dismiss);
                dialog.action.onClick.AddListener(FollowUp);
            }
        }

        private void OnEnable() => nextCheck = Time.unscaledTime + quietTime;

        // Levels settle after a run and upgrades are bought on another page, so look again
        // on a slow tick instead of following every source.
        private void Update()
        {
            if (shown != SkillTreeNotice.None) return;
            var screen = GameController.MainMenuScreenBehavior;
            bool busy = screen == null || !screen.IsDockEnabled;
            if (!busy && Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + quietTime;
            if (busy) return;

            var notice = SkillTree.CheckNotice();
            if (notice != SkillTreeNotice.None) Open(notice, screen);
        }

        private void Open(SkillTreeNotice notice, MainMenuScreenBehavior screen)
        {
            shown = notice;
            menu = screen;
            bool vi = MenuLanguage.Code == "vi", isOpen = notice == SkillTreeNotice.Unlocked;
            var dialog = isOpen ? unlocked : halfway;
            if (isOpen) FillUnlocked(vi);
            else FillHalfway(notice, vi);

            previousFocus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            menu.DisableDock();
            (menu.CurrentPage as MainMenuStagesPageBehavior)?.SetLanguageModalInput(true);
            halfway.root.gameObject.SetActive(!isOpen);
            unlocked.root.gameObject.SetActive(isOpen);
            panel.SetActive(true);
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnCancel;

            opening.StopIfExists();
            dialog.root.localScale = Vector3.one * 0.85f;
            opening = dialog.root.DoLocalScale(Vector3.one, 0.22f).SetEasing(EasingType.BackOut).SetUnscaledTime(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(dialog.action.gameObject);
        }

        private void FillHalfway(SkillTreeNotice notice, bool vi)
        {
            var progress = SkillTree.Goal;
            bool level = notice == SkillTreeNotice.LevelReached;
            halfway.title.text = level ? (vi ? "ĐẠT CẤP " : "LEVEL ") + progress.RequiredLevel + (vi ? "" : " REACHED")
                : vi ? "ĐÃ NÂNG TỐI ĐA" : "ALL STATS MAXED";
            halfway.message.text = vi ? "Xong 1 trong 2 điều kiện\nđể mở Nâng cấp kỹ năng."
                : "1 of 2 goals done\nto open Skill Upgrades.";
            halfway.actionLabel.text = level ? (vi ? "ĐI NÂNG CẤP" : "GO UPGRADE") : vi ? "XEM TRƯỚC" : "PREVIEW";
            goal.Show(progress, vi);
        }

        private void FillUnlocked(bool vi)
        {
            unlocked.title.text = vi ? "ĐÃ MỞ KHÓA!" : "UNLOCKED!";
            unlocked.message.text = vi ? "Nâng cấp kỹ năng" : "Skill Upgrades";
            unlocked.actionLabel.text = vi ? "XEM NGAY" : "VIEW NOW";
            pointsBefore.text = vi ? "Bạn có" : "You have";
            pointsAmount.text = SkillTree.AvailablePoints.ToString();
            pointsAfter.text = vi ? "điểm kỹ năng" : "skill points";
            int price = SkillTree.Database.ResetPrice.Amount;
            string amount = price.ToString("N0", CultureInfo.GetCultureInfo(vi ? "vi-VN" : "en-US"));
            pointsNote.text = price <= 0 ? (vi ? "Đặt lại điểm miễn phí bất cứ lúc nào" : "Reset your points for free at any time")
                : vi ? $"Đặt lại điểm: {amount} vàng mỗi lần" : $"Reset your points for {amount} gold each time";
            branchNames[0].text = vi ? "Lướt" : "Dash";
            branchNames[1].text = SkillTree.Database.FindBranch(SkillTree.Hero)?.GetName(vi) ?? (vi ? "Mưa Tên" : "Arrow Rain");
            heroBranchIcon.sprite = SkillTree.FindCell("impact_unlock").Icon;
            branchNames[2].text = vi ? "Bị động" : "Passive";
        }

        private void OnCancel(InputAction.CallbackContext _) => Dismiss();

        private void Dismiss()
        {
            if (shown == SkillTreeNotice.None) return;
            GameController.AudioManager.PlayButtonClick();
            SkillTree.MarkNoticeSeen(shown);
            var focus = previousFocus;
            Close();
            if (focus != null && focus.activeInHierarchy && EventSystem.current) EventSystem.current.SetSelectedGameObject(focus);
        }

        private void FollowUp()
        {
            if (shown == SkillTreeNotice.None) return;
            var notice = shown;
            var screen = menu;
            Dismiss();
            screen.OpenPage(MainMenuPageType.Upgrades);
            if (screen.CurrentPage is UpgradeDashboardPage page) page.ShowPreview(notice == SkillTreeNotice.UpgradesMaxed);
        }

        private void Close()
        {
            shown = SkillTreeNotice.None;
            opening.StopIfExists();
            panel.SetActive(false);
            nextCheck = Time.unscaledTime + quietTime;
            if (GameController.InputManager != null) GameController.InputManager.InputAsset.UI.Cancel.performed -= OnCancel;
            if (menu != null)
            {
                menu.EnableDock();
                (menu.CurrentPage as MainMenuStagesPageBehavior)?.SetLanguageModalInput(false);
            }
            menu = null;
            previousFocus = null;
        }

        // Leaving the scene with the message open keeps it unread, so it comes back next time.
        private void OnDisable()
        {
            if (shown != SkillTreeNotice.None) Close();
        }
    }
}
