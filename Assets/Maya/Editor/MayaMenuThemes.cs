using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Persist the selection in the assets used by the build. No runtime theme
// loader, scene overrides or Resources references to unused celebrations.
internal static class MayaMenuThemes
{
    internal enum Theme { Default, Noel, Tet, Halloween }

    const string Prefix = "Tools/MrX Studio/Giao diện sự kiện/";
    internal const string DefaultCommand = Prefix + "Mặc định";
    internal const string NoelCommand = Prefix + "Noel";
    internal const string TetCommand = Prefix + "Tết Nguyên đán";
    internal const string HalloweenCommand = Prefix + "Halloween";
    internal const string MenuPrefab = "Assets/The Archer/Prefabs/UI/Menu Pages/MainMenu_Android.prefab";
    internal const string Stage = "Assets/The Archer/Scriptables/Stages/Stage Data 003.asset";
    const string BaseUI = "Assets/The Archer/Sprites/UI/";
    internal static string ThemeFolder(Theme theme) => "Assets/Maya/" + theme;
    internal static string BackgroundName(Theme theme, string art)
        => (theme == Theme.Noel ? "Winter" : theme.ToString()) + " " + art;

    readonly struct Variants
    {
        readonly string original, noel, tet, halloween;
        public Variants(string original, string noel, string tet, string halloween)
        {
            this.original = original;
            this.noel = noel;
            this.tet = tet;
            this.halloween = halloween;
        }

        public Variants(string original, string art)
            : this(original, BackgroundName(Theme.Noel, art), BackgroundName(Theme.Tet, art),
                BackgroundName(Theme.Halloween, art)) { }

        public string PathFor(Theme theme)
        {
            if (theme == Theme.Default) return original;
            var name = theme switch
            {
                Theme.Noel => noel,
                Theme.Tet => tet,
                Theme.Halloween => halloween,
                _ => throw new ArgumentOutOfRangeException(nameof(theme))
            };
            return ThemeFolder(theme) + "/" + name + ".png";
        }

        public T Select<T>(Theme theme, T current) where T : UnityEngine.Object
        {
            string before = current ? AssetDatabase.GetAssetPath(current) : null;
            if (before != original && before != PathFor(Theme.Noel) && before != PathFor(Theme.Tet) &&
                before != PathFor(Theme.Halloween))
                throw new InvalidOperationException("Giữ nguyên ảnh tùy chỉnh. Vui lòng kiểm tra " + (before ?? original));
            var path = PathFor(theme);
            return path == null ? null : Load<T>(path);
        }
    }

    static readonly Variants Village = new(BaseUI + "Main Menu/Moonlit Village Journey.png", "Village");
    static readonly Variants Gate = new("Assets/Maya/Art/Armory Gate.png", "Gate");
    static readonly Variants Pack = new("Assets/Maya/Inventory/Totem Pack.png", "Present Pack", "Lucky Pouch", "Pumpkin Bag");
    static readonly Variants Sun = new("Assets/Maya/Elements/sun.png", "Sun of Noel", "Apricot Sun", "Bat Medallion");
    static readonly Variants Left = new(null, "Holly Left", "Mai", "Candle Pumpkin");
    static readonly Variants Right = new(null, "Holly Right", "Dao", "Jade Skull");

    internal static readonly (string art, string path)[] Pages =
    {
        ("Upgrades", "Upgrades Page/Dimed"),
        ("Hero", "Character_List/Background"),
        ("Forge", "Forge Page/Popup Backdrop"),
        ("Shop", "Shop Page/Popup Backdrop")
    };

    internal static Theme Current
    {
        get
        {
            var asset = Load<MrX.StageData>(Stage);
            string path = AssetDatabase.GetAssetPath(asset.JourneyMap);
            if (path == Village.PathFor(Theme.Halloween)) return Theme.Halloween;
            if (path == Village.PathFor(Theme.Tet)) return Theme.Tet;
            if (path == Village.PathFor(Theme.Noel)) return Theme.Noel;
            return Theme.Default;
        }
    }

