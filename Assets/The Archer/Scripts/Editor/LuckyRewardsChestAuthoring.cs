using System;
using MrX.Armory;
using MrX.Currency;
using MrX.Rewards;
using MrX.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    public static partial class LuckyRewardsAuthoring
    {
        private const string EquipmentChestPopupPath = Folder + "/Gem Chest Popup.prefab";
        private const string ChestIconFolder =
            "Assets/The Archer/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprite/Components/IconMisc";

        private static readonly Color32 Navy = new Color32(14, 31, 59, 255);
        private static readonly Color32 Slate = new Color32(22, 46, 79, 255);
        private static readonly Color32 White = new Color32(239, 246, 255, 255);
        private static readonly Color32 Ice = new Color32(161, 201, 238, 255);
        private static readonly Color32 Gold = new Color32(255, 211, 112, 255);
        private static TMP_FontAsset chestFont;

        public static void UpgradeEquipmentChestKeyLayout()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating the chest payment layout.");

            chestFont = Resources.Load<TMP_FontAsset>("Menu Latin Font");
            art = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath);
            var root = PrefabUtility.LoadPrefabContents(EquipmentChestPopupPath);
            try
            {
                var popup = new SerializedObject(root.GetComponent<EquipmentChestPopup>());
                var cards = popup.FindProperty("cards");
                for (int i = 0; i < cards.arraySize; i++)
                {
                    var card = cards.GetArrayElementAtIndex(i);
                    var chest = (EquipmentChestData)card.FindPropertyRelative("data").objectReferenceValue;
                    var single = (Button)card.FindPropertyRelative("single").objectReferenceValue;
                    var ten = (Button)card.FindPropertyRelative("ten").objectReferenceValue;
                    var wallet = (TMP_Text)card.FindPropertyRelative("walletAmount").objectReferenceValue;
                    var holder = (RectTransform)single.transform.parent;
                    var keyIcon = KeyCurrencySprite(chest);
                    if (!keyIcon)
                        throw new InvalidOperationException("Missing chest key icon for " + chest.Title + ".");

                    var artwork = (RectTransform)holder.Find("Chest Artwork");
                    Place(artwork, .045f, .265f, .29f, .875f);
                    Place((RectTransform)wallet.transform.parent, .049f, .043f, .285f, .145f);
                    BindDefaultPriceLayout(card, "single");
                    BindDefaultPriceLayout(card, "ten");
                    if (!card.FindPropertyRelative("keyWalletIcon").objectReferenceValue)
                        BuildKeyWallet(holder, card, keyIcon);
                    if (!card.FindPropertyRelative("singlePayment").FindPropertyRelative("root").objectReferenceValue)
                        BuildSplitPayment(single, card.FindPropertyRelative("singlePayment"), keyIcon);
                    if (!card.FindPropertyRelative("tenPayment").FindPropertyRelative("root").objectReferenceValue)
                        BuildSplitPayment(ten, card.FindPropertyRelative("tenPayment"), keyIcon);
                }
                popup.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, EquipmentChestPopupPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void UpgradeEquipmentChestPrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating the equipment chest prefabs.");

            BuildEquipmentChestPopup(AssetDatabase.LoadAssetAtPath<GameObject>(EquipmentChestPopupPath));
            string shortcutPath = Folder + "/Stage Lucky Rewards.prefab";
            var shortcut = PrefabUtility.LoadPrefabContents(shortcutPath);
            try
            {
                var hub = shortcut.GetComponent<StageLuckyRewards>();
                Field(hub, "chestPopup", shortcut.GetComponentInChildren<EquipmentChestPopup>(true));
                var label = shortcut.transform.Find("Gem Chest Shortcut/Label").GetComponent<TMP_Text>();
                label.text = "RUNE CHESTS";
                label.fontSizeMin = 26;
                PrefabUtility.SaveAsPrefabAsset(shortcut, shortcutPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(shortcut);
            }
        }

        private static GameObject BuildEquipmentChestPopup(GameObject oldAsset)
        {
            var warrior = AssetDatabase.LoadAssetAtPath<EquipmentChestData>(DataFolder + "/Warrior Chest.asset");
            var glory = AssetDatabase.LoadAssetAtPath<EquipmentChestData>(DataFolder + "/Glory Chest.asset");
            if (!warrior || !glory) throw new InvalidOperationException("Both equipment chest configurations must exist.");

            chestFont = Resources.Load<TMP_FontAsset>("Menu Latin Font");
            art = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath);
            var root = oldAsset ? PrefabUtility.LoadPrefabContents(EquipmentChestPopupPath) : Root("Gem Chest Popup").gameObject;
            try
            {
                // Retain the prefab root and nested menu overrides that target it.
                var rootRect = (RectTransform)root.transform;
                for (int i = rootRect.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(rootRect.GetChild(i).gameObject);
                var previousPopup = root.GetComponent<LuckyRewardsPopup>();
                if (previousPopup) UnityEngine.Object.DestroyImmediate(previousPopup);
                var popup = root.GetComponent<EquipmentChestPopup>() ?? root.AddComponent<EquipmentChestPopup>();
                var canvas = root.GetComponent<Canvas>() ?? root.AddComponent<Canvas>();
                canvas.sortingOrder = 200;
                if (!root.GetComponent<GraphicRaycaster>()) root.AddComponent<GraphicRaycaster>();
                var shade = root.GetComponent<Image>() ?? root.AddComponent<Image>();
                shade.color = new Color32(5, 11, 28, 218);
                shade.raycastTarget = true;

                var bounds = Rect(rootRect, "Dialog Bounds", .045f, .13f, .955f, .87f);
                var panel = Rect(bounds, "Dialog", 0, 0, 1, 1);
                panel.pivot = new Vector2(.5f, .5f);
                var fit = panel.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = .93f;
                ConfigureChestFrame(panel.gameObject.AddComponent<Image>(), Navy);

                var data = new SerializedObject(popup);
                var list = Rect(panel, "Rune Chests", 0, 0, 1, 1);
                Assign(data, "chestList", list.gameObject);
                Assign(data, "heading", ChestLabel(list, "Heading", "Rune Chests", 72, .064f, .894f, .87f, .985f));
                Assign(data, "close", CloseControl(list, "Close"));
                var cards = data.FindProperty("cards");
                cards.arraySize = 2;
                ChestPanel(list, cards.GetArrayElementAtIndex(0), warrior, "Icon_ChestIcon_Blue03_l.png", .47f,
                    new Color32(23, 63, 107, 255), new Color32(124, 224, 255, 255));
                ChestPanel(list, cards.GetArrayElementAtIndex(1), glory, "Icon_ChestIcon_Gold01_xl.png", .039f,
                    new Color32(52, 43, 92, 255), Gold);

                BuildOdds(panel, data);
                BuildResults(panel, data);
                data.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, EquipmentChestPopupPath);
            }
            finally
            {
                if (oldAsset) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ChestPanel(RectTransform list, SerializedProperty fields, EquipmentChestData chest,
            string artFile, float bottom, Color32 frameColor, Color32 accent)
        {
            var card = ChestFrame(list, chest.Title, frameColor, .045f, bottom, .955f, bottom + .418f);
            var artSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ChestIconFolder + "/" + artFile);
            var keyIcon = KeyCurrencySprite(chest);
            Icon(card, "Chest Artwork", artSprite, .045f, .265f, .29f, .875f);
            Set(fields, "data", chest);
            Set(fields, "title", ChestLabel(card, "Title", chest.Title, 67, .325f, .744f, .817f, .963f, accent));

            var info = ChestButton(card, "Drop Rates", new Color32(27, 48, 75, 255), .835f, .765f, .959f, .965f);
            Icon(info.transform, "Info Icon", Sprite("Generic/ui_icon_info.png"), .18f, .18f, .82f, .82f);
            Set(fields, "details", info);

            var pity = ChestFrame(card, "Guarantee", Navy, .32f, .532f, .959f, .741f);
            Set(fields, "guarantee", ChestLabel(pity, "Countdown", "10 draws until " + chest.GuaranteeRarity + "+",
                45, .035f, .23f, .97f, .97f, accent));
            var progress = Rect(pity, "Progress Rail", .036f, .145f, .965f, .208f);
            var rail = progress.gameObject.AddComponent<Image>();
            rail.color = new Color32(48, 69, 101, 255);
            rail.raycastTarget = false;
            var fill = Icon(progress, "Fill", art.slotSprite, 0, 0, 1, 1);
            fill.preserveAspect = false;
            fill.color = accent;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0;
            Set(fields, "guaranteeProgress", fill);

            var wallet = ChestFrame(card, "Currency Wallet", Navy, .049f, .043f, .285f, .145f);
            Set(fields, "walletCurrency", Icon(wallet, "Currency", Sprite("Generic/gem.png"), .05f, .17f, .24f, .83f));
            Set(fields, "walletAmount", ChestLabel(wallet, "Balance", "0", 40, .29f, .04f, .94f, .96f));
            BuildKeyWallet(card, fields, keyIcon);

            var single = ChestButton(card, "Open ×1", new Color32(35, 105, 177, 255), .32f, .185f, .62f, .474f);
            var ten = ChestButton(card, "Open ×10", new Color32(56, 125, 191, 255), .64f, .185f, .96f, .474f);
            BuildPurchase(single, fields, "single", "Open ×1", chest.SinglePrice, keyIcon);
            BuildPurchase(ten, fields, "ten", "Open ×10", chest.TenPrice, keyIcon);
            Set(fields, "status", ChestLabel(card, "Purchase Status", string.Empty, 37, .32f, .03f, .956f, .157f, Ice));
        }

        private static Sprite KeyCurrencySprite(EquipmentChestData chest)
        {
            var currencies = AssetDatabase.LoadAssetAtPath<CurrenciesDatabase>("Assets/The Archer/Scriptables/Currencies Database.asset");
            return currencies && !string.IsNullOrEmpty(chest.KeyCurrencyId) ? currencies.GetCurrency(chest.KeyCurrencyId)?.Icon : null;
        }

        private static void BuildKeyWallet(RectTransform card, SerializedProperty fields, Sprite keyIcon)
        {
            var keyWallet = ChestFrame(card, "Key Wallet", Navy, .049f, .151f, .285f, .254f);
            Set(fields, "keyWalletIcon", Icon(keyWallet, "Chest Key", keyIcon, .055f, .095f, .26f, .906f));
            Set(fields, "keyWalletAmount", ChestLabel(keyWallet, "Balance", "0", 40, .29f, .04f, .94f, .96f));
        }

        private static void BuildPurchase(Button button, SerializedProperty fields, string field, string label, int price, Sprite keyIcon)
        {
            Set(fields, field, button);
            var colors = button.colors;
            // ColorTint multiplies the blue button art. Reduce green and blue to make disabled buttons opaque and muted.
            colors.disabledColor = new Color32(255, 116, 82, 255);
            button.colors = colors;
            Set(fields, field + "Label", ChestLabel(button.transform, "Label", label, 48, .035f, .43f, .965f, .967f, centered: true));
            Set(fields, field + "Currency", Icon(button.transform, "Currency", Sprite("Generic/gem.png"), .285f, .08f, .445f, .424f));
            Set(fields, field + "Price", ChestLabel(button.transform, "Price", price.ToString("N0"), 37, .456f, .06f, .92f, .438f, Gold));
            BuildSplitPayment(button, fields.FindPropertyRelative(field + "Payment"), keyIcon);
        }

        private static void BindDefaultPriceLayout(SerializedProperty fields, string field)
        {
            var icon = (Image)fields.FindPropertyRelative(field + "Currency").objectReferenceValue;
            var price = (TMP_Text)fields.FindPropertyRelative(field + "Price").objectReferenceValue;
            icon.sprite = Sprite("Generic/gem.png");
            Place(icon.rectTransform, .285f, .08f, .445f, .424f);
            Place(price.rectTransform, .456f, .06f, .92f, .438f);
        }

        private static void BuildSplitPayment(Button button, SerializedProperty fields, Sprite keyIcon)
        {
            var group = Rect(button.transform, "Split Payment", .035f, .057f, .965f, .432f);
            Set(fields, "root", group.gameObject);
            Set(fields, "keyIcon", Icon(group, "Key", keyIcon, .055f, .105f, .205f, .908f));
            Set(fields, "keyAmount", ChestLabel(group, "Keys Required", "3", 34, .215f, .035f, .32f, .965f, White, true));
            ChestLabel(group, "Plus", "+", 32, .336f, .035f, .454f, .965f, Ice, true);
            Set(fields, "currencyIcon", Icon(group, "Currency", Sprite("Generic/gem.png"), .478f, .105f, .622f, .908f));
            Set(fields, "currencyAmount", ChestLabel(group, "Currency Required", "350", 34, .631f, .035f, .975f, .965f, Gold));
            group.gameObject.SetActive(false);
        }

        private static void BuildOdds(RectTransform panel, SerializedObject data)
        {
            var odds = Rect(panel, "Drop Rates", 0, 0, 1, 1);
            Assign(data, "oddsPanel", odds.gameObject);
            Assign(data, "oddsTitle", ChestLabel(odds, "Title", "Warrior Chest", 68, .065f, .875f, .86f, .984f));
            Assign(data, "closeOdds", CloseControl(odds, "Back to Chests"));
            Assign(data, "oddsHeading", ChestLabel(odds, "Base Column", "Rune drop rates", 38, .68f, .78f, .917f, .863f, Ice, true));
            var rarities = (ItemRarityType[])Enum.GetValues(typeof(ItemRarityType));
            var rows = data.FindProperty("oddsRows");
            rows.arraySize = rarities.Length;
            for (int i = 0; i < rarities.Length; i++)
            {
                var rarity = rarities[i];
                float top = .77f - i * .087f;
                var row = ChestFrame(odds, rarity.ToString(), i % 2 == 0 ? Slate : Navy, .055f, top - .08f, .945f, top);
                var fields = rows.GetArrayElementAtIndex(i);
                fields.FindPropertyRelative("rarity").enumValueIndex = i;
                var runeLabel = ChestLabel(row, "Rarity", $"{rarity} Rune", 46, .054f, .055f, .66f, .95f);
                runeLabel.textWrappingMode = TextWrappingModes.NoWrap;
                Set(fields, "name", runeLabel);
                Set(fields, "percent", ChestLabel(row, "Base Rate", "0.00%", 43, .72f, .055f, .95f, .95f, Ice, true));
            }
            Assign(data, "oddsGuarantee", ChestLabel(odds, "Guarantee Rule", "Guaranteed draws award a rune at Rare or higher.",
                43, .078f, .151f, .915f, .225f, Gold));
            Assign(data, "oddsReset", ChestLabel(odds, "Reset Rule", "A Rare+ rune resets the guarantee to 10 draws.",
                41, .078f, .058f, .915f, .151f, Ice));
            odds.gameObject.SetActive(false);
        }

        private static void BuildResults(RectTransform panel, SerializedObject data)
        {
            var result = Rect(panel, "Reward Result", 0, 0, 1, 1);
            Assign(data, "resultPanel", result.gameObject);
            Assign(data, "resultTitle", ChestLabel(result, "Heading", "Rewards Received", 70, .065f, .884f, .935f, .982f, centered: true));
            var single = ChestFrame(result, "Single Reward", Slate, .18f, .23f, .82f, .844f);
            var fields = data.FindProperty("singleReward");
            Set(fields, "root", single.gameObject);
            Set(fields, "icon", Icon(single, "Item Icon", null, .166f, .37f, .833f, .953f));
            Set(fields, "title", ChestLabel(single, "Name", "Reward", 69, .045f, .222f, .955f, .378f, centered: true));
            Set(fields, "rarity", ChestLabel(single, "Rarity", "Rare", 54, .05f, .122f, .95f, .241f, Ice, true));
            Set(fields, "note", ChestLabel(single, "Note", "Lv. 1", 45, .05f, .037f, .95f, .125f, Gold, true));

            var batch = Rect(result, "Batch Rewards", .05f, .176f, .95f, .871f);
            Assign(data, "batchRewards", batch.gameObject);
            var tiles = data.FindProperty("rewardTiles");
            tiles.arraySize = 10;
            for (int i = 0; i < tiles.arraySize; i++)
            {
                float top = 1 - i / 2 * .2f;
                float left = i % 2 * .505f;
                var tile = ChestFrame(batch, "Reward " + (i + 1), Slate, left, top - .191f, left + .495f, top);
                fields = tiles.GetArrayElementAtIndex(i);
                Set(fields, "root", tile.gameObject);
                Set(fields, "icon", Icon(tile, "Item Icon", null, .025f, .065f, .279f, .945f));
                Set(fields, "title", ChestLabel(tile, "Name", "Reward", 42, .297f, .63f, .972f, .963f));
                Set(fields, "rarity", ChestLabel(tile, "Rarity", "Rare", 38, .297f, .342f, .962f, .651f, Ice));
                Set(fields, "note", ChestLabel(tile, "Note", "Lv. 1", 36, .297f, .045f, .965f, .37f, Gold));
            }

            var next = ChestButton(result, "Continue", new Color32(35, 105, 177, 255), .24f, .047f, .76f, .144f);
            Assign(data, "continueButton", next);
            Assign(data, "continueLabel", ChestLabel(next.transform, "Label", "Continue", 54, .06f, .05f, .94f, .95f, centered: true));
            result.gameObject.SetActive(false);
        }

        private static RectTransform ChestFrame(Transform parent, string name, Color32 color, float left, float bottom, float right, float top)
        {
            var rect = Rect(parent, name, left, bottom, right, top);
            ConfigureChestFrame(rect.gameObject.AddComponent<Image>(), color);
            return rect;
        }

        private static void ConfigureChestFrame(Image image, Color32 color)
        {
            image.sprite = art.slotSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
            image.color = color;
            image.raycastTarget = false;
        }

        private static Button ChestButton(Transform parent, string name, Color32 color, float left, float bottom, float right, float top)
        {
            var rect = ChestFrame(parent, name, color, left, bottom, right, top);
            var background = rect.GetComponent<Image>();
            background.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1.2f;
            colors.disabledColor = new Color32(146, 161, 180, 155);
            button.colors = colors;
            return button;
        }

        private static Button CloseControl(RectTransform root, string name)
        {
            var button = ChestButton(root, name, Slate, .884f, .887f, .963f, .975f);
            Icon(button.transform, "Close Icon", Sprite("Generic/ui_button_close.png"), .04f, .04f, .96f, .96f);
            return button;
        }

        private static TMP_Text ChestLabel(Transform parent, string name, string value, float size,
            float left, float bottom, float right, float top, Color32? color = null, bool centered = false)
        {
            var label = Text(parent, name, value, size, left, bottom, right, top, centered);
            if (chestFont) label.font = chestFont;
            label.fontStyle = FontStyles.Bold;
            label.color = color ?? White;
            label.fontSizeMin = size * .43f;
            return label;
        }

        private static void Assign(SerializedObject data, string field, UnityEngine.Object value) =>
            data.FindProperty(field).objectReferenceValue = value;

        private static void Set(SerializedProperty data, string field, UnityEngine.Object value) =>
            data.FindPropertyRelative(field).objectReferenceValue = value;
    }
}
