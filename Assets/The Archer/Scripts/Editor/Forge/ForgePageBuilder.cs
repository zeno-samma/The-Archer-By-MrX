using MrX.Armory;
using MrX.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MrX.EditorTools
{
    public static class ForgePageBuilder
    {
        public const string Folder = "Assets/The Archer/Scriptables/Resources";
        public const string PrefabPath = MenuPrefabAuthoring.Folder + "/Forge Page.prefab";
        private const string AnvilPath = "Main Menu/ui_dock_forge_anvil.png";
        private static readonly Color Well = Hex(0x0B2028);
        private static readonly Color Panel = Hex(0x122D36);
        private static readonly Color Tile = Hex(0x1C3D43);
        private static readonly Color Bronze = Hex(0x8C6037);
        private static readonly Color Ink = Hex(0xFAEEE0);
        private static readonly Color Secondary = Hex(0xB1C8CA);
        private static readonly Color Ember = Hex(0xFFCF88);

        [MenuItem("Tools/MrX Studio/Forge/Create Database If Missing")]
        private static void CreateDatabaseFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(CreateDatabase);
        public static void CreateDatabase()
        {
            var path = Folder + "/Forge Page Database.asset";
            var database = AssetDatabase.LoadAssetAtPath<ForgePageDatabase>(path);
            if (database != null) { Selection.activeObject = database; return; }
            database = ScriptableObject.CreateInstance<ForgePageDatabase>();
            database.armory = AssetDatabase.LoadAssetAtPath<ArmoryDatabase>("Assets/The Archer/Scriptables/Armory/Armory Database.asset");
            database.slotSprite = Sprite("Armory/ui_slot.png"); database.forgeIcon = database.anvilIllustration = Sprite(AnvilPath);
            database.coinIcon = Sprite("Generic/ui_coin.png"); database.settingsIcon = Sprite("Main Menu/ui_settings.png");
            database.circleSprite = Sprite("Generic/ui_circle.png"); database.forgeButtonSprite = Sprite("Generic/ui_button_yellow.png"); database.disabledButtonSprite = Sprite("Generic/ui_button_gray.png");
            database.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + "/Menu Latin Font.asset");
            var material = new Material(Shader.Find("UI/Default")) { name = "Forge Pastel Slot" };
            material.color = new Color(1.07f, 1.13f, 1.30f, 1);
            AssetDatabase.CreateAsset(material, Folder + "/Forge Pastel Slot.mat"); database.slotMaterial = material;
            AssetDatabase.CreateAsset(database, path); AssetDatabase.SaveAssets(); Selection.activeObject = database;
        }
        [MenuItem("Tools/MrX Studio/Forge/Build Editable Page Prefab")]
        private static void BuildPrefabFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(BuildPrefab);
        public static void BuildPrefab()
        {
            var database = AssetDatabase.LoadAssetAtPath<ForgePageDatabase>(Folder + "/Forge Page Database.asset");
            if (database == null || database.armory == null || database.slotSprite == null || database.font == null)
            { Debug.LogError("Forge: missing page database, armory, background or font."); return; }
            var anvil = Sprite(AnvilPath);
            if (anvil == null) throw new System.InvalidOperationException("The Forge anvil sprite is missing.");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var root = existing ? PrefabUtility.LoadPrefabContents(PrefabPath) : ForgePageBehavior.Create(null, database).gameObject;
            try
            {
                ApplyPresentation((RectTransform)root.transform, database, anvil);
                if (!PrefabUtility.SaveAsPrefabAsset(root, PrefabPath))
                    throw new System.InvalidOperationException("Could not save the Forge page.");
                database.forgeIcon = database.anvilIllustration = anvil;
                EditorUtility.SetDirty(database);
                AssetDatabase.SaveAssetIfDirty(database);
            }
            finally
            {
                if (existing) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        private static void ApplyPresentation(RectTransform root, ForgePageDatabase database, Sprite anvil)
        {
            DefaultMenuPopupAuthoring.ApplyCanvasOrder(root.GetComponent<Canvas>());
            DefaultMenuPopupAuthoring.AddIllustratedBackdrop(root, "ArcBorn Forge Background");
            var bounds = Part(root, "Workbench bounds", .026f, .12f, .974f, .768f);
            var bench = Part(bounds, "Forge Workbench", 0, 0, 1, 1);
            var aspect = bench.GetComponent<AspectRatioFitter>() ?? bench.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = .66f;
            DefaultMenuPopupAuthoring.ApplyDialogImage(bench);
            var obsoleteAccent = Find(bench, "Forge header accent");
            if (obsoleteAccent) obsoleteAccent.gameObject.SetActive(false);
            var close = DefaultMenuPopupAuthoring.AddHeader(bench, "Equipment Forge");
            Find(bench, "Popup Title Line").GetComponent<Image>().color = Bronze;
            Style(Find(bench, "Popup Title"), 50, Ink, TextAlignmentOptions.Center);
            var page = new SerializedObject(root.GetComponent<ForgePageBehavior>());
            page.FindProperty("closeButton").objectReferenceValue = close;
            page.ApplyModifiedPropertiesWithoutUndo();

            var top = Move(root, "Top Bar", bench, .064f, .906f, .935f, 1f);
            top.gameObject.SetActive(false);

            var aura = Move(root, "Forge Aura", bench, .748f, .913f, .965f, .994f);
            aura.gameObject.SetActive(false);
            var illustration = Move(root, "Anvil Illustration", bench, .068f, .915f, .177f, .98f);
            foreach (Transform child in illustration) child.gameObject.SetActive(false);
            var anvilArt = illustration.Find("Forge Emblem") as RectTransform ?? Part(illustration, "Anvil Art", 0, 0, 1, 1);
            anvilArt.gameObject.SetActive(true);
            Place(anvilArt, 0, 0, 1, 1);
            SetSprite(anvilArt, anvil);

            var selector = Part(bench, "Recipe selector panel", .045f, .718f, .955f, .879f);
            selector.SetSiblingIndex(2);
            Surface(selector, Panel, Bronze);
            var showcase = Move(root, "Equipment Showcase", bench, .151f, .739f, .326f, .855f);
            Surface(showcase, Well, Bronze);
            SetSprite(Find(showcase, "Equipment Icon"), anvil);
            var badge = Find(showcase, "Enhancement Badge");
            Surface(badge, Hex(0x553922), Bronze);
            Place(badge, .34f, -.025f, 1f, .21f);
            Style(Find(badge, "Enhancement"), 23, Ember);
            var previous = Move(root, "Previous Equipment", bench, .062f, .764f, .134f, .831f);
            var next = Move(root, "Next Equipment", bench, .866f, .764f, .938f, .831f);
            Surface(previous, Tile, Bronze);
            Surface(next, Tile, Bronze);
            previous.GetComponent<Image>().raycastTarget = next.GetComponent<Image>().raycastTarget = true;
            Style(Find(previous, "Label"), 42, Ember);
            Style(Find(next, "Label"), 42, Ember);
            var selection = Move(root, "Equipment Selection", bench, .355f, .73f, .845f, .759f);
            Style(selection, 23, Ember, TextAlignmentOptions.MidlineLeft);

            var details = Move(root, "Upgrade Details - ui_slot sliced", bench, .045f, .035f, .955f, .698f);
            Surface(details, Panel, Bronze);
            var itemName = Move(details, "Item Name", bench, .355f, .8f, .848f, .867f);
            Style(itemName, 45, Ink, TextAlignmentOptions.MidlineLeft);
            var level = Move(details, "Level Preview", bench, .355f, .762f, .845f, .8f);
            level.GetComponent<Image>().enabled = false;
            Style(Find(level, "Level Text"), 25, Secondary, TextAlignmentOptions.MidlineLeft);
            Find(details, "Selected Equipment").gameObject.SetActive(false);

            var stats = Find(details, "Stat Comparison");
            Place(stats, .04f, .637f, .96f, .899f);
            Surface(stats, Well);
            var statTitle = Part(details, "Recipe stat heading", .055f, .911f, .945f, .985f);
            var statLabel = statTitle.GetComponent<TextMeshProUGUI>() ?? statTitle.gameObject.AddComponent<TextMeshProUGUI>();
            statLabel.font = database.font;
            statLabel.text = "Base Stats";
            statLabel.raycastTarget = false;
            Style(statTitle, 33, Ember, TextAlignmentOptions.MidlineLeft);
            foreach (Transform row in stats)
            {
                var label = Find(row, "Stat Name");
                Place(label, .015f, .06f, .57f, .94f);
                Style(label, 30, Ink, TextAlignmentOptions.MidlineLeft);
                var amount = Find(row, "Next");
                Place(amount, .575f, .06f, .975f, .94f);
                Style(amount, 30, Ink, TextAlignmentOptions.MidlineRight);
            }

            var materials = Move(root, "Crafting Materials - ui_slot sliced", details, .04f, .325f, .96f, .555f);
            Surface(materials, Well);
            Style(Find(materials, "Cost Heading"), 32, Ember);
            foreach (Transform child in materials)
            {
                if (!child.name.StartsWith("Material ", System.StringComparison.Ordinal)) continue;
                Surface((RectTransform)child, Tile, Bronze);
                Place(Find(child, "Icon"), .16f, .384f, .84f, .97f);
                Place(Find(child, "Material Name"), .04f, .2f, .96f, .44f);
                Style(Find(child, "Material Name"), 27, Ink);
                Style(Find(child, "Amount"), 23, Secondary);
            }
            var fragmentPlate = Part(details, "Fragment count plate", .04f, .567f, .96f, .627f);
            Surface(fragmentPlate, Tile);
            fragmentPlate.SetAsLastSibling();
            var cost = Move(root, "Fragment Progress", details, .06f, .569f, .94f, .625f);
            cost.SetAsLastSibling();
            Style(cost, 27, Secondary);

            var result = Find(details, "Upgrade Result");
            Place(result, .045f, .142f, .955f, .315f);
            result.GetComponent<Image>().enabled = false;
            Find(result, "Result Heading").gameObject.SetActive(false);
            Find(result, "Upgrade Icon").gameObject.SetActive(false);
            Find(result, "Result Summary").gameObject.SetActive(false);
            var status = Find(result, "Status");
            Place(status, 0, .5f, 1f, 1f);
            Style(status, 29, Secondary);
            var feedback = Find(result, "Feedback");
            Place(feedback, .02f, 0, .98f, .5f);
            Style(feedback, 23, Secondary);

            var craft = Find(details, "Forge");
            Place(craft, .225f, .028f, .775f, .151f);
            var craftLabel = Find(craft, "Label");
            Place(craftLabel, .28f, .1f, .91f, .91f);
            craftLabel.GetComponent<TMP_Text>().text = "Craft equipment";
            Style(craftLabel, 41, Hex(0x182432));
            var craftIcon = Find(craft, "Hammer");
            Place(craftIcon, .08f, .125f, .28f, .875f);
            SetSprite(craftIcon, anvil);
        }

        private static RectTransform Find(Transform parent, string name) =>
            (RectTransform)parent.Find(name);

        private static RectTransform Move(Transform original, string name, Transform parent,
            float left, float bottom, float right, float top)
        {
            var rect = Find(original, name) ?? Find(parent, name);
            if (rect.parent != parent) rect.SetParent(parent, false);
            Place(rect, left, bottom, right, top);
            return rect;
        }

        private static RectTransform Part(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var rect = Find(parent, name);
            if (rect == null)
            {
                rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.gameObject.layer = parent.gameObject.layer;
                rect.SetParent(parent, false);
            }
            Place(rect, left, bottom, right, top);
            return rect;
        }

        private static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Surface(RectTransform rect, Color color, Color? edge = null)
        {
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.material = null;
            image.color = color;
            image.raycastTarget = false;
            var outline = rect.GetComponent<Outline>();
            if (edge.HasValue)
            {
                outline ??= rect.gameObject.AddComponent<Outline>();
                outline.effectColor = edge.Value;
                outline.effectDistance = new Vector2(1.25f, -1.25f);
                outline.enabled = true;
            }
            else if (outline) outline.enabled = false;
        }

        private static void Style(RectTransform rect, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Midline)
        {
            var text = rect.GetComponent<TMP_Text>();
            text.color = color;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = 14;
            text.enableAutoSizing = true;
            text.alignment = alignment;
            text.raycastTarget = false;
        }

        private static void SetSprite(RectTransform rect, Sprite sprite)
        {
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.color = Color.white;
            image.sprite = sprite;
        }

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        private static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/The Archer/Sprites/UI/" + path);
    }
}
