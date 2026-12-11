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

        private static RuneAvailabilitySettings settings;
        private static bool loaded;

        public static bool IsBanned(RuneData rune)
        {
            if (rune == null) return false;
            if (!loaded)
            {
                settings = Resources.Load<RuneAvailabilitySettings>(ResourcePath);
                loaded = true;
            }

            var banned = settings != null ? settings.bannedRunes : null;
            return banned != null && (Array.IndexOf(banned, rune) >= 0 ||
                (rune.FusionSource != null && Array.IndexOf(banned, rune.FusionSource) >= 0));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSettings()
        {
            settings = null;
            loaded = false;
        }
    }
}
