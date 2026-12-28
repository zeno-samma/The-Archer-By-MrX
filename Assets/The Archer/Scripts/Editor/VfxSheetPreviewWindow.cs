using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public sealed class VfxSheetPreviewWindow : EditorWindow
    {
        internal const string RootFolder = "Assets/The Archer/Sprites/Sprites VFX";
        private const string MenuPath = "Tools/MrX Studio/VFX Sheet Preview";
        private const string ContextPath = "Assets/MrX Studio/Xem thử VFX";
        private const string PreferencePrefix = "MrX.VfxSheetPreview.";
        private const float ListRowHeight = 22f;
        private static readonly string DefaultSheet = RootFolder + "/FX_Hit_BingCi.png";
        private static readonly string[] BackgroundNames = { "Bàn cờ", "Tối", "Sáng" };
        private static readonly Color SelectionColor = new Color(.23f, .52f, .76f, .58f);
        private static readonly GUIContent TrashLabel = new GUIContent("Xóa ảnh", "Chuyển ảnh đang chọn trong Sprites VFX vào Thùng rác.");

        [Serializable]
        private sealed class SheetSettings
        {
            public int columns = 1;
            public int rows = 1;
            public Vector2Int margin;
            public Vector2Int spacing;
            public bool useSlices;
            public int first = 1;
            public int last; // Zero includes the last available frame.
            public int fps = 18;
            public bool loop = true;
            public bool reverse;
        }

        [SerializeField] private Texture2D sheet;
        [SerializeField] private string filter = string.Empty;
        [SerializeField] private int background;
        [SerializeField] private float sceneSize = 2f;

        private SheetSettings settings = new SheetSettings();
        private string[] catalog = Array.Empty<string>();
        private string[] matches = Array.Empty<string>();
        private RectInt[] frameRects = Array.Empty<RectInt>();
        private RectInt[] slicedRects = Array.Empty<RectInt>();
        private Vector2 listScroll;
        private Vector2 panelScroll;
        private Vector2Int previewCellSize;
        private string sheetPath;
        private string prefsKey;
        private int playhead;
        private int playFrom;
        private double playStarted;
        private bool playing;
        private bool showLayout;
        private bool showInScene;
        private Vector3 sceneAnchor;
        private Transform sceneTarget;

        private int Last => settings.last == 0 ? frameRects.Length : settings.last;
        private int FrameCount => frameRects.Length == 0 ? 0 : Last - settings.first + 1;
        private int CurrentIndex => (settings.reverse ? Last - playhead : settings.first + playhead) - 1;
        private bool CanTrashSheet => sheet && sheetPath.StartsWith(RootFolder + "/", StringComparison.OrdinalIgnoreCase);

        [MenuItem(MenuPath)]
        private static void OpenFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Open);
        private static void Open() => GetWindow<VfxSheetPreviewWindow>("Xem thử VFX");

        [MenuItem(ContextPath, true)]
        private static bool CanPreviewSelection() => TextureFrom(Selection.activeObject) != null;

        [MenuItem(ContextPath)]
        private static void OpenSelection()
        {
            var window = GetWindow<VfxSheetPreviewWindow>("Xem thử VFX");
            window.SelectSheet(TextureFrom(Selection.activeObject));
        }

        private void OnEnable()
        {
            minSize = new Vector2(700f, 520f);
            RefreshCatalog();
            var initial = sheet ? sheet : TextureFrom(Selection.activeObject);
            if (initial == null) initial = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultSheet);
            if (initial == null && catalog.Length > 0) initial = AssetDatabase.LoadAssetAtPath<Texture2D>(catalog[0]);
            SelectSheet(initial);
            EditorApplication.update += UpdatePlayback;
            SceneView.duringSceneGui += DrawScenePreview;
        }

        private void OnDisable()
        {
            EditorApplication.update -= UpdatePlayback;
            SceneView.duringSceneGui -= DrawScenePreview;
            if (showInScene) SceneView.RepaintAll();
        }

        private void OnProjectChange()
        {
            bool resume = playing;
            RefreshCatalog();
            SelectSheet(sheet, resume);
            Repaint();
        }

        private static Texture2D TextureFrom(UnityEngine.Object asset) => asset switch
        {
            Texture2D texture => texture,
            Sprite sprite => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(sprite)),
            _ => null
        };

        private void RefreshCatalog()
        {
            catalog = AssetDatabase.IsValidFolder(RootFolder)
                ? AssetDatabase.FindAssets("t:Texture2D", new[] { RootFolder })
                    .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray()
                : Array.Empty<string>();
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string query = filter.Trim();
            matches = catalog.Where(path => Path.GetFileNameWithoutExtension(path).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        }

        private void SelectSheet(Texture2D value, bool autoPlay = true)
        {
            sheet = value;
            sheetPath = sheet ? AssetDatabase.GetAssetPath(sheet) : string.Empty;
            prefsKey = string.IsNullOrEmpty(sheetPath) ? string.Empty : PreferencePrefix + AssetDatabase.AssetPathToGUID(sheetPath);
            slicedRects = sheet ? AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>()
                .Select(sprite => sprite.rect)
                .OrderByDescending(rect => rect.yMax).ThenBy(rect => rect.xMin)
                .Select(rect => new RectInt(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y),
                    Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height)))
                .Where(rect => rect.width > 0 && rect.height > 0 && rect.xMin >= 0 && rect.yMin >= 0 &&
                    rect.xMax <= sheet.width && rect.yMax <= sheet.height).ToArray() : Array.Empty<RectInt>();
            settings = DefaultSettings();
            if (prefsKey.Length > 0 && EditorPrefs.HasKey(prefsKey))
                JsonUtility.FromJsonOverwrite(EditorPrefs.GetString(prefsKey), settings);
            RebuildFrames();
            Seek(0);
            if (autoPlay && FrameCount > 1) Play();
        }

        private SheetSettings DefaultSettings()
        {
            var result = new SheetSettings { useSlices = slicedRects.Length > 1 };
            if (sheet && VfxSheetPresets.TryGet(sheet.name, out int columns, out int rows))
            {
                result.columns = columns;
                result.rows = rows;
            }
            return result;
        }

        private void SaveSettings()
        {
            if (prefsKey.Length > 0) EditorPrefs.SetString(prefsKey, JsonUtility.ToJson(settings));
        }

        private void RebuildFrames()
        {
            settings.fps = Mathf.Clamp(settings.fps, 1, 60);
            settings.columns = Mathf.Clamp(settings.columns, 1, 64);
            settings.rows = Mathf.Clamp(settings.rows, 1, 64);
            settings.useSlices &= slicedRects.Length > 1;
            frameRects = !sheet ? Array.Empty<RectInt>() : settings.useSlices ? slicedRects :
                BuildGrid(sheet.width, sheet.height, settings.columns, settings.rows, settings.margin, settings.spacing);
            settings.first = Mathf.Clamp(settings.first, 1, Mathf.Max(1, frameRects.Length));
            if (settings.last != 0) settings.last = Mathf.Clamp(settings.last, settings.first, Mathf.Max(settings.first, frameRects.Length));
            previewCellSize = Vector2Int.one;
            foreach (var frame in frameRects) previewCellSize = Vector2Int.Max(previewCellSize, frame.size);
        }

        internal static RectInt[] BuildGrid(int width, int height, int columns, int rows, Vector2Int margin, Vector2Int spacing)
        {
            margin.Clamp(Vector2Int.zero, new Vector2Int(width, height));
            spacing.Clamp(Vector2Int.zero, new Vector2Int(width, height));
            int usableWidth = width - 2 * margin.x - (columns - 1) * spacing.x;
            int usableHeight = height - 2 * margin.y - (rows - 1) * spacing.y;
            if (columns < 1 || rows < 1 || usableWidth < columns || usableHeight < rows) return Array.Empty<RectInt>();

            var result = new RectInt[columns * rows];
            for (int row = 0; row < rows; row++)
            {
                int top = margin.y + row * spacing.y + row * usableHeight / rows;
                int bottom = margin.y + row * spacing.y + (row + 1) * usableHeight / rows;
                for (int column = 0; column < columns; column++)
                {
                    int left = margin.x + column * spacing.x + column * usableWidth / columns;
                    int right = margin.x + column * spacing.x + (column + 1) * usableWidth / columns;
                    result[row * columns + column] = new RectInt(left, height - bottom, right - left, bottom - top);
                }
            }
            return result;
        }

        private void Play()
        {
            if (FrameCount < 2) return;
            if (!settings.loop && playhead == FrameCount - 1) playhead = 0;
            playFrom = playhead;
            playStarted = EditorApplication.timeSinceStartup;
            playing = true;
        }

        private void Seek(int value)
        {
            playing = false;
            playhead = Mathf.Clamp(value, 0, Mathf.Max(0, FrameCount - 1));
            RefreshPreviews();
        }

        private void UpdatePlayback()
        {
            if (!playing || FrameCount < 2) return;
            int elapsed = Mathf.FloorToInt((float)(EditorApplication.timeSinceStartup - playStarted) * settings.fps);
            int next = playFrom + elapsed;
            if (settings.loop) next %= FrameCount;
            else if (next >= FrameCount)
            {
                Seek(FrameCount - 1);
                return;
            }
            if (next == playhead) return;
            playhead = next;
            RefreshPreviews();
        }

        private void RefreshPreviews()
        {
            Repaint();
            if (showInScene) SceneView.RepaintAll();
        }

        private void ConfirmTrashSheet()
        {
            if (!CanTrashSheet) return;
            string path = sheetPath;
            string relativePath = path.Substring(RootFolder.Length + 1);
            if (!EditorUtility.DisplayDialog("Xóa ảnh VFX", $"Chuyển {relativePath} vào Thùng rác?", "Chuyển vào Thùng rác", "Hủy")) return;
            if (!TrashSheet(path))
                EditorUtility.DisplayDialog("Không xóa được ảnh", $"Unity không thể chuyển {relativePath} vào Thùng rác.", "Đóng");
        }

        private bool TrashSheet(string path)
        {
            if (!CanTrashSheet || path != AssetDatabase.GetAssetPath(sheet)) return false;
            int index = Array.IndexOf(matches, path);
            if (!AssetDatabase.MoveAssetToTrash(path)) return false;

            RefreshCatalog();
            var next = matches.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(
                matches[Mathf.Clamp(index, 0, matches.Length - 1)]);
            SelectSheet(next);
            return true;
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var selected = (Texture2D)EditorGUILayout.ObjectField(sheet, typeof(Texture2D), false);
                if (selected != sheet) SelectSheet(selected);
                using (new EditorGUI.DisabledScope(!sheet))
                    if (GUILayout.Button("Tìm trong Project", EditorStyles.toolbarButton, GUILayout.Width(112f))) EditorGUIUtility.PingObject(sheet);
                if (GUILayout.Button("Đọc lại", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                {
                    AssetDatabase.Refresh();
                    RefreshCatalog();
                }
                using (new EditorGUI.DisabledScope(!CanTrashSheet))
                    if (GUILayout.Button(TrashLabel, EditorStyles.toolbarButton, GUILayout.Width(60f))) ConfirmTrashSheet();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawCatalog();
                using (var scroll = new EditorGUILayout.ScrollViewScope(panelScroll, GUILayout.ExpandWidth(true)))
                {
                    panelScroll = scroll.scrollPosition;
                    if (!sheet)
                        EditorGUILayout.HelpBox("Chọn ảnh trong danh sách hoặc kéo sprite sheet vào ô trên cùng.", MessageType.Info);
                    else
                        DrawSheetPanel();
                }
            }
        }

        private void DrawCatalog()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(205f)))
            {
                string query = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
                if (query != filter)
                {
                    filter = query;
                    listScroll = Vector2.zero;
                    ApplyFilter();
                }
                EditorGUILayout.LabelField($"{matches.Length}/{catalog.Length} ảnh trong Sprites VFX", EditorStyles.miniLabel);
                if (matches.Length == 0) return;
                var area = GUILayoutUtility.GetRect(205f, 200f, GUILayout.ExpandHeight(true));
                float rowWidth = area.width - 17f;
                listScroll = GUI.BeginScrollView(area, listScroll, new Rect(0, 0, rowWidth, matches.Length * ListRowHeight));
                int first = Mathf.Max(0, Mathf.FloorToInt(listScroll.y / ListRowHeight));
                int end = Mathf.Min(matches.Length, first + Mathf.CeilToInt(area.height / ListRowHeight) + 1);
                for (int index = first; index < end; index++)
                {
                    var row = new Rect(0, index * ListRowHeight, rowWidth, ListRowHeight);
                    string path = matches[index];
                    if (path == sheetPath) EditorGUI.DrawRect(row, SelectionColor);
                    if (GUI.Button(row, new GUIContent(Path.GetFileNameWithoutExtension(path), path), EditorStyles.label) && path != sheetPath)
                        SelectSheet(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                }
                GUI.EndScrollView();
            }
        }

        private void DrawSheetPanel()
        {
            EditorGUILayout.LabelField(sheet.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{sheet.width} × {sheet.height} px  ·  {frameRects.Length} ô", EditorStyles.miniLabel);

            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(frameRects.Length < 2))
                {
                    if (GUILayout.Button("Về đầu", GUILayout.Width(58f))) Seek(0);
                    if (GUILayout.Button("◀", GUILayout.Width(27f))) Seek(playhead - 1);
                    if (GUILayout.Button(playing ? "Dừng" : "Phát", GUILayout.Width(57f)))
                    {
                        if (playing) Seek(playhead);
                        else Play();
                    }
                    if (GUILayout.Button("▶", GUILayout.Width(27f))) Seek(playhead + 1);
                }
                GUILayout.FlexibleSpace();
                GUILayout.Label("FPS", GUILayout.Width(25f));
                settings.fps = EditorGUILayout.IntField(settings.fps, GUILayout.Width(35f));
                settings.loop = GUILayout.Toggle(settings.loop, "Lặp", GUILayout.Width(45f));
            }
            if (EditorGUI.EndChangeCheck())
            {
                bool resume = playing;
                settings.fps = Mathf.Clamp(settings.fps, 1, 60);
                SaveSettings();
                if (resume) Play();
            }

            if (FrameCount > 1)
            {
                int scrub = EditorGUILayout.IntSlider("Khung phát", playhead + 1, 1, FrameCount) - 1;
                if (scrub != playhead) Seek(scrub);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Nền xem thử", GUILayout.Width(85f));
                background = EditorGUILayout.Popup(background, BackgroundNames, GUILayout.Width(100f));
                GUILayout.FlexibleSpace();
                EditorGUILayout.LabelField("Nhấp ô trên sheet để dừng tại khung đó", EditorStyles.miniLabel, GUILayout.Width(212f));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                float height = Mathf.Clamp(position.height * .45f, 205f, 440f);
                var sample = GUILayoutUtility.GetRect(200f, height, GUILayout.ExpandWidth(true));
                var source = GUILayoutUtility.GetRect(140f, height, GUILayout.ExpandWidth(true));
                DrawBackground(sample);
                DrawBackground(source);
                if (FrameCount > 0) DrawFrame(sample, frameRects[CurrentIndex]);
                DrawSource(source);
            }

            DrawLayoutSettings();
            DrawSceneControls();
        }

        private void DrawLayoutSettings()
        {
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Lưới", GUILayout.Width(32f));
                using (new EditorGUI.DisabledScope(settings.useSlices))
                {
                    settings.columns = EditorGUILayout.IntField(settings.columns, GUILayout.Width(34f));
                    GUILayout.Label("×", GUILayout.Width(12f));
                    settings.rows = EditorGUILayout.IntField(settings.rows, GUILayout.Width(34f));
                }
                if (slicedRects.Length > 1) settings.useSlices = GUILayout.Toggle(settings.useSlices, "Dùng sprite đã cắt", GUILayout.Width(122f));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Mặc định", GUILayout.Width(74f)))
                {
                    settings = DefaultSettings();
                    GUI.changed = true;
                }
            }
            bool layoutChanged = EditorGUI.EndChangeCheck();
            showLayout = EditorGUILayout.Foldout(showLayout, "Khoảng khung và mép ô", true);
            EditorGUI.BeginChangeCheck();
            if (showLayout)
            {
                using (new EditorGUI.DisabledScope(settings.useSlices))
                {
                    settings.margin = EditorGUILayout.Vector2IntField("Viền ngoài (px)", settings.margin);
                    settings.spacing = EditorGUILayout.Vector2IntField("Khoảng cách ô (px)", settings.spacing);
                }
                settings.first = EditorGUILayout.IntField("Ô bắt đầu", settings.first);
                settings.last = EditorGUILayout.IntField("Ô kết thúc (0 = đến cuối)", settings.last);
                settings.reverse = EditorGUILayout.Toggle("Đảo thứ tự phát", settings.reverse);
            }
            if (EditorGUI.EndChangeCheck() || layoutChanged)
            {
                RebuildFrames();
                SaveSettings();
                Seek(0);
                Play();
            }

            if (frameRects.Length == 0)
                EditorGUILayout.HelpBox("Số ô, viền hoặc khoảng cách đang vượt kích thước ảnh.", MessageType.Warning);
            else if (frameRects.Length == 1)
                EditorGUILayout.HelpBox("Nếu ảnh có nhiều khung, nhập số cột và hàng theo đường chia trên sheet.", MessageType.Info);
        }

        private void DrawSceneControls()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(showInScene ? "Tắt xem ở Scene" : "Xem ở Scene", GUILayout.Width(112f)))
                {
                    showInScene = !showInScene;
                    if (showInScene)
                    {
                        var view = SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
                        sceneAnchor = view.pivot;
                    }
                    SceneView.RepaintAll();
                }
                if (!showInScene) return;
                using (new EditorGUI.DisabledScope(Selection.activeTransform == null))
                    if (GUILayout.Button("Đặt tại vật thể chọn", GUILayout.Width(142f))) sceneTarget = Selection.activeTransform;
                GUILayout.Label("Cỡ", GUILayout.Width(25f));
                sceneSize = Mathf.Clamp(EditorGUILayout.FloatField(sceneSize, GUILayout.Width(45f)), .1f, 100f);
                if (GUILayout.Button("Tâm Scene", GUILayout.Width(78f)))
                {
                    sceneTarget = null;
                    if (SceneView.lastActiveSceneView != null) sceneAnchor = SceneView.lastActiveSceneView.pivot;
                }
                if (GUI.changed) SceneView.RepaintAll();
            }
        }

        private void DrawScenePreview(SceneView view)
        {
            if (!showInScene || !sheet || FrameCount == 0 || Event.current.type != EventType.Repaint || !view.camera) return;
            Vector3 center = sceneTarget ? sceneTarget.position : sceneAnchor;
            if (view.camera.WorldToViewportPoint(center).z <= 0f) return;
            Vector2 point = HandleUtility.WorldToGUIPoint(center);
            float side = Vector2.Distance(point, HandleUtility.WorldToGUIPoint(center + view.camera.transform.right * sceneSize));
            if (side < 1f || side > 4096f) return;
            Handles.BeginGUI();
            DrawFrame(new Rect(point.x - side / 2f, point.y - side / 2f, side, side), frameRects[CurrentIndex]);
            Handles.EndGUI();
        }

        private void DrawSource(Rect area)
        {
            Rect fitted = Fit(Inset(area, 5f), new Vector2(sheet.width, sheet.height));
            GUI.DrawTexture(fitted, sheet, ScaleMode.StretchToFill, true);
            for (int i = 0; i < frameRects.Length; i++)
            {
                RectInt frame = frameRects[i];
                var box = new Rect(fitted.x + frame.xMin / (float)sheet.width * fitted.width,
                    fitted.y + (sheet.height - frame.yMax) / (float)sheet.height * fitted.height,
                    frame.width / (float)sheet.width * fitted.width, frame.height / (float)sheet.height * fitted.height);
                bool selected = i == CurrentIndex;
                Outline(box, selected ? new Color(.31f, .83f, 1f) : new Color(.64f, .73f, .81f, .44f), selected ? 2f : 1f);
                if (i >= settings.first - 1 && i < Last && Event.current.type == EventType.MouseDown && Event.current.button == 0 && box.Contains(Event.current.mousePosition))
                {
                    Seek(settings.reverse ? Last - 1 - i : i + 1 - settings.first);
                    Event.current.Use();
                }
            }
        }

        private void DrawFrame(Rect area, RectInt frame)
        {
            float scale = Mathf.Min(area.width / previewCellSize.x, area.height / previewCellSize.y) * .88f;
            var size = (Vector2)frame.size * scale;
            var destination = new Rect(area.center - size / 2f, size);
            var uv = new Rect((frame.xMin + .5f) / sheet.width, (frame.yMin + .5f) / sheet.height,
                (frame.width - 1f) / sheet.width, (frame.height - 1f) / sheet.height);
            GUI.DrawTextureWithTexCoords(destination, sheet, uv, true);
        }

        private void DrawBackground(Rect area)
        {
            EditorGUI.DrawRect(area, background == 2 ? new Color(.72f, .75f, .80f) : new Color(.10f, .13f, .18f));
            if (background != 0 || Event.current.type != EventType.Repaint) return;
            const int tile = 16;
            var checker = new Color(.16f, .20f, .25f);
            for (int y = 0; y * tile < area.height; y++)
                for (int x = y % 2; x * tile < area.width; x += 2)
                    EditorGUI.DrawRect(new Rect(area.x + x * tile, area.y + y * tile,
                        Mathf.Min(tile, area.width - x * tile), Mathf.Min(tile, area.height - y * tile)), checker);
        }

        private static void Outline(Rect area, Color color, float thickness)
        {
            EditorGUI.DrawRect(new Rect(area.xMin, area.yMin, area.width, thickness), color);
            EditorGUI.DrawRect(new Rect(area.xMin, area.yMax - thickness, area.width, thickness), color);
            EditorGUI.DrawRect(new Rect(area.xMin, area.yMin, thickness, area.height), color);
            EditorGUI.DrawRect(new Rect(area.xMax - thickness, area.yMin, thickness, area.height), color);
        }

        private static Rect Inset(Rect rect, float margin) => new Rect(rect.x + margin, rect.y + margin,
            Mathf.Max(1, rect.width - 2 * margin), Mathf.Max(1, rect.height - 2 * margin));

        private static Rect Fit(Rect area, Vector2 size)
        {
            size *= Mathf.Min(area.width / size.x, area.height / size.y);
            return new Rect(area.center - size / 2f, size);
        }
    }
}
