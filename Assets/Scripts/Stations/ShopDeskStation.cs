/// <summary>
/// The shop desk. During the prep phase, press E here to spend your money on upgrades.
/// </summary>
public class ShopDeskStation : Station
{
    public override bool UsableInPrep { get { return true; } }
    public override bool UsableInDay { get { return false; } }

    public override string GetPrompt(PlayerInteraction player)
    {
        return "[E] Open the shop";
    }

    public override void Grab(PlayerInteraction player)
    {
        if (GameManager.Instance != null) GameManager.Instance.OpenShop();
    }
}
