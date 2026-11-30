using UnityEngine;

/// <summary>
/// Names, colors, prices and which dishes are on the menu each day.
/// </summary>
public static class MenuData
{
    public static string ItemName(ItemType t)
    {
        switch (t)
        {
            case ItemType.Plate: return "Plate";
            case ItemType.DirtyPlate: return "Dirty Plate";
            case ItemType.Cup: return "Cup";
            case ItemType.Coffee: return "Coffee";
            case ItemType.Bread: return "Bread";
            case ItemType.ToastedBread: return "Toast";
            case ItemType.Cheese: return "Cheese";
            case ItemType.SlicedCheese: return "Sliced Cheese";
            case ItemType.Dough: return "Dough";
            case ItemType.Muffin: return "Muffin";
            default: return "Nothing";
        }
    }

    public static Color ItemColor(ItemType t)
    {
        switch (t)
        {
            case ItemType.Plate: return new Color(0.95f, 0.95f, 0.95f);
            case ItemType.DirtyPlate: return new Color(0.55f, 0.45f, 0.35f);
            case ItemType.Cup: return new Color(0.85f, 0.85f, 0.9f);
            case ItemType.Coffee: return new Color(0.45f, 0.27f, 0.12f);
            case ItemType.Bread: return new Color(0.85f, 0.65f, 0.35f);
            case ItemType.ToastedBread: return new Color(0.65f, 0.4f, 0.15f);
            case ItemType.Cheese: return new Color(1f, 0.85f, 0.2f);
            case ItemType.SlicedCheese: return new Color(1f, 0.75f, 0.1f);
            case ItemType.Dough: return new Color(0.9f, 0.85f, 0.7f);
            case ItemType.Muffin: return new Color(0.75f, 0.3f, 0.5f);
            default: return Color.gray;
        }
    }

    public static string DishName(DishType d)
    {
        return d == DishType.None ? "Nothing" : d.ToString();
    }

    public static int DishPrice(DishType d)
    {
        switch (d)
        {
            case DishType.Coffee: return 3;
            case DishType.Muffin: return 4;
            case DishType.Sandwich: return 8;
            default: return 0;
        }
    }

    /// <summary>Sprite file name (without .png) that shows this dish.</summary>
    public static string DishSpriteName(DishType d)
    {
        switch (d)
        {
            case DishType.Coffee: return "coffee";
            case DishType.Muffin: return "dish_muffin";
            case DishType.Sandwich: return "dish_sandwich";
            default: return "";
        }
    }

    public static Color DishColor(DishType d)
    {
        switch (d)
        {
            case DishType.Coffee: return new Color(0.45f, 0.27f, 0.12f);
            case DishType.Muffin: return new Color(0.75f, 0.3f, 0.5f);
            case DishType.Sandwich: return new Color(0.2f, 0.55f, 0.2f);
            default: return Color.gray;
        }
    }

    /// <summary>Day 1 serves Coffee and Muffin. The Sandwich joins the menu on day 2.</summary>
    public static DishType RandomDish(int day)
    {
        int count = day >= 2 ? 3 : 2;
        int pick = Random.Range(0, count);
        if (pick == 0) return DishType.Coffee;
        if (pick == 1) return DishType.Muffin;
        return DishType.Sandwich;
    }

    public static string RecipeText(int day, bool heading = true)
    {
        string text = (heading ? "<color=#C8694A><b>RECIPES</b></color>\n\n" : "") +
                      "<b>Coffee</b>\nCup > Coffee Machine\n\n" +
                      "<b>Muffin</b>\nDough > Oven, then onto a Plate";
        if (day >= 2)
            text += "\n\n<b>Sandwich</b>\nBread > Toaster\nCheese > Chop Board (hold F)\nBoth onto a Plate";
        return text;
    }
}
