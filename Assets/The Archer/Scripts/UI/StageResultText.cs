using MrX.Localization;
using System.Globalization;

namespace MrX.UI
{
    internal static class StageResultText
    {
        public static bool Vietnamese => MenuLanguage.Code == "vi";

        public static string Number(double value) => Vietnamese
            ? value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.')
            : value.ToString("N0");

        public static string StageCaption()
        {
            var stage = StageController.StageData;
            if (stage == null) return string.Empty;
            var name = MenuLanguage.Text(stage.StageName);
            if (StageController.IsTowerRun) return name;
            var code = stage.CampaignNumber > 0
                ? stage.GetCampaignCode(StageController.CurrentDifficulty)
                : (StageController.StageIndex + 1).ToString();
            return Vietnamese ? $"Ải {code} · {name}" : $"Stage {code} · {name}";
        }
    }
}
