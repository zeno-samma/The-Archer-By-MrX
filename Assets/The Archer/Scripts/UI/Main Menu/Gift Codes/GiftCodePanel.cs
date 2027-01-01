using System;
using System.Globalization;
using MrX.Easing;
using MrX.GiftCodes;
using MrX.Localization;
using MrX.Rewards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    /// <summary>The box in Settings where a player types a gift code, and the board with what it gave.</summary>
    public sealed class GiftCodePanel : MonoBehaviour
    {
        [Serializable]
        private sealed class RewardView
        {
            public GameObject root;
            public Image icon;
            public TMP_Text amount, title;
        }

        [SerializeField] private Button[] closeButtons;

        [Header("Typing")]
        [SerializeField] private RectTransform entry;
        [SerializeField] private TMP_Text entryTitle, entryMessage, placeholder, pasteLabel, redeemLabel;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button paste, redeem;
        // Each state keeps its own label, so colors stay in the prefab.
        [SerializeField] private TMP_Text hint, checking, error;

        [Header("Received")]
        [SerializeField] private RectTransform received;
        [SerializeField] private TMP_Text receivedTitle, receivedMessage, againLabel, doneLabel;
        [SerializeField] private Button again, done;
        [SerializeField] private GameObject secondRow;
        [SerializeField] private RewardView[] rewards;

        private Action onClosed;
        private IEasingCoroutine opening;

        private static bool Vietnamese => MenuLanguage.Code == "vi";

        public bool IsShowing => gameObject.activeSelf;

        private void Awake()
        {
            foreach (var button in closeButtons) button.onClick.AddListener(Close);
            done.onClick.AddListener(Close);
            again.onClick.AddListener(() => { GameController.AudioManager.PlayButtonClick(); ShowEntry(); });
            paste.onClick.AddListener(Paste);
            redeem.onClick.AddListener(Redeem);
            input.onSubmit.AddListener(_ => Redeem());
            input.onValueChanged.AddListener(_ => { if (!checking.gameObject.activeSelf) ShowHint(); });
        }

        public void Open(Action closed)
        {
            onClosed = closed;
            gameObject.SetActive(true);
            ShowEntry();
        }

        public void Close()
        {
            if (!IsShowing) return;
            GameController.AudioManager.PlayButtonClick();
            gameObject.SetActive(false);
        }

        // Turning the object off also stops a check that has not been answered. Nothing was given at that point.
        private void OnDisable()
        {
            opening.StopIfExists();
            var closed = onClosed;
            onClosed = null;
            closed?.Invoke();
        }

        private void ShowEntry()
        {
            bool vi = Vietnamese;
            entryTitle.text = vi ? "NHẬP MÃ QUÀ" : "GIFT CODE";
            entryMessage.text = vi ? "Gõ hoặc dán mã bạn nhận được.\nChữ hoa hay chữ thường đều được." : "Type or paste the code you received.\nCapital letters do not matter.";
            placeholder.text = vi ? "Nhập mã tại đây" : "Enter your code";
            pasteLabel.text = vi ? "Dán" : "Paste";
            redeemLabel.text = vi ? "NHẬN QUÀ" : "CLAIM GIFT";
            input.SetTextWithoutNotify("");
            SetChecking(false);
            ShowHint();
            Show(entry, received);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(redeem.gameObject);
        }

        private void Show(RectTransform dialog, RectTransform other)
        {
            other.gameObject.SetActive(false);
            dialog.gameObject.SetActive(true);
            opening.StopIfExists();
            dialog.localScale = Vector3.one * 0.85f;
            opening = dialog.DoLocalScale(Vector3.one, 0.2f).SetEasing(EasingType.BackOut).SetUnscaledTime(true);
        }

        private void Paste()
        {
            GameController.AudioManager.PlayButtonClick();
            string copied = GiftCodeDatabase.Normalize(GUIUtility.systemCopyBuffer);
            if (copied.Length == 0)
            {
                ShowError(Vietnamese ? "Bạn chưa sao chép mã nào." : "You have not copied a code yet.");
                return;
            }
            input.text = copied.Length > input.characterLimit ? copied.Substring(0, input.characterLimit) : copied;
        }

        private void Redeem()
        {
            if (!redeem.interactable) return;
            GameController.AudioManager.PlayButtonClick();
            SetChecking(true);
            StartCoroutine(GiftCodeRedeemer.Redeem(input.text, OnAnswer));
        }

        private void OnAnswer(GiftCodeResult result)
        {
            SetChecking(false);
            if (result.Status == GiftCodeStatus.Success) ShowReceived(result);
            else ShowError(Explain(result, Vietnamese));
        }

        private void SetChecking(bool busy)
        {
            input.interactable = paste.interactable = redeem.interactable = !busy;
            hint.gameObject.SetActive(false);
            error.gameObject.SetActive(false);
            checking.gameObject.SetActive(busy);
            checking.text = Vietnamese ? "Đang kiểm tra ngày giờ qua mạng..." : "Checking the date online...";
        }

        private void ShowHint()
        {
            hint.text = Vietnamese ? "Cần có mạng để kiểm tra ngày giờ của mã." : "You need to be online to check the code's date.";
            error.gameObject.SetActive(false);
            hint.gameObject.SetActive(true);
        }

        private void ShowError(string text)
        {
            error.text = text;
            hint.gameObject.SetActive(false);
            error.gameObject.SetActive(true);
        }

        private void ShowReceived(GiftCodeResult result)
        {
            bool vi = Vietnamese;
            receivedTitle.text = vi ? "ĐÃ NHẬN QUÀ" : "GIFT RECEIVED";
            againLabel.text = vi ? "Mã khác" : "Another";
            doneLabel.text = vi ? "XONG" : "DONE";
            string note = vi ? result.Gift.MessageVietnamese : result.Gift.MessageEnglish;
            receivedMessage.text = note;
            receivedMessage.gameObject.SetActive(!string.IsNullOrWhiteSpace(note));

            var armory = GameController.ArmoryManager;
            var delivery = new LuckyRewardDelivery(armory, GameController.CurrenciesManager);
            for (int i = 0; i < rewards.Length; i++)
            {
                var view = rewards[i];
                view.root.SetActive(i < result.Grants.Count);
                if (i >= result.Grants.Count) continue;
                var grant = result.Grants[i];
                view.icon.sprite = delivery.Icon(grant);
                view.amount.text = "x" + grant.amount.ToString(CultureInfo.InvariantCulture);
                view.title.text = MenuLanguage.Text(grant.kind == LuckyRewardKind.HeroShard ? armory.GetHeroData(grant.heroId).Name : grant.DisplayTitle);
            }
            secondRow.SetActive(result.Grants.Count > rewards.Length / 2);

            Show(received, entry);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(done.gameObject);
        }

        /// <summary>Dates are shown on the player's own clock.</summary>
        internal static string Explain(GiftCodeResult result, bool vi)
        {
            string time = vi ? result.Time.ToLocalTime().ToString("HH:mm 'ngày' dd/MM/yyyy", CultureInfo.InvariantCulture)
                : result.Time.ToLocalTime().ToString("HH:mm 'on' d MMM yyyy", CultureInfo.InvariantCulture);
            int number = result.Number;
            return result.Status switch
            {
                GiftCodeStatus.Empty => vi ? "Hãy nhập mã trước." : "Enter a code first.",
                GiftCodeStatus.NoNetwork => vi ? "Chưa có mạng. Hãy bật mạng rồi bấm lại." : "You are offline. Connect and try again.",
                GiftCodeStatus.MustWait => vi ? $"Bạn gõ sai nhiều lần. Thử lại sau {number} giây." : $"Too many wrong codes. Try again in {number} seconds.",
                GiftCodeStatus.NotStarted => vi ? $"Mã dùng được từ {time}." : $"This code opens at {time}.",
                GiftCodeStatus.Expired => vi ? $"Mã đã hết hạn lúc {time}." : $"This code expired at {time}.",
                GiftCodeStatus.AlreadyUsed => vi ? "Bạn đã dùng mã này rồi." : "You have already used this code.",
                GiftCodeStatus.UsedToday => vi ? $"Hôm nay bạn đã dùng mã này. Nhập lại được từ {time}." : $"You used this code today. It opens again at {time}.",
                GiftCodeStatus.GroupUsed => vi ? "Bạn đã dùng một mã khác cùng chương trình." : "You already used another code from this event.",
                GiftCodeStatus.LevelTooLow => vi ? $"Mã cần cấp tài khoản {number} trở lên." : $"This code needs account level {number} or higher.",
                GiftCodeStatus.LevelTooHigh => vi ? $"Mã chỉ dành cho cấp tài khoản {number} trở xuống." : $"This code is only for account level {number} or lower.",
                GiftCodeStatus.WrongVersion => vi ? "Mã không dùng được ở phiên bản game này." : "This code does not work in this game version.",
                GiftCodeStatus.CannotDeliver => vi ? "Chưa phát được quà. Mã vẫn dùng được, hãy thử lại sau." : "The gift could not be delivered. The code is still unused, try again later.",
                _ => vi ? "Mã không đúng. Hãy kiểm tra lại." : "This code is not valid. Check it and try again."
            };
        }
    }
}