    static void UpdateCheckmarks()
    {
        var selected = Current;
        Menu.SetChecked(DefaultCommand, selected == Theme.Default);
        Menu.SetChecked(NoelCommand, selected == Theme.Noel);
        Menu.SetChecked(TetCommand, selected == Theme.Tet);
        Menu.SetChecked(HalloweenCommand, selected == Theme.Halloween);
    }

    [MenuItem(DefaultCommand, true)]
    [MenuItem(NoelCommand, true)]
    [MenuItem(TetCommand, true)]
    [MenuItem(HalloweenCommand, true)]
    static bool CanEdit() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        !EditorApplication.isUpdating && !EditorApplication.isCompiling && !BuildPipeline.isBuildingPlayer;

    [MenuItem(DefaultCommand, false, 101)] private static void DefaultMenuFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(DefaultMenu);
    static void DefaultMenu() => Apply(Theme.Default);
    [MenuItem(NoelCommand, false, 102)] private static void NoelMenuFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(NoelMenu);
    static void NoelMenu() => Apply(Theme.Noel);
    [MenuItem(TetCommand, false, 103)] private static void TetMenuFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(TetMenu);
    static void TetMenu() => Apply(Theme.Tet);
    [MenuItem(HalloweenCommand, false, 104)] private static void HalloweenMenuFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(HalloweenMenu);
    static void HalloweenMenu() => Apply(Theme.Halloween);

