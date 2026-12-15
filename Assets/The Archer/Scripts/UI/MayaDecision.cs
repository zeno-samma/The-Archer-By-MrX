using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrX.UI
{
    [System.Serializable]
    public sealed class MayaDecision
    {
        [SerializeField] private CanvasGroup[] behind;
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text heading, context, explanation, keepLabel, proceedLabel;
        [SerializeField] private Button keep, proceed;

        internal static string Text(string vi, string en) => MenuLanguage.Code == "vi" ? vi : MenuLanguage.Text(en);
        internal bool Visible => overlay != null && overlay.activeSelf;
        internal GameObject DefaultFocus => keep.gameObject;

        internal void Bind(UnityAction onKeep, UnityAction onProceed)
        {
            if (!overlay) return;
            keep.onClick.AddListener(onKeep);
            proceed.onClick.AddListener(onProceed);
        }

        internal void Show(string title, string detail, string note, string cancel, string accept)
        {
            if (!overlay) return;
            heading.text = title;
            context.text = detail;
            explanation.text = note;
            keepLabel.text = cancel;
            proceedLabel.text = accept;
            SetVisible(true);
            EventSystem.current?.SetSelectedGameObject(DefaultFocus);
        }

        internal void Hide()
        {
            if (Visible) SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            foreach (var group in behind)
            {
                group.blocksRaycasts = !visible;
                group.interactable = !visible;
            }
            overlay.SetActive(visible);
        }
    }
}
