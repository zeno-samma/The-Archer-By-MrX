using System;
using MrX.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MrX.EditorTools
{
    public static partial class EquipmentTooltipAuthoring
    {
        private const string EnhancementPath = "Assets/The Archer/Scriptables/Resources/Equipment/Equipment Enhancement.prefab";

        [MenuItem("Tools/MrX Studio/UI/Build Equipment Enhancement Popup")]
        public static void BuildEnhancement()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");
            if (font == null) throw new InvalidOperationException("The menu font is missing.");

            var root = Rect(null, "Equipment Enhancement");
            try
            {
                var canvas = root.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 78;
                root.gameObject.AddComponent<GraphicRaycaster>();
                root.gameObject.AddComponent<LocalizedMenuScope>();
                var view = root.gameObject.AddComponent<EquipmentEnhancementPopup>();
                var props = new SerializedObject(view);

                var backdrop = Button(root, "Tap outside to close", new Color32(5, 13, 28, 180));
                backdrop.transition = Selectable.Transition.None;
                backdrop.navigation = new Navigation { mode = Navigation.Mode.None };
                Link(props, "backdrop", backdrop);

                var panel = Rect(root, "Enhancement panel");
                panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
                panel.sizeDelta = new Vector2(704, 876);
                Paint(panel, Hex(0x091624));
                var inner = Rect(panel, "Inner panel");
                Inset(inner, 5, 5, 5, 5);
                Paint(inner, Hex(0x172D47)).raycastTarget = false;
                Link(props, "panel", panel);

                var strip = Rect(panel, "Title underline");
                Box(strip, .035f, .965f, 0, 2, 70);
                Paint(strip, Hex(0x41657D), false).raycastTarget = false;
                var title = Text(panel, "Title", "Enhance equipment", font, 33, Ink, TextAlignmentOptions.MidlineLeft, true);
                Box(title.rectTransform, .035f, .855f, 0, 56, 8);
                var closeArea = Rect(panel, "Close");
                Box(closeArea, .887f, .963f, 0, 48, 15);
                var close = Button(closeArea, "Close popup", Hex(0x284863));
                Text(close.transform, "Close icon", "×", font, 34, Ink, TextAlignmentOptions.Center, true);
                Link(props, "closeButton", close);

                var scrollArea = Rect(panel, "Item detail scroll");
                Inset(scrollArea, 23, 166, 16, 82);
                Paint(scrollArea, new Color32(0, 0, 0, 0), false);
                var scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 54;
                var viewport = Rect(scrollArea, "Viewport");
                Inset(viewport, 0, 0, 13, 0);
                viewport.gameObject.AddComponent<RectMask2D>();
                scroll.viewport = viewport;
                var details = BuildBody(viewport, font, compact: false, upgradePreview: true);
                scroll.content = (RectTransform)details.transform;
                var track = Rect(scrollArea, "Scroll track");
                track.anchorMin = new Vector2(1, 0);
                track.offsetMin = new Vector2(-8, 0);
                track.offsetMax = Vector2.zero;
                Paint(track, Hex(0x102337), false);
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                var handle = Rect(Rect(track, "Sliding area"), "Handle");
                bar.handleRect = handle;
                bar.targetGraphic = Paint(handle, Hex(0x6CB5CF));
                scroll.verticalScrollbar = bar;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                Link(props, "scroll", scroll);
                Link(props, "details", details);

                var footer = Rect(panel, "Costs and confirmation");
                footer.anchorMin = Vector2.zero;
                footer.anchorMax = Vector2.right;
                footer.offsetMin = new Vector2(23, 13);
                footer.offsetMax = new Vector2(-23, 158);
                var goldLabels = CostTile(footer, "Gold", 0f, .488f, Gold, font, out var goldIcon);
                var stoneLabels = CostTile(footer, "Enhancement Stone", .512f, 1f, Hex(0x7FD9F6), font, out var stoneIcon);
                Link(props, "walletIcon", goldIcon);
                Link(props, "walletName", goldLabels.name);
                Link(props, "walletCounts", goldLabels.counts);
                Link(props, "stoneIcon", stoneIcon);
                Link(props, "stoneCounts", stoneLabels.counts);

                var status = Text(footer, "Status", string.Empty, font, 20, Secondary, TextAlignmentOptions.Center);
                Box(status.rectTransform, 0, 1, 0, 27, 66);
                Link(props, "status", status);

                var confirmArea = Rect(footer, "Confirm area");
                Box(confirmArea, 0, 1, 0, 48, 97);
                var confirm = Button(confirmArea, "Confirm enhancement", Hex(0xE9AA43));
                Text(confirm.transform, "Confirm label", "Enhance", font, 26, Hex(0x1D2732), TextAlignmentOptions.Center, true);
                Link(props, "confirmButton", confirm);
                props.ApplyModifiedPropertiesWithoutUndo();

                root.gameObject.SetActive(false);
                if (PrefabUtility.SaveAsPrefabAsset(root.gameObject, EnhancementPath) == null)
                    throw new InvalidOperationException("Unable to save the Equipment Enhancement prefab.");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static (TMP_Text name, TMP_Text counts) CostTile(RectTransform footer, string name, float left, float right,
            Color accent, TMP_FontAsset font, out Image icon)
        {
            var tile = Rect(footer, name + " cost");
            Box(tile, left, right, 0, 63, 0);
            Paint(tile, Hex(0x112337)).raycastTarget = false;
            var iconRect = Rect(tile, "Cost icon");
            Box(iconRect, .025f, .157f, 0, 41, 11);
            icon = Paint(iconRect, Color.white, false);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var label = Text(tile, "Resource name", name, font, 22, accent, TextAlignmentOptions.MidlineLeft, true);
            Box(label.rectTransform, .181f, .981f, 0, 24, 6);
            var counts = Text(tile, "Owned and required", string.Empty, font, 20, Ink, TextAlignmentOptions.MidlineLeft);
            Box(counts.rectTransform, .181f, .981f, 0, 23, 32);
            return (label, counts);
        }
    }
}
