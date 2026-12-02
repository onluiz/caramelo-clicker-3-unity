using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    public double petiscos;
    public double totalEarned;
    public long clicks;
    public int[] owned;
    public string[] upgrades;
    public long savedAtTicks;
    public double ossos;
    public double ossosEver;
    public double lifetimeBase;
    public int ascensions;
    public string[] blessings;
    public int parkDogs;
    public int dailyDay;        // streak day of the last daily reward claimed, 1..7 (0 = never)
    public long dailyDateTicks; // local calendar date of that claim
}

public class GameState
{
    const string SaveKey = "caramelo_clicker_save_v7";
    public const double FrenzyMultiplier = 7;
    public const double ClickFrenzyMultiplier = 777;

    public double Petiscos;
    public double TotalEarned;
    public long Clicks;
    public readonly int[] Owned = new int[GameDefs.Buildings.Length];
    public readonly HashSet<string> Upgrades = new HashSet<string>();

    // Prestige: Ossos is the spendable balance, OssosEver everything ever earned (it drives the bonus).
    public double Ossos;
    public double OssosEver;
    public double LifetimeBase; // petiscos earned in previous runs; TotalEarned is the current run
    public int Ascensions;
    public const int ParkCapacity = 12;
    public const int ParkStartDogs = 6; // puppies already living in the playground when it is first bought
    public int ParkDogs; // puppies living in the playground (cleared on rebirth)
    public readonly HashSet<string> Blessings = new HashSet<string>();

    public double Time;
    public double FrenzyUntil;
    public double ClickFrenzyUntil;
    // Offline earnings waiting for the welcome back screen (already added to Petiscos); GameUI shows and clears them.
    public double OfflineGain;
    public double OfflineSeconds;
    public bool OfflineCapped;

    // Daily login reward (DailyRewards): the streak survives a rebirth, only a full reset clears it.
    public int DailyDay;          // streak day of the last claim, 1..7 (0 = never claimed)
    public long DailyDateTicks;   // local date of the last claim, as DateTime ticks (0 = never)
    // What the daily reward screen shows (already paid); GameUI clears it with FinishDaily.
    public double DailyGain;
    public int DailyGainDay;
    public bool DailyBroken;

    bool dirty = true;
    double baseCps;
    double clickMult = 1;
    double clickPercent;
    double costMult = 1, startPetiscos, goldenInterval = 1;
    double offlineEfficiency = PrestigeDefs.BaseOfflineEfficiency, offlineSeconds = PrestigeDefs.BaseOfflineSeconds;
    readonly double[] buildingMult = new double[GameDefs.Buildings.Length];

    public double LifetimeEarned => LifetimeBase + TotalEarned;
    public double PendingOssos => Math.Max(0, PrestigeDefs.OssosFor(LifetimeEarned) - OssosEver);
    public double Fragments => Math.Max(0, PrestigeDefs.OssosExact(LifetimeEarned) - OssosEver);
    public double PrestigeBonus => OssosEver * PrestigeDefs.BonusPerOsso; // 0.2 = +20%
    public double GoldenInterval { get { Recalc(); return goldenInterval; } }

    public bool FrenzyActive => Time < FrenzyUntil;
    public bool ClickFrenzyActive => Time < ClickFrenzyUntil;

    public double BaseCps { get { Recalc(); return baseCps; } }
    public double Cps => BaseCps * (FrenzyActive ? FrenzyMultiplier : 1);

    public double ClickValue
    {
        get
        {
            Recalc();
            double v = clickMult * (1 + Cps * clickPercent);
            return v * (ClickFrenzyActive ? ClickFrenzyMultiplier : 1);
        }
    }

    // How many upgrades of one building have been bought.
    public int TierOf(int building)
    {
        int n = 0;
        foreach (var id in Upgrades)
            if (GameDefs.ById.TryGetValue(id, out var u) && u.Kind == UpgradeKind.Building && u.Building == building) n++;
        return n;
    }

    public double CpsEach(int building)
    {
        Recalc();
        return GameDefs.Buildings[building].BaseCps * buildingMult[building];
    }

