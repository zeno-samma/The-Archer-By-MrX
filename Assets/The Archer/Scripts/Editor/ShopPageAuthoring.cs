using System;
using MrX.Shop;
using MrX.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MrX.EditorTools
{
    public static class ShopPageAuthoring
    {
        public const string PrefabPath = MenuPrefabAuthoring.Folder + "/Shop Page.prefab";
        private const string FontPath = "Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset";
        private static readonly Color Ink = new Color32(239, 248, 255, 255);
        private static readonly Color Pale = new Color32(178, 209, 239, 255);
        private static readonly Color Gold = new Color32(255, 223, 153, 255);
        private static readonly Color Card = new Color32(22, 51, 67, 255);
        private static readonly Color Well = new Color32(9, 28, 43, 255);
        private static readonly Color Tab = new Color32(29, 61, 79, 255);
        private static readonly Color Action = new Color32(239, 181, 89, 255);
        private static readonly string[] Categories = { "New items", "Promotions", "Limited time", "Common items" };

        [MenuItem("Tools/MrX Studio/Shop/Build Editable Shop Page")]
        private static void BuildPrefabFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(BuildPrefab);
        public static void BuildPrefab()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before authoring the shop.");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) throw new InvalidOperationException("Shop font is unavailable.");

            var root = Rect(null, "Shop Page", 0, 0, 1, 1);
            try
            {
                root.sizeDelta = new Vector2(1672, 3600);
                var canvas = root.gameObject.AddComponent<Canvas>();
                DefaultMenuPopupAuthoring.ApplyCanvasOrder(canvas);
                canvas.overrideSorting = true;
                root.gameObject.AddComponent<GraphicRaycaster>();
                var group = root.gameObject.AddComponent<CanvasGroup>();
                root.gameObject.AddComponent<LocalizedMenuScope>();
                var page = root.gameObject.AddComponent<ShopPageBehavior>();
                var data = new SerializedObject(page);
                data.FindProperty("pageType").intValue = (int)MainMenuPageType.Shop;
                Link(data.FindProperty("pageRect"), root);
                Link(data.FindProperty("canvas"), canvas);
                Link(data.FindProperty("canvasGroup"), group);
                Link(data.FindProperty("catalog"), Resources.Load<ShopCatalog>(ShopCatalog.ResourcePath));

                DefaultMenuPopupAuthoring.AddIllustratedBackdrop(root, "ArcBorn Shop Background");
                var bounds = Rect(root, "Shop safe area", .032f, .122f, .968f, .955f);
                var dialog = Rect(bounds, "Shop dialog", 0, 0, 1, 1);
                var fit = dialog.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = 1.025f;
                DefaultMenuPopupAuthoring.ApplyDialogImage(dialog);
                dialog.GetComponent<Image>().color = new Color(.65f, .86f, .84f);
                var close = DefaultMenuPopupAuthoring.AddHeader(dialog, "SHOP");
                var title = dialog.Find("Popup Title").GetComponent<TMP_Text>();
                Place(title.rectTransform, .12f, .928f, .88f, .986f);
                title.font = font;
                title.fontSizeMin = 25f;
                title.fontSizeMax = 57f;
                var emblem = Icon(dialog, "Shop emblem", .059f, .912f, .155f, .99f);
                emblem.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShopDockAuthoring.ShopIconPath);
                emblem.enabled = emblem.sprite != null;
                Place((RectTransform)dialog.Find("Popup Title Line"), .061f, .916f, .939f, .924f);
                Place((RectTransform)close.transform, .88f, .926f, .951f, .99f);
                Link(data.FindProperty("closeButton"), close);

                BuildWallets(dialog, font, data);
                BuildCategories(dialog, font, data);
                BuildCards(dialog, font, data);
                BuildFooter(dialog, font, data);
                close.transform.SetAsLastSibling();

                data.ApplyModifiedPropertiesWithoutUndo();
                page.PrepareInitialState(false);
                if (!PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath))
                    throw new InvalidOperationException("Could not save the Shop page prefab.");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static void BuildWallets(RectTransform dialog, TMP_FontAsset font, SerializedObject data)
        {
            var tabs = data.FindProperty("currencyTabs");
            var icons = data.FindProperty("currencyIcons");
            var balances = data.FindProperty("balances");
            tabs.arraySize = icons.arraySize = balances.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                float left = .051f + i * .454f;
                string currency = i == 0 ? "Gold" : "Gems";
                var tab = Rect(dialog, currency + " tab", left, .832f, left + .442f, .9f);
                Link(tabs.GetArrayElementAtIndex(i), Button(tab, Tab));
                Link(icons.GetArrayElementAtIndex(i), Icon(tab, "Currency icon", .033f, .17f, .17f, .83f));
                Label(tab, "Currency name", currency, font, 33, Ink, TextAlignmentOptions.MidlineLeft, .19f, .15f, .53f, .85f);
                Link(balances.GetArrayElementAtIndex(i), Label(tab, "Wallet balance", "0", font, 34, Gold,
                    TextAlignmentOptions.MidlineRight, .49f, .15f, .94f, .85f));
            }
        }

        private static void BuildCategories(RectTransform dialog, TMP_FontAsset font, SerializedObject data)
        {
            var tabs = data.FindProperty("categoryTabs");
            tabs.arraySize = Categories.Length;
            for (int i = 0; i < Categories.Length; i++)
            {
                float left = .051f + i * .228f;
                var tab = Rect(dialog, Categories[i] + " tab", left, .752f, left + .215f, .81f);
                Link(tabs.GetArrayElementAtIndex(i), Button(tab, Tab));
                Label(tab, "Category label", Categories[i], font, 26, Ink, TextAlignmentOptions.Center, .03f, .09f, .97f, .91f);
            }
        }

        private static void BuildCards(RectTransform dialog, TMP_FontAsset font, SerializedObject data)
        {
            var catalog = Rect(dialog, "Offer catalog", .043f, .165f, .957f, .735f);
            Background(catalog, Well);
            var rows = data.FindProperty("products");
            rows.arraySize = 2;
            for (int i = 0; i < rows.arraySize; i++)
            {
                float left = .022f + i * .486f;
                var rect = Rect(catalog, "Offer card " + (i + 1), left, .04f, left + .47f, .96f);
                Background(rect, Card);
                var row = rows.GetArrayElementAtIndex(i);
                Link(row.FindPropertyRelative("root"), rect.gameObject);
                Link(row.FindPropertyRelative("title"), Label(rect, "Product name", "", font, 31, Ink,
                    TextAlignmentOptions.MidlineLeft, .06f, .822f, .954f, .972f));
                var slot = Rect(rect, "Item icon well", .055f, .46f, .36f, .817f);
                Background(slot, Well);
                Link(row.FindPropertyRelative("icon"), Icon(slot, "Product icon", .08f, .2f, .92f, .96f));
                Link(row.FindPropertyRelative("quantity"), Label(slot, "Quantity", "", font, 23, Ink,
                    TextAlignmentOptions.MidlineRight, .05f, .01f, .9f, .26f));
                Label(rect, "Total label", "Order total", font, 23, Pale,
                    TextAlignmentOptions.MidlineLeft, .41f, .626f, .95f, .711f);
                Link(row.FindPropertyRelative("currencyIcon"), Icon(rect, "Price currency", .41f, .477f, .55f, .623f));
                Link(row.FindPropertyRelative("price"), Label(rect, "Price", "", font, 35, Gold,
                    TextAlignmentOptions.MidlineLeft, .563f, .477f, .952f, .623f));
                Link(row.FindPropertyRelative("originalPrice"), Label(rect, "Original price", "", font, 23, Pale,
                    TextAlignmentOptions.MidlineLeft, .41f, .729f, .958f, .818f));
                Link(row.FindPropertyRelative("availability"), Label(rect, "Remaining time", "", font, 20, Pale,
                    TextAlignmentOptions.MidlineLeft, .056f, .384f, .953f, .454f));
                BuildQuantityStepper(rect, font, row);
                var buy = Rect(rect, "Buy", .055f, .046f, .95f, .19f);
                Link(row.FindPropertyRelative("buyButton"), Button(buy, Action));
                Label(buy, "Buy label", "BUY", font, 27, Well, TextAlignmentOptions.Center, .045f, .08f, .955f, .92f);
                rect.gameObject.SetActive(false);
            }
            Link(data.FindProperty("emptyState"), Label(catalog, "Empty catalog", "No offers in this category.", font, 34, Pale,
                TextAlignmentOptions.Center, .08f, .35f, .92f, .65f));
        }

        private static void BuildQuantityStepper(RectTransform card, TMP_FontAsset font, SerializedProperty row)
        {
            var stepper = Rect(card, "Pack selector", .055f, .212f, .95f, .376f);
            Background(stepper, Well);
            var decrease = Rect(stepper, "Decrease packs", .027f, .105f, .225f, .895f);
            var increase = Rect(stepper, "Increase packs", .775f, .105f, .973f, .895f);
            Link(row.FindPropertyRelative("decreaseButton"), Button(decrease, Tab));
            Link(row.FindPropertyRelative("increaseButton"), Button(increase, Tab));
            Label(decrease, "Minus", "−", font, 36, Ink, TextAlignmentOptions.Center, 0, .05f, 1, .95f);
            Label(increase, "Plus", "+", font, 36, Ink, TextAlignmentOptions.Center, 0, .05f, 1, .95f);
            Label(stepper, "Pack label", "Packs", font, 20, Pale, TextAlignmentOptions.Center, .24f, .535f, .76f, .96f);
            Link(row.FindPropertyRelative("packCount"), Label(stepper, "Selected packs", "1", font, 26, Ink,
                TextAlignmentOptions.Center, .24f, .04f, .76f, .545f));
        }

        private static void BuildFooter(RectTransform dialog, TMP_FontAsset font, SerializedObject data)
        {
            Link(data.FindProperty("feedback"), Label(dialog, "Purchase feedback", "", font, 25, Ink,
                TextAlignmentOptions.Center, .062f, .092f, .938f, .139f));
            var previous = Rect(dialog, "Previous page", .292f, .028f, .378f, .082f);
            Link(data.FindProperty("previousButton"), Button(previous, Tab));
            Label(previous, "Previous arrow", "‹", font, 42, Ink, TextAlignmentOptions.Center, .05f, .045f, .95f, .96f);
            Link(data.FindProperty("pageNumber"), Label(dialog, "Page number", "1 / 1", font, 29, Pale,
                TextAlignmentOptions.Center, .389f, .032f, .611f, .077f));
            var next = Rect(dialog, "Next page", .622f, .028f, .708f, .082f);
            Link(data.FindProperty("nextButton"), Button(next, Tab));
            Label(next, "Next arrow", "›", font, 42, Ink, TextAlignmentOptions.Center, .05f, .045f, .95f, .96f);
        }

        private static RectTransform Rect(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var obj = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            Place(rect, left, bottom, right, top);
            return rect;
        }

        private static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static TMP_Text Label(RectTransform parent, string name, string text, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions alignment, float left, float bottom, float right, float top)
        {
            var label = Rect(parent, name, left, bottom, right, top).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMin = 15f;
            label.fontSize = label.fontSizeMax = size;
            label.color = color;
            label.raycastTarget = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private static Image Icon(RectTransform parent, string name, float left, float bottom, float right, float top)
        {
            var image = Rect(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.enabled = false;
            return image;
        }

        private static Image Background(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Button Button(RectTransform rect, Color color)
        {
            var image = Background(rect, color);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var states = button.colors;
            states.disabledColor = new Color(.58f, .61f, .69f);
            states.highlightedColor = new Color(.91f, .96f, 1);
            states.pressedColor = new Color(.7f, .81f, .93f);
            states.selectedColor = new Color(.84f, .98f, 1);
            button.colors = states;
            return button;
        }

        private static void Link(SerializedProperty field, Object value) => field.objectReferenceValue = value;
    }
}
