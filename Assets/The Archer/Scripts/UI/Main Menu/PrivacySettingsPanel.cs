using System;
using MrX.Localization;
using MrX.Rewards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    // All controls are authored in the Android settings prefab.
    public sealed class PrivacySettingsPanel : MonoBehaviour
    {
        [Serializable] private class Section { public string title, body; }
        [Serializable] private class Policy { public Section[] en, vi; public string url; }

        [SerializeField] private TextAsset policy;
        [SerializeField] private GameObject[] settingsGroups;
        [SerializeField] private Button policyButton, optionsButton;
        [SerializeField] private TMP_Text policyLabel, optionsLabel;
        [SerializeField] private GameObject reader;
        [SerializeField] private TMP_Text heading, body, pageNumber;
        [SerializeField] private Button previous, next, online;
        [SerializeField] private TMP_Text previousLabel, nextLabel, onlineLabel;
        private Policy document;
        private int index;
        private bool Vietnamese => MenuLanguage.Code == "vi";
        private Section[] Pages => Vietnamese ? document.vi : document.en;
        internal bool Reading => reader.activeSelf;

        private void OnEnable()
        {
            document ??= JsonUtility.FromJson<Policy>(policy.text);
            policyButton.onClick.AddListener(Open);
            optionsButton.onClick.AddListener(AdPrivacy.OpenOptions);
            previous.onClick.AddListener(Previous);
            next.onClick.AddListener(Next);
            online.onClick.AddListener(OpenOnline);
            MenuLanguage.Changed += Refresh;
            AdPrivacy.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            MenuLanguage.Changed -= Refresh;
            AdPrivacy.Changed -= Refresh;
            policyButton.onClick.RemoveListener(Open);
            optionsButton.onClick.RemoveListener(AdPrivacy.OpenOptions);
            previous.onClick.RemoveListener(Previous);
            next.onClick.RemoveListener(Next);
            online.onClick.RemoveListener(OpenOnline);
            if (Reading) SetReading(false);
        }

        private void Refresh()
        {
            bool vi = Vietnamese;
            policyLabel.text = vi ? "Chính sách bảo mật" : "Privacy Policy";
            optionsLabel.text = AdPrivacy.OptionsFailed
                ? (vi ? "Thử lại tùy chọn" : "Retry privacy options")
                : (vi ? "Tùy chọn riêng tư" : "Privacy options");
            bool required = AdPrivacy.OptionsRequired;
            if (!required && !Reading && EventSystem.current?.currentSelectedGameObject == optionsButton.gameObject)
                policyButton.Select();
            optionsButton.gameObject.SetActive(required);
            optionsButton.interactable = required && !AdPrivacy.Busy;
            if (!Reading) return;

            index = Mathf.Clamp(index, 0, Pages.Length - 1);
            heading.text = Pages[index].title;
            body.text = Pages[index].body;
            pageNumber.text = $"{index + 1} / {Pages.Length}";
            previousLabel.text = index == 0 ? (vi ? "Cài đặt" : "Settings") : (vi ? "Trước" : "Previous");
            nextLabel.text = index + 1 == Pages.Length ? (vi ? "Xong" : "Done") : (vi ? "Tiếp" : "Next");
            onlineLabel.text = vi ? "Xem trên web" : "View online";
            online.gameObject.SetActive(HasWebsite());
        }

        private bool HasWebsite() => Uri.TryCreate(document.url, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);

        private void OpenOnline()
        {
            if (Reading && HasWebsite()) Application.OpenURL(document.url);
        }

        private void SetReading(bool value)
        {
            foreach (var group in settingsGroups) group.SetActive(!value);
            reader.SetActive(value);
        }

        private void Open()
        {
            index = 0;
            SetReading(true);
            Refresh();
            next.Select();
        }

        internal void Close()
        {
            SetReading(false);
            policyButton.Select();
        }

        private void Previous()
        {
            if (index == 0) Close();
            else { index--; Refresh(); }
        }

        private void Next()
        {
            if (index + 1 >= Pages.Length) Close();
            else { index++; Refresh(); }
        }
    }
}