    void Recalc()
    {
        if (!dirty) return;
        dirty = false;

        int clickUpgrades = 0, percentUpgrades = 0, globalUpgrades = 0;
        var tiers = new int[GameDefs.Buildings.Length];
        foreach (var id in Upgrades)
        {
            if (!GameDefs.ById.TryGetValue(id, out var u)) continue;
            switch (u.Kind)
            {
                case UpgradeKind.ClickMultiplier: clickUpgrades++; break;
                case UpgradeKind.ClickPercent: percentUpgrades++; break;
                case UpgradeKind.GlobalMultiplier: globalUpgrades++; break;
                case UpgradeKind.Building: tiers[u.Building]++; break;
            }
        }

        double blessedProduction = 1, blessedClick = 1;
        costMult = 1;
        startPetiscos = 0;
        goldenInterval = 1;
        offlineEfficiency = PrestigeDefs.BaseOfflineEfficiency;
        offlineSeconds = PrestigeDefs.BaseOfflineSeconds;
        foreach (var id in Blessings)
        {
            if (!PrestigeDefs.ById.TryGetValue(id, out var b)) continue;
            switch (b.Effect)
            {
                case BlessingEffect.Production: blessedProduction *= b.Value; break;
                case BlessingEffect.Click: blessedClick *= b.Value; break;
                case BlessingEffect.Discount: costMult *= b.Value; break;
                case BlessingEffect.StartPetiscos: startPetiscos = Math.Max(startPetiscos, b.Value); break;
                case BlessingEffect.GoldenSpeed: goldenInterval *= b.Value; break;
                case BlessingEffect.Offline:
                    offlineEfficiency = Math.Max(offlineEfficiency, b.Value);
                    offlineSeconds = PrestigeDefs.BlessedOfflineSeconds;
                    break;
            }
        }

        clickMult = Math.Pow(2, clickUpgrades) * blessedClick;
        clickPercent = percentUpgrades * 0.01;
        double global = Math.Pow(1.25, globalUpgrades) * (1 + PrestigeBonus) * blessedProduction;

        baseCps = 0;
        for (int i = 0; i < buildingMult.Length; i++)
        {
            buildingMult[i] = Math.Pow(2, tiers[i]) * global;
            baseCps += Owned[i] * GameDefs.Buildings[i].BaseCps * buildingMult[i];
        }
    }

    public void Tick(double dt)
    {
        Time += dt;
        double gain = Cps * dt;
        Petiscos += gain;
        TotalEarned += gain;
    }

    // A click's value without the click frenzy, for rewards counted in clicks.
    double BaseClickValue
    {
        get
        {
            Recalc();
            return clickMult * (1 + BaseCps * clickPercent);
        }
    }

    public double Click()
    {
        double v = ClickValue;
        Petiscos += v;
        TotalEarned += v;
        Clicks++;
        return v;
    }

    public double BuyCost(int building, int count)
    {
        Recalc();
        double g = GameDefs.CostGrowth;
        double first = GameDefs.Buildings[building].BaseCost * costMult * Math.Pow(g, Owned[building]);
        return first * (Math.Pow(g, count) - 1) / (g - 1);
    }

    public int MaxAffordable(int building)
    {
        Recalc();
        double g = GameDefs.CostGrowth;
        double first = GameDefs.Buildings[building].BaseCost * costMult * Math.Pow(g, Owned[building]);
        if (Petiscos < first) return 0;
        return (int)Math.Floor(Math.Log(1 + Petiscos * (g - 1) / first) / Math.Log(g));
    }

    // A building stays locked until every building it requires has been bought at least once.
    public bool IsBuildingLocked(int building)
    {
        foreach (int r in GameDefs.RequiresOf(building))
            if (r >= 0 && Owned[r] <= 0) return true;
        return false;
    }

    // Names of the required buildings still missing, for the shop row.
    public string MissingRequirements(int building)
    {
        var names = new List<string>();
        foreach (int r in GameDefs.RequiresOf(building))
            if (r >= 0 && Owned[r] <= 0) names.Add(GameDefs.NameOf(GameDefs.Buildings[r]));
        return string.Join(", ", names);
    }

    public bool TryBuy(int building, int count)
    {
        if (count <= 0 || IsBuildingLocked(building)) return false;
        double cost = BuyCost(building, count);
        if (Petiscos < cost) return false;
        Petiscos -= cost;
        if (GameDefs.Buildings[building].Key == "parque" && Owned[building] == 0) ParkDogs = Math.Max(ParkDogs, ParkStartDogs);
        Owned[building] += count;
        dirty = true;
        return true;
    }

    public bool IsBuildingKnown(int building)
    {
        return Owned[building] > 0 || TotalEarned >= GameDefs.Buildings[building].BaseCost * 0.5;
    }

    public bool IsUpgradeAvailable(UpgradeDef u)
    {
        if (Upgrades.Contains(u.Id)) return false;
        if (u.Kind == UpgradeKind.Building) return Owned[u.Building] >= u.RequiredOwned;
        return TotalEarned >= u.Cost * 0.5;
    }

    public bool TryBuyUpgrade(UpgradeDef u)
    {
        if (!IsUpgradeAvailable(u) || Petiscos < u.Cost) return false;
        Petiscos -= u.Cost;
        Upgrades.Add(u.Id);
        dirty = true;
        return true;
    }

