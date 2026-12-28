using UnityEngine;
using UnityEditor;
using MrX.Currency;

namespace MrX.Save
{
    public static class SaveActionsMenu
    {
        [MenuItem("Tools/MrX Studio/Delete Save File", priority = 3)]
        private static void DeleteSaveFileFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(DeleteSaveFile);
        private static void DeleteSaveFile()
        {
            if (!EditorUtility.DisplayDialog("Xóa dữ liệu thử trong Unity?",
                "Thao tác này sẽ xóa bản lưu và mọi tùy chọn PlayerPrefs của dự án trong Editor. Không thể hoàn tác.",
                "Xóa dữ liệu", "Hủy")) return;

            SaveManager.DeleteSaveFile();
        }

        [MenuItem("Tools/MrX Studio/Delete Save File", true)]
        private static bool DeleteSaveFileValidation()
        {
            return !Application.isPlaying;
        }

        [MenuItem("Tools/MrX Studio/Open All Stages", priority = 2)]
        private static void OpenAllStagesFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(OpenAllStages);
        private static void OpenAllStages()
        {
            var stageSave = GameController.SaveManager.GetSave<StageSave>("Stage");

            string[] guiID = AssetDatabase.FindAssets("t:StageDatabase");

            if (guiID != null)
            {
                var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(AssetDatabase.GUIDToAssetPath(guiID[0]));

                if(database != null)
                {
                    for(int i = 0; i < database.StagesAmount; i++)
                    {
                        var stageData = database.GetStageData(i);

                        stageSave.UnlockStage(stageData);
                    }

                    EditorApplication.isPlaying = false;
                }
            }
        }

        [MenuItem("Tools/MrX Studio/Open All Stages", true)]
        private static bool OpenAllStagesValidation()
        {
            return Application.isPlaying;
        }

        [MenuItem("Tools/MrX Studio/Get Currencies (1K)", priority = 1)]
        private static void GetGoldFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(GetGold);
        private static void GetGold()
        {
            var currencies = GameController.CurrenciesManager.GetAllCurrencies(StageController.IsLoaded);
            for (int i = 0; i < currencies.Count; i++)
            {
                currencies[i].Deposit(1000);
            }
        }

        [MenuItem("Tools/MrX Studio/Get Currencies (1K)", true)]
        private static bool GetGoldValidation()
        {
            return Application.isPlaying;
        }

        [MenuItem("Tools/MrX Studio/Get Currencies (10K)", priority = 1)]
        private static void GetGoldBigFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(GetGoldBig);
        private static void GetGoldBig()
        {
            var currencies = GameController.CurrenciesManager.GetAllCurrencies(StageController.IsLoaded);
            for (int i = 0; i < currencies.Count; i++)
            {
                currencies[i].Deposit(10000);
            }
        }

        [MenuItem("Tools/MrX Studio/Get Currencies (10K)", true)]
        private static bool GetGoldBigValidation()
        {
            return Application.isPlaying;
        }
    }
}