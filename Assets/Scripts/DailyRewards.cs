using System;

// Daily login reward: a 7-day streak with a growing prize and a big one on day 7, then it starts over at day 1.
// One claim per local calendar day. Coming back the next day moves the streak on; missing a whole day starts it over
// (MissedDayResets). All the tuning is in this file.
public static class DailyRewards
{
    public const int Days = 7;

    // Each day pays this many minutes of production (BaseCps, so an active frenzy does not count)...
    public static readonly double[] Minutes = { 5, 10, 15, 20, 30, 45, 120 };
    // ...or this many clicks (without the click frenzy), whichever is more, so a new player still gets something.
    public static readonly double[] Clicks = { 20, 40, 60, 80, 120, 180, 500 };

    // Day 7 also starts a production frenzy (GameState.FrenzyMultiplier) for this long when its screen is closed.
    public const double Day7FrenzySeconds = 60;

    // A brand-new game waits for this many clicks before the first reward, so the calendar does not cover the very first
    // seconds of play. Existing saves are far past it.
    public const long FirstClaimMinClicks = 30;

    // false: a missed day only pauses the streak instead of starting it over.
    public const bool MissedDayResets = true;

    // The streak day the next claim is (1..7), from the last claim's day (0 = never) and local date and today's local
    // date. 0 means there is nothing to claim: already claimed today, or the clock was set back before the last claim.
    // broken is true when a missed day sent the streak back to day 1.
    public static int NextDay(int lastDay, DateTime lastDate, DateTime today, out bool broken)
    {
        broken = false;
        if (lastDay <= 0 || lastDay > Days || lastDate == DateTime.MinValue) return 1;

        int days = (today.Date - lastDate.Date).Days;
        if (days <= 0) return 0;
        if (days == 1 || !MissedDayResets) return lastDay % Days + 1;

        broken = true;
        return 1;
    }

    public static double MinutesOf(int day) => Minutes[Math.Clamp(day, 1, Days) - 1];
    public static double ClicksOf(int day) => Clicks[Math.Clamp(day, 1, Days) - 1];
}
