using UnityEngine;

/// <summary>
/// Phase 5 - home interactions. The bed zone action ("home_sleep") sends the player to sleep:
/// it starts the next day (ShopManager.NewDay - daily expense, salaries, helper restock) and resets
/// the clock &amp; weather to a fresh 08:00 sunny morning. The study desk zone ("home_computer") is
/// handled by ShopComputerUI, which opens the panel on the UPGRADES tab.
/// </summary>
public class HomeController : MonoBehaviour
{
    public ShopManager manager;
    public DayNightWeather env;
    public AreaManager area;
    public HudToast toast;
    public string sleepAction = "home_sleep";

    public int SleepCount { get; private set; }
    public int SleepBlockedCount { get; private set; }
    public string LastMessage { get; private set; }
    public string LastSleepZoneId { get; private set; }

    bool subscribed;

    void OnEnable() { Subscribe(); }
    void OnDisable() { Unsubscribe(); }

    void Start()
    {
        if (manager == null) manager = ShopManager.Instance;
        if (env == null) env = DayNightWeather.Instance != null ? DayNightWeather.Instance : FindFirstObjectByType<DayNightWeather>();
        if (area == null) area = FindFirstObjectByType<AreaManager>();
        if (toast == null) toast = FindFirstObjectByType<HudToast>();
        Subscribe();
    }

    void Subscribe()
    {
        if (subscribed || area == null) return;
        subscribed = true;
        area.ZoneAction += OnZoneAction;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (area != null) area.ZoneAction -= OnZoneAction;
    }

    void OnZoneAction(AreaZone zone)
    {
        if (zone == null || zone.action != sleepAction) return;
        Sleep(zone.zoneId);
    }

    /// <summary>Starts the next day from the bedroom. Returns false when the POS cart still has items.</summary>
    public bool Sleep(string fromZoneId = "home_bed")
    {
        if (manager == null) manager = ShopManager.Instance;
        if (manager == null) return false;
        manager.EnsureLoaded();
        LastSleepZoneId = fromZoneId;
        if (manager.State.cart.Count > 0)
        {
            SleepBlockedCount++;
            LastMessage = "Complete or clear the POS cart before sleeping";
            if (toast != null) toast.Show(LastMessage, 2.8f);
            Debug.Log("HOME_SLEEP_BLOCKED cart=" + manager.State.cart.Count);
            return false;
        }
        int exp = manager.NewDay();   // raises DayChanged: DayNightWeather resets clock to 08:00 Sunny, AudioDirector plays day chime
        if (env == null) env = FindFirstObjectByType<DayNightWeather>();
        if (env != null) env.ResetToMorning();
        SleepCount++;
        string msg = "Good morning! Day " + manager.State.day + " started  \u2022  daily expense -" + Money.Format(exp);
        if (manager.LastHelperRestockCount > 0)
            msg += "  \u2022  Ramesh restocked " + manager.LastHelperRestockCount + (manager.LastHelperRestockCount == 1 ? " item" : " items") + " for " + Money.Format(manager.LastHelperRestockSpend);
        LastMessage = msg;
        if (toast != null) toast.Show(msg, 3.4f);
        Debug.Log("HOME_SLEEP_OK day=" + manager.State.day + " expense=" + exp + " hour=" + (env != null ? env.Hour.ToString("F2") : "?") + " weather=" + (env != null ? env.weather : "?"));
        return true;
    }
}