    static T Load<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset) throw new FileNotFoundException(path);
        return asset;
    }

    static void ChangeIcon(Transform parent, string path, Variants choices, Theme theme, bool ornament = false)
    {
        var node = parent.Find(path);
        if (!node || !node.TryGetComponent<Image>(out var target))
            throw new InvalidOperationException("Missing image " + path);
        if (ornament && node.gameObject.activeSelf != (target.sprite != null))
            throw new InvalidOperationException("Giữ trạng thái hiển thị tùy chỉnh của " + path);
        target.sprite = choices.Select(theme, target.sprite);
        if (ornament) node.gameObject.SetActive(theme != Theme.Default);
    }

    static Color32 Accent(Theme theme) => theme switch
    {
        Theme.Noel => new Color32(63, 211, 255, 255),
        Theme.Tet => new Color32(249, 132, 34, 255),
        Theme.Halloween => new Color32(166, 71, 237, 255),
        _ => new Color32(12, 209, 186, 255)
    };

    static void ApplyHero(Transform page, Theme previous, Theme theme)
    {
        var gallery = page.Find("Maya portraits");
        if (!gallery) return;
        var crest = new Variants(BaseUI + "Main Menu/ui_dock_heroes.png", "Sun of Noel", "Apricot Sun", "Bat Medallion");
        ChangeIcon(gallery, "Heading/Crest", crest, theme);
        ChangeIcon(gallery, "Summary/Left ornament", Left, theme, true);
        ChangeIcon(gallery, "Summary/Right ornament", Right, theme, true);
        var aura = gallery.Find("Illustration/Portrait/Sunlight");
        foreach (var part in new[] { "Halo", "Back" })
        {
            var image = aura.Find(part).GetComponent<Image>();
            // Preserve independently authored tint and transparency.
            if (((Color32)image.color).Equals(Accent(previous))) image.color = Accent(theme);
        }
    }

    static void SetMap(MrX.StageData stage, Texture2D value)
    {
        if (stage.JourneyMap == value) return;
        using var serialized = new SerializedObject(stage);
        var field = serialized.FindProperty("journeyMap");
        if (field == null) throw new MissingFieldException(Stage, "journeyMap");
        field.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(stage);
        if (stage.JourneyMap != value || EditorUtility.IsDirty(stage)) throw new IOException(Stage);
    }

    internal static void Apply(Theme theme)
    {
        if (!CanEdit()) throw new InvalidOperationException("Chỉ đổi giao diện ở Edit Mode khi Unity đã hoàn tất nhập tài nguyên.");
        if (PrefabStageUtility.GetCurrentPrefabStage()?.assetPath == MenuPrefab)
            throw new InvalidOperationException("Đóng chế độ sửa prefab MainMenu_Android trước khi đổi sự kiện.");
        var stage = Load<MrX.StageData>(Stage);
        if (EditorUtility.IsDirty(stage) || !AssetDatabase.IsOpenForEdit(Stage) || !AssetDatabase.IsOpenForEdit(MenuPrefab))
            throw new InvalidOperationException("Kiểm tra trạng thái lưu của Stage Data 003 và MainMenu_Android.");
        var previous = Current;
        var oldMap = stage.JourneyMap;
        var village = Village.Select(theme, oldMap);
        using var logo = theme == Theme.Noel || previous == Theme.Noel
            ? new MayaChristmasLogo(theme == Theme.Noel) : null;
        var root = PrefabUtility.LoadPrefabContents(MenuPrefab);
        try
        {
            // Modify only the specific images: Pet and Heroes share their original art.
            foreach (var (art, path) in Pages)
            {
                var variants = new Variants(BaseUI + "ArcBorn " + art + " Background.png", art);
                ChangeIcon(root.transform, path, variants, theme);
            }
            ApplyHero(root.transform.Find("Character_List"), previous, theme);
            SetUpgradeBounds(root.transform, theme != Theme.Default);
            var page = root.transform.Find("Armory Page");
            var panel = page.Find("Armory Panel");
            var gate = page.Find("Bg/Temple entrance").GetComponent<RawImage>();
            gate.texture = Gate.Select(theme, gate.texture);
            ChangeIcon(panel, "Inventory Type Filters/All/Icon", Pack, theme);
            ChangeIcon(panel, "Inventory Tabs/Rune Tab/Icon", Sun, theme);
            // Keep the original authored anchors and clear inactive sprite references.
            ChangeIcon(panel, "Noel - Holly Left", Left, theme, true);
            ChangeIcon(panel, "Noel - Holly Right", Right, theme, true);
            var map = root.GetComponentInChildren<MrX.UI.StageEncounterPreview>(true)
                .GetComponentsInChildren<RawImage>(true).Single(x => x.name == "Stage Map");
            map.texture = Village.Select(theme, map.texture);

            // The live StageEncounterPreview binds its map from StageData in LateUpdate.
            // Resolve all references before saving either asset.
            try
            {
                logo?.Save();
                SetMap(stage, village);
                PrefabUtility.SaveAsPrefabAsset(root, MenuPrefab, out bool saved);
                if (!saved) throw new IOException(MenuPrefab);
            }
            catch
            {
                try { SetMap(stage, oldMap); }
                finally { logo?.Restore(); }
                throw;
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        UpdateCheckmarks();
        Debug.Log("[ArcBorn] Đã đổi giao diện sự kiện: " + theme);
    }

    // Round-trip the two exterior bounds with the theme. Keep custom Inspector
    // layouts as-is. The card contents and scroll content retain their sizes.
    static void SetUpgradeBounds(Transform root, bool on)
    {
        var frame = (RectTransform)root.Find("Upgrades Page/Main Frame");
        var list = (RectTransform)frame.Find("Upgrade List");
        bool original = Matches(frame, .5f, .5f, -911.5f, 911.5f) && Matches(list, 0, 0, 0, 1100);
        bool fitted = Matches(frame, 0, .9f, 236, 0) && Matches(list, 0, 1, 0, -723);
        if (on && original)
        {
            // Keep the upper tenth for the wallet and 236 canvas units for the dock.
            SetEdges(frame, 0, .9f, 236, 0);
            SetEdges(list, 0, 1, 0, -723);
        }
        else if (!on && fitted)
        {
            SetEdges(frame, .5f, .5f, -911.5f, 911.5f);
            SetEdges(list, 0, 0, 0, 1100);
        }
    }

    static bool Matches(RectTransform r, float low, float high, float bottom, float top) =>
        Mathf.Approximately(r.anchorMin.y, low) && Mathf.Approximately(r.anchorMax.y, high) &&
        Mathf.Abs(r.offsetMin.y - bottom) < .01f && Mathf.Abs(r.offsetMax.y - top) < .01f;

    static void SetEdges(RectTransform r, float low, float high, float bottom, float top)
    {
        r.anchorMin = new Vector2(r.anchorMin.x, low);
        r.anchorMax = new Vector2(r.anchorMax.x, high);
        r.offsetMin = new Vector2(r.offsetMin.x, bottom);
        r.offsetMax = new Vector2(r.offsetMax.x, top);
    }
}
