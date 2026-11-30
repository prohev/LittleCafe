using UnityEngine;

public enum TableState { Free, Reserved, WaitingToOrder, WaitingForFood, Eating, Dirty }

/// <summary>
/// A table with one seat. Serve the customer's dish here (E), and clear the dirty plate afterwards.
/// </summary>
public class TableStation : Station
{
    public Vector3 seatPosition;

    /// <summary>Waypoints between the door and the seat, so customers walk around other tables.</summary>
    public Vector3[] route = new Vector3[0];

    public TableState State { get; private set; } = TableState.Free;
    public CustomerController Customer { get; private set; }

    Item dishOnTable;
    ItemView view;

    protected override void Awake()
    {
        base.Awake();
        view = ItemView.Create(transform, 0.5f, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.78f, 0f), 1.8f, 3);
    }

    // --- called by the customer ---
    public void Reserve(CustomerController customer)
    {
        Customer = customer;
        State = TableState.Reserved;
    }

    public void CustomerSeated()
    {
        State = TableState.WaitingToOrder;
    }

    public void OrderTaken()
    {
        State = TableState.WaitingForFood;
    }

    public void CustomerLeftUnserved()
    {
        Customer = null;
        State = TableState.Free;
    }

    public void FinishedEating()
    {
        Customer = null;
        if (dishOnTable != null && dishOnTable.IsPlate)
        {
            dishOnTable = new Item(ItemType.DirtyPlate);
            State = TableState.Dirty;
            view.Show(dishOnTable);
        }
        else
        {
            dishOnTable = null;
            State = TableState.Free;
            view.Hide();
        }
    }

    // --- called by the player ---
    public override string GetPrompt(PlayerInteraction player)
    {
        switch (State)
        {
            case TableState.WaitingToOrder:
                return "[E] Take their order";
            case TableState.WaitingForFood:
                return player.IsHolding
                    ? $"[E] Serve {player.Held.Describe()}"
                    : $"Customer #{Customer.Number} wants {MenuData.DishName(Customer.Order)}";
            case TableState.Eating:
                return "The customer is eating...";
            case TableState.Dirty:
                if (!player.IsHolding) return "[E] Clear the dirty plate";
                return CanStackDirty(player) ? "[E] Add the dirty plate to your stack" : "Your hands are full";
            default:
                return "Table";
        }
    }

    public override void Grab(PlayerInteraction player)
    {
        switch (State)
        {
            case TableState.WaitingToOrder:
                if (Customer != null) Customer.TakeOrder();
                break;

            case TableState.WaitingForFood:
                TryServe(player);
                break;

            case TableState.Eating:
                Say("They are still eating.", UIManager.InfoColor);
                break;

            case TableState.Dirty:
                if (CanStackDirty(player))
                {
                    player.Held.Count++;
                    player.RefreshHeld();
                }
                else if (player.IsHolding)
                {
                    Say("Your hands are full! Put down what you are holding first.", UIManager.BadColor);
                    return;
                }
                else
                {
                    player.SetHeld(new Item(ItemType.DirtyPlate));
                }
                dishOnTable = null;
                view.Hide();
                State = TableState.Free;
                break;
        }
    }

    /// <summary>You can carry up to two dirty plates: holding one already and room for another.</summary>
    static bool CanStackDirty(PlayerInteraction player)
    {
        return player.IsHolding && player.Held.Type == ItemType.DirtyPlate && player.Held.Count < Item.MaxDirtyPlates;
    }

    void TryServe(PlayerInteraction player)
    {
        if (!player.IsHolding)
        {
            Say($"Customer #{Customer.Number} wants {MenuData.DishName(Customer.Order)}.", UIManager.InfoColor);
            return;
        }

        DishType dish = player.Held.Dish;
        if (dish == DishType.None)
        {
            Say("That isn't a finished dish yet.", UIManager.BadColor);
            return;
        }
        if (dish != Customer.Order)
        {
            Say($"Wrong order! They want {MenuData.DishName(Customer.Order)}, not {MenuData.DishName(dish)}.", UIManager.BadColor);
            return;
        }

        dishOnTable = player.Held;
        player.ClearHeld();
        State = TableState.Eating;
        view.Show(dishOnTable);
        Customer.ReceiveDish();
    }

    public override void ResetStation()
    {
        State = TableState.Free;
        Customer = null;
        dishOnTable = null;
        if (view != null) view.Hide();
    }
}
