using System;
using System.Collections.Generic;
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
        private const string RoulettePath = Folder + "/Lucky Wheel Popup.prefab";
        private const string DemoRouletteArt = "Assets/The Archer/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprite/Demo/Demo_Play/Play_Roulette_";
        private static readonly Color32 WheelNavy = new Color32(14, 32, 60, 255);
        private static readonly Color32 WheelSlate = new Color32(30, 60, 100, 255);
        private static readonly Color32 WheelBlue = new Color32(48, 105, 161, 255);
        private static readonly Color32 WheelIce = new Color32(160, 213, 251, 255);
        private static readonly Color32 WheelGold = new Color32(255, 212, 122, 255);
        private static TMP_FontAsset wheelFont;

        [MenuItem("Tools/MrX Studio/Lucky Rewards/Upgrade Roulette Prefab")]
        public static void UpgradeRoulettePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before editing the Roulette prefab.");

            art = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath);
            wheelFont = Resources.Load<TMP_FontAsset>("Menu Latin Font");
            gem = Sprite("Generic/gem.png");
            var table = AssetDatabase.LoadAssetAtPath<LuckyRewardTable>(DataFolder + "/Lucky Wheel.asset");
            if (!art || !wheelFont || !table)
                throw new InvalidOperationException("The Roulette authoring assets or reward table are missing.");

            var slice = UpgradeRouletteSlice();
            var row = UpgradeRouletteOddsRow();
            var root = PrefabUtility.LoadPrefabContents(RoulettePath);
            try
            {
                RedesignRoulette(root, table, slice, row);
                PrefabUtility.SaveAsPrefabAsset(root, RoulettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void RefreshRoulettePrizeLayout()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before refreshing the Roulette prizes.");

            art = Resources.Load<ForgePageDatabase>(ForgePageDatabase.ResourcePath);
            wheelFont = Resources.Load<TMP_FontAsset>("Menu Latin Font");
            var table = AssetDatabase.LoadAssetAtPath<LuckyRewardTable>(DataFolder + "/Lucky Wheel.asset");
            if (!art || !wheelFont || !table)
                throw new InvalidOperationException("The Roulette authoring assets or reward table are missing.");

            var slice = UpgradeRouletteSlice();
            var row = AssetDatabase.LoadAssetAtPath<LuckyPrizeView>(Folder + "/Prize Row.prefab");
            var root = PrefabUtility.LoadPrefabContents(RoulettePath);
            try
            {
                var spec = new SerializedObject(root.GetComponent<LuckyRewardsPopup>());
                RemoveExistingPrizeViews(spec, "slicePool");
                RemoveExistingPrizeViews(spec, "prizePool");
                AuthorPrizeViews(spec, table, slice, row);
                spec.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RoulettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RemoveExistingPrizeViews(SerializedObject spec, string name)
        {
            var pool = spec.FindProperty(name);
            for (int i = 0; i < pool.arraySize; i++)
            {
                var view = pool.GetArrayElementAtIndex(i).objectReferenceValue as Component;
                if (view) UnityEngine.Object.DestroyImmediate(view.gameObject);
            }
        }

        private static void RedesignRoulette(GameObject root, LuckyRewardTable table,
            LuckyWheelSlice slicePrefab, LuckyPrizeView rowPrefab)
        {
            var popup = root.GetComponent<LuckyRewardsPopup>();
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

            root.GetComponent<Image>().color = new Color32(5, 12, 28, 221);
            var spec = new SerializedObject(popup);
            Assign(spec, "table", table);
            Assign(spec, "prizePrefab", rowPrefab);
            Assign(spec, "slicePrefab", slicePrefab);

            var bounds = Rect(root.transform, "Roulette Bounds", .038f, .06f, .962f, .94f);
            var fitted = Rect(bounds, "Roulette Layout", 0, 0, 1, 1);
            var fit = fitted.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = .73f;

            var panel = WheelFrame(fitted, "Roulette", WheelNavy, 0, 0, 1, 1);
            Assign(spec, "wheelPanel", panel.gameObject);
            Assign(spec, "heading", WheelText(panel, "Title", "LUCKY WHEEL", 76, .06f, .91f, .67f, .985f));
            var wallet = WheelFrame(panel, "Gem Wallet", WheelSlate, .67f, .925f, .855f, .975f);
            Icon(wallet, "Gems", gem, .06f, .08f, .29f, .92f);
            Assign(spec, "walletText", WheelText(wallet, "Balance", "0", 36, .34f, .03f, .94f, .98f));
            Assign(spec, "closeButton", WheelIconButton(panel, "Close", Sprite("Generic/ui_button_close.png"), .88f, .916f, .956f, .980f));
            Assign(spec, "detailsButton", WheelIconButton(panel, "Wheel Details", Sprite("Generic/ui_icon_info.png"), .88f, .835f, .956f, .898f));

            var timer = WheelFrame(panel, "Event Timer", WheelSlate, .06f, .838f, .855f, .897f);
            Assign(spec, "timeText", WheelText(timer, "Remaining Time", "Event ends in 6d 12h", 42, .045f, 0, .956f, 1, WheelIce));

            var wheelArea = Rect(panel, "Wheel Area", .067f, .327f, .933f, .83f);
            var frame = Rect(wheelArea, "Wheel Frame", 0, 0, 1, 1);
            var wheelFit = frame.gameObject.AddComponent<AspectRatioFitter>();
            wheelFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            wheelFit.aspectRatio = 1;
            Icon(frame, "Roulette Frame", RouletteArt("Bg"), .012f, .012f, .988f, .988f).color = WheelIce;
            var disc = Rect(frame, "Rotating Disc", .034f, .034f, .966f, .966f);
            Assign(spec, "wheelDisc", disc);
            Icon(disc, "Disc Background", art.circleSprite, 0, 0, 1, 1).color = WheelNavy;
            Icon(frame, "Roulette Cap", RouletteArt("Btn_spin"), .405f, .405f, .595f, .595f);
            Icon(frame, "Fixed Pointer", RouletteArt("Arrow"), .452f, .87f, .548f, 1.025f);

            var milestones = WheelFrame(panel, "Milestones", WheelSlate, .06f, .166f, .94f, .315f);
            BuildWheelMilestones(milestones, spec, table);
            var ad = WheelButton(panel, "Watch Ad", WheelBlue, "Watch ad · 3/3", out var adText, .06f, .062f, .49f, .147f);
            var buy = WheelButton(panel, "Spin With Gems", new Color32(155, 107, 41, 255), "Spin · 10 gems",
                out var cost, .51f, .062f, .94f, .147f);
            Assign(spec, "watchAdButton", ad);
            Assign(spec, "adLabel", adText);
            Assign(spec, "purchaseButton", buy);
            Assign(spec, "costText", cost);
            Assign(spec, "status", WheelText(panel, "Purchase Status", "", 33, .06f, .012f, .94f, .056f, WheelIce, true));

            var details = BuildWheelDetails(fitted, spec);
            var results = BuildWheelResults(fitted, spec);
            details.SetActive(false);
            results.SetActive(false);
            AuthorPrizeViews(spec, table, slicePrefab, rowPrefab);
            spec.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AuthorPrizeViews(SerializedObject spec, LuckyRewardTable table,
            LuckyWheelSlice slicePrefab, LuckyPrizeView rowPrefab)
        {
            var disc = (RectTransform)spec.FindProperty("wheelDisc").objectReferenceValue;
            var rows = new List<LuckyPrizeView>();
            var slices = new List<LuckyWheelSlice>();
            table.IsValid(out double total);
            int count = table.prizes.FindAll(prize => prize != null && prize.enabled && prize.weight > 0).Count;
            var rowRoot = (Transform)spec.FindProperty("prizeContent").objectReferenceValue;
            foreach (var prize in table.prizes)
            {
                if (prize == null || !prize.enabled || prize.weight <= 0) continue;
                string quantity = "×" + prize.minimumAmount;
                if (prize.minimumAmount != prize.maximumAmount) quantity += "–" + prize.maximumAmount;
                var row = ((GameObject)PrefabUtility.InstantiatePrefab(rowPrefab.gameObject, rowRoot)).GetComponent<LuckyPrizeView>();
                row.icon.sprite = prize.icon;
                row.title.text = prize.title;
                row.amount.text = quantity;
                row.odds.text = (prize.weight / total * 100).ToString("0.00") + "%";
                rows.Add(row);

                var slice = ((GameObject)PrefabUtility.InstantiatePrefab(slicePrefab.gameObject, disc)).GetComponent<LuckyWheelSlice>();
                slice.Bind(slices.Count * 360f / count, 1f / count, prize.icon, quantity, slices.Count);
                slices.Add(slice);
            }

            AssignList(spec, "prizePool", rows);
            AssignList(spec, "slicePool", slices);
            if (count > 0)
            {
                float restingAngle = 180f / count;
                disc.localEulerAngles = new Vector3(0, 0, restingAngle);
                foreach (var slice in slices) slice.SetWheelRotation(restingAngle);
            }
        }

        private static void BuildWheelMilestones(RectTransform parent, SerializedObject spec, LuckyRewardTable table)
        {
            Assign(spec, "eventPanel", parent.gameObject);
            Assign(spec, "milestonesHeading", WheelText(parent, "Heading", "Milestone rewards", 35, .046f, .746f, .588f, .975f));
            Assign(spec, "spinCountText", WheelText(parent, "Spin Count", "Event spins: 0", 35, .610f, .746f, .960f, .975f,
                WheelGold, true));
            var rail = Rect(parent, "Progress", .046f, .655f, .954f, .714f);
            rail.gameObject.AddComponent<Image>().color = WheelNavy;
            rail.GetComponent<Image>().raycastTarget = false;
            var progress = Icon(rail, "Progress Fill", art.slotSprite, 0, 0, 1, 1);
            progress.preserveAspect = false;
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.color = WheelGold;
            progress.fillAmount = 0;
            Assign(spec, "milestoneProgress", progress);

            int count = table.wheelEvent?.milestones?.Count ?? 0;
            var views = spec.FindProperty("milestoneViews");
            views.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var reward = table.wheelEvent.milestones[i];
                var entry = views.GetArrayElementAtIndex(i);
                float width = .908f / count;
                float left = .046f + i * width;
                var cell = WheelFrame(parent, "Milestone " + reward.spins, WheelNavy, left, .085f, left + width - .016f, .588f);
                Set(entry, "root", cell.gameObject);
                Set(entry, "frame", cell.GetComponent<Image>());
                Set(entry, "icon", Icon(cell, "Reward", reward.prize.icon, .05f, .16f, .36f, .9f));
                Set(entry, "threshold", WheelText(cell, "Required Spins", reward.spins.ToString(), 38, .4f, .45f, .91f, .94f,
                    WheelGold, true));
                Set(entry, "amount", WheelText(cell, "Amount", "×" + reward.prize.minimumAmount, 31, .4f, .055f, .91f, .45f,
                    Color.white, true));
                var earned = WheelFrame(cell, "Claimed Badge", new Color32(66, 133, 102, 255), .05f, .69f, .21f, .969f);
                WheelText(earned, "Check", "✓", 27, 0, 0, 1, 1, Color.white, true);
                earned.gameObject.SetActive(false);
                Set(entry, "earned", earned.gameObject);
            }
        }

        private static GameObject BuildWheelDetails(RectTransform fitted, SerializedObject spec)
        {
            var details = WheelFrame(fitted, "Wheel Details", WheelNavy, .017f, .13f, .983f, .87f);
            Assign(spec, "detailsPanel", details.gameObject);
            Assign(spec, "detailsHeading", WheelText(details, "Title", "Wheel details", 68, .06f, .865f, .82f, .977f));
            Assign(spec, "closeDetailsButton", WheelIconButton(details, "Close", Sprite("Generic/ui_button_close.png"),
                .873f, .875f, .956f, .969f));
            Assign(spec, "rulesTab", WheelButton(details, "Rules", WheelBlue, "Rules", out var rulesLabel,
                .06f, .751f, .493f, .845f));
            Assign(spec, "ratesTab", WheelButton(details, "Drop Rates", WheelSlate, "Drop Rates", out var ratesLabel,
                .507f, .751f, .94f, .845f));
            Assign(spec, "rulesLabel", rulesLabel);
            Assign(spec, "ratesLabel", ratesLabel);

            var rules = WheelFrame(details, "Rules Text", WheelSlate, .06f, .07f, .94f, .721f);
            Assign(spec, "rulesPanel", rules.gameObject);
            var rulesText = WheelText(rules, "Description", "", 49, .047f, .046f, .955f, .963f);
            rulesText.alignment = TextAlignmentOptions.TopLeft;
            rulesText.textWrappingMode = TextWrappingModes.Normal;
            Assign(spec, "rulesText", rulesText);

            var odds = WheelFrame(details, "Odds List", WheelSlate, .06f, .07f, .94f, .721f);
            odds.GetComponent<Image>().raycastTarget = true;
            odds.gameObject.AddComponent<RectMask2D>();
            var scroll = odds.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = odds;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45;
            var list = Rect(odds, "Prizes", .02f, 1, .98f, 1);
            list.pivot = new Vector2(.5f, 1);
            scroll.content = list;
            var vertical = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(8, 8, 12, 12);
            vertical.spacing = 7;
            vertical.childControlWidth = vertical.childControlHeight = true;
            vertical.childForceExpandHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Assign(spec, "ratesPanel", odds.gameObject);
            Assign(spec, "prizeContent", list);
            return details.gameObject;
        }

        private static GameObject BuildWheelResults(RectTransform fitted, SerializedObject spec)
        {
            var result = WheelFrame(fitted, "Spin Result", WheelNavy, .035f, .201f, .965f, .799f);
            Assign(spec, "resultPanel", result.gameObject);
            Assign(spec, "resultHeading", WheelText(result, "Title", "Reward Received", 66, .065f, .837f, .935f, .970f,
                WheelGold, true));
            Assign(spec, "resultIcon", Icon(result, "Reward Icon", gem, .36f, .526f, .64f, .788f));
            Assign(spec, "resultTitle", WheelText(result, "Reward Name", "Gold", 58, .065f, .435f, .935f, .529f,
                Color.white, true));
            Assign(spec, "resultAmount", WheelText(result, "Amount", "×100", 44, .064f, .310f, .936f, .433f,
                WheelIce, true));

            var bonus = WheelFrame(result, "Milestone Bonus", WheelSlate, .08f, .164f, .92f, .299f);
            Assign(spec, "milestoneBonus", bonus.gameObject);
            Assign(spec, "milestoneBonusIcon", Icon(bonus, "Icon", gem, .05f, .08f, .25f, .91f));
            Assign(spec, "milestoneBonusTitle", WheelText(bonus, "Milestone", "Milestone 3 spins", 35, .28f, .506f, .96f,
                .965f, WheelGold));
            Assign(spec, "milestoneBonusAmount", WheelText(bonus, "Reward", "Gold  ×300", 36, .28f, .06f, .96f, .524f));
            bonus.gameObject.SetActive(false);
            Assign(spec, "continueButton", WheelButton(result, "Continue", WheelBlue, "Continue", out var next,
                .216f, .034f, .784f, .139f));
            Assign(spec, "continueLabel", next);
            return result.gameObject;
        }

        private static LuckyWheelSlice UpgradeRouletteSlice()
        {
            string path = Folder + "/Wheel Slice.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponent<LuckyWheelSlice>();
                Place(root.GetComponent<RectTransform>(), 0, 0, 1, 1);
                var icon = view.icon.rectTransform;
                icon.sizeDelta = new Vector2(100, 100);
                var amount = icon.Find("Quantity")?.GetComponent<TMP_Text>() ??
                    WheelText(icon, "Quantity", "×100", 34, -.17f, -.37f, 1.17f, -.014f,
                        Color.white, true);
                Field(view, "amount", amount);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<LuckyWheelSlice>(path);
        }

        private static LuckyPrizeView UpgradeRouletteOddsRow()
        {
            string path = Folder + "/Prize Row.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var row = root.GetComponent<LuckyPrizeView>();
                var bg = root.GetComponent<Image>();
                bg.color = WheelNavy;
                bg.material = null;
                root.GetComponent<LayoutElement>().preferredHeight = 103;
                ApplyWheelText(row.title, 39, Color.white, false);
                ApplyWheelText(row.amount, 32, WheelIce, false);
                ApplyWheelText(row.odds, 43, WheelGold, true);
                Place(row.icon.rectTransform, .025f, .117f, .156f, .883f);
                Place(row.title.rectTransform, .17f, .425f, .702f, .978f);
                Place(row.amount.rectTransform, .17f, .02f, .70f, .505f);
                Place(row.odds.rectTransform, .707f, .08f, .980f, .92f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<LuckyPrizeView>(path);
        }

        private static void AssignList<T>(SerializedObject spec, string name, List<T> values) where T : UnityEngine.Object
        {
            var items = spec.FindProperty(name);
            items.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                items.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static RectTransform WheelFrame(Transform parent, string name, Color32 color, float left, float bottom,
            float right, float top)
        {
            var rect = Panel(parent, name, left, bottom, right, top);
            var image = rect.GetComponent<Image>();
            image.color = color;
            image.material = null;
            image.pixelsPerUnitMultiplier = 2;
            return rect;
        }

        private static Button WheelButton(Transform parent, string name, Color32 color, string title, out TMP_Text label,
            float left, float bottom, float right, float top)
        {
            var rect = WheelFrame(parent, name, color, left, bottom, right, top);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var tint = button.colors;
            tint.highlightedColor = Color.white;
            tint.selectedColor = Color.white;
            tint.disabledColor = new Color32(145, 169, 199, 178);
            tint.colorMultiplier = 1.2f;
            button.colors = tint;
            label = string.IsNullOrEmpty(title) ? null : WheelText(rect, "Label", title, 46, .06f, .10f, .94f, .90f,
                Color.white, true);
            return button;
        }

        private static Button WheelIconButton(Transform parent, string name, Sprite icon, float left, float bottom, float right, float top)
        {
            var button = WheelButton(parent, name, WheelSlate, "", out _, left, bottom, right, top);
            Icon(button.transform, "Icon", icon, .15f, .15f, .85f, .85f);
            return button;
        }

        private static TMP_Text WheelText(Transform parent, string name, string value, float size, float left,
            float bottom, float right, float top, Color? color = null, bool centered = false)
        {
            var label = Text(parent, name, value, size, left, bottom, right, top, centered);
            ApplyWheelText(label, size, color ?? Color.white, centered);
            return label;
        }

        private static void ApplyWheelText(TMP_Text label, float size, Color color, bool centered)
        {
            label.font = wheelFont;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.fontSizeMax = size;
            label.fontSizeMin = .48f * size;
            label.enableAutoSizing = true;
            label.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static Sprite RouletteArt(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(DemoRouletteArt + name + ".png");
    }
}
