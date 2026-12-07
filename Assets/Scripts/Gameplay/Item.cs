using System.Collections.Generic;

public enum ItemType { None, Plate, DirtyPlate, Cup, Coffee, Bread, ToastedBread, Cheese, SlicedCheese, Dough, Muffin }
public enum DishType { None, Coffee, Sandwich, Muffin }

/// <summary>
/// Anything the player can carry or leave on a counter. Plates also hold a
/// list of ingredients; when the contents form a recipe the plate is a finished dish.
/// </summary>
public class Item
{
    public const int MaxDirtyPlates = 2; // how many dirty plates can be carried in one go

    public ItemType Type;
    public int Count = 1; // only used for stacks of dirty plates
    public readonly List<ItemType> Contents = new List<ItemType>();

    public Item(ItemType type)
    {
        Type = type;
    }

    public bool IsPlate => Type == ItemType.Plate;

    /// <summary>Which menu dish this item is right now (None if it is not a finished dish).</summary>
    public DishType Dish
    {
        get
        {
            if (Type == ItemType.Coffee) return DishType.Coffee;
            if (IsPlate)
            {
                if (Contents.Count == 1 && Contents[0] == ItemType.Muffin) return DishType.Muffin;
                if (Contents.Count == 2 && Contents.Contains(ItemType.ToastedBread) && Contents.Contains(ItemType.SlicedCheese))
                    return DishType.Sandwich;
            }
            return DishType.None;
        }
    }

    public bool CanAddToPlate(Item other)
    {
        if (!IsPlate || other == null) return false;
        ItemType t = other.Type;
        if (t != ItemType.ToastedBread && t != ItemType.SlicedCheese && t != ItemType.Muffin) return false;
        if (Contents.Contains(t)) return false;
        if (t == ItemType.Muffin) return Contents.Count == 0;
        return !Contents.Contains(ItemType.Muffin);
    }

    public void AddToPlate(Item other)
    {
        Contents.Add(other.Type);
    }

    public string Describe()
    {
        if (Type == ItemType.DirtyPlate && Count > 1) return "Dirty plates x" + Count;
        DishType dish = Dish;
        if (dish != DishType.None) return MenuData.DishName(dish) + (IsPlate ? " (ready)" : "");
        if (IsPlate && Contents.Count > 0)
        {
            List<string> names = new List<string>();
            foreach (ItemType t in Contents) names.Add(MenuData.ItemName(t));
            return "Plate: " + string.Join(" + ", names);
        }
        return MenuData.ItemName(Type);
    }
}
