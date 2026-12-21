using System;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace MrX.Rewards
{
    // UMP owns the decision. No consent values are stored in the player's save.
    internal static class AdPrivacy
    {
        private enum Phase { Initial, Updating, WaitingForMenu, Form, Complete, Retry }
        private static Phase phase;
        private static int revision;
        private static float deadline;
        private static float retryDelay;

        internal static bool CanRequestAds { get; private set; }
        internal static bool OptionsRequired { get; private set; }
        internal static bool OptionsFailed { get; private set; }
        internal static bool Busy => phase == Phase.Form || phase == Phase.Updating;
        internal static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            ++revision;
            phase = Phase.Initial;
            CanRequestAds = Application.isEditor; // Editor only uses Google's simulated rewarded ad.
            OptionsRequired = OptionsFailed = false;
            Changed = null;
            retryDelay = 30f;
        }

        // Only the active main menu can present a new form. Never interrupt a battle.
        internal static void InMenu()
        {
            if (phase == Phase.Complete || phase == Phase.Form || Application.platform != RuntimePlatform.Android) return;
            if (GameController.IsChangingScene || !Application.isFocused) return;
            if (phase == Phase.WaitingForMenu)
            {
                Present(false);
                return;
            }
            if (phase == Phase.Updating)
            {
                if (Time.unscaledTime >= deadline) Finish(true, false);
                return;
            }
            if (phase == Phase.Retry && Time.unscaledTime < deadline) return;

            int request = ++revision;
            phase = Phase.Updating;
            deadline = Time.unscaledTime + 30f;
            Changed?.Invoke();
            try
            {
                // The callback dispatcher must exist before MobileAds.Initialize is allowed.
                MobileAdsEventExecutor.Initialize();
                ConsentInformation.Update(new ConsentRequestParameters(), error =>
                    MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        if (request != revision || phase != Phase.Updating) return;
                        if (error != null) Finish(true, false);
                        else phase = Phase.WaitingForMenu;
                    }));
            }
            catch (Exception) { Finish(true, false); }
        }

        internal static void OpenOptions()
        {
            if (!OptionsRequired || (phase != Phase.Complete && phase != Phase.Retry)) return;
            Present(true);
        }

        private static void Present(bool options)
        {
            int request = ++revision;
            phase = Phase.Form;
            CanRequestAds = false;
            OptionsFailed = false;
            Changed?.Invoke();

            void OnClosed(FormError error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (request == revision && phase == Phase.Form) Finish(error != null, options);
            });

            try
            {
                if (options) ConsentForm.ShowPrivacyOptionsForm(OnClosed);
                else ConsentForm.LoadAndShowConsentFormIfRequired(OnClosed);
            }
            catch (Exception) { Finish(true, options); }
        }

        private static void Finish(bool failed, bool options)
        {
            ++revision;
            CanRequestAds = false;
            try
            {
                var status = ConsentInformation.PrivacyOptionsRequirementStatus;
                if (status != PrivacyOptionsRequirementStatus.Unknown)
                    OptionsRequired = status == PrivacyOptionsRequirementStatus.Required;
                // UMP can authorize requests using an existing decision after an update error.
                CanRequestAds = ConsentInformation.CanRequestAds();
            }
            catch (Exception) { failed = true; }
            OptionsFailed = options && failed;
            phase = failed && !options && !CanRequestAds ? Phase.Retry : Phase.Complete;
            if (phase == Phase.Retry)
            {
                deadline = Time.unscaledTime + retryDelay;
                retryDelay = Mathf.Min(300f, retryDelay * 2f);
            }
            if (failed) Debug.LogWarning("[ArcBorn] Ad privacy service could not complete the request.");
            Changed?.Invoke();
        }
    }
}
