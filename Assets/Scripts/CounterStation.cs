using UnityEngine;

/// <summary>
/// A counter that holds one item. Put things down, pick them up, or combine
/// ingredients with a plate (hold the plate and face a counter with an ingredient, or the reverse).
/// </summary>
public class CounterStation : Station
{
    public Item Stored { get; protected set; }

    protected ItemView view;

    protected override void Awake()
    {
        base.Awake();
        view = ItemView.Create(transform, 0.5f, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.78f, 0f), 1.8f, 3);
    }

    protected virtual bool CanStore(Item item) { return true; }
    protected virtual void OnStored() { }
    protected virtual void OnTaken() { }

    protected void Refresh()
    {
        if (Stored == null) view.Hide();
        else view.Show(Stored);
    }

    public override string GetPrompt(PlayerInteraction player)
    {
        if (Stored == null)
        {
            if (!player.IsHolding) return displayName;
            return CanStore(player.Held) ? $"[E] Put down {player.Held.Describe()}" : "That doesn't go here";
        }
        if (!player.IsHolding) return $"[E] Pick up {Stored.Describe()}";
        if (CanCombine(player.Held)) return "[E] Add to plate";
        return "Your hands are full";
    }

    bool CanCombine(Item held)
    {
        return (held.IsPlate && held.CanAddToPlate(Stored)) || (Stored.IsPlate && Stored.CanAddToPlate(held));
    }

    public override void Grab(PlayerInteraction player)
    {
        if (Stored == null && player.IsHolding)
        {
            if (!CanStore(player.Held))
            {
                Say("That doesn't go here.", UIManager.BadColor);
                return;
            }
            Stored = player.Held;
            player.ClearHeld();
            OnStored();
            Refresh();
        }
        else if (Stored != null && !player.IsHolding)
        {
            player.SetHeld(Stored);
            Stored = null;
            OnTaken();
            Refresh();
        }
        else if (Stored != null && player.IsHolding)
        {
            Item held = player.Held;
            if (held.IsPlate && held.CanAddToPlate(Stored))
            {
                held.AddToPlate(Stored);
                Stored = null;
                player.RefreshHeld();
                OnTaken();
                Refresh();
            }
            else if (Stored.IsPlate && Stored.CanAddToPlate(held))
            {
                Stored.AddToPlate(held);
                player.ClearHeld();
                Refresh();
            }
            else
            {
                Say("Those don't go together.", UIManager.BadColor);
            }
        }
    }

    public override void ResetStation()
    {
        Stored = null;
        OnTaken();
        Refresh();
    }
}
