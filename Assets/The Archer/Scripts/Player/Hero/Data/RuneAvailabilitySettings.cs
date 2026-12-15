using System;
using UnityEngine;

namespace MrX.Armory
{
    [CreateAssetMenu(fileName = "Rune Availability Settings", menuName = "MrX Studio/Armory/Rune Availability Settings")]
    public sealed class RuneAvailabilitySettings : ScriptableObject
    {
        private const string ResourcePath = "Equipment/Rune Availability Settings";

        [SerializeField, InspectorName("Rune bị cấm (bannedRunes)")]
        [Tooltip("Chọn RuneData để chặn nhận mới, hợp nhất, khảm và hiệu lực của rune. Các bậc sinh từ rune đã chọn cũng bị cấm. Bản sao đã sở hữu vẫn được lưu.")]
        private RuneData[] bannedRunes = Array.Empty<RuneData>();

        public static bool IsBanned(RuneData rune)
        {
            if (rune == null) return false;
            if (rune.BonusAmount <= 0) return true;
            var settings = RuneBalanceSettings.Availability;
            if (settings == null) settings = Resources.Load<RuneAvailabilitySettings>(ResourcePath);
            if (settings == null || settings.bannedRunes == null) return false;
            // Treat aliases as a single slot/effect. Banning its base blocks all generated tiers.
            foreach (var blocked in settings.bannedRunes)
            {
                if (blocked != null && blocked.TargetSlot == rune.TargetSlot && blocked.BonusType == rune.BonusType &&
                    (blocked.Quality == RuneQuality.Standard || blocked.Quality == rune.Quality))
                    return true;
            }
            return false;
        }

#if UNITY_EDITOR
        private void OnValidate() => RuneInventory.InvalidateFilters();
#endif
    }
}
