using MrX.UI;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(MenuHeroAnimationSequence))]
    public sealed class MenuHeroAnimationSequenceEditor : Editor
    {
        private const float ColumnSpacing = 4f;

        private static readonly GUIContent ClipHeader = new GUIContent("Clip · Hoạt ảnh", "Kéo clip hoạt ảnh từ cửa sổ Project vào đây.");
        private static readonly GUIContent DurationHeader = new GUIContent("Seconds · Giây", "Thời lượng phát bước này. Nhập 0 để dùng độ dài gốc của clip.");
        private static readonly GUIContent RepeatHeader = new GUIContent("Repeat · Lặp", "Phát lại clip trong thời lượng của bước.");
        private static readonly GUIContent BlendHeader = new GUIContent("Blend · Chuyển", "Số giây hòa trộn sang clip kế tiếp sau khi hết thời lượng của bước.");

        private ReorderableList stepList;
        private SerializedProperty steps;

        private void OnEnable()
        {
            steps = serializedObject.FindProperty("steps");
            stepList = new ReorderableList(serializedObject, steps, true, true, true, true)
            {
                headerHeight = BilingualFields.ColumnHeaderHeight,
                elementHeight = EditorGUIUtility.singleLineHeight + 4f,
                drawHeaderCallback = DrawHeader,
                drawElementCallback = DrawStep,
                onAddCallback = AddStep
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "steps");
            stepList.DoLayoutList();
            EditorGUILayout.LabelField("Thời lượng 0 dùng độ dài gốc của clip.", EditorStyles.wordWrappedMiniLabel);
            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawHeader(Rect rect)
        {
            BilingualFields.HeaderBackground(rect);
            rect.xMin += 14f;
            GetColumns(rect, out Rect clip, out Rect duration, out Rect repeat, out Rect blend);
            BilingualFields.ColumnHeader(clip, ClipHeader);
            BilingualFields.ColumnHeader(duration, DurationHeader);
            BilingualFields.ColumnHeader(repeat, RepeatHeader);
            BilingualFields.ColumnHeader(blend, BlendHeader);
        }

        private void DrawStep(Rect rect, int index, bool isActive, bool isFocused)
        {
            SerializedProperty step = steps.GetArrayElementAtIndex(index);
            rect.y += 2f;
            rect.height = EditorGUIUtility.singleLineHeight;
            GetColumns(rect, out Rect clip, out Rect duration, out Rect repeat, out Rect blend);
            EditorGUI.PropertyField(clip, step.FindPropertyRelative("clip"), GUIContent.none);
            EditorGUI.PropertyField(duration, step.FindPropertyRelative("durationSeconds"), GUIContent.none);
            EditorGUI.PropertyField(repeat, step.FindPropertyRelative("repeatClip"), GUIContent.none);
            EditorGUI.PropertyField(blend, step.FindPropertyRelative("blendSeconds"), GUIContent.none);
        }

        private void AddStep(ReorderableList list)
        {
            int index = steps.arraySize;
            steps.arraySize++;
            SerializedProperty step = steps.GetArrayElementAtIndex(index);
            step.FindPropertyRelative("clip").objectReferenceValue = null;
            step.FindPropertyRelative("durationSeconds").floatValue = 0f;
            step.FindPropertyRelative("repeatClip").boolValue = false;
            step.FindPropertyRelative("blendSeconds").floatValue = 0f;
            list.index = index;
        }

        private static void GetColumns(Rect rect, out Rect clip, out Rect duration, out Rect repeat, out Rect blend)
        {
            float controlsWidth = Mathf.Min(180f, rect.width * 0.6f);
            float durationWidth = controlsWidth * 0.35f;
            float repeatWidth = controlsWidth * 0.25f;
            float blendWidth = controlsWidth - durationWidth - repeatWidth;
            clip = new Rect(rect.x, rect.y, rect.width - controlsWidth - ColumnSpacing, rect.height);
            duration = new Rect(clip.xMax + ColumnSpacing, rect.y, durationWidth - ColumnSpacing, rect.height);
            repeat = new Rect(duration.xMax + ColumnSpacing, rect.y, repeatWidth - ColumnSpacing, rect.height);
            blend = new Rect(repeat.xMax + ColumnSpacing, rect.y, blendWidth, rect.height);
        }
    }
}