    // Returns the message to show the player.
    public string ApplyGoldenBone()
    {
        double roll = UnityEngine.Random.value;
        if (roll < 0.10)
        {
            ClickFrenzyUntil = Math.Max(ClickFrenzyUntil, Time) + 13;
            return Loc.F("Pata Furiosa! Seus cliques valem x{0} por 13s!", ClickFrenzyMultiplier);
        }
        if (roll < 0.45)
        {
            double gain = Math.Min(Petiscos * 0.15, BaseCps * 900) + 13;
            Petiscos += gain;
            TotalEarned += gain;
            return Loc.F("Sorte! +{0} petiscos!", NumberFormat.Format(gain));
        }
        FrenzyUntil = Math.Max(FrenzyUntil, Time) + 30;
        return Loc.F("Frenesi! Produção x{0} por 30s!", FrenzyMultiplier);
    }

    // Reward for the money bag, after the player watched its ad: a minute of production or 50 clicks, whichever is more.
    public string ApplyMoneyBag()
    {
        double gain = Math.Max(Cps * 60, ClickValue * 50);
        Petiscos += gain;
        TotalEarned += gain;
        return Loc.F("Sacola de moedas! +{0} petiscos!", NumberFormat.Format(gain));
    }

    // Reward for dropping the puppies off at the daycare: the golden bone's "lucky" payout (15% of the stash, capped
    // at 15 minutes of income, plus a floor), scaled by how full the pack was.
    public string ApplyCreche(double fullness, out double gain)
    {
        gain = (Math.Min(Petiscos * 0.15, BaseCps * 900) + 13) * Math.Max(0.0, Math.Min(1.0, fullness));
        Petiscos += gain;
        TotalEarned += gain;
        return Loc.F("Filhotes na creche! +{0} petiscos!", NumberFormat.Format(gain));
    }

    // Reward for tapping a bonus trash can: a chunk of income, with a small floor for the first minutes.
    public string ApplyTrashCan(out double gain)
    {
        gain = BaseCps * UnityEngine.Random.Range(60f, 180f) + 13;
        Petiscos += gain;
        TotalEarned += gain;
        return Loc.F("Achado na lixeira! +{0} petiscos!", NumberFormat.Format(gain));
    }

    DateTime DailyLastDate => DailyDateTicks > 0 ? new DateTime(DailyDateTicks) : DateTime.MinValue;

    // Today's daily reward has not been claimed yet.
    public bool DailyAvailable => (DailyDay > 0 || Clicks >= DailyRewards.FirstClaimMinClicks)
        && DailyRewards.NextDay(DailyDay, DailyLastDate, DateTime.Now, out _) > 0;

    // Claims today's daily reward: pays it, moves the streak on and keeps the amount in DailyGain for the screen.
    // Returns what was paid, 0 when it was already claimed today.
    public double ClaimDaily()
    {
        if (!DailyAvailable) return 0;
        int day = DailyRewards.NextDay(DailyDay, DailyLastDate, DateTime.Now, out bool broken);
        if (day <= 0) return 0;

        double gain = Math.Max(BaseCps * DailyRewards.MinutesOf(day) * 60, BaseClickValue * DailyRewards.ClicksOf(day));
        Petiscos += gain;
        TotalEarned += gain;
        DailyDay = day;
        DailyDateTicks = DateTime.Now.Date.Ticks;
        DailyGain = gain;
        DailyGainDay = day;
        DailyBroken = broken;
        return gain;
    }

    // The daily reward screen's "double" reward: the same amount again.
    public void AddDailyBonus(double amount)
    {
        if (amount <= 0) return;
        Petiscos += amount;
        TotalEarned += amount;
    }

    // The daily reward screen was closed. Day 7 starts its frenzy now, so it is not spent while the screen is open.
    // Returns true when it did.
    public bool FinishDaily()
    {
        bool frenzy = DailyGain > 0 && DailyGainDay == DailyRewards.Days;
        if (frenzy) FrenzyUntil = Math.Max(FrenzyUntil, Time) + DailyRewards.Day7FrenzySeconds;
        DailyGain = 0;
        DailyGainDay = 0;
        DailyBroken = false;
        return frenzy;
    }

    // Dev helper: pretends the last daily claim was `days` earlier, so the next day's reward can be tested.
    public void DevShiftDaily(int days)
    {
        if (DailyDateTicks > 0) DailyDateTicks = new DateTime(DailyDateTicks).AddDays(-days).Ticks;
    }

    public bool IsBlessed(BlessingDef b) { return Blessings.Contains(b.Id); }

    public bool TryBuyBlessing(BlessingDef b)
    {
        if (IsBlessed(b) || Ossos < b.Cost) return false;
        Ossos -= b.Cost;
        Blessings.Add(b.Id);
        dirty = true;
        return true;
    }

