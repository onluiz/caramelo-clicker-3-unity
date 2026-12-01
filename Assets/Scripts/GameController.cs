using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class GameController : MonoBehaviour
{
    const float AutoSaveSeconds = 5f;

    GameState state;
    GameAudio sfx;
    GameUI ui;
    float saveTimer;
    DateTime? pausedAt; // when the app went to the background (Android), to pay offline earnings when it comes back

    void Awake()
    {
        Application.runInBackground = true;
        EnsureEventSystem();
        Loc.Init();

        state = new GameState();
        state.Load();
        sfx = new GameAudio(gameObject);
        ui = new GameUI(state, sfx);
    }

    void Update()
    {
        // Clamp so a long tab-out doesn't dump a huge step into the simulation.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
        state.Tick(dt);
        ui.Update(dt);

        saveTimer += dt;
        if (saveTimer >= AutoSaveSeconds)
        {
            saveTimer = 0f;
            state.Save();
        }
    }

    // On Android the game stops while in the background, so coming back pays the time away as offline earnings and
    // shows the welcome back screen, like a cold start does. A rewarded ad also pauses the app; that is not time away.
    // The Editor keeps running in the background (runInBackground), so there the time was never lost and is not paid.
    void OnApplicationPause(bool paused)
    {
        if (state == null) return;
        if (paused)
        {
            state.Save();
            pausedAt = RewardedAds.Showing || Application.isEditor ? (DateTime?)null : DateTime.UtcNow;
            return;
        }
        if (pausedAt == null) return;
        var since = pausedAt.Value;
        pausedAt = null;
        if (state.ApplyOffline(since) > 0)
        {
            state.Save();
            ui.ShowWelcomeBack();
        }
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && state != null) state.Save();
    }

    void OnApplicationQuit()
    {
        if (state != null) state.Save();
    }

    static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }
}
