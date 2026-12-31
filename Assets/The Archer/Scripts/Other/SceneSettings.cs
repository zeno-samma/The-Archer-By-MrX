using UnityEngine;

namespace MrX
{
    [CreateAssetMenu(fileName = "SceneSettings", menuName = "MrX Studio/Scene Settings", order = 1)]
    public class SceneSettings : ScriptableObject
    {
        [InspectorName("Cảnh sảnh chính")]
        [SerializeField] protected SceneWrapper mainMenuScene;
        public SceneWrapper MainMenuScene => mainMenuScene;

        [InspectorName("Cảnh trận đấu")]
        [SerializeField] protected SceneWrapper gameScene;
        public SceneWrapper GameScene => gameScene;

        [InspectorName("Cảnh chờ tải")]
        [SerializeField] protected SceneWrapper loadingScene;
        public SceneWrapper LoadingScene => loadingScene;

        [InspectorName("Bảng chỉ số nền của nhân vật")]
        [SerializeField] private Combat.PcCharacterBaseStats characterBaseStats;
        internal Combat.PcCharacterBaseStats CharacterBaseStats => characterBaseStats;

        [InspectorName("Bảng chỉ số nền của quái")]
        [SerializeField] private Combat.PcEnemyStatsData enemyStatCurves;
        public Combat.PcEnemyStatsData EnemyStatCurves => enemyStatCurves;

        protected void OnValidate()
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this); // Mark asset dirty for saving

            // Dynamically call editor-only method
            var editorType = System.Type.GetType("MrX.DefaultSceneLoader, Assembly-CSharp-Editor");
            if (editorType != null)
            {
                var method = editorType.GetMethod("OnSceneSettingsChanged", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                method?.Invoke(null, new object[] { });
            }
#endif
        }
    }
}
