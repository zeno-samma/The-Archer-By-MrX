using MrX.Localization;
using TMPro;
using UnityEngine;

namespace MrX.UI
{
    // Run after MainMenuSettingsPopup.Start has read the player's preferences.
    [DefaultExecutionOrder(100)]
    public sealed class MayaSettingsLabels : MonoBehaviour
    {
        [SerializeField] private TMP_Text title, quit;
        [SerializeField] private Option[] options;

        [System.Serializable]
        private sealed class Option
        {
            public ToggleBehavior toggle;
            public TMP_Text caption, on, off;
            public string english, vietnamese;

            public void Indicate(bool enabled)
            {
                on.gameObject.SetActive(enabled);
                off.gameObject.SetActive(!enabled);
            }
        }

        private void OnEnable()
        {
            foreach (var option in options) option.toggle.onChanged += option.Indicate;
            MenuLanguage.Changed += Refresh;
            Refresh();
        }

        private void Start() => Refresh();

        private void OnDisable()
        {
            MenuLanguage.Changed -= Refresh;
            foreach (var option in options) option.toggle.onChanged -= option.Indicate;
        }

        private void Refresh()
        {
            bool vi = MenuLanguage.Code == "vi";
            title.text = vi ? "CÀI ĐẶT" : MenuLanguage.Text("Settings").ToUpperInvariant();
            quit.text = vi ? "THOÁT GAME" : "QUIT GAME";
            foreach (var option in options)
            {
                option.caption.text = vi ? option.vietnamese : MenuLanguage.Text(option.english);
                option.on.text = vi ? "BẬT" : "ON";
                option.off.text = vi ? "TẮT" : "OFF";
                option.Indicate(option.toggle.IsOn);
            }
        }
    }
}
