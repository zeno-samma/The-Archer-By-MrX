using System;
using MrX.Easing;
using MrX.Localization;
using MrX.LoginGifts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>
    /// The seven day gift board and its lobby button. Opens by itself once per day when a gift is waiting
    /// and no other popup is using the screen. Stays active in the menu; only the panel is turned on and off.
    /// </summary>
    public sealed class LoginGiftPopup : MonoBehaviour
    {
        [SerializeField, InspectorName("Toàn bộ bảng, tắt sẵn")] private GameObject panel;
        [SerializeField] private RectTransform dialog;
        [SerializeField, Min(0f), InspectorName("Chừa trên dưới khi màn hình thấp")] private float verticalMargin = 240f;
        [SerializeField] private Button close;
        [SerializeField] private TMP_Text title, message;
        [SerializeField, InspectorName("Các ô theo thứ tự ngày")] private LoginGiftDayCard[] cards = Array.Empty<LoginGiftDayCard>();

        [Header("Nút dưới cùng")]
        [SerializeField, InspectorName("Có quà chờ nhận")] private Button claim;
        [SerializeField] private TMP_Text claimLabel;
        [SerializeField, InspectorName("Đã nhận hôm nay")] private GameObject waiting;
        [SerializeField] private TMP_Text waitingLabel;
        [SerializeField, InspectorName("Chưa xác nhận được ngày")] private GameObject offline;
        [SerializeField] private TMP_Text offlineLabel;

        [Header("Nút ở sảnh")]
        [SerializeField] private Button lobbyButton;
        [SerializeField] private TMP_Text lobbyLabel;
        [SerializeField, InspectorName("Dấu đỏ")] private GameObject lobbyNotice;

        [SerializeField, Min(0.1f), InspectorName("Chờ sảnh trống rồi tự mở (giây)")] private float quietTime = 0.6f;

        private const float RefreshInterval = 0.25f;
        private MainMenuScreenBehavior menu;
        private GameObject previousFocus;
        private IEasingCoroutine opening;
        private float nextRefresh, quietSince;

        private void Awake()
        {
            close.onClick.AddListener(Dismiss);
            claim.onClick.AddListener(Claim);
            lobbyButton.onClick.AddListener(OnLobbyButton);
        }

        private void OnEnable() => quietSince = Time.unscaledTime;

        // The day can change while the lobby is open, and the clock may be confirmed late.
        private void Update()
        {
            bool free = IsLobbyFree(out var screen);
            if (!free) quietSince = Time.unscaledTime;
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;

            RefreshLobby();
            if (menu != null) RefreshBoard();
            else if (free && Time.unscaledTime - quietSince >= quietTime && LoginGift.ShouldOpenItself) Open(screen);
        }

        private static bool IsLobbyFree(out MainMenuScreenBehavior screen)
        {
            screen = GameController.MainMenuScreenBehavior;
            return screen != null && screen.IsDockEnabled && screen.CurrentPageType == MainMenuPageType.Stages && !WheelTrackTrial.Active;
        }

        private void RefreshLobby()
        {
            var state = LoginGift.State;
            lobbyButton.gameObject.SetActive(state != LoginGiftState.Finished);
            lobbyNotice.SetActive(state == LoginGiftState.Ready);
            if (state != LoginGiftState.Finished)
                lobbyLabel.text = LoginGift.Database.Days.Count + (MenuLanguage.Code == "vi" ? " ngày" : " days");
        }

        private void RefreshBoard()
        {
            bool vi = MenuLanguage.Code == "vi";
            var state = LoginGift.State;
            var days = LoginGift.Database.Days;
            int received = LoginGift.ClaimedDays, next = received + 1;

            title.text = vi ? $"QUÀ {days.Count} NGÀY" : $"{days.Count}-DAY GIFT";
            message.text = vi ? "Mỗi ngày vào game nhận một ô.\nBỏ lỡ một ngày không mất quà."
                : "Log in each day to open one gift.\nMissing a day does not lose any.";
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < days.Count);
                if (i < days.Count) cards[i].Show(i + 1, days[i], i == received && state == LoginGiftState.Ready, i < received, vi);
            }

            claim.gameObject.SetActive(state == LoginGiftState.Ready);
            offline.SetActive(state == LoginGiftState.TimeUnconfirmed);
            waiting.SetActive(state == LoginGiftState.ClaimedToday || state == LoginGiftState.Finished);
            claimLabel.text = vi ? $"NHẬN QUÀ NGÀY {next}" : $"CLAIM DAY {next}";
            offlineLabel.text = vi ? "Cần mạng để xác nhận ngày" : "Go online to confirm the date";
            if (state == LoginGiftState.Finished) waitingLabel.text = vi ? "Bạn đã nhận đủ quà" : "You have every gift";
            else if (state == LoginGiftState.ClaimedToday)
            {
                string left = LoginGift.TimeUntilNextDay.ToString(@"hh\:mm\:ss");
                waitingLabel.text = vi ? $"Quà ngày {next} mở sau {left}" : $"Day {next} opens in {left}";
            }
        }

        private void OnLobbyButton()
        {
            if (menu == null && IsLobbyFree(out var screen) && LoginGift.State != LoginGiftState.Finished) Open(screen);
        }

        private void Open(MainMenuScreenBehavior screen)
        {
            menu = screen;
            LoginGift.MarkShown();
            RefreshBoard();
            previousFocus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            menu.DisableDock();
            (menu.CurrentPage as MainMenuStagesPageBehavior)?.SetLanguageModalInput(true);
            panel.SetActive(true);
            GameController.InputManager.InputAsset.UI.Cancel.performed += OnCancel;

            // A tablet leaves less height than a phone, so the whole board shrinks instead of being cut.
            var room = ((RectTransform)panel.transform).rect.size;
            float scale = Mathf.Min((room.y - verticalMargin) / dialog.rect.height, room.x / dialog.rect.width);
            var fit = Vector3.one * Mathf.Clamp(scale, 0.5f, 1f);
            opening.StopIfExists();
            dialog.localScale = fit * 0.85f;
            opening = dialog.DoLocalScale(fit, 0.22f).SetEasing(EasingType.BackOut).SetUnscaledTime(true);
            Focus();
        }

        private void Focus()
        {
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(claim.gameObject.activeSelf ? claim.gameObject : close.gameObject);
        }

        private void Claim()
        {
            if (menu == null) return;
            GameController.AudioManager.PlayButtonClick();
            int index = LoginGift.ClaimedDays;
            bool delivered = LoginGift.TryClaim();
            RefreshLobby();
            RefreshBoard();
            if (!delivered) return;
            if (index < cards.Length) cards[index].PlayClaimed();
            Focus();
        }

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
