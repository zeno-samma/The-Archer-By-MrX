using System;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

namespace MrX.Rewards
{
    public sealed class RewardedAdSession : IDisposable
    {
        internal const string AndroidSampleUnit = "ca-app-pub-3940256099942544/5224354917";
        private const float InitialRetryDelay = 2f;
        private const float MaxRetryDelay = 30f;
        private const int RewardCallbackGraceMilliseconds = 1500;

        private static bool sdkReady;
        private static bool sdkInitializing;
        private readonly string unitId;
        private readonly bool useEditorPreview;
        private RewardedAd readyAd;
        private RewardedAd showingAd;
        private bool loading;
        private bool disposed;
        private float nextAttempt;
        private float retryDelay = InitialRetryDelay;

        public event Action Changed;
        public bool Supported => !disposed && !string.IsNullOrEmpty(unitId) &&
            (Application.platform == RuntimePlatform.Android || useEditorPreview);
        public bool Ready => Supported && !Showing && readyAd != null && readyAd.CanShowAd();
        public bool Showing => showingAd != null;
        internal bool HasFailed { get; private set; }

        public RewardedAdSession(string androidUnitId, bool allowEditorPreview = false)
        {
            useEditorPreview = allowEditorPreview && Application.isEditor;
            unitId = useEditorPreview ? AndroidSampleUnit : androidUnitId?.Trim();
            if (string.IsNullOrEmpty(unitId) && Debug.isDebugBuild)
                unitId = AndroidSampleUnit;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            sdkReady = false;
            sdkInitializing = false;
        }

        public void Prepare()
        {
            if (!Supported || Showing || loading || Time.unscaledTime < nextAttempt || Ready) return;
            readyAd?.Destroy();
            readyAd = null;
            if (sdkReady)
            {
                Load();
                return;
            }
            if (sdkInitializing) return;

            sdkInitializing = true;
            try
            {
                MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    sdkInitializing = false;
                    sdkReady = status != null;
                    if (disposed) return;
                    if (sdkReady) Prepare();
                    else
                    {
                        Debug.LogWarning("[ArcBorn] Google Mobile Ads did not return an initialization status.");
                        Retry();
                    }
                }));
            }
            catch (Exception error)
            {
                sdkInitializing = false;
                Debug.LogWarning($"[ArcBorn] Could not initialize rewarded ads: {error.Message}");
                Retry();
            }
        }

        private void Load()
        {
            loading = true;
            try
            {
                RewardedAd.Load(unitId, new AdRequest(), (ad, error) =>
                    MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        loading = false;
                        if (disposed)
                        {
                            ad?.Destroy();
                            return;
                        }
                        if (error != null || ad == null || !ad.CanShowAd())
                        {
                            ad?.Destroy();
                            Debug.LogWarning($"[ArcBorn] Could not load a rewarded ad: {error?.ToString() ?? "No playable ad returned."}");
                            Retry();
                            return;
                        }
                        readyAd = ad;
                        HasFailed = false;
                        retryDelay = InitialRetryDelay;
                        nextAttempt = 0f;
                        Changed?.Invoke();
                    }));
            }
            catch (Exception error)
            {
                loading = false;
                Debug.LogWarning($"[ArcBorn] Could not load a rewarded ad: {error.Message}");
                Retry();
            }
        }

        public bool TryShow(Action rewarded, Action finished)
        {
            if (!Ready || rewarded == null) return false;
            var ad = readyAd;
            readyAd = null;
            showingAd = ad;
            bool earned = false;
            bool failed = false;
            bool closed = false;
            Changed?.Invoke();

            void Finish()
            {
                if (showingAd != ad) return;
                showingAd = null;
                ad.Destroy();
                if (disposed) return;
                try { finished?.Invoke(); }
                finally { Changed?.Invoke(); }
            }

            async void WaitForRewardCallback()
            {
                // Native close and reward notifications can be queued independently.
                // Keep the action locked briefly after close if its reward has not arrived.
                await Task.Delay(RewardCallbackGraceMilliseconds).ConfigureAwait(false);
                MobileAdsEventExecutor.ExecuteInUpdate(Finish);
            }

            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (showingAd != ad || closed) return;
                closed = true;
                if (earned) Finish();
                else WaitForRewardCallback();
            });
            ad.OnAdFullScreenContentFailed += error => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (showingAd != ad) return;
                failed = true;
                Debug.LogWarning($"[ArcBorn] Could not show a rewarded ad: {error}");
                Retry();
                Finish();
            });

            try
            {
                ad.Show(_ => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (disposed || failed || earned || showingAd != ad) return;
                    earned = true;
                    try { rewarded(); }
                    finally { if (closed) Finish(); }
                }));
            }
            catch (Exception error)
            {
                failed = true;
                Debug.LogWarning($"[ArcBorn] Could not show a rewarded ad: {error.Message}");
                Retry();
                Finish();
            }
            return true;
        }

        private void Retry()
        {
            if (disposed) return;
            HasFailed = true;
            nextAttempt = Time.unscaledTime + retryDelay;
            retryDelay = Mathf.Min(retryDelay * 2f, MaxRetryDelay);
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            var loaded = readyAd;
            var showing = showingAd;
            readyAd = null;
            showingAd = null;
            Changed = null;
            loaded?.Destroy();
            showing?.Destroy();
        }
    }
}
