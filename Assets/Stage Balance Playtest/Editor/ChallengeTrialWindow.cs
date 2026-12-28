using MrX.StageCreator;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    internal sealed class ChallengeTrialWindow : EditorWindow
    {
        [SerializeField] private int stageIndex;
        [SerializeField] private StageDifficulty difficulty = StageDifficulty.Basic;
        [SerializeField] private bool copyCurrentProfile;
        [SerializeField] private bool timedCampaign;

        [MenuItem("Tools/MrX Studio/Challenge Playtest")]
        private static void OpenFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Open);
        private static void Open()
        {
            GetWindow<ChallengeTrialWindow>("Challenge Playtest");
        }

        private void OnGUI()
        {
            bool timed = EditorGUILayout.ToggleLeft("Thử chiến dịch · Boss 3 phút", timedCampaign);
            if (timed != timedCampaign)
            {
                timedCampaign = timed;
                stageIndex = 0;
                difficulty = StageDifficulty.Basic;
            }
            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(timedCampaign
                ? StageDifficultyTrial.SourceDatabasePath : StageDifficultyTrial.ChallengeDatabasePath);
            if (database == null)
            {
                EditorGUILayout.HelpBox("Challenge Trial Database is missing.", MessageType.Error);
                return;
            }

            EditorGUILayout.LabelField("Bản chơi thử độ khó", EditorStyles.boldLabel);
            var names = System.Array.ConvertAll(database.Stages, stage => stage.StageName);
            stageIndex = Mathf.Clamp(stageIndex, 0, names.Length - 1);
            stageIndex = EditorGUILayout.Popup("Ải", stageIndex, names);
            difficulty = timedCampaign
                ? (StageDifficulty)EditorGUILayout.Popup("Độ khó", Mathf.Clamp((int)difficulty, 0, 2),
                    new[] { "1 · Dễ", "2 · Trung bình", "3 · Khó" })
                : (StageDifficulty)EditorGUILayout.EnumPopup("Độ khó", difficulty);
            if (timedCampaign)
            {
                EditorGUILayout.HelpBox("Hạ boss cuối trước khi hết giờ. Tạm dừng và chọn kỹ năng không trừ giờ.", MessageType.Info);
                if (GUILayout.Button("Xem hệ số từng màn"))
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<CampaignPacingSettings>(CampaignPacingSettings.AssetPath);
            }
            copyCurrentProfile = EditorGUILayout.ToggleLeft("Sao chép trang bị và tiến trình hiện tại", copyCurrentProfile);
            EditorGUILayout.HelpBox("Bản thử lưu riêng. Có thể tiếp tục nâng cấp và chơi nhiều lượt trong cùng phiên Play.",
                MessageType.Info);

            if (!StageDifficultyPlaytest.CanStart)
                EditorGUILayout.HelpBox("Mở scene Main Menu và thoát Play Mode để bắt đầu.", MessageType.Info);

            using (new EditorGUI.DisabledScope(!StageDifficultyPlaytest.CanStart))
            {
                if (GUILayout.Button("Mở bản chơi thử"))
                {
                    StageDifficultyPlaytest.Start(database.GetStageData(stageIndex), difficulty, database, copyCurrentProfile);
                    SessionState.SetBool(CampaignPacingSettings.SessionKey, timedCampaign);
                }
            }
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (!timedCampaign && GUILayout.Button("Mở dữ liệu trong Stage Creator"))
                    StageCreatorWindow.OpenChallengeDatabase(database);
            }
        }
    }
}
