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
        private const string Path = "Assets/The Archer/Scriptables/Resources/Equipment/Equipment Tooltip.prefab";
        private const string ComparisonPath = "Assets/The Archer/Scriptables/Resources/Equipment/Equipment Comparison Popup.prefab";
        private const string EquippedDetailsPath = "Assets/The Archer/Scriptables/Resources/Equipment/Equipped Item Details.prefab";
        private static readonly Color Ink = new Color32(243, 248, 255, 255);
        private static readonly Color Secondary = new Color32(174, 198, 220, 255);
        private static readonly Color Gold = new Color32(255, 203, 112, 255);
        private static readonly Color Green = new Color32(168, 236, 202, 255);

        [MenuItem("Tools/MrX Studio/UI/Build Equipment Tooltip")]
        private static void BuildFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Build);
        public static void Build()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");
            if (font == null) throw new InvalidOperationException("The menu font is missing.");
            var root = Rect(null, "Equipment Tooltip");
            try
            {
                var group = root.gameObject.AddComponent<CanvasGroup>();
                var canvas = root.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 75;
                root.gameObject.AddComponent<GraphicRaycaster>();
                root.gameObject.AddComponent<LocalizedMenuScope>();
                var component = root.gameObject.AddComponent<EquipmentTooltip>();
                var props = new SerializedObject(component);
                Link(props, "interaction", group);

                var shade = Rect(root, "Tap outside to close");
                var shadeImage = Paint(shade, new Color32(5, 13, 28, 166), false);
                var backdrop = shade.gameObject.AddComponent<Button>();
                backdrop.targetGraphic = shadeImage;
                backdrop.transition = Selectable.Transition.None;
                backdrop.navigation = new Navigation { mode = Navigation.Mode.None };
                Link(props, "backdrop", backdrop);

                var panel = Rect(root, "Navy equipment panel");
                panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
                panel.sizeDelta = new Vector2(704, 1136);
                var panelImage = Paint(panel, Hex(0x091624));
                var inner = Rect(panel, "Inner panel");
                Inset(inner, 5, 5, 5, 5);
                Paint(inner, Hex(0x172D47)).raycastTarget = false;
                var border = Rect(panel, "Gold rim");
                Box(border, .27f, .73f, 0, 4, 6);
                Paint(border, Hex(0xB88A4B), false).raycastTarget = false;
                Link(props, "panel", panel);

                var view = Rect(panel, "Scrollable content viewport");
                Inset(view, 23, 86, 23, 16);
                Paint(view, new Color32(0, 0, 0, 0), false);
                view.gameObject.AddComponent<RectMask2D>();
                var scroll = view.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 54;
                scroll.viewport = view;
                var body = BuildBody(view, font, false, includeSetText: true);
                scroll.content = (RectTransform)body.transform;
                Link(props, "viewport", view);
                Link(props, "scroll", scroll);
                Link(props, "body", body);

                var footer = Rect(panel, "Inspect other item actions");
                footer.anchorMin = new Vector2(0, 0);
                footer.anchorMax = new Vector2(1, 0);
                footer.pivot = new Vector2(.5f, 0);
                footer.offsetMin = new Vector2(23, 14);
                footer.offsetMax = new Vector2(-23, 68);
                var action = Button(footer, "Compare or manage equipment", Hex(0x216591));
                var actionLabel = Text(action.transform, "Action label", "Compare", font, 24, Ink, TextAlignmentOptions.Center, true);
                Link(props, "footer", footer.gameObject);
                Link(props, "action", action);
                Link(props, "actionLabel", actionLabel);
                AddEquippedActions(footer, props, font);

                var closeArea = Rect(panel, "Close");
                closeArea.anchorMin = closeArea.anchorMax = Vector2.one;
                closeArea.pivot = Vector2.one;
                closeArea.anchoredPosition = new Vector2(-21, -22);
                closeArea.sizeDelta = new Vector2(52, 52);
                var close = Button(closeArea, "Close equipment tooltip", Hex(0x284863));
                Text(close.transform, "Close icon", "×", font, 36, Ink, TextAlignmentOptions.Center, true);
                close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = action };
                action.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = close };
                Link(props, "close", close);

                props.ApplyModifiedPropertiesWithoutUndo();
                root.gameObject.SetActive(false);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Path);
                if (prefab == null) throw new InvalidOperationException("Unable to save Equipment Tooltip prefab.");
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        [MenuItem("Tools/MrX Studio/UI/Build Equipped Tooltip Actions")]
        private static void BuildEquippedActionsFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(BuildEquippedActions);
        public static void BuildEquippedActions()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");
            if (font == null) throw new InvalidOperationException("The menu font is missing.");
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var props = new SerializedObject(root.GetComponent<EquipmentTooltip>());
                var footer = (RectTransform)((GameObject)props.FindProperty("footer").objectReferenceValue).transform;
                var previous = footer.Find("Equipped item actions");
                if (previous != null) Object.DestroyImmediate(previous.gameObject);
                AddEquippedActions(footer, props, font);
                props.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, Path) == null)
                    throw new InvalidOperationException("Unable to save Equipment Tooltip actions.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void AddEquippedActions(RectTransform footer, SerializedObject props, TMP_FontAsset font)
        {
            var group = Rect(footer, "Equipped item actions");
            group.anchorMin = Vector2.zero;
            group.anchorMax = Vector2.right;
            group.offsetMin = Vector2.zero;
            group.offsetMax = new Vector2(0, 238);

            var actions = Rect(group, "Bottom actions");
            actions.anchorMin = Vector2.zero;
            actions.anchorMax = Vector2.right;
            actions.offsetMin = Vector2.zero;
            actions.offsetMax = new Vector2(0, 54);
            var unequip = EquippedAction(actions, "Unequip", 0f, .49f, Hex(0x29435E), Ink, font, out var unequipLabel);
            var enhance = EquippedAction(actions, "Enhance", .51f, 1f, Hex(0xFFC660), Hex(0x1E293D), font, out _);
            var sockets = AddEquippedSocketStrip(group, font);
            group.gameObject.SetActive(false);
            Link(props, "equippedActions", group.gameObject);
            Link(props, "unequip", unequip);
            Link(props, "unequipLabel", unequipLabel);
            Link(props, "enhance", enhance);
            Link(props, "socketPanel", sockets);
        }

        private static EquipmentRuneSocketPanel AddEquippedSocketStrip(RectTransform group, TMP_FontAsset font)
        {
            const string path = "Assets/The Archer/Scriptables/Resources/Equipment Rune Sockets.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException($"The equipment socket prefab is missing at {path}.");

            var frame = Rect(group, "Socket strip frame");
            Inset(frame, 0, 62, 0, 0);
            Paint(frame, Hex(0x0D2134)).raycastTarget = false;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, frame);
            var pane = (RectTransform)instance.transform;
            pane.anchorMin = Vector2.zero;
            pane.anchorMax = Vector2.one;
            Inset(pane, 0, 0, 0, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pane);
            var panel = instance.GetComponent<EquipmentRuneSocketPanel>();
            var socketProps = new SerializedObject(panel);
            var title = (TMP_Text)socketProps.FindProperty("title").objectReferenceValue;
            title.font = font;
            title.fontSize = title.fontSizeMax = 19f;
            title.fontSizeMin = 15f;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.color = Secondary;
            Box(title.rectTransform, .035f, .965f, 0, 21, 2);
            PrefabUtility.RecordPrefabInstancePropertyModifications(title);
            PrefabUtility.RecordPrefabInstancePropertyModifications(title.rectTransform);
            var divider = (RectTransform)pane.Find("Header Divider");
            Box(divider, .035f, .965f, 0, 1, 24);
            PrefabUtility.RecordPrefabInstancePropertyModifications(divider);

            var slots = socketProps.FindProperty("sockets");
            if (slots.arraySize != MrX.Armory.EquipmentRuneSockets.MaxSockets)
                throw new InvalidOperationException("The equipment socket prefab must contain five socket buttons.");
            for (int index = 0; index < slots.arraySize; index++)
            {
                var slot = slots.GetArrayElementAtIndex(index);
                var socket = (Button)slot.FindPropertyRelative("button").objectReferenceValue;
                var rect = (RectTransform)socket.transform;
                rect.anchorMin = rect.anchorMax = new Vector2((index + .5f) / slots.arraySize, 1);
                rect.anchoredPosition = new Vector2(0, -87);
                rect.localScale = new Vector3(1.18f, 1.18f, 1f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rect);

                var bonus = Text(pane, "Socket " + (index + 1) + " rune bonus", string.Empty,
                    font, 17, Green, TextAlignmentOptions.Midline, true);
                bonus.fontSizeMin = 9;
                Box(bonus.rectTransform, index / (float)slots.arraySize + .012f,
                    (index + 1f) / slots.arraySize - .012f, 0, 20, 150);
                bonus.gameObject.SetActive(false);
                slot.FindPropertyRelative("bonus").objectReferenceValue = bonus;
            }
            socketProps.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(panel);

            return panel;
        }

        private static Button EquippedAction(RectTransform parent, string caption, float left, float right,
            Color background, Color ink, TMP_FontAsset font, out TMP_Text label)
        {
            var button = Button(parent, caption, background);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(left, 0);
            rect.anchorMax = new Vector2(right, 1);
            label = Text(rect, "Action label", caption, font, 24, ink, TextAlignmentOptions.Center, true);
            Inset(label.rectTransform, 5, 2, 5, 2);
            return button;
        }

        [MenuItem("Tools/MrX Studio/UI/Build Full Equipment Comparison")]
        private static void BuildComparisonFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(BuildComparison);
        public static void BuildComparison()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");
            var root = PrefabUtility.LoadPrefabContents(ComparisonPath);
            try
            {
                var props = new SerializedObject(root.GetComponent<EquipmentComparisonPopup>());
                var panel = (RectTransform)root.transform.Find("Safe Comparison Area/Comparison Panel");
                var heading = (RectTransform)panel.Find("Comparison heading");
                var actions = (RectTransform)panel.Find("Comparison actions");
                var close = (Button)props.FindProperty("closeButton").objectReferenceValue;
                for (int i = panel.childCount - 1; i >= 0; i--)
                {
                    var child = panel.GetChild(i);
                    if (child != heading && child != actions && !close.transform.IsChildOf(child) && child != close.transform)
                        Object.DestroyImmediate(child.gameObject);
                }
                foreach (var layout in panel.GetComponents<LayoutGroup>()) Object.DestroyImmediate(layout);
                foreach (var fitter in panel.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(fitter);
                panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
                panel.anchoredPosition = Vector2.zero;
                panel.sizeDelta = new Vector2(920, 1200);
                Link(props, "panel", panel);
                panel.GetComponent<Image>().color = Hex(0x17314B);

                Box(heading, 0, 1, 0, 98, 9);
                actions.anchorMin = Vector2.zero;
                actions.anchorMax = Vector2.right;
                Inset(actions, 18, 12, 18, -79);

                var roleRow = Rect(panel, "Comparison roles");
                Box(roleRow, .025f, .975f, 0, 48, 111);
                CompareRole(roleRow, "Equipped equipment", 0f, .491f, Hex(0x24435D), font);
                CompareRole(roleRow, "In bag", .509f, 1f, Hex(0x23526A), font);

                var viewport = Rect(panel, "Scrollable comparison");
                Inset(viewport, 16, 88, 16, 167);
                Paint(viewport, Hex(0x0F2236), false);
                viewport.gameObject.AddComponent<RectMask2D>();
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 54;
                scroll.viewport = viewport;

                var columns = Rect(viewport, "Equipment columns");
                columns.anchorMin = new Vector2(0, 1);
                columns.anchorMax = Vector2.one;
                columns.pivot = new Vector2(.5f, 1);
                columns.offsetMin = columns.offsetMax = Vector2.zero;
                var row = columns.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.padding = new RectOffset(9, 9, 8, 10);
                row.spacing = 13;
                row.childControlWidth = row.childForceExpandWidth = true;
                row.childControlHeight = true;
                row.childForceExpandHeight = false;
                columns.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                scroll.content = columns;

                var equipped = BuildBody(columns, font, true, false);
                equipped.name = "Equipped item details";
                var candidate = BuildBody(columns, font, true, false);
                candidate.name = "Bag item details";
                Link(props, "equippedBody", equipped);
                Link(props, "selectedBody", candidate);
                Link(props, "comparisonScroll", scroll);
                close.transform.SetAsLastSibling();
                props.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, ComparisonPath) == null)
                    throw new InvalidOperationException("Unable to save equipment comparison.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void CompareRole(RectTransform row, string title, float left, float right, Color background,
            TMP_FontAsset font)
        {
            var role = Rect(row, title);
            role.anchorMin = new Vector2(left, 0);
            role.anchorMax = new Vector2(right, 1);
            Paint(role, background).raycastTarget = false;
            Text(role, title + " label", title, font, 27, Ink, TextAlignmentOptions.Center, true);
        }

        [MenuItem("Tools/MrX Studio/UI/Build Equipped Item Detail Content")]
        private static void BuildEquippedDetailsFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(BuildEquippedDetails);
        public static void BuildEquippedDetails()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");
            var root = PrefabUtility.LoadPrefabContents(EquippedDetailsPath);
            try
            {
                var props = new SerializedObject(root.GetComponent<EquippedItemDetailsPopup>());
                var scroll = (ScrollRect)props.FindProperty("equipmentScroll").objectReferenceValue;
                if (scroll.content != null) Object.DestroyImmediate(scroll.content.gameObject);
                var details = BuildBody(scroll.viewport, font, false, includeIdentity: false);
                scroll.content = (RectTransform)details.transform;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 54;
                Inset(scroll.viewport, 16, 14, 23, 14);
                var panel = scroll.GetComponent<Image>();
                panel.color = Hex(0x172D47);

                var track = scroll.transform.Find("Details scroll track") as RectTransform;
                if (track != null) Object.DestroyImmediate(track.gameObject);
                track = Rect(scroll.transform, "Details scroll track");
                track.anchorMin = new Vector2(1, 0);
                track.offsetMin = new Vector2(-13, 20);
                track.offsetMax = new Vector2(-5, -20);
                var trackImage = Paint(track, Hex(0x112539), false);
                var scrollbar = track.gameObject.AddComponent<Scrollbar>();
                scrollbar.direction = Scrollbar.Direction.BottomToTop;
                scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
                var slide = Rect(track, "Sliding area");
                var thumb = Rect(slide, "Thumb");
                scrollbar.handleRect = thumb;
                scrollbar.targetGraphic = Paint(thumb, Hex(0x6CB5CF));
                trackImage.raycastTarget = true;
                scroll.verticalScrollbar = scrollbar;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                Link(props, "equipmentDetails", details);
                props.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, EquippedDetailsPath) == null)
                    throw new InvalidOperationException("Unable to save equipped item detail content.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Tools/MrX Studio/UI/Build Equipped Set Text")]
        private static void BuildEquippedSetTextFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(BuildEquippedSetText);
        public static void BuildEquippedSetText()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/The Archer/Scriptables/Resources/Menu Latin Font.asset");
            if (font == null) throw new InvalidOperationException("The menu font is missing.");
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var detail = root.GetComponentInChildren<EquipmentDetailBody>(true);
                var props = new SerializedObject(detail);
                var section = (GameObject)props.FindProperty("setSection").objectReferenceValue;
                var cards = (RectTransform)section.transform.Find("Ten set pieces");
                var existing = section.transform.Find("Compact set piece names");
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
                AddCompactSetPieceText(cards, props, font);
                props.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, Path) == null)
                    throw new InvalidOperationException("Unable to save the equipped set text.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static EquipmentDetailBody BuildBody(RectTransform parent, TMP_FontAsset font, bool compact,
            bool fitHeight = true, bool includeIdentity = true, bool upgradePreview = false, bool includeSetText = false)
        {
            var body = Rect(parent, "Equipment information");
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = Vector2.one;
            body.pivot = new Vector2(.5f, 1);
            Flow(body, compact ? 7 : 9);
            if (fitHeight) body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var detail = body.gameObject.AddComponent<EquipmentDetailBody>();
            var props = new SerializedObject(detail);
            Link(props, "abilityDatabase", AssetDatabase.LoadAssetAtPath<MrX.Abilities.AbilitiesDatabase>(
                "Assets/The Archer/Scriptables/Abilities/Abilities Database.asset"));
            Header(body, props, font, compact, includeIdentity, upgradePreview);
            Attack(body, props, font);
            Stats(body, props, font, compact, upgradePreview);
            Set(body, props, font, compact, includeSetText);
            Notes(body, props, font, "Abilities", "abilitySection", "abilitiesLabel");
            Enhancement(body, props, font);
            Notes(body, props, font, "Upgrade", "progressionSection", "progressionLabel");
            if (compact)
            {
                var width = body.gameObject.AddComponent<LayoutElement>();
                width.minWidth = width.preferredWidth = 0;
                width.flexibleWidth = 1;
                foreach (var text in body.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.fontSizeMax = Mathf.Min(text.fontSizeMax, 23);
                    text.fontSizeMin = Mathf.Min(text.fontSizeMin, 13);
                }
            }

            props.ApplyModifiedPropertiesWithoutUndo();
            return detail;
        }

        private static void Notes(RectTransform body, SerializedObject props, TMP_FontAsset font,
            string heading, string sectionField, string labelField)
        {
            var section = Rect(body, heading + " section");
            Flow(section, 4);
            Heading(section, heading, font);
            var text = Text(section, "Information", string.Empty, font, 22, Secondary, TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = false;
            text.fontSize = 20;
            text.margin = new Vector4(5, 3, 5, 6);
            Link(props, sectionField, section.gameObject);
            Link(props, labelField, text);
        }

        private static void Header(RectTransform body, SerializedObject props, TMP_FontAsset font, bool compact,
            bool includeIdentity, bool upgradePreview)
        {
            var titleRow = Row(body, "Item identity", 124);
            var iconFrame = Rect(titleRow, "Item art frame");
            Box(iconFrame, 0, .171f, 0, 118, 4);
            Paint(iconFrame, Hex(0x335872));
            var rim = Rect(iconFrame, "Inset art frame");
            Inset(rim, 3, 3, 3, 3);
            Paint(rim, Hex(0x102C43));
            var iconRect = Rect(rim, "Equipment icon");
            Inset(iconRect, 7, 7, 7, 7);
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Link(props, "icon", icon);
            var name = Text(titleRow, "Item name", "Sunwood Bow", font, 41, Ink, TextAlignmentOptions.MidlineLeft, true);
            float titleRight = upgradePreview ? .755f : (compact ? .98f : .789f);
            Box(name.rectTransform, compact ? .225f : .199f, titleRight, 0, compact ? 57 : 51, 3);
            name.textWrappingMode = TextWrappingModes.Normal;
            name.overflowMode = TextOverflowModes.Ellipsis;
            Link(props, "title", name);
            var badge = Rect(titleRow, "Enhancement badge");
            float badgeLeft = upgradePreview ? .765f : (compact ? .69f : .779f);
            float badgeRight = upgradePreview ? .99f : (compact ? .985f : .89f);
            Box(badge, badgeLeft, badgeRight, 0, compact ? 24 : 40, compact ? 99 : 15);
            Paint(badge, Hex(0x40362C));
            Link(props, "enhancementLabel", Text(badge, "Current enhancement", "+0", font, 27, Gold, TextAlignmentOptions.Center, true));
            var classification = Text(titleRow, "Type and hero classes", "Weapon", font, 22, Secondary, TextAlignmentOptions.MidlineLeft);
            Box(classification.rectTransform, compact ? .225f : .199f, .987f, 0, compact ? 35 : 30, compact ? 57 : 64);
            classification.textWrappingMode = TextWrappingModes.Normal;
            classification.overflowMode = TextOverflowModes.Ellipsis;
            var rarity = Text(titleRow, "Rarity", "Common", font, 19, Gold, TextAlignmentOptions.MidlineLeft, true);
            Box(rarity.rectTransform, compact ? .225f : .199f, compact ? .68f : .76f, 0, 24, 96);
            Link(props, "itemRarity", rarity);
            titleRow.gameObject.SetActive(includeIdentity);
            Link(props, "classification", classification);

            var levels = Row(body, "Account requirement and equipment tier", 76);
            Link(props, "requirement", InfoTile(levels, "Account level", "Required account level", "Level 50", font, 0, .492f, Gold));
            Link(props, "tier", InfoTile(levels, "Tier", "Equipment Tier", "Level 5", font, .508f, 1, Ink));
        }

        private static void Attack(RectTransform body, SerializedObject props, TMP_FontAsset font)
        {
            var block = Rect(body, "Weapon attack range");
            Flow(block, 3);
            Heading(block, "Base Attack", font);
            var row = Row(block, "Attack limits", 76);
            Link(props, "attackMin", InfoTile(row, "Weapon Min", "Minimum", "85", font, 0, .492f, Gold));
            Link(props, "attackMax", InfoTile(row, "Weapon Max", "Maximum", "90", font, .508f, 1, Gold));
            Link(props, "attackBlock", block.gameObject);
        }

        private static void Stats(RectTransform body, SerializedObject props, TMP_FontAsset font, bool compact, bool upgradePreview)
        {
            Heading(body, "Bonus Stats", font, out var headingText);
            Link(props, "statsTitle", headingText);
            var table = Rect(body, "Rolled stat table");
            Paint(table, Hex(0x0D2136)).raycastTarget = false;
            Flow(table, 0);
            var head = Row(table, "Stat column headings", 30);
            float nameRight = upgradePreview ? .368f : .5f;
            float valueLeft = upgradePreview ? .381f : .51f;
            Column(head, "Stat", 17, Secondary, .026f, nameRight, font, false);
            if (!compact)
            {
                var valueHeading = Column(head, upgradePreview ? "Current → Next" : "Rolled value",
                    17, Secondary, valueLeft, .716f, font, true);
                if (upgradePreview) Link(props, "statValueHeading", valueHeading);
            }
            Column(head, "Min–Max", 17, Secondary, .731f, .968f, font, true);
            var rows = props.FindProperty("stats");
            rows.arraySize = 9;
            for (int i = 0; i < rows.arraySize; i++)
            {
                var row = Row(table, "Stat row " + (i + 1), compact ? 55 : 39);
                if (i % 2 == 0) Paint(row, Hex(0x19334C)).raycastTarget = false;
                var data = rows.GetArrayElementAtIndex(i);
                Link(data, "root", row.gameObject);
                var name = Column(row, "Physical Attack", 23, Ink, .026f, nameRight + .011f, font, false);
                var value = Column(row, upgradePreview ? "+46 → +51" : "+46", 23, Green, valueLeft + .007f, .716f, font, true, true);
                var range = Column(row, "41–50", 22, Gold, .728f, .968f, font, true);
                if (compact)
                {
                    Box(name.rectTransform, .03f, .72f, 0, 26, 1);
                    Box(value.rectTransform, .03f, .37f, 0, 24, 28);
                    value.alignment = TextAlignmentOptions.MidlineLeft;
                    Box(range.rectTransform, .4f, .97f, 0, 24, 28);
                    var delta = Column(row, "Change", 19, Green, .73f, .97f, font, true, true);
                    Box(delta.rectTransform, .73f, .97f, 0, 26, 1);
                    Link(data, "change", delta);
                }
                Link(data, "name", name);
                Link(data, "value", value);
                Link(data, "range", range);
                row.gameObject.SetActive(i < 3);
            }
        }

        private static void Set(RectTransform parent, SerializedObject props, TMP_FontAsset font, bool compact, bool includeSetText)
        {
            var body = Rect(parent, "Equipment set section");
            Flow(body, 6);
            Link(props, "setSection", body.gameObject);
            var heading = Heading(body, "Set Bonuses", font);
            Link(props, "setCount", Counter(heading, "0/10", font, Hex(0x244A60), Ink));
            var row = Row(body, "Equipment set name", 29);
            Link(props, "setName", Text(row, "Set name", "Sunstone Set", font, 22, Gold, TextAlignmentOptions.MidlineLeft, true));
            var items = Rect(body, "Ten set pieces");
            Flow(items, 5);
            var pieces = props.FindProperty("pieces");
            pieces.arraySize = 10;
            if (compact)
            {
                for (int i = 0; i < pieces.arraySize; i++)
                    Piece(Row(items, "Set slot " + (i + 1), 34), pieces.GetArrayElementAtIndex(i), font, 0, 1);
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    var pair = Row(items, "Set slot pair " + (i + 1), 41);
                    Piece(pair, pieces.GetArrayElementAtIndex(2 * i), font, 0, .493f);
                    Piece(pair, pieces.GetArrayElementAtIndex(2 * i + 1), font, .507f, 1);
                }
            }
            if (includeSetText) AddCompactSetPieceText(items, props, font);
            MilestoneRows(body, props.FindProperty("setBonuses"), font, false);
        }

        private static void AddCompactSetPieceText(RectTransform cards, SerializedObject props, TMP_FontAsset font)
        {
            var section = Rect(cards.parent, "Compact set piece names");
            section.SetSiblingIndex(cards.GetSiblingIndex() + 1);
            Flow(section, 3);
            Link(props, "setPieceCards", cards.gameObject);
            Link(props, "setPieceText", section.gameObject);
            var rows = props.FindProperty("setPieceTextRows");
            rows.arraySize = 2;
            for (int i = 0; i < rows.arraySize; i++)
            {
                var label = Text(section, "Set piece names " + (i + 1), string.Empty, font, 18, Secondary,
                    TextAlignmentOptions.MidlineLeft);
                label.fontSizeMin = 12;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.margin = new Vector4(3, 0, 3, 0);
                var layout = label.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = layout.preferredHeight = 25;
                rows.GetArrayElementAtIndex(i).objectReferenceValue = label;
            }
            section.gameObject.SetActive(false);
        }

        private static void Piece(RectTransform parent, SerializedProperty props, TMP_FontAsset font, float left, float right)
        {
            var card = Rect(parent, "Set item");
            card.anchorMin = new Vector2(left, 0);
            card.anchorMax = new Vector2(right, 1);
            Paint(card, Hex(0x233D56)).raycastTarget = false;
            var iconArea = Rect(card, "Set item icon");
            Inset(iconArea, 6, 4, 4, 4);
            iconArea.anchorMax = new Vector2(.13f, 1);
            var icon = iconArea.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var name = Column(card, "Sunwood Bow", 19, Secondary, .15f, .885f, font, false);
            var marker = Rect(card, "Equipped state");
            marker.anchorMin = marker.anchorMax = new Vector2(.94f, .5f);
            marker.sizeDelta = new Vector2(9, 9);
            var markerImage = Paint(marker, Secondary, false);
            markerImage.raycastTarget = false;
            Link(props, "root", card.gameObject);
            Link(props, "icon", icon);
            Link(props, "name", name);
            Link(props, "marker", markerImage);
        }

        private static void Enhancement(RectTransform parent, SerializedObject props, TMP_FontAsset font)
        {
            var body = Rect(parent, "Enhancement section");
            Flow(body, 6);
            Link(props, "enhancementSection", body.gameObject);
            var heading = Heading(body, "Enhancement", font);
            Link(props, "enhancementCount", Counter(heading, "0/8", font, Hex(0x45382D), Gold));
            MilestoneRows(body, props.FindProperty("enhancementBonuses"), font, true);
        }

        private static void MilestoneRows(RectTransform body, SerializedProperty rows, TMP_FontAsset font, bool enhancement)
        {
            rows.arraySize = 2;
            for (int i = 0; i < rows.arraySize; i++)
            {
                var row = Row(body, (enhancement ? "Enhancement bonus " : "Equipped set bonus ") + (i + 1), enhancement ? 48 : 40);
                var background = Paint(row, Hex(0x172B40));
                background.raycastTarget = false;
                var data = rows.GetArrayElementAtIndex(i);
                Link(data, "root", row.gameObject);
                Link(data, "background", background);
                Link(data, "threshold", Column(row, enhancement ? "+4" : "2 pieces", 18, Secondary, .029f, .188f, font, false, true));
                Link(data, "name", Column(row, enhancement ? "HP Recovery per second" : "Max HP", 22, Ink, .21f, .801f, font, false));
                Link(data, "value", Column(row, "+5", 22, Secondary, .805f, .971f, font, true, true));
            }
        }

        private static TMP_Text InfoTile(RectTransform parent, string name, string caption, string placeholder, TMP_FontAsset font,
            float left, float right, Color valueColor)
        {
            var tile = Rect(parent, name);
            tile.anchorMin = new Vector2(left, 0);
            tile.anchorMax = new Vector2(right, 1);
            Paint(tile, Hex(0x12253D)).raycastTarget = false;
            var label = Text(tile, "Label", caption, font, 20, Secondary, TextAlignmentOptions.MidlineLeft);
            Box(label.rectTransform, .05f, .95f, 0, 31, 4);
            var value = Text(tile, "Value", placeholder, font, 29, valueColor, TextAlignmentOptions.MidlineLeft, true);
            Box(value.rectTransform, .05f, .95f, 0, 35, 33);
            return value;
        }

        private static RectTransform Heading(RectTransform parent, string title, TMP_FontAsset font) =>
            Heading(parent, title, font, out _);

        private static RectTransform Heading(RectTransform parent, string title, TMP_FontAsset font, out TMP_Text headingText)
        {
            var row = Row(parent, title, 39);
            var stripe = Rect(row, "Section accent");
            stripe.anchorMin = new Vector2(.003f, .14f);
            stripe.anchorMax = new Vector2(.011f, .87f);
            Paint(stripe, Hex(0x65BED2), false).raycastTarget = false;
            headingText = Column(row, title, 27, Ink, .025f, .828f, font, false, true);
            return row;
        }

        private static TMP_Text Counter(RectTransform row, string placeholder, TMP_FontAsset font, Color background, Color ink)
        {
            var frame = Rect(row, "Progress count badge");
            Inset(frame, 0, 3, 0, 3);
            frame.anchorMin = new Vector2(.853f, 0);
            Paint(frame, background).raycastTarget = false;
            return Text(frame, "Progress count", placeholder, font, 22, ink, TextAlignmentOptions.Center, true);
        }

        private static void Flow(RectTransform parent, float spacing)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
        }

        private static RectTransform Row(RectTransform parent, string name, float height)
        {
            var row = Rect(parent, name);
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = height;
            return row;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.layer = 5;
            var rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void Inset(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Box(RectTransform rect, float left, float right, float y, float height, float down)
        {
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(0, y - down - height);
            rect.offsetMax = new Vector2(0, y - down);
        }

        private static Button Button(RectTransform parent, string name, Color background)
        {
            var rect = Rect(parent, name);
            var image = Paint(rect, background);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private static Image Paint(RectTransform rect, Color color, bool rounded = true)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded)
            {
                image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        private static TMP_Text Column(RectTransform row, string value, int size, Color ink, float left, float right,
            TMP_FontAsset font, bool rightAlign, bool bold = false)
        {
            var text = Text(row, value, value, font, size, ink, rightAlign ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft, bold);
            text.rectTransform.anchorMin = new Vector2(left, 0);
            text.rectTransform.anchorMax = new Vector2(right, 1);
            return text;
        }

        private static TMP_Text Text(Transform parent, string name, string value, TMP_FontAsset font, int size, Color color,
            TextAlignmentOptions alignment, bool bold = false)
        {
            var text = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Min(size, 13);
            text.fontSizeMax = size;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Color Hex(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);

        private static void Link(SerializedObject props, string name, Object value) => props.FindProperty(name).objectReferenceValue = value;
        private static void Link(SerializedProperty props, string name, Object value) => props.FindPropertyRelative(name).objectReferenceValue = value;
    }
}