    // Starts a new run: keeps ossos, blessings, clicks and lifetime totals; everything else resets.
    // Returns the ossos gained (0 means nothing happened).
    public double Ascend()
    {
        double gained = PendingOssos;
        if (gained < 1) return 0;

        Ossos += gained;
        OssosEver += gained;
        LifetimeBase += TotalEarned;
        Ascensions++;
        ParkDogs = 0;

        TotalEarned = 0;
        Array.Clear(Owned, 0, Owned.Length);
        Upgrades.Clear();
        FrenzyUntil = 0;
        ClickFrenzyUntil = 0;
        dirty = true;
        Recalc();
        Petiscos = startPetiscos;
        return gained;
    }

    // Test helper for the Dev tab.
    public void DevAddOssos(double amount)
    {
        Ossos += amount;
        OssosEver += amount;
        dirty = true;
    }

    public void ResetAll()
    {
        Petiscos = 0;
        TotalEarned = 0;
        Clicks = 0;
        Ossos = 0;
        OssosEver = 0;
        LifetimeBase = 0;
        Ascensions = 0;
        ParkDogs = 0;
        DailyDay = 0;
        DailyDateTicks = 0;
        Blessings.Clear();
        Array.Clear(Owned, 0, Owned.Length);
        Upgrades.Clear();
        FrenzyUntil = 0;
        ClickFrenzyUntil = 0;
        dirty = true;
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    public void Save()
    {
        var data = new SaveData
        {
            petiscos = Petiscos,
            totalEarned = TotalEarned,
            clicks = Clicks,
            owned = (int[])Owned.Clone(),
            upgrades = new string[Upgrades.Count],
            savedAtTicks = DateTime.UtcNow.Ticks,
            ossos = Ossos,
            ossosEver = OssosEver,
            lifetimeBase = LifetimeBase,
            ascensions = Ascensions,
            parkDogs = ParkDogs,
            dailyDay = DailyDay,
            dailyDateTicks = DailyDateTicks,
            blessings = new string[Blessings.Count],
        };
        Upgrades.CopyTo(data.upgrades);
        Blessings.CopyTo(data.blessings);
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public void Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return;

        SaveData data;
        try { data = JsonUtility.FromJson<SaveData>(json); }
        catch (Exception) { return; }
        if (data == null) return;

        Petiscos = data.petiscos;
        TotalEarned = data.totalEarned;
        Clicks = data.clicks;
        if (data.owned != null)
            Array.Copy(data.owned, Owned, Math.Min(data.owned.Length, Owned.Length));
        Upgrades.Clear();
        if (data.upgrades != null)
            foreach (var id in data.upgrades)
                if (GameDefs.ById.ContainsKey(id)) Upgrades.Add(id);

        Ossos = data.ossos;
        OssosEver = data.ossosEver;
        LifetimeBase = data.lifetimeBase;
        Ascensions = data.ascensions;
        ParkDogs = Math.Clamp(data.parkDogs, 0, ParkCapacity);
        DailyDay = Math.Clamp(data.dailyDay, 0, DailyRewards.Days);
        DailyDateTicks = data.dailyDateTicks > 0 && data.dailyDateTicks <= DateTime.MaxValue.Ticks ? data.dailyDateTicks : 0;
        Blessings.Clear();
        if (data.blessings != null)
            foreach (var id in data.blessings)
                if (PrestigeDefs.ById.ContainsKey(id)) Blessings.Add(id);
        dirty = true;

        if (data.savedAtTicks > 0) ApplyOffline(new DateTime(data.savedAtTicks, DateTimeKind.Utc));
    }

    // Pays the offline earnings for the time since `since` (capped at 8h, or 12h with the "sono" blessing, at 50% or 80%)
    // and adds them to OfflineGain for the welcome back screen. Called on load and when the app comes back from the
    // background. Returns what was paid, 0 when the player was away a minute or less.
    public double ApplyOffline(DateTime since)
    {
        double away = (DateTime.UtcNow - since).TotalSeconds;
        Recalc();
        bool capped = away >= offlineSeconds;
        away = Math.Min(away, offlineSeconds);
        double gain = BaseCps * away * offlineEfficiency;
        if (away <= 60 || gain < 1) return 0;

        Petiscos += gain;
        TotalEarned += gain;
        OfflineGain += gain;
        OfflineSeconds = Math.Min(OfflineSeconds + away, offlineSeconds);
        OfflineCapped |= capped;
        return gain;
    }

    // The welcome back screen was closed: nothing is waiting for it any more.
    public void ClearOffline()
    {
        OfflineGain = 0;
        OfflineSeconds = 0;
        OfflineCapped = false;
    }

    // The welcome back screen's "double" reward: the same amount again.
    public void AddOfflineBonus(double amount)
    {
        if (amount <= 0) return;
        Petiscos += amount;
        TotalEarned += amount;
    }
}
