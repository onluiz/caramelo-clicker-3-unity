using System;
using UnityEngine;
#if UNITY_ANDROID
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

// Rewarded video ads. On Android it asks for consent (UMP) and then keeps one AdMob ad preloaded; in the Editor
// it pretends an ad is always ready and always rewards; in every other build (WebGL) there are no ads at all.
// Where UMP requires it, the settings offer a button to reopen the consent choices (ShowPrivacyOptions).
// Development builds use Google's test ad, release builds the real unit, so the real one is never clicked by us.
public static class RewardedAds
{
    const string TestUnit = "ca-app-pub-3940256099942544/5224354917";
    const string MoneyBagUnit = "ca-app-pub-4380393767380236/8285391492";
    const float RetrySeconds = 30f;

#if UNITY_ANDROID
    static RewardedAd ad;
    static bool started, sdkStarting, sdkReady, loading, ready;
    static float retryAt;

    public static bool Ready => Application.isEditor || ready;

    // Rewarded ads exist in this build (Android, or the Editor's fake ones); false on WebGL.
    public static bool Supported => true;

    // An ad is on screen. It pauses the app on Android, so the resume that follows must not count as time away.
    public static bool Showing { get; private set; }

    static string Unit => Debug.isDebugBuild ? TestUnit : MoneyBagUnit;

    // Call once at startup; it never blocks and every failure just leaves the ads off.
    public static void Begin()
    {
        if (started || Application.isEditor) return;
        started = true;
        try
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            ConsentInformation.Update(new ConsentRequestParameters(), _ =>
                ConsentForm.LoadAndShowConsentFormIfRequired(__ =>
                {
                    if (ConsentInformation.CanRequestAds()) InitializeSdk();
                }));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Ads disabled: " + e.Message);
        }
    }

    // True when UMP says the player must be able to change their consent later (e.g. in the EEA/UK); the settings
    // then show a "privacy options" button. Unknown until the startup consent request has answered, so false before.
    public static bool PrivacyOptionsRequired
    {
        get
        {
            if (!started) return false;
            try
            {
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    // Reopens the consent form so the player can change their choice; if that now allows ads, start them.
    public static void ShowPrivacyOptions()
    {
        try
        {
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning("Privacy options form: " + error.Message);
                if (ConsentInformation.CanRequestAds()) InitializeSdk();
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("Privacy options form unavailable: " + e.Message);
        }
    }

    static void InitializeSdk()
    {
        if (sdkStarting) return;
        sdkStarting = true;
        MobileAds.Initialize(_ =>
        {
            sdkReady = true;
            Load();
        });
    }

    // Keeps trying to have an ad ready, a little apart when loading fails (no network, no fill).
    public static void Tick()
    {
        if (sdkReady && !ready && !loading && Time.realtimeSinceStartup >= retryAt) Load();
    }

    static void Load()
    {
        if (loading) return;
        loading = true;
        RewardedAd.Load(Unit, new AdRequest(), (loaded, error) =>
        {
            loading = false;
            if (error != null || loaded == null)
            {
                retryAt = Time.realtimeSinceStartup + RetrySeconds;
                return;
            }
            ad = loaded;
            ready = true;
        });
    }

    // done(true) only when the player watched the ad to the end.
    public static void Show(Action<bool> done)
    {
        if (Application.isEditor)
        {
            done(true);
            return;
        }

        if (!ready || ad == null || !ad.CanShowAd())
        {
            done(false);
            return;
        }

        var current = ad;
        ad = null;
        ready = false;
        Showing = true;
        bool rewarded = false, finished = false;

        void Finish()
        {
            if (finished) return;
            finished = true;
            Showing = false;
            current.Destroy();
            retryAt = 0f;
            done(rewarded);
        }

        current.OnAdFullScreenContentClosed += Finish;
        current.OnAdFullScreenContentFailed += _ =>
        {
            rewarded = false;
            Finish();
        };
        current.Show(_ => rewarded = true);
    }
#else
    public static bool Ready => Application.isEditor;

    public static bool Supported => Application.isEditor;

    public static bool Showing => false;

    public static void Begin() { }

    public static bool PrivacyOptionsRequired => false;

    public static void ShowPrivacyOptions() { }

    public static void Tick() { }

    public static void Show(Action<bool> done)
    {
        done(Application.isEditor);
    }
#endif
}
