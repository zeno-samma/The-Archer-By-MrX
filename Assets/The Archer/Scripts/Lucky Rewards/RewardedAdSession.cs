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
        private const float RequestTimeout = 45f;
        private const float CachedAdLifetime = 55f * 60f;
        private const int RewardCallbackGraceMilliseconds = 1500;

        private static bool sdkReady;
        private static float sdkDeadline;
        private static int sdkRequest;
        private readonly string unitId;
        private readonly string placement;
        private readonly bool useEditorPreview;
        private RewardedAd readyAd;
        private RewardedAd showingAd;
        private float loadDeadline;
        private int loadRequest;
        private float readyUntil;
        private bool disposed;
        private float nextAttempt;
        private float retryDelay = InitialRetryDelay;

        public event Action Changed;
        public bool Supported => !disposed && !string.IsNullOrEmpty(unitId) &&
            (Application.platform == RuntimePlatform.Android || useEditorPreview);
        public bool Ready => Supported && AdPrivacy.CanRequestAds && !Showing && readyAd != null &&
            Time.unscaledTime < readyUntil && readyAd.CanShowAd();
        public bool Showing => showingAd != null;
        internal bool IsLoading => loadDeadline > 0f || sdkDeadline > 0f;
        internal bool HasFailed { get; private set; }

        public RewardedAdSession(string androidUnitId, string placement, bool allowEditorPreview = false)
        {
            this.placement = placement;
            useEditorPreview = allowEditorPreview && Application.isEditor;
            unitId = useEditorPreview || Debug.isDebugBuild ? AndroidSampleUnit : androidUnitId?.Trim();
            AdPrivacy.Changed += OnPrivacyChanged;
            if (Application.platform == RuntimePlatform.Android && string.IsNullOrEmpty(unitId))
                Debug.LogWarning($"[ArcBorn][Rewarded:{placement}] No Android rewarded ad unit is configured.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            sdkReady = false;
            sdkDeadline = 0f;
            sdkRequest++;
        }

        private void OnPrivacyChanged()
        {
            if (disposed) return;
            // Even if ads remain eligible, a cached ad can belong to an earlier choice.
            ++loadRequest;
            loadDeadline = readyUntil = nextAttempt = 0f;
            readyAd?.Destroy();
            readyAd = null;
            HasFailed = false;
            retryDelay = InitialRetryDelay;
            Changed?.Invoke();
        }

        public void Prepare()
        {
            float now = Time.unscaledTime;
            if (!Supported || !AdPrivacy.CanRequestAds || Showing || now < nextAttempt || Ready) return;
            if (loadDeadline > 0f)
            {
                if (now >= loadDeadline)
                {
                    loadDeadline = 0f;
                    Retry("Ad load timed out.");
                }
                return;
            }
            readyAd?.Destroy();
            readyAd = null;
            if (sdkReady)
            {
                Load();
                return;
            }
            if (sdkDeadline > 0f)
            {
                if (now >= sdkDeadline)
                {
                    sdkDeadline = 0f;
                    Retry("SDK initialization timed out.");
                }
                return;
            }

            int request = ++sdkRequest;
            sdkDeadline = now + RequestTimeout;
            try
            {
                MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (request != sdkRequest || (sdkDeadline <= 0f && status == null)) return;
                    sdkDeadline = 0f;
                    sdkReady = status != null;
                    if (disposed) return;
                    if (sdkReady) Prepare();
                    else Retry("Google Mobile Ads returned no initialization status.");
                }));
            }
            catch (Exception error)
            {
                sdkDeadline = 0f;
                Retry($"Could not initialize SDK: {error.Message}");
            }
        }

        private void Load()
        {
            int request = ++loadRequest;
            loadDeadline = Time.unscaledTime + RequestTimeout;
            if (Debug.isDebugBuild) Debug.Log($"[ArcBorn][Rewarded:{placement}] Requesting {UnitKind} ad.");
            try
            {
                RewardedAd.Load(unitId, new AdRequest(), (ad, error) =>
                    MobileAdsEventExecutor.ExecuteInUpdate(() => CompleteLoad(request, ad, error)));
            }
            catch (Exception error)
            {
                loadDeadline = 0f;
                Retry($"Could not load ad: {error.Message}");
            }
        }

        private void CompleteLoad(int request, RewardedAd ad, LoadAdError error)
        {
            if (disposed || !AdPrivacy.CanRequestAds || request != loadRequest || loadDeadline <= 0f)
            {
                ad?.Destroy();
                return;
            }
            loadDeadline = 0f;
            if (error != null || ad == null || !ad.CanShowAd())
            {
                ad?.Destroy();
                Retry(error?.ToString() ?? "No playable ad returned.");
                return;
            }
            readyAd = ad;
            readyUntil = Time.unscaledTime + CachedAdLifetime;
            HasFailed = false;
            retryDelay = InitialRetryDelay;
            nextAttempt = 0f;
            if (Debug.isDebugBuild) Debug.Log($"[ArcBorn][Rewarded:{placement}] {UnitKind} ad ready.");
            Changed?.Invoke();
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
                Retry($"Could not show ad: {error}");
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
                Retry($"Could not show ad: {error.Message}");
                Finish();
            }
            return true;
        }

        private string UnitKind => unitId == AndroidSampleUnit ? "sample" : "configured";

        private void Retry(string reason)
        {
            if (disposed) return;
            Debug.LogWarning($"[ArcBorn][Rewarded:{placement}] {reason} ({UnitKind}, network: {Application.internetReachability})");
            HasFailed = true;
            nextAttempt = Time.unscaledTime + retryDelay;
            retryDelay = Mathf.Min(retryDelay * 2f, MaxRetryDelay);
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            AdPrivacy.Changed -= OnPrivacyChanged;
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
