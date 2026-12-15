using UnityEngine;
using TMPro;
using MrX.Localization;

namespace MrX.UI
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class MayaCaption : MonoBehaviour
    {
        public string english, vietnamese;
        public static string L(string en, string vi) => MenuLanguage.Code == "vi" ? vi : MenuLanguage.Text(en);
        void OnEnable(){MenuLanguage.Changed += Refresh; Refresh();}
        void OnDisable(){MenuLanguage.Changed -= Refresh;}
        void Refresh() => GetComponent<TMP_Text>().text = L(english,vietnamese);
    }
}