using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && FIREBASE_ANALYTICS
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
#endif

// Game events for Firebase Analytics (Android only). The Firebase code only compiles when the FIREBASE_ANALYTICS define
// is set, which Assets/Editor/FirebaseSetup.cs does for Android once the Firebase Analytics SDK is imported, so the
// project builds with or without the SDK and the WebGL build never sees it. In the Editor the events are only printed
// to the console; in every other build (WebGL, or Android without the SDK) they go nowhere.
// first_open, session_start and screen time are collected by Firebase itself, so they are not logged here.
// Event and parameter names are snake_case, at most 40 characters, and must not use Firebase's reserved names.
public static class GameAnalytics
{
#if UNITY_ANDROID && FIREBASE_ANALYTICS
    const int MaxPending = 32;

    static bool started, ready, failed;
    static readonly List<(string name, Parameter[] ps)> pending = new List<(string, Parameter[])>();

    // Call once at startup; it never blocks and every failure just leaves analytics off.
    public static void Begin()
    {
        if (started || Application.isEditor) return;
        started = true;
        try
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled || task.Result != DependencyStatus.Available)
                {
                    failed = true;
                    pending.Clear();
                    // Result throws on a faulted or cancelled task, so only read it when the task completed.
                    Debug.LogWarning("Analytics disabled: " + (task.IsFaulted ? task.Exception?.Message
                        : task.IsCanceled ? "cancelled" : task.Result.ToString()));
                    return;
                }
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                ready = true;
                foreach (var e in pending) Send(e.name, e.ps);
                pending.Clear();
            });
        }
        catch (Exception e)
        {
            failed = true;
            Debug.LogWarning("Analytics disabled: " + e.Message);
        }
    }

    static void Log(string name, params (string key, object value)[] args)
    {
        if (Application.isEditor)
        {
            EditorLog(name, args);
            return;
        }
        if (failed) return;

        var ps = new Parameter[args.Length];
        for (int i = 0; i < args.Length; i++)
        {
            var (key, value) = args[i];
            ps[i] = value switch
            {
                int n => new Parameter(key, (long)n),
                long n => new Parameter(key, n),
                double d => new Parameter(key, d),
                _ => new Parameter(key, value?.ToString() ?? ""),
            };
        }

        // Events from before Firebase answered (the first second or so) wait in a small queue.
        if (!ready)
        {
            if (pending.Count < MaxPending) pending.Add((name, ps));
            return;
        }
        Send(name, ps);
    }

    static void Send(string name, Parameter[] ps)
    {
        try
        {
            if (ps.Length == 0) FirebaseAnalytics.LogEvent(name);
            else FirebaseAnalytics.LogEvent(name, ps);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Analytics event " + name + " failed: " + e.Message);
        }
    }
#else
    public static void Begin() { }

    static void Log(string name, params (string key, object value)[] args)
    {
        if (Application.isEditor) EditorLog(name, args);
    }
#endif

    static void EditorLog(string name, (string key, object value)[] args)
    {
        var parts = new string[args.Length];
        for (int i = 0; i < args.Length; i++) parts[i] = args[i].key + "=" + args[i].value;
        Debug.Log("[Analytics] " + name + (parts.Length > 0 ? " " + string.Join(", ", parts) : ""));
    }

    // ---------------------------------------------------------------- events

    // A building bought from the shop: its key in GameDefs, how many in this purchase and how many are owned now.
    public static void BuildingPurchased(string buildingId, int count, int owned) =>
        Log("building_purchase", ("building_id", buildingId), ("count", count), ("owned", owned));

    // The golden bone was tapped; effect is lucky, frenzy or click_frenzy.
    public static void GoldenBoneCollected(string effect) =>
        Log("golden_bone_collected", ("effect", effect));

    // The falling money bag was tapped, which starts its rewarded ad.
    public static void MoneyBagOpened() => Log("money_bag_opened");

    // A rewarded ad was watched to the end and paid out; placement says which reward it was for (money_bag,
    // welcome_back, daily_reward).
    public static void RewardedAdWatched(string placement) =>
        Log("rewarded_ad_watched", ("placement", placement));

    // The welcome back screen opened: minutes away that were paid (capped at the offline limit), and capped = 1 when the
    // player was away longer than that limit.
    public static void WelcomeBackShown(int awayMinutes, bool capped) =>
        Log("welcome_back_shown", ("away_minutes", awayMinutes), ("capped", capped ? 1 : 0));

    // "Double with an ad" tapped on the welcome back screen (rewarded_ad_watched with placement welcome_back follows when
    // the ad pays out).
    public static void WelcomeBackDoubleTapped() => Log("welcome_back_double_tap");

    // Today's daily login reward was claimed (paid when its screen opens): day is the streak day (1..7), streak_broken = 1
    // when a missed day sent the streak back to day 1.
    public static void DailyRewardClaimed(int day, bool streakBroken) =>
        Log("daily_reward_claimed", ("day", day), ("streak_broken", streakBroken ? 1 : 0));

    // "Double with an ad" tapped on the daily reward screen (rewarded_ad_watched with placement daily_reward follows when
    // the ad pays out).
    public static void DailyRewardDoubleTapped(int day) => Log("daily_reward_double_tap", ("day", day));

    // A rebirth ("Renascer"): the Ossos Celestiais it gave and the number of rebirths so far, this one included.
    public static void Prestige(double ossosGained, int ascensions) =>
        Log("prestige", ("ossos_gained", ossosGained), ("ascensions", ascensions));
}
