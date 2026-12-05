using MrX.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.UI
{
    public sealed class WuxingGearControl : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image sealIcon;
        [SerializeField] private Sprite[] elementIcons;

        private WuxingLoadoutPopup popup;
        private RectTransform page;

        internal Selectable Selectable => button;

        private void Awake() => button.onClick.AddListener(Open);

        internal void LinkNavigation(Selectable up, Selectable down)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
            };
        }

        public void Bind(RectTransform menuPage)
        {
            page = menuPage;
            Refresh();
        }

        public void Close()
        {
            if (popup != null) popup.Close();
        }

        private void Open()
        {
            if (popup == null)
            {
                var prefab = Resources.Load<GameObject>("Wuxing Loadout Popup");
                if (prefab == null || !prefab.TryGetComponent(out WuxingLoadoutPopup view)) return;
                popup = Instantiate(view, page, false);
            }
            popup.Open(button, Refresh);
        }

        private void Refresh()
        {
            var element = WuxingLoadoutSave.Load().Element;
            label.text = $"Seal: {WuxingUiText.Name(element)}";
            sealIcon.sprite = WuxingUiText.Icon(elementIcons, element);
        }
    }

    internal static class WuxingUiText
    {
        public static Color BadgeColor(WuxingElement element) => element switch
        {
            WuxingElement.Metal => new Color32(255, 215, 64, 255),
            WuxingElement.Wood => new Color32(99, 213, 94, 255),
            WuxingElement.Earth => new Color32(167, 107, 65, 255),
            WuxingElement.Water => new Color32(64, 170, 247, 255),
            WuxingElement.Fire => new Color32(255, 89, 69, 255),
            _ => Color.clear,
        };

        public static Sprite Icon(Sprite[] icons, WuxingElement element)
        {
            int index = (int)element - 1;
            return icons != null && index >= 0 && index < icons.Length ? icons[index] : null;
        }

        public static string Name(WuxingElement element) => element switch
        {
            WuxingElement.Metal => "Metal",
            WuxingElement.Wood => MenuLanguage.Code == "en" ? "Wood" : MenuLanguage.Text("Wood element"),
            WuxingElement.Earth => "Earth",
            WuxingElement.Water => "Water",
            WuxingElement.Fire => "Fire",
            _ => "Neutral",
        };
    }
}
