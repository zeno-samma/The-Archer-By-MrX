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
        public static Sprite Icon(Sprite[] icons, WuxingElement element)
        {
            int index = (int)element - 1;
            return icons != null && index >= 0 && index < icons.Length ? icons[index] : null;
        }

        public static string Name(WuxingElement element) => element switch
        {
            WuxingElement.Metal => "Metal",
            WuxingElement.Wood => "Wood",
            WuxingElement.Earth => "Earth",
            WuxingElement.Water => "Water",
            WuxingElement.Fire => "Fire",
            _ => "Neutral",
        };
    }
}
