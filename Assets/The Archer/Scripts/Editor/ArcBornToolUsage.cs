using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    // Keep this class in a file of the same name. Otherwise Unity saves the asset without its script
    // and cannot load it again.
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
}
