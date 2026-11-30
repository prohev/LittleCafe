using TMPro;
using UnityEngine;

/// <summary>
/// Draws one item (sprite or colored square) with a text label. Used for the item the
/// player carries and for items sitting on counters, appliances and tables.
/// The parent object must have a scale of 1.
/// </summary>
public class ItemView : MonoBehaviour
{
    SpriteRenderer icon;
    TextMeshPro label;
    float squareSize;
    float spriteSize;

    public static ItemView Create(Transform parent, float iconSize, Vector3 iconPos, Vector3 labelPos, float fontSize, int order)
    {
        GameObject root = new GameObject("Item View");
        root.transform.SetParent(parent, false);
        ItemView view = root.AddComponent<ItemView>();
        view.squareSize = iconSize;
        view.spriteSize = iconSize * 1.5f; // pixel-art icons look better a bit larger than the squares

        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(root.transform, false);
        iconObj.transform.localPosition = iconPos;
        view.icon = iconObj.AddComponent<SpriteRenderer>();
        view.icon.sprite = SpriteFactory.Square;
        view.icon.sortingOrder = order;

        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(root.transform, false);
        textObj.transform.localPosition = labelPos;
        view.label = textObj.AddComponent<TextMeshPro>();
        view.label.fontSize = fontSize;
        view.label.alignment = TextAlignmentOptions.Center;
        view.label.color = Color.white;
        view.label.outlineWidth = 0.3f;
        view.label.outlineColor = new Color32(60, 36, 28, 255);
        CafeTheme.Style(view.label);
        view.label.sortingOrder = order + 1;
        view.label.rectTransform.sizeDelta = new Vector2(4f, 0.5f);

        root.SetActive(false);
        return view;
    }

    public void Show(Item item)
    {
        if (item == null) { Hide(); return; }
        DishType dish = item.Dish;
        Color color = dish != DishType.None && item.IsPlate ? MenuData.DishColor(dish) : MenuData.ItemColor(item.Type);
        // The sprite says what it is, so the text is only needed when the art is missing
        string sprite = SpriteNameFor(item);
        ShowCustom(color, SpriteLibrary.Has(sprite) ? "" : item.Describe(), sprite);
    }

    /// <summary>Shows any icon with a label. spriteName is optional; without it a colored square is used.</summary>
    public void ShowCustom(Color color, string text, string spriteName = null)
    {
        gameObject.SetActive(true);
        bool hasArt = SpriteLibrary.Apply(icon, spriteName, color);
        float size = hasArt ? spriteSize : squareSize;
        icon.transform.localScale = new Vector3(size, size, 1f);
        label.text = text;
    }

    /// <summary>Changes the label colours (for example dark text with a light outline over a pale icon).</summary>
    public void SetLabelStyle(Color fill, Color outline)
    {
        label.color = fill;
        label.outlineColor = outline;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public static string SpriteNameFor(Item item)
    {
        if (item.IsPlate)
        {
            DishType dish = item.Dish;
            if (dish != DishType.None) return "dish_" + dish.ToString().ToLower();
            if (item.Contents.Count == 1) return "plate_" + item.Contents[0].ToString().ToLower();
            return "plate";
        }
        if (item.Type == ItemType.DirtyPlate && item.Count > 1) return "dirtyplate_stack";
        return item.Type.ToString().ToLower();
    }
}
