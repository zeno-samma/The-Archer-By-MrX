using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace MrX.EditorTools
{
    [FilePath("UserSettings/ArcBornToolUsage.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class ArcBornToolUsage : ScriptableSingleton<ArcBornToolUsage>
    {
        [Serializable]
        internal sealed class Entry
        {
            public string path;
            public long count;
            public bool pinned;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();
        internal static event Action Changed;

        // MenuItem accepts a shortcut suffix. ExecuteMenuItem and the usage keys use the plain path.
        internal static string Normalize(string path)
        {
            int split = path.LastIndexOf(' ');
            return split >= 0 && split + 1 < path.Length && "%#&_".Contains(path[split + 1])
                ? path.Substring(0, split) : path;
        }

        internal Entry Find(string path) => entries.Find(e => e.path == path);

        // The MenuItem wrapper and the original command are declared on the same type.
        internal static void Run(Action action, [CallerMemberName] string menuMethod = null)
        {
            try
            {
                var wrapper = action.Method.DeclaringType?.GetMethod(menuMethod,
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                var attr = wrapper?.GetCustomAttributes<MenuItem>(false)
                    .FirstOrDefault(a => !a.validate && a.menuItem.StartsWith("Tools/", StringComparison.Ordinal));
                if (attr != null) Record(attr.menuItem);
            }
            catch (Exception error)
            {
                Debug.LogWarning("ArcBorn · Không nhận diện được lệnh để thống kê. " + error.Message);
            }
            action();
        }

        // Only the actual command entry points call Record, never validators or this window.
        internal static void Record(string path) => UpdateEntry(path, false);
        internal static void TogglePin(string path) => UpdateEntry(path, true);

        private static void UpdateEntry(string path, bool pin)
        {
            try
            {
                path = Normalize(path);
                var data = instance;
                var entry = data.Find(path);
                if (entry == null)
                {
                    entry = new Entry { path = path };
                    data.entries.Add(entry);
                }

                if (pin) entry.pinned = !entry.pinned;
                else entry.count++;
                Changed?.Invoke();
                data.Save(true);
            }
            catch (Exception error)
            {
                // A read-only settings folder must never prevent the underlying tool from running.
                Debug.LogWarning("ArcBorn · Không thể lưu thống kê công cụ. " + error.Message);
            }
        }
    }

    public sealed class ArcBornToolsWindow : EditorWindow
    {
        private const string WindowMenu = "Tools/ArcBorn - Bảng công cụ";
        private enum Group { All, Pinned, Design, Play, Checks, Utilities, Maintenance, Used }
        private static readonly string[] Groups =
        {
            "Tất cả", "Đã ghim", "Thiết kế và tra cứu", "Chơi thử", "Kiểm tra", "Tiện ích và dữ liệu", "Cài đặt và chuyển đổi", "Đã dùng"
        };
        private static readonly string[] Orders = { "Lượt dùng", "Tên A–Z", "Theo nhóm" };

        private sealed class Tool
        {
            public string path, label, hint;
            public Group group;
            public long count;
            public bool pinned;
        }

        [SerializeField] private int filter, order;
        [SerializeField] private string query = "";
        [SerializeField] private Vector2 scroll;
        private Tool[] all, visible;
        private long total;
        private SearchField search;
        private bool refresh;

        [MenuItem(WindowMenu, false, -100)]
        private static void Open()
        {
            if (HasOpenInstances<ArcBornToolsWindow>())
            {
                GetWindow<ArcBornToolsWindow>().Focus();
                return;
            }

            var window = CreateInstance<ArcBornToolsWindow>();
            var editor = EditorGUIUtility.GetMainWindowPosition();
            var size = new Vector2(Mathf.Clamp(editor.width * .65f, 580f, 850f), Mathf.Clamp(editor.height * .68f, 310f, 680f));
            window.position = new Rect(editor.center - size * .5f, size);
            window.Show();
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("ArcBorn · Công cụ");
            minSize = new Vector2(580, 310);
            search = new SearchField();
            all = Discover().ToArray();
            ArcBornToolUsage.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => ArcBornToolUsage.Changed -= Refresh;
        private void OnSelectionChange() => Repaint();
        private void OnFocus() => Repaint();
        private void Refresh() { refresh = true; Repaint(); }

        private static IEnumerable<Tool> Discover()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var method in TypeCache.GetMethodsWithAttribute<MenuItem>())
            {
                string assembly = method.Module.Assembly.GetName().Name;
                if (assembly != "Assembly-CSharp-Editor" && assembly != "Assembly-CSharp") continue;

                foreach (MenuItem attr in method.GetCustomAttributes(typeof(MenuItem), false))
                {
                    if (attr.validate || !attr.menuItem.StartsWith("Tools/", StringComparison.Ordinal)) continue;
                    var path = ArcBornToolUsage.Normalize(attr.menuItem);
                    if (path == WindowMenu || !seen.Add(path)) continue;

                    int slash = path.LastIndexOf('/');
                    string label = path.Substring(slash + 1);
                    var group = Classify(path, label);
                    string keys = attr.menuItem.Substring(path.Length).Trim().Replace("%", "Ctrl+").Replace("#", "Shift+").Replace("&", "Alt+").ToUpperInvariant();
                    string folder = slash > 5 ? path.Substring(6, slash - 6) : "Tools";
                    yield return new Tool
                    {
                        path = path, label = label, group = group,
                        hint = Groups[(int)group] + "  ·  " + folder + (keys.Length == 0 ? "" : "  ·  " + keys)
                    };
                }
            }
        }

        private static Group Classify(string path, string label)
        {
            if (label.Contains("Checks") || label.StartsWith("Verify ") || label == "Check Android ads")
                return Group.Checks;
            if (path.Contains("/Trial/") || path.Contains("/Playtests/") || label.StartsWith("Play ") ||
                label.Contains("Playtest") || label.Contains("Layout Trial") || label.StartsWith("Set Trial ") ||
                label.StartsWith("Spawn ")) return Group.Play;
            if (label.StartsWith("Build ") || label.StartsWith("Create ") || label.StartsWith("Install ") ||
                label.StartsWith("Upgrade ") || label.StartsWith("Migrate ") || label.StartsWith("Import ") ||
                label == "Apply Shop Icon" || label.StartsWith("Enable Default Recipes")) return Group.Maintenance;
            if (path.StartsWith("Tools/Run Telemetry/") || path.StartsWith("Tools/Debug/") ||
                label.StartsWith("Get Currencies") || label == "Open All Stages" || label == "Delete Save File" ||
                label == "Lưu data" || label == "Default Scene Loader Enabled") return Group.Utilities;
            return Group.Design;
        }

        private void Filter()
        {
            total = 0;
            foreach (var item in all)
            {
                var entry = ArcBornToolUsage.instance.Find(item.path);
                item.count = entry?.count ?? 0;
                item.pinned = entry?.pinned ?? false;
                total += item.count;
            }

            string term = query.Trim();
            var filtered = all.Where(t =>
                (filter == 0 || (int)t.group == filter || (filter == (int)Group.Pinned && t.pinned) ||
                 (filter == (int)Group.Used && t.count > 0)) &&
                (t.path.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 t.hint.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0));
            visible = filtered.OrderByDescending(t => t.pinned)
                .ThenByDescending(t => order == 0 ? t.count : 0)
                .ThenBy(t => order == 1 ? Group.All : t.group)
                .ThenBy(t => t.label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(t => t.path, StringComparer.OrdinalIgnoreCase).ToArray();
            refresh = false;
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Tìm", GUILayout.Width(28));
                query = search.OnToolbarGUI(query, GUILayout.ExpandWidth(true));
                filter = EditorGUILayout.Popup(filter, Groups, EditorStyles.toolbarPopup, GUILayout.Width(162));
                order = EditorGUILayout.Popup(order, Orders, EditorStyles.toolbarPopup, GUILayout.Width(108));
            }
            if (EditorGUI.EndChangeCheck()) { scroll = Vector2.zero; refresh = true; }
            if (refresh) Filter();

            GUILayout.Space(4);
            EditorGUILayout.LabelField($"{visible.Length}/{all.Length} công cụ   ·   {total:N0} lượt   ·   Mục ghim luôn ở trên", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(total == 0
                ? "Chưa có số liệu. Bắt đầu đếm từ lần gọi lệnh đầu tiên sau khi thêm bộ đếm."
                : "Tỉ lệ trên tổng lượt gọi của tất cả công cụ trong dự án này. Chỉ lưu trên máy.", EditorStyles.miniLabel);

            if (visible.Length == 0)
            {
                string tip = filter == (int)Group.Pinned && query.Length == 0 ? "Chọn Tất cả rồi bấm Ghim bên cạnh lệnh bạn hay dùng."
                    : filter == (int)Group.Used && total == 0 ? "Các lệnh bạn chạy sẽ xuất hiện ở đây."
                    : "Không có kết quả. Thử bỏ từ khóa hoặc chọn Tất cả.";
                EditorGUILayout.HelpBox(tip, MessageType.Info);
            }

            using (var list = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = list.scrollPosition;
                foreach (var item in visible)
                {
                    Rect row = EditorGUILayout.GetControlRect(false, 42);
                    if (row.yMax >= scroll.y && row.yMin < scroll.y + position.height) DrawRow(row, item);
                }
            }
        }

        private void DrawRow(Rect row, Tool tool)
        {
            float x = row.x, y = row.y;
            if (GUI.Button(new Rect(x, y + 7, 62, 24), tool.pinned ? "Bỏ ghim" : "Ghim", EditorStyles.miniButton))
                ArcBornToolUsage.TogglePin(tool.path);

            float width = row.width - 230;
            string title = Menu.GetChecked(tool.path) ? "✓ " + tool.label : tool.label;
            GUI.Label(new Rect(x + 70, y, width, 20), new GUIContent(title, tool.path), EditorStyles.boldLabel);
            GUI.Label(new Rect(x + 70, y + 19, width, 18), new GUIContent(tool.hint, tool.path), EditorStyles.miniLabel);
            GUI.Label(new Rect(row.xMax - 152, y, 85, 20), $"{tool.count:N0} lượt");
            GUI.Label(new Rect(row.xMax - 152, y + 19, 85, 18), total == 0 ? "—" : $"{(double)tool.count / total:P1}", EditorStyles.miniLabel);

            bool enabled = !EditorApplication.isCompiling && !EditorApplication.isUpdating && Menu.GetEnabled(tool.path);
            using (new EditorGUI.DisabledScope(!enabled))
            {
                string tip = enabled ? tool.path : "Hãy kiểm tra chế độ Play/Edit và đối tượng đang chọn.";
                string verb = tool.label == "Delete Save File" || tool.label == "Reset CSV Data" ? "Xóa…" : "Chạy";
                if (GUI.Button(new Rect(row.xMax - 66, y + 7, 65, 24), new GUIContent(verb, tip)))
                    EditorApplication.delayCall += () => Execute(tool);
            }
            EditorGUI.DrawRect(new Rect(x, row.yMax - 1, row.width, 1), new Color(0.5f, 0.5f, 0.5f, 0.2f));
        }

        private void Execute(Tool tool)
        {
            if (!this) return;
            // Save deletion and CSV reset already ask for confirmation in their native commands.
            string warning = null;
            if (tool.group == Group.Maintenance || tool.path.Contains("/Giao diện sự kiện/"))
                warning = "Lệnh này có thể ghi thay đổi vào dữ liệu, prefab hoặc cấu hình của dự án.";
            else if (tool.label.StartsWith("Get Currencies") || tool.label == "Open All Stages")
                warning = "Thao tác này thay đổi tiến trình của bản lưu đang dùng trong Editor.";
            else if (tool.label == "Force Fail Run") warning = "Lượt chơi hiện tại sẽ kết thúc với kết quả thất bại.";
            if (warning != null && !EditorUtility.DisplayDialog("ArcBorn · Xác nhận", tool.path + "\n\n" + warning, "Tiếp tục", "Hủy")) return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                !Menu.GetEnabled(tool.path) || !EditorApplication.ExecuteMenuItem(tool.path))
                ShowNotification(new GUIContent("Lệnh chưa sẵn sàng. Kiểm tra chế độ Play/Edit và đối tượng đã chọn."));
        }
    }
}

