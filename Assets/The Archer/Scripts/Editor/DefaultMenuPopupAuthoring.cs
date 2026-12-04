using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    internal static class DefaultMenuPopupAuthoring
    {
        internal static void AddIllustratedBackdrop(Transform parent, string assetName)
        {
            var illustration = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/The Archer/Sprites/UI/" + assetName + ".png");
            if (illustration == null)
                throw new System.InvalidOperationException($"Menu background sprite is missing: {assetName}");

            var template = Template;
            var backdrop = CopyPart(template.Find("Dimed"), parent, "Popup Backdrop");
            Place(backdrop, 0, 0, 1, 1);
            backdrop.SetAsFirstSibling();
            var image = backdrop.GetComponent<Image>();
            image.sprite = illustration;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.material = null;
            image.preserveAspect = false;
            image.raycastTarget = false;
        }

        internal static void ApplyDialogImage(RectTransform dialog)
        {
            var source = Template.Find("Dialog").GetComponent<Image>();
            var image = dialog.GetComponent<Image>() ?? dialog.gameObject.AddComponent<Image>();
            image.enabled = true;
            image.sprite = source.sprite;
            image.color = source.color;
            image.material = source.material;
            image.type = source.type;
            image.fillCenter = source.fillCenter;
            image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            image.raycastTarget = true;
            if (dialog.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
        }

        internal static Button AddHeader(RectTransform dialog, string title)
        {
            var template = Template.Find("Dialog");
            var titleRect = CopyPart(template.Find("Language"), dialog, "Popup Title");
            Place(titleRect, .17f, .911f, .82f, .982f);
            var label = titleRect.GetComponent<TMP_Text>();
            label.text = title;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSize = label.fontSizeMax = 50;
            label.fontSizeMin = 22;
            label.margin = Vector4.zero;
            label.raycastTarget = false;

            var line = CopyPart(template.Find("TitleLine"), dialog, "Popup Title Line");
            Place(line, .05f, .893f, .95f, .909f);
            line.GetComponent<Image>().raycastTarget = false;

            var close = CopyPart(template.Find("Button_Close"), dialog, "Popup Close");
            Place(close, .876f, .923f, .975f, .984f);
            var closeIcon = (RectTransform)close.Find("Icon");
            Place(closeIcon, .25f, .25f, .75f, .75f);
            closeIcon.GetComponent<Image>().preserveAspect = true;
            closeIcon.GetComponent<Image>().raycastTarget = false;
            var button = close.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            return button;
        }

        internal static void ApplyCanvasOrder(Canvas canvas)
        {
            var source = Template.GetComponent<Canvas>();
            canvas.overrideSorting = source.overrideSorting;
            canvas.sortingLayerID = source.sortingLayerID;
            canvas.sortingOrder = source.sortingOrder;
        }

        private static Transform Template =>
            AssetDatabase.LoadAssetAtPath<GameObject>(MenuPrefabAuthoring.Folder + "/Popup_Container.prefab")
                .transform.Find("Language Modal");

        private static RectTransform CopyPart(Transform source, Transform parent, string name)
        {
            var part = parent.Find(name) as RectTransform;
            if (part == null) part = Object.Instantiate((RectTransform)source, parent, false);
            part.name = name;
            part.gameObject.SetActive(true);
            return part;
        }

        private static void Place(RectTransform part, float left, float bottom, float right, float top)
        {
            part.anchorMin = new Vector2(left, bottom);
            part.anchorMax = new Vector2(right, top);
            part.offsetMin = part.offsetMax = Vector2.zero;
        }
    }
}
