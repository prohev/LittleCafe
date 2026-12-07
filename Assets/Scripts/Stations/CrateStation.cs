/// <summary>
/// Endless supply of one item (bread, cheese, dough, cups).
/// </summary>
public class CrateStation : Station
{
    public ItemType gives;

    public override string GetPrompt(PlayerInteraction player)
    {
        if (!player.IsHolding) return $"[E] Take {MenuData.ItemName(gives)}";
        return player.Held.Type == gives ? $"[E] Put the {MenuData.ItemName(gives)} back" : "Your hands are full";
    }

    public override void Grab(PlayerInteraction player)
    {
        if (player.IsHolding)
        {
            // Changed your mind? The same item goes straight back into its crate.
            if (player.Held.Type == gives) player.ClearHeld();
            else Say("Your hands are full!", UIManager.BadColor);
            return;
        }
        player.SetHeld(new Item(gives));
    }
}
