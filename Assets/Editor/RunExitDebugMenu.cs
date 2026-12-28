using UnityEditor;
using MrX;

public static class RunExitDebugMenu
{
    [MenuItem("Tools/Debug/Force Fail Run")]
    private static void ForceFailFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(ForceFail);
    private static void ForceFail()
    {
        if (!EditorApplication.isPlaying ||
            !StageController.IsLoaded ||
            StageController.IsResultFinalized)
            return;

        StageController.ForceFail();
    }
}