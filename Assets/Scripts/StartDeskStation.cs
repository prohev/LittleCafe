/// <summary>
/// The bell desk. During the prep phase, press E here to open the café and start the day.
/// </summary>
public class StartDeskStation : Station
{
    public override bool UsableInPrep { get { return true; } }
    public override bool UsableInDay { get { return false; } }

    public override string GetPrompt(PlayerInteraction player)
    {
        GameManager gm = GameManager.Instance;
        return gm != null ? $"[E] Open the café for Day {gm.Day}" : "Open the café";
    }

    public override void Grab(PlayerInteraction player)
    {
        if (GameManager.Instance != null) GameManager.Instance.StartDay();
    }
}
