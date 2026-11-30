using UnityEngine;

public enum GameState { Menu, Prep, Playing, DayOver }

/// <summary>
/// Game state, day timer, day number and stats. Money carries over between days.
/// Flow: Menu -> Prep (set up, shop) -> Playing (the day) -> DayOver -> Prep of the next day.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Settings")]
    public float dayLengthSeconds = 180f;
    public Vector2 playerSpawnPosition = new Vector2(0f, 3.5f);

    [Header("References (assigned by CafeBootstrap)")]
    public PlayerController player;
    public PlayerInteraction playerInteraction;
    public CustomerSpawner spawner;
    public UIManager ui;
    public UpgradeManager upgrades;
    public GameObject shopDesk;   // only appears during prep

    public GameState State { get; private set; } = GameState.Menu;
    public int Day { get; private set; } = 1;
    public int Money { get; private set; }          // total bank
    public int TodayEarnings { get; private set; }
    public int TodayServed { get; private set; }
    public int TodayMissed { get; private set; }
    public float TimeRemaining { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsShopOpen { get; private set; }

    /// <summary>The timer hit zero: no new customers, and the day ends when the last one leaves.</summary>
    public bool IsClosing { get; private set; }

    public bool IsPrep => State == GameState.Prep;
    // Customers, appliances and the day timer freeze while paused because they check IsPlaying.
    public bool IsPlaying => State == GameState.Playing && !IsPaused;
    // The player can walk around during prep and during the day.
    public bool CanMove => (State == GameState.Playing || State == GameState.Prep) && !IsPaused && !IsShopOpen;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        ReturnToMenu();
    }

    void Update()
    {
        if (!IsPlaying) return;

        if (IsClosing)
        {
            if (spawner == null || spawner.CustomersRemaining == 0) EndDay();
            return;
        }

        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            IsClosing = true;
            if (spawner != null) spawner.StopSpawning();
            if (ui != null) ui.ShowMessage("Closing time! Serve your last customers.", UIManager.InfoColor);
        }
    }

    public void StartNewGame()
    {
        Day = 1;
        Money = 0;
        if (upgrades != null) upgrades.ResetAll();
        Station.ResetLayoutAll();
        EnterPrep();
    }

    public void NextDay()
    {
        Day++;
        EnterPrep();
    }

    /// <summary>The calm part before the café opens: walk around, visit the shop, then ring the bell.</summary>
    void EnterPrep()
    {
        IsPaused = false;
        IsShopOpen = false;
        TodayEarnings = 0;
        TodayServed = 0;
        TodayMissed = 0;
        TimeRemaining = dayLengthSeconds;
        IsClosing = false;

        if (spawner != null) spawner.ClearAll();
        if (upgrades != null) upgrades.Apply();
        foreach (Station s in Station.All) s.ResetStation();
        if (player != null) player.ResetTo(playerSpawnPosition);
        if (playerInteraction != null) playerInteraction.ClearHeld();

        State = GameState.Prep;
        SetShopVisible(true);
        if (ui != null) ui.ShowPrep(Day);
    }

    /// <summary>Called by the bell desk. Opens the café.</summary>
    public void StartDay()
    {
        if (State != GameState.Prep || IsPaused) return;

        IsShopOpen = false;
        IsClosing = false;
        TimeRemaining = dayLengthSeconds;
        if (spawner != null) spawner.BeginDay(Day);

        State = GameState.Playing;
        SetShopVisible(false);
        if (ui != null) ui.ShowHUD(Day);
    }

    void SetShopVisible(bool visible)
    {
        if (shopDesk != null && shopDesk.activeSelf != visible) shopDesk.SetActive(visible);
    }

    public void OpenShop()
    {
        if (State != GameState.Prep || IsPaused) return;

        IsShopOpen = true;
        if (player != null) player.Stop();
        if (ui != null) ui.ShowShop();
    }

    public void CloseShop()
    {
        IsShopOpen = false;
        if (ui != null) ui.HideShop();
    }

    public void BuyUpgrade(int index)
    {
        if (!IsShopOpen || upgrades == null) return;

        string message;
        bool ok = upgrades.TryBuy(index, this, out message);
        if (ui != null) ui.RefreshShop(message, ok);
    }

    public bool TrySpend(int amount)
    {
        if (Money < amount) return false;
        Money -= amount;
        return true;
    }

    public void TogglePause()
    {
        if (State != GameState.Playing && State != GameState.Prep) return;

        IsPaused = !IsPaused;
        if (IsPaused && player != null) player.Stop();
        if (ui != null)
        {
            if (IsPaused) ui.ShowPause();
            else ui.HidePause();
        }
    }

    public void EndDay()
    {
        IsPaused = false;
        IsClosing = false;
        State = GameState.DayOver;
        if (spawner != null) spawner.ClearAll();
        if (player != null) player.Stop();
        if (playerInteraction != null) playerInteraction.ClearHeld();
        if (ui != null) ui.ShowSummary(Day, TodayEarnings, Money, TodayServed, TodayMissed);
    }

    public void ReturnToMenu()
    {
        IsPaused = false;
        IsShopOpen = false;
        IsClosing = false;
        State = GameState.Menu;
        SetShopVisible(true);
        if (spawner != null) spawner.ClearAll();
        foreach (Station s in Station.All) s.ResetStation();
        if (player != null) player.ResetTo(playerSpawnPosition);
        if (playerInteraction != null) playerInteraction.ClearHeld();
        if (ui != null) ui.ShowMenu();
    }

    public void RecordServed(int amount)
    {
        Money += amount;
        TodayEarnings += amount;
        TodayServed++;
    }

    public void RecordMissed()
    {
        TodayMissed++;
    }
}
