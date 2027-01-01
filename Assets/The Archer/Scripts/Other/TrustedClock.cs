using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace MrX
{
    /// <summary>
    /// The clock behind every daily reward. It takes the real time from Google and then follows the time since the
    /// device booted, so changing the device date has no effect. Until it is confirmed, UtcNow stays before any real
    /// day, which keeps a new day from starting.
    /// </summary>
    public static class TrustedClock
    {
        private const string AnchorKey = "Trusted Clock";
        private const int RequestTimeoutSeconds = 8;
        private static readonly string[] TimeSources =
        {
            "https://www.google.com/generate_204",
            "https://www.gstatic.com/generate_204"
        };

        internal static readonly DateTime Unconfirmed = new DateTime(1, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime EarliestRealTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static DateTime bootTimeUtc;
        private static TimeSpan uptimeAtResume;
        private static Stopwatch sinceResume;

        public static bool IsConfirmed { get; private set; }
        public static DateTime UtcNow => IsConfirmed ? bootTimeUtc + Uptime : Unconfirmed;

        internal static bool IsReal(DateTime utc) => utc >= EarliestRealTime;

        private static TimeSpan Uptime
        {
            get
            {
                if (sinceResume == null) Resume();
                return uptimeAtResume + sinceResume.Elapsed;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Forget()
        {
            IsConfirmed = false;
            sinceResume = null;
        }

        // The stopwatch can stop while the device sleeps, so read the boot timer again on every return to the game.
        internal static void Resume()
        {
            uptimeAtResume = ReadUptime();
            sinceResume = Stopwatch.StartNew();
        }

        internal static IEnumerator Synchronize()
        {
            RestoreAnchor();
            for (int attempt = 0; ; attempt++)
            {
                bool confirmed = false;
                yield return Ask(TimeSources[attempt % TimeSources.Length], answer => confirmed = answer);
                if (confirmed) yield break;
                yield return new WaitForSecondsRealtime(Mathf.Min(60, 5 * (attempt + 1)));
            }
        }

        /// <summary>Asks the network again even when the time is already known, for actions that require a connection.</summary>
        internal static IEnumerator CheckNow(Action<bool> done)
        {
            bool confirmed = false;
            foreach (string source in TimeSources)
            {
                yield return Ask(source, answer => confirmed = answer);
                if (confirmed) break;
            }
            done(confirmed);
        }

        private static IEnumerator Ask(string source, Action<bool> done)
        {
            using var request = UnityWebRequest.Head(source);
            request.timeout = RequestTimeoutSeconds;
            yield return request.SendWebRequest();
            bool confirmed = request.result == UnityWebRequest.Result.Success && TryConfirm(request.GetResponseHeader("Date"));
            if (confirmed) StoreAnchor();
            done(confirmed);
        }

        internal static bool TryConfirm(string httpDate)
        {
            if (!DateTime.TryParseExact(httpDate, "r", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc) || !IsReal(utc)) return false;
            Confirm(utc);
            return true;
        }

        internal static void Confirm(DateTime utc)
        {
            bootTimeUtc = utc - Uptime;
            IsConfirmed = true;
        }

        // The confirmed time stays valid without a network until the device restarts.
        private static void RestoreAnchor()
        {
            int boot = ReadBootCount();
            var parts = PlayerPrefs.GetString(AnchorKey, "").Split('|');
            if (boot < 0 || parts.Length != 2 || parts[0] != boot.ToString(CultureInfo.InvariantCulture) ||
                !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out long ticks) ||
                ticks > DateTime.MaxValue.Ticks) return;

            var utc = new DateTime(ticks, DateTimeKind.Utc) + Uptime;
            if (IsReal(utc)) Confirm(utc);
        }

        private static void StoreAnchor()
        {
            int boot = ReadBootCount();
            if (boot < 0) return;
            PlayerPrefs.SetString(AnchorKey, string.Format(CultureInfo.InvariantCulture, "{0}|{1}", boot, bootTimeUtc.Ticks));
            PlayerPrefs.Save();
        }

        private static TimeSpan ReadUptime()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var clock = new AndroidJavaClass("android.os.SystemClock");
            return TimeSpan.FromMilliseconds(clock.CallStatic<long>("elapsedRealtime"));
#else
            return TimeSpan.FromSeconds(Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
#endif
        }

        private static int ReadBootCount()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                using var settings = new AndroidJavaClass("android.provider.Settings$Global");
                return settings.CallStatic<int>("getInt", resolver, "boot_count", -1);
            }
            catch (AndroidJavaException)
            {
                // Without a boot count the time is confirmed again on the next launch.
                return -1;
            }
#else
            return -1;
#endif
        }
    }
}
