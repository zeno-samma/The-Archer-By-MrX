using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    /// <summary>Lists the fields and choices of game ScriptableObjects that still miss a Vietnamese name.</summary>
    public static class BilingualFieldsVerification
    {
        private const string MenuPath = "Tools/MrX Studio/Data/Verify Bilingual Fields";
        private const string Separator = " · ";

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            var problems = Collect(out int fields, out int choices);
            string summary = $"{fields} ô và {choices} lựa chọn";
            if (problems.Count == 0) Debug.Log($"Nhãn hai thứ tiếng: đủ cho {summary}.");
            else Debug.LogWarning($"Nhãn hai thứ tiếng: {problems.Count} chỗ cần bổ sung trong {summary}.\n{string.Join("\n", problems)}");
        }

        /// <summary>Returns the number of names checked. Throws when one is missing.</summary>
        public static int Verify()
        {
            var problems = Collect(out int fields, out int choices);
            if (problems.Count > 0) throw new InvalidOperationException(string.Join("\n", problems));
            return fields + choices;
        }

        private static List<string> Collect(out int fields, out int choices)
        {
            var problems = new List<string>();
            var visited = new HashSet<Type>();
            var counted = new HashSet<string>();
            var pending = new Queue<Type>(TypeCache.GetTypesDerivedFrom<ScriptableObject>()
                .Where(type => IsGameType(type) && !type.IsAbstract && !type.ContainsGenericParameters));
            var assets = new HashSet<Type>(pending);
            var drawers = TypeCache.GetTypesWithAttribute<CustomPropertyDrawer>()
                .SelectMany(type => type.GetCustomAttributes<CustomPropertyDrawer>()).Select(ReadTarget).ToList();
            fields = choices = 0;

            while (pending.Count > 0)
            {
                var type = pending.Dequeue();
                if (!visited.Add(type)) continue;
                if (type.IsEnum)
                {
                    foreach (var value in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                    {
                        choices++;
                        string name = value.GetCustomAttribute<InspectorNameAttribute>()?.displayName;
                        if (name == null || !name.StartsWith(value.Name + Separator))
                            problems.Add($"{Name(type)}.{value.Name}: lựa chọn cần dạng \"{value.Name}{Separator}tên tiếng Việt\".");
                    }
                    continue;
                }

                if (!assets.Contains(type) && !drawers.Any(drawer => Draws(drawer, type)))
                    problems.Add($"{Name(type)}: thêm lớp này vào BilingualGroupDrawer.");

                for (var owner = type; owner != null && IsGameType(owner); owner = owner.BaseType)
                    foreach (var field in owner.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!IsShown(field)) continue;
                        if (counted.Add($"{owner.FullName}.{field.Name}")) fields++;

                        string name = field.GetCustomAttribute<InspectorNameAttribute>()?.displayName;
                        if (string.IsNullOrWhiteSpace(name))
                            problems.Add($"{Name(owner)}.{field.Name}: thiếu tên tiếng Việt.");
                        else if (name.Contains(field.Name) || name.StartsWith(ObjectNames.NicifyVariableName(field.Name) + Separator))
                            problems.Add($"{Name(owner)}.{field.Name}: chỉ ghi tiếng Việt, phần tiếng Anh được thêm tự động.");

                        var value = BilingualFields.ElementType(field.FieldType);
                        if (!IsGameType(value) || typeof(UnityEngine.Object).IsAssignableFrom(value)) continue;
                        if (field.IsDefined(typeof(SerializeReference)))
                            foreach (var concrete in TypeCache.GetTypesDerivedFrom(value).Where(concrete => !concrete.IsAbstract)) pending.Enqueue(concrete);
                        else pending.Enqueue(value);
                    }
            }
            return problems.Distinct().OrderBy(problem => problem).ToList();
        }

        private static bool IsGameType(Type type) => type.Assembly.GetName().Name == "Assembly-CSharp";

        private static string Name(Type type) => type.IsNested ? $"{type.DeclaringType.Name}.{type.Name}" : type.Name;

        private static bool IsShown(FieldInfo field)
        {
            if (field.IsInitOnly || field.IsNotSerialized || field.IsDefined(typeof(HideInInspector))) return false;
            if (!field.IsPublic && !field.IsDefined(typeof(SerializeField)) && !field.IsDefined(typeof(SerializeReference))) return false;
            var type = BilingualFields.ElementType(field.FieldType);
            if (type.IsPrimitive || type.IsEnum || type == typeof(string)) return true;
            if (type.IsGenericType && !type.IsSerializable) return false;
            return typeof(UnityEngine.Object).IsAssignableFrom(type) || type.IsSerializable || type.Namespace == "UnityEngine" ||
                field.IsDefined(typeof(SerializeReference));
        }

        private static (Type type, bool children) ReadTarget(CustomPropertyDrawer drawer)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            return ((Type)typeof(CustomPropertyDrawer).GetField("m_Type", flags).GetValue(drawer),
                (bool)typeof(CustomPropertyDrawer).GetField("m_UseForChildren", flags).GetValue(drawer));
        }

        private static bool Draws((Type type, bool children) drawer, Type type) =>
            drawer.type == type || drawer.children && drawer.type.IsAssignableFrom(type);
    }
}
