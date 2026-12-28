using System;
using MrX.Crafting;
using MrX.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    public static partial class EquipmentTooltipAuthoring
    {
        private const string EnhancementPath = "Assets/The Archer/Scriptables/Resources/Equipment/Equipment Enhancement.prefab";

        [MenuItem("Tools/MrX Studio/UI/Build Equipment Enhancement Popup")]
        private static void BuildEnhancementFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(BuildEnhancement);
        public static void BuildEnhancement()
        {
            var root = PrefabUtility.LoadPrefabContents(EnhancementPath);
            try
            {
                var view = root.GetComponent<EquipmentEnhancementPopup>();
                var props = new SerializedObject(view);
                if (props.FindProperty("fillStones").objectReferenceValue != null) return;

                // Extend the saved prefab so the equipment preview and existing styles stay editable.
                var panel = (RectTransform)root.transform.Find("Enhancement panel");
                var footer = (RectTransform)panel.Find("Costs and confirmation");
                var scroll = (ScrollRect)props.FindProperty("scroll").objectReferenceValue;
                var confirm = (Button)props.FindProperty("confirmButton").objectReferenceValue;
                var status = (TMP_Text)props.FindProperty("status").objectReferenceValue;
                var wallet = (TMP_Text)props.FindProperty("walletName").objectReferenceValue;
                var stoneTile = footer.Find("Enhancement Stone cost");
                var stoneName = stoneTile.Find("Resource name").GetComponent<TMP_Text>();
                var font = wallet.font;

                var bounds = Rect(root.transform, "Enhancement bounds");
                bounds.SetSiblingIndex(panel.GetSiblingIndex());
                Inset(bounds, 18, 18, 18, 18);
                panel.SetParent(bounds, false);
                var aspect = panel.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = 704f / 1040f;
                Inset((RectTransform)scroll.transform, 23, 275, 16, 82);
                footer.offsetMax = new Vector2(footer.offsetMax.x, 266);
                Box(status.rectTransform, 0, 1, 0, 37, 166);
                Box((RectTransform)confirm.transform.parent, 0, 1, 0, 46, 207);

                var goldIcon = wallet.transform.parent.Find("Cost icon").GetComponent<Image>();
                if (goldIcon.sprite == null)
                    goldIcon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/The Archer/Sprites/UI/Generic/ui_coin.png");
                var stoneIcon = stoneTile.Find("Cost icon").GetComponent<Image>();
                if (stoneIcon.sprite == null)
                {
                    var crafting = AssetDatabase.LoadAssetAtPath<CraftingDatabase>("Assets/The Archer/Scriptables/Resources/Crafting Database.asset");
                    stoneIcon.sprite = crafting?.Material(CraftingMaterial.RefinementEssence)?.icon;
                }
                stoneName.text = "Enhancement Stone";
                Link(props, "stoneName", stoneName);

                Link(props, "previousStone", StoneButton(footer, "Previous stone type", "‹", 0f, .10f, font));
                Link(props, "nextStone", StoneButton(footer, "Next stone type", "›", .109f, .209f, font));
                Link(props, "removeStone", StoneButton(footer, "Remove one stone", "−", .33f, .43f, font));
                Link(props, "addStone", StoneButton(footer, "Add one stone", "+", .439f, .539f, font));
                Link(props, "fillStones", StoneButton(footer, "Fill to 100%", "Fill to 100%", .55f, .80f, font));
                Link(props, "clearStones", StoneButton(footer, "Clear stones", "Clear", .81f, 1f, font));

                var selection = Text(footer, "Total stones selected", "0 enhancement stones selected", font, 18, Secondary, TextAlignmentOptions.MidlineLeft);
                Box(selection.rectTransform, 0, .57f, 0, 24, 114);
                Link(props, "selection", selection);
                var chance = Text(footer, "Success chance", "Enhancement chance: 0%", font, 19, Gold, TextAlignmentOptions.MidlineRight, true);
                Box(chance.rectTransform, .58f, 1, 0, 24, 114);
                Link(props, "chance", chance);
                var warning = Text(footer, "Failed attempt cost explanation", "A failed attempt consumes the selected stones and gold.", font,
                    17, Secondary, TextAlignmentOptions.Center);
                Box(warning.rectTransform, 0, 1, 0, 22, 141);

                props.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, EnhancementPath) == null)
                    throw new InvalidOperationException("Unable to save the Equipment Enhancement prefab.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Button StoneButton(RectTransform parent, string name, string caption, float left, float right, TMP_FontAsset font)
        {
            var button = Button(parent, name, Hex(0x284863));
            Box((RectTransform)button.transform, left, right, 0, 40, 69);
            Text(button.transform, "Label", caption, font, 21, Ink, TextAlignmentOptions.Center, true);
            return button;
        }
    }
}
