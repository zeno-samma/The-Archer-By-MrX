using System.Collections.Generic;
using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrX.Save
{
    // This overlay must work even before the menu, language table and wallets have initialized.
    [DefaultExecutionOrder(1100)]
    public sealed class SaveRecoveryDialog : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_Text retryLabel;
        [SerializeField] private Button retry;

        private readonly List<InputAction> suspendedActions = new();
        private SaveManager owner;
        private GameObject previousSelection;
        private float resumeScale;
        private bool vietnamese;

        internal void Show(SaveManager manager, bool loading)
        {
            owner = manager;
            DontDestroyOnLoad(gameObject);
            vietnamese = loading ? Application.systemLanguage == SystemLanguage.Vietnamese : MenuLanguage.Code == "vi";
            if (loading)
            {
                title.text = vietnamese ? "Chưa thể mở hồ sơ" : "Unable to load progress";
                message.text = vietnamese
                    ? "Game chưa đọc được dữ liệu. Bản lưu đã được giữ nguyên. Hãy kiểm tra bộ nhớ rồi thử lại."
                    : "Your save files are unchanged. Check your device storage and try again.";
            }
            else
            {
                title.text = vietnamese ? "Chưa lưu được tiến trình" : "Progress not saved";
                message.text = vietnamese
                    ? "Hãy giải phóng dung lượng rồi thử lại. Đừng đóng game vì bạn có thể mất tiến trình vừa chơi."
                    : "Free up space and try again. Keep the game open to avoid losing your latest progress.";
            }
            retryLabel.text = vietnamese ? "THỬ LẠI" : "RETRY";
            retry.onClick.AddListener(Retry);
            previousSelection = EventSystem.current?.currentSelectedGameObject;
            resumeScale = Time.timeScale;
            Time.timeScale = 0f;
            // The scene's UI input module has its own actions for the retry button.
            var input = GameController.InputManager?.InputAsset;
            if (input == null) return;
            foreach (var action in input)
                if (action.enabled) suspendedActions.Add(action);
            input.Disable();
        }

        private void LateUpdate()
        {
            if (owner == null) return;
            // An unscaled transition underneath this panel may finish while saving is blocked.
            if (Time.timeScale != 0f)
            {
                resumeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != retry.gameObject)
                retry.Select();
        }

        private void Retry()
        {
            if (owner == null) return;
            owner.RetrySave();
            if (owner != null && owner.NeedsRecovery)
                retryLabel.text = vietnamese ? "THỬ LẠI LẦN NỮA" : "TRY AGAIN";
        }

        internal void Close()
        {
            owner = null;
            retry.onClick.RemoveListener(Retry);
            foreach (var action in suspendedActions) action.Enable();
            Time.timeScale = resumeScale;
            if (EventSystem.current != null && previousSelection != null && previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousSelection);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
