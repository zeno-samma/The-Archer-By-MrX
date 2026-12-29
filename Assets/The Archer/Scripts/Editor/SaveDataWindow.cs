using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MrX.Armory;
using MrX.Currency;
using MrX.Progression;
using MrX.Save;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    /// <summary>
    /// Keeps labelled copies of the Editor profile outside the project, so a balance pass can return to the same point.
    /// Each copy is the exact save JSON. The file name carries the account level, the hero level and the note.
    /// </summary>
    public sealed class SaveDataWindow : EditorWindow
    {
        private const string FolderName = "ArcBorn Lưu data";
        private const string Separator = " · ";
        private const string TimeFormat = "yyyy-MM-dd HH-mm-ss";
        private const int NoteLimit = 60;
        private const string StagesPath = "Assets/The Archer/Scriptables/Stages/Stage Database.asset";
        private const string ArmoryPath = "Assets/The Archer/Scriptables/Armory/Armory Database.asset";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

        private sealed class Entry
        {
            public string path, title, details;
            public bool readable;
        }

        // Only the fields the label needs. The saved JSON itself is never rebuilt from these views.
        [Serializable] private sealed class FileView { public CellView[] saveCells; }
        [Serializable] private sealed class CellView { public int hash; public string json; }
        [Serializable] private sealed class ArmoryView { public HeroView[] heroes; }
        [Serializable] private sealed class HeroView { public string id; public bool isEquipped; public int level; public int shards; }

        [SerializeField] private string note = "";
        [SerializeField] private Vector2 scroll;
        private List<Entry> entries = new List<Entry>();
        private string currentTitle, currentDetails, currentProblem;

        public static string Folder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), FolderName);

        [MenuItem("Tools/MrX Studio/Lưu data", priority = 2)]
        private static void OpenFromTools() => ArcBornToolUsage.Run(Open);
        private static void Open()
        {
            var window = GetWindow<SaveDataWindow>("Lưu data");
            window.minSize = new Vector2(460, 320);
            window.Show();
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Refresh();
        }

        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        private void OnFocus() => Refresh();
        private void OnPlayModeChanged(PlayModeStateChange state) => Refresh();

        private void Refresh()
        {
            currentTitle = currentDetails = null;
            if (TryReadCurrent(out string snapshot, out currentProblem) &&
                !TryDescribe(snapshot, out currentTitle, out currentDetails))
                currentProblem = "Không đọc được hồ sơ hiện tại.";
            entries = LoadEntries();
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Hồ sơ hiện tại", EditorStyles.boldLabel);
                if (GUILayout.Button("Làm mới", GUILayout.Width(80))) Refresh();
            }

            if (currentProblem != null) EditorGUILayout.HelpBox(currentProblem, MessageType.Info);
            else
            {
                EditorGUILayout.LabelField(currentTitle, EditorStyles.largeLabel);
                EditorGUILayout.LabelField(currentDetails, EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.Space(4);
            using (new EditorGUI.DisabledScope(currentProblem != null))
            {
                note = EditorGUILayout.TextField(new GUIContent("Ghi chú", "Không bắt buộc. Ví dụ: trước 5-1"), note);
                EditorGUILayout.LabelField("Tên bản lưu", ComposeTitle(currentTitle, note));
                if (GUILayout.Button("Lưu data", GUILayout.Height(30))) SaveFromWindow();
            }

            EditorGUILayout.Space(10);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Bản đã lưu ({entries.Count})", EditorStyles.boldLabel);
                if (GUILayout.Button("Mở thư mục", GUILayout.Width(100)))
                {
                    Directory.CreateDirectory(Folder);
                    EditorUtility.OpenWithDefaultApp(Folder);
                }
            }

            string blocked = RestoreProblem();
            if (blocked != null && entries.Count > 0) EditorGUILayout.HelpBox(blocked, MessageType.None);
            Entry chosen = null;
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                foreach (var entry in entries)
                    using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                    {
                        using (new EditorGUILayout.VerticalScope())
                        {
                            EditorGUILayout.LabelField(entry.title, EditorStyles.boldLabel);
                            EditorGUILayout.LabelField(entry.details, EditorStyles.wordWrappedMiniLabel);
                        }
                        using (new EditorGUI.DisabledScope(blocked != null || !entry.readable))
                            if (GUILayout.Button("Nạp lại", GUILayout.Width(70), GUILayout.Height(32))) chosen = entry;
                    }
            }
            if (chosen == null) return;
            RestoreFromWindow(chosen);
            GUIUtility.ExitGUI();
        }

        private void SaveFromWindow()
        {
            try
            {
                if (!TryReadCurrent(out string snapshot, out string problem)) throw new IOException(problem);
                string path = Store(snapshot, note);
                note = "";
                GUI.FocusControl(null);
                ShowNotification(new GUIContent("Đã lưu\n" + TitleOf(path)));
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog("Chưa lưu được", error.Message, "Đóng");
            }
            Refresh();
        }

        private void RestoreFromWindow(Entry entry)
        {
            string current = currentTitle ?? "Không có hoặc không đọc được";
            if (!EditorUtility.DisplayDialog("Nạp lại bản đã lưu?",
                $"Hồ sơ hiện tại: {current}\nSẽ thay bằng: {entry.title}\n\nHồ sơ hiện tại được tự cất vào danh sách trước khi thay.",
                "Nạp lại", "Hủy")) return;
            try
            {
                Restore(entry.path);
                ShowNotification(new GUIContent("Đã nạp\n" + entry.title));
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog("Chưa nạp được", error.Message, "Đóng");
            }
            Refresh();
        }

        /// <summary>Reads the live profile in the menu, or the save file outside Play Mode.</summary>
        public static bool TryReadCurrent(out string snapshot, out string problem)
        {
            snapshot = null;
            problem = IsolatedProblem();
            if (problem != null) return false;

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (EditorApplication.isPlaying && !StageController.IsLoaded &&
                    GameController.SaveManager is SaveManager manager && manager.TryCaptureEditorSnapshot(out snapshot)) return true;
                problem = "Đang trong trận hoặc đang tải. Về menu rồi bấm Làm mới để lưu.";
                return false;
            }

            string path = SerializationHelper.GetPersistentFilePath(SaveManager.SAVE_FILE_NAME_EDITOR);
            if (!File.Exists(path))
            {
                problem = "Chưa có hồ sơ trong Unity. Bấm Play một lần để tạo.";
                return false;
            }
            snapshot = File.ReadAllText(path, Utf8);
            return true;
        }

        /// <summary>Writes one labelled copy and returns its path.</summary>
        public static string Store(string snapshot, string noteText)
        {
            string title = ComposeTitle(TryDescribe(snapshot, out string label, out _) ? label : "Không rõ cấp", noteText);
            Directory.CreateDirectory(Folder);
            string name = DateTime.Now.ToString(TimeFormat, CultureInfo.InvariantCulture) + Separator + title;
            string path = Path.Combine(Folder, name + ".json");
            for (int copy = 2; File.Exists(path); copy++) path = Path.Combine(Folder, $"{name} ({copy}).json");

            string temporary = path + ".tmp";
            File.WriteAllText(temporary, snapshot, Utf8);
            File.Move(temporary, path);
            return path;
        }

        /// <summary>Replaces the Editor profile. The current one is stored first, unless an identical copy exists.</summary>
        public static void Restore(string path)
        {
            string blocked = RestoreProblem();
            if (blocked != null) throw new InvalidOperationException(blocked);

            string target = File.ReadAllText(path, Utf8);
            if (!TryDescribe(target, out _, out _)) throw new InvalidDataException("Bản lưu này không đọc được nên hồ sơ được giữ nguyên.");

            string current = SerializationHelper.GetPersistentFilePath(SaveManager.SAVE_FILE_NAME_EDITOR);
            if (File.Exists(current))
            {
                string previous = File.ReadAllText(current, Utf8);
                if (!Directory.GetFiles(Folder, "*.json").Any(file => File.ReadAllText(file, Utf8) == previous))
                    Store(previous, "tự cất trước khi nạp");
            }
            SaveManager.ReplaceEditorProfile(target);
        }

        private static string RestoreProblem() => IsolatedProblem() ??
            (EditorApplication.isPlayingOrWillChangePlaymode ? "Thoát Play để dùng Nạp lại." : null);

        // Trials use a separate profile. Copying it here would mix test data into the player's list.
        private static string IsolatedProblem() =>
            StageDifficultyTrial.IsActive || !string.IsNullOrEmpty(SessionState.GetString(SerializationHelper.VerificationDirectoryKey, ""))
                ? "Đang chơi thử bằng hồ sơ riêng. Kết thúc phiên thử để lưu hoặc nạp hồ sơ chính." : null;

        private static List<Entry> LoadEntries()
        {
            var result = new List<Entry>();
            if (!Directory.Exists(Folder)) return result;
            foreach (string path in Directory.GetFiles(Folder, "*.json").OrderByDescending(Path.GetFileName, StringComparer.Ordinal))
            {
                var entry = new Entry { path = path, title = TitleOf(path) };
                string details = "Không đọc được bản lưu này.";
                try { entry.readable = TryDescribe(File.ReadAllText(path, Utf8), out _, out details); }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException) { }
                entry.details = SavedAt(path) + (entry.readable ? details : "Không đọc được bản lưu này.");
                result.Add(entry);
            }
            return result;
        }

        private static string TitleOf(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            return HasTime(name, out _) ? name.Substring(TimeFormat.Length + Separator.Length) : name;
        }

        private static string SavedAt(string path) =>
            HasTime(Path.GetFileNameWithoutExtension(path), out var time) ? time.ToString("dd/MM/yyyy HH:mm") + Separator : "";

        private static bool HasTime(string name, out DateTime time)
        {
            time = default;
            return name.Length > TimeFormat.Length + Separator.Length &&
                DateTime.TryParseExact(name.Substring(0, TimeFormat.Length), TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
        }

        private static string ComposeTitle(string title, string noteText)
        {
            string clean = string.Concat((noteText ?? "").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c)).Trim().TrimEnd('.');
            if (clean.Length > NoteLimit) clean = clean.Substring(0, NoteLimit).TrimEnd();
            return clean.Length == 0 ? title : title + Separator + clean;
        }

        /// <summary>Builds the label from a snapshot without changing it.</summary>
        public static bool TryDescribe(string snapshot, out string title, out string details)
        {
            title = details = null;
            try
            {
                var cells = JsonUtility.FromJson<FileView>(snapshot)?.saveCells;
                if (cells == null) return false;
                T Read<T>(string key) where T : class, new()
                {
                    int hash = key.GetHashCode();
                    string json = Array.Find(cells, cell => cell.hash == hash)?.json;
                    return string.IsNullOrEmpty(json) ? new T() : JsonUtility.FromJson<T>(json);
                }

                int level = PlayerXpCurve.Evaluate(Read<PlayerProgressionSave>(PlayerProgression.SaveKey).TotalXp).Level;
                var hero = Array.Find(Read<ArmoryView>("Armory").heroes ?? Array.Empty<HeroView>(), h => h.isEquipped);
                var armory = AssetDatabase.LoadAssetAtPath<ArmoryDatabase>(ArmoryPath);
                string heroName = hero == null || armory == null ? null : armory.GetHero(hero.id)?.Name;
                title = $"Cấp {level}" + (hero == null ? "" : $"{Separator}{heroName ?? "Hero"} {hero.level + 1}");

                var facts = new List<string> { DescribeStages(Read<StageSave>("Stage"), Read<ContinuePlayingSave>("Continue Playing")) };
                if (hero != null) facts.Add(hero.shards.ToString("N0", Vietnamese) + " thẻ hero");
                facts.Add(Read<CurrencySave>("gold").Amount.ToString("N0", Vietnamese) + " vàng");
                facts.Add(Read<CurrencySave>("gem").Amount.ToString("N0", Vietnamese) + " ngọc");
                details = string.Join(Separator, facts);
                return true;
            }
            catch (ArgumentException)
            {
                title = details = null;
                return false;
            }
        }

        private static string DescribeStages(StageSave progress, ContinuePlayingSave run)
        {
            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(StagesPath);
            if (database == null) return "Không tìm thấy danh sách ải";

            progress.Init();
            string cleared = null, unfinished = null;
            for (int i = 0; i < database.StagesAmount; i++)
            {
                var stage = database.GetStageData(i);
                for (var difficulty = StageDifficulty.Basic; difficulty <= StageDifficulty.Hard; difficulty++)
                    if (progress.IsDifficultyCompleted(stage, difficulty)) cleared = $"{i + 1}-{(int)difficulty + 1}";
                if (run.HasUnfinishedStageData && stage.StageId == run.StageContentId)
                    unfinished = $"đang dở {i + 1}-" + (run.Difficulty == StageDifficulty.Nightmare ? "Ác Mộng" : ((int)run.Difficulty + 1).ToString()) +
                        $" phòng {run.ActiveRoomId + 1}";
            }
            return (cleared == null ? "Chưa qua ải nào" : "Đã qua đến " + cleared) + Separator +
                (unfinished ?? $"đang chọn ải {progress.SelectedStageId + 1}");
        }
    }
}
