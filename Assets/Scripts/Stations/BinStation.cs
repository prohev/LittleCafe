/// <summary>
/// Throw away mistakes. A plate keeps being a plate; its contents are tipped out.
/// </summary>
public class BinStation : Station
{
    public override string GetPrompt(PlayerInteraction player)
    {
        if (!player.IsHolding) return "Bin";
        if (player.Held.Type == ItemType.DirtyPlate) return "Dirty plates go in the sink";
        if (player.Held.IsPlate) return player.Held.Contents.Count > 0 ? "[E] Empty the plate" : "The plate is already empty";
        return $"[E] Throw away {MenuData.ItemName(player.Held.Type)}";
    }

    public override void Grab(PlayerInteraction player)
    {
        if (!player.IsHolding) return;

        Item held = player.Held;
        if (held.Type == ItemType.DirtyPlate)
        {
            Say("Dirty plates go in the sink, not the bin!", UIManager.BadColor);
        }
        else if (held.IsPlate)
        {
            held.Contents.Clear();
            player.RefreshHeld();
        }
        else
        {
            player.ClearHeld();
        }
    }
}
