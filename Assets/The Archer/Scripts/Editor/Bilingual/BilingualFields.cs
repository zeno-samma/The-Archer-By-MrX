using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace MrX.EditorTools
{
    /// <summary>
    /// Shows each field as "Original Name · Tên tiếng Việt". Unity itself only reads InspectorName on enum values,
    /// so the Vietnamese name of a field has to be drawn here.
    /// </summary>
    internal static class BilingualFields
    {
        internal const float WidestLabelShare = .62f;
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static readonly Dictionary<(Type, string), string> Names = new();

        /// <summary>Label of a field whose declaring type is already known.</summary>
        internal static GUIContent Label(Type owner, SerializedProperty property) => new(Text(owner, property), property.tooltip);

        /// <summary>Label of any field, wherever it is nested.</summary>
        internal static GUIContent Label(SerializedProperty property) => Label(OwnerOf(property), property);

        /// <summary>Label written in an editor script, in the same form as the automatic ones.</summary>
        internal static GUIContent Label(string identifier, string vietnamese, string tooltip = null) =>
            new($"{Nicify(identifier)} · {vietnamese}", tooltip);

        /// <summary>Replaces EditorGUILayout.PropertyField(property).</summary>
        internal static bool Field(SerializedProperty property) => Field(property, Label(property));

        /// <summary>A name too long for the label column gets a line of its own, so it is never cut.</summary>
        internal static bool Field(SerializedProperty property, GUIContent label)
        {
            if (!NeedsOwnLine(property, label.text, EditorGUIUtility.labelWidth - EditorGUI.indentLevel * 15f))
                return EditorGUILayout.PropertyField(property, label, true);
            float width = EditorGUIUtility.currentViewWidth - 50f - EditorGUI.indentLevel * 15f;
            return FieldBelow(EditorGUILayout.GetControlRect(true, HeightBelow(property, label.text, width)), property, label);
        }

        /// <summary>Height of a field whose name sits on its own line, wrapping when even that is too narrow.</summary>
        internal static float HeightBelow(SerializedProperty property, string text, float width) =>
            EditorGUI.GetPropertyHeight(property, GUIContent.none, true) + EditorGUIUtility.standardVerticalSpacing +
            Mathf.Max(EditorGUIUtility.singleLineHeight, EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(text), width));

        internal static bool FieldBelow(Rect row, SerializedProperty property, GUIContent label)
        {
            // Unity draws [Header] and [Space] together with the field. The name has to come after them.
            float total = EditorGUI.GetPropertyHeight(property, GUIContent.none, true);
            float decorators = DrawDecorators(row, property);
            var name = new Rect(row.x, row.y + decorators, row.width, 0f);
            name.height = Mathf.Max(EditorGUIUtility.singleLineHeight,
                EditorStyles.wordWrappedLabel.CalcHeight(label, row.width - EditorGUI.indentLevel * 15f));
            var field = new Rect(row.x, 0f, row.width, total - decorators);
            field.y = Mathf.Min(name.yMax + EditorGUIUtility.standardVerticalSpacing, row.yMax - field.height);
            EditorGUI.LabelField(name, label, EditorStyles.wordWrappedLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                if (decorators <= 0f) return EditorGUI.PropertyField(field, property, GUIContent.none, true);
                GUI.BeginClip(field);
                bool expanded = EditorGUI.PropertyField(new Rect(0f, -decorators, field.width, total), property, GUIContent.none, true);
                GUI.EndClip();
                return expanded;
            }
        }

        private static float DrawDecorators(Rect row, SerializedProperty property)
        {
            float line = EditorGUIUtility.singleLineHeight, height = 0f;
            var attributes = FindField(OwnerOf(property), property.name)?.GetCustomAttributes<PropertyAttribute>();
            if (attributes == null) return height;
            foreach (var attribute in attributes)
            {
                if (attribute is SpaceAttribute space) height += space.height;
                if (attribute is not HeaderAttribute header) continue;
                EditorGUI.LabelField(new Rect(row.x, row.y + height + line * .5f, row.width, line), header.header, EditorStyles.boldLabel);
                height += line * 1.5f;
            }
            return height;
        }

        internal static bool NeedsOwnLine(SerializedProperty property, string text, float room) =>
            SharesLine(property) && TextWidth(text) > room;

        internal static float TextWidth(string text) => EditorStyles.label.CalcSize(new GUIContent(text)).x;

        // Lists, groups and text areas already give their name the whole row.
        internal static bool SharesLine(SerializedProperty property)
        {
            if (property.isArray && property.propertyType != SerializedPropertyType.String) return false;
            if (property.propertyType == SerializedPropertyType.ManagedReference) return false;
            if (property.propertyType == SerializedPropertyType.Generic)
                return property.type is "Float" or "Int" or "Price" or "CurrencyId" or "SceneWrapper";
            return property.propertyType != SerializedPropertyType.String ||
                EditorGUI.GetPropertyHeight(property, GUIContent.none) <= EditorGUIUtility.singleLineHeight;
        }

        /// <summary>Widens the label column until the scope ends. For editors that place their fields themselves.</summary>
        internal static IDisposable WideLabels() => new LabelScope(EditorGUIUtility.currentViewWidth * .52f);

        /// <summary>Widens the label column just enough for these names, leaving room for the values.</summary>
        internal static IDisposable LabelsFor(Rect row, params GUIContent[] labels) => LabelsFor(row, .66f, labels);

        internal static IDisposable LabelsFor(Rect row, float widestShare, params GUIContent[] labels)
        {
            float widest = 0f;
            foreach (var label in labels) widest = Mathf.Max(widest, TextWidth(label.text));
            return new LabelScope(Mathf.Min(widest + EditorGUI.indentLevel * 15f + 6f, row.width * widestShare));
        }

        internal const float ColumnHeaderHeight = 32f;

        /// <summary>Unity draws list headers one line tall. This fills the taller one. Call it first in drawHeaderCallback.</summary>
        internal static void HeaderBackground(Rect header)
        {
            if (Event.current.type != EventType.Repaint) return;
            var style = new GUIStyle("RL Header") { fixedHeight = 0f };
            style.Draw(new Rect(header.x - 6f, header.y - 1f, header.width + 12f, ColumnHeaderHeight), false, false, false, false);
        }

        /// <summary>Table header with the Vietnamese name under the original one, because columns are narrow.</summary>
        internal static void ColumnHeader(Rect column, GUIContent label)
        {
            column.height = ColumnHeaderHeight - 4f;
            column.width += 5f;
            GUI.Label(column, new GUIContent(label.text.Replace(" · ", "\n"), label.tooltip), EditorStyles.miniBoldLabel);
        }

        private sealed class LabelScope : IDisposable
        {
            private readonly float previous = EditorGUIUtility.labelWidth;
            internal LabelScope(float width) => EditorGUIUtility.labelWidth = Mathf.Max(previous, width);
            public void Dispose() => EditorGUIUtility.labelWidth = previous;
        }

        /// <summary>
        /// Same result as ObjectNames.NicifyVariableName, which Unity forbids while an Inspector is being constructed.
        /// </summary>
        internal static string Nicify(string identifier)
        {
            string name = Regex.Replace(identifier, "^(m_|_|k(?=[A-Z]))", string.Empty);
            name = Regex.Replace(name, "(?<=[a-z])(?=[A-Z0-9])|(?<=[A-Z0-9])(?=[A-Z][a-z])|(?<=[0-9])(?=[A-Z])", " ");
            return name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        internal static string VietnameseName(Type owner, string field)
        {
            if (owner == null) return null;
            if (Names.TryGetValue((owner, field), out var name)) return name;
            name = FindField(owner, field)?.GetCustomAttribute<InspectorNameAttribute>()?.displayName;
            return Names[(owner, field)] = name;
        }

        /// <summary>Replaces DrawDefaultInspector. Returns true when a value changed.</summary>
        internal static bool DrawAll(SerializedObject data)
        {
            var owner = data.targetObject.GetType();
            float previousWidth = EditorGUIUtility.labelWidth;
            data.UpdateIfRequiredOrScript();
            EditorGUI.BeginChangeCheck();
            EditorGUIUtility.labelWidth = LabelWidth(data, owner, previousWidth);

            var property = data.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = false)
                using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script"))
                    Field(property, Label(owner, property));

            EditorGUIUtility.labelWidth = previousWidth;
            data.ApplyModifiedProperties();
            return EditorGUI.EndChangeCheck();
        }

        /// <summary>Room for the longest top-level name that fits, without squeezing the values.</summary>
        internal static float LabelWidth(SerializedObject data, Type owner, float current)
        {
            float widest = current, limit = EditorGUIUtility.currentViewWidth * WidestLabelShare;
            var property = data.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = false)
            {
                float width = SharesLine(property) ? TextWidth(Text(owner, property)) + 8f : 0f;
                if (width <= limit) widest = Mathf.Max(widest, width);
            }
            return widest;
        }

        internal static string Text(Type owner, SerializedProperty property)
        {
            string name = VietnameseName(owner, property.name);
            return name == null ? property.displayName : $"{property.displayName} · {name}";
        }

        internal static string Text(FieldInfo field)
        {
            string name = field.GetCustomAttribute<InspectorNameAttribute>()?.displayName;
            string original = Nicify(field.Name);
            return name == null ? original : $"{original} · {name}";
        }

        /// <summary>The type that declares this field, found by following the property path.</summary>
        internal static Type OwnerOf(SerializedProperty property)
        {
            var owner = property.serializedObject.targetObject.GetType();
            string path = property.propertyPath;
            for (int start = 0, dot; (dot = path.IndexOf('.', start)) >= 0; start = dot + 1)
            {
                string part = path.Substring(start, dot - start);
                if (part == "Array") continue;
                if (part.StartsWith("data[")) owner = ElementType(owner);
                else owner = FindField(owner, part)?.FieldType;
                if (owner == null) return null;

                // A managed reference stores its concrete type in the value, not in the field.
                if (owner.IsAbstract || owner.IsInterface)
                    owner = property.serializedObject.FindProperty(path.Substring(0, dot))?.managedReferenceValue?.GetType() ?? owner;
            }
            return owner;
        }

        /// <summary>The type stored in a field or list element.</summary>
        internal static Type TypeOf(SerializedProperty property)
        {
            string path = property.propertyPath;
            int element = path.LastIndexOf(".Array.data[", StringComparison.Ordinal);
            bool isElement = element >= 0 && path.IndexOf('.', element + 12) < 0;
            var field = isElement ? property.serializedObject.FindProperty(path.Substring(0, element)) : property;
            var type = FindField(OwnerOf(field), field.name)?.FieldType;
            return type != null && isElement ? ElementType(type) : type;
        }

        internal static Type ElementType(Type type) => type.IsArray ? type.GetElementType()
            : type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0] : type;

        private static FieldInfo FindField(Type owner, string name)
        {
            for (var type = owner; type != null; type = type.BaseType)
                if (type.GetField(name, Declared) is { } field) return field;
            return null;
        }
    }

    /// <summary>Every ScriptableObject of the game without an editor of its own is drawn with both names.</summary>
    [CustomEditor(typeof(ScriptableObject), true, isFallback = true), CanEditMultipleObjects]
    internal sealed class BilingualScriptableObjectEditor : Editor
    {
        private bool IsGameData => target != null && target.GetType().Assembly.GetName().Name.StartsWith("Assembly-CSharp");

        public override VisualElement CreateInspectorGUI()
        {
            if (IsGameData) return null;
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            return root;
        }

        public override void OnInspectorGUI()
        {
            if (!IsGameData) DrawDefaultInspector();
            else if (BilingualFields.DrawAll(serializedObject)) Repaint();
        }
    }
}
