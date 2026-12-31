using System.Globalization;
using MrX.Player;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(RangerFurySkillData)), CanEditMultipleObjects]
    public sealed class RangerFurySkillDataEditor : Editor
    {
        private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

        public override void OnInspectorGUI()
        {
            using var labelColumn = BilingualFields.WideLabels();
            serializedObject.Update();

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

            Section("Display · Hiển thị");
            Field("displayName", "Tên kỹ năng", "Tên trên trang nhân vật và nút kỹ năng trong trận.");
            Field("icon", "Biểu tượng", "Hình dùng chung cho trang nhân vật và nút kích hoạt Cuồng Nộ.");

            Section("Activation · Kích hoạt và hồi chiêu");
            Field("manaCost", "Nội lực tiêu hao",
                "Số MP trừ một lần khi kích hoạt, kể cả khi chưa có mục tiêu. Các loạt bắn không tốn thêm MP.");
            var cooldown = Field("cooldown", "Hồi chiêu",
                "Số giây hồi tính từ lúc kích hoạt, song song với thời gian hiệu lực. Chỉ dùng lại được khi cả hai đã kết thúc và đủ nội lực.");
            var duration = Field("duration", "Thời gian hiệu lực",
                "Số giây duy trì Cuồng Nộ, kể cả khi di chuyển hoặc mất mục tiêu. Tạm dừng trận sẽ dừng cả hai bộ đếm.");

            Section("Attack · Tấn công trong Cuồng Nộ");
            Field("attackSpeedMultiplier", "Hệ số tốc đánh",
                "Nhân tốc đánh và tốc độ hoạt ảnh. Hệ số 1 giữ nguyên, 1,5 tăng 50%. Nhịp bắn Cuồng Nộ do shotInterval quyết định.");
            Field("damageMultiplier", "Hệ số sát thương",
                "Hệ số 1 giữ nguyên sức công. Với hệ số 1,5, 100 công tăng thành 150 trước khi tính hệ số từng mũi, chí mạng và phòng thủ của địch.");
            var interval = Field("shotInterval", "Khoảng cách giữa hai loạt",
                "Số giây giữa hai lần bắt đầu loạt bắn. Giảm để bắn nhanh hơn. Ranger có thể bắn ngay khi đứng yên và có mục tiêu. Di chuyển làm ngừng đếm. Các phát MultiShot trong cùng loạt cách nhau 0,1 giây.");

            if (!cooldown.hasMultipleDifferentValues && !duration.hasMultipleDifferentValues &&
                !interval.hasMultipleDifferentValues && interval.floatValue > 0f)
            {
                float wait = Mathf.Max(0f, cooldown.floatValue - duration.floatValue);
                EditorGUILayout.HelpBox(string.Format(Vietnamese,
                    "Nhịp lý thuyết khi đứng yên và luôn có mục tiêu ≈ {0:0.##} loạt/giây.\nThời gian hồi còn lại khi hết Cuồng Nộ ≈ {1:0.##} giây.",
                    1f / interval.floatValue, wait), MessageType.Info);
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static void Section(string title)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        private SerializedProperty Field(string name, string title, string explanation)
        {
            var property = serializedObject.FindProperty(name);
            var label = BilingualFields.Label(name, title, explanation);
            float width = Mathf.Max(255f, EditorStyles.label.CalcSize(label).x + 8f);
            if (EditorGUIUtility.currentViewWidth < width + 135f)
            {
                GUILayout.Label(label, EditorStyles.wordWrappedLabel);
                EditorGUILayout.PropertyField(property, GUIContent.none);
            }
            else
            {
                float previousWidth = EditorGUIUtility.labelWidth;
                try
                {
                    EditorGUIUtility.labelWidth = Mathf.Max(previousWidth, width);
                    EditorGUILayout.PropertyField(property, label);
                }
                finally
                {
                    EditorGUIUtility.labelWidth = previousWidth;
                }
            }
            GUILayout.Label(explanation, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(3);
            return property;
        }
    }
}

