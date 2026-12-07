using TMPro;
using UnityEngine;

/// <summary>
/// Clean plates. Taking one uses it up; the sink gives washed plates back.
/// </summary>
public class PlateStack : Station
{
    public int startPlates = 4;
    public int Count { get; private set; }

    TextMeshPro countLabel;

    protected override void Awake()
    {
        base.Awake();
        Count = startPlates;

        GameObject go = new GameObject("Count");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, -(topHeight + 0.55f));
        Billboard.Add(go);
        countLabel = go.AddComponent<TextMeshPro>();
        countLabel.fontSize = 2.6f;
        countLabel.alignment = TextAlignmentOptions.Center;
        countLabel.fontStyle = FontStyles.Bold;
        countLabel.color = new Color32(60, 36, 28, 255);      // dark brown text...
        countLabel.outlineWidth = 0.25f;                      // ...with a cream outline, so it reads on the white plate
        countLabel.outlineColor = new Color32(255, 248, 235, 255);
        CafeTheme.Style(countLabel);
        countLabel.sortingOrder = 31;
        countLabel.rectTransform.sizeDelta = new Vector2(1f, 0.5f);
        UpdateLabel();
    }

    public void Add(int amount)
    {
        Count += amount;
        UpdateLabel();
    }

    void UpdateLabel()
    {
        if (countLabel != null) countLabel.text = "x" + Count;
    }

    public override string GetPrompt(PlayerInteraction player)
    {
        if (!player.IsHolding) return Count > 0 ? "[E] Take a clean plate" : "No clean plates - wash some at the sink!";
        if (player.Held.IsPlate && player.Held.Contents.Count == 0) return "[E] Put the plate back";
        if (CanPlateHeld(player)) return Count > 0 ? "[E] Put it on a plate" : "No clean plates - wash some at the sink!";
        return "Your hands are full";
    }

    /// <summary>True when the held item can go straight onto a fresh plate (muffin, toast, sliced cheese).</summary>
    static bool CanPlateHeld(PlayerInteraction player)
    {
        return player.IsHolding && new Item(ItemType.Plate).CanAddToPlate(player.Held);
    }

    public override void Grab(PlayerInteraction player)
    {
        if (!player.IsHolding)
        {
            if (Count <= 0)
            {
                Say("No clean plates left! Wash some at the sink.", UIManager.BadColor);
                return;
            }
            Count--;
            UpdateLabel();
            player.SetHeld(new Item(ItemType.Plate));
        }
        else if (player.Held.IsPlate && player.Held.Contents.Count == 0)
        {
            Count++;
            UpdateLabel();
            player.ClearHeld();
        }
        else if (CanPlateHeld(player))
        {
            if (Count <= 0)
            {
                Say("No clean plates left! Wash some at the sink.", UIManager.BadColor);
                return;
            }
            Count--;
            UpdateLabel();
            Item plate = new Item(ItemType.Plate);
            plate.AddToPlate(player.Held);
            player.SetHeld(plate);
        }
        else
        {
            Say("Only an empty clean plate can go back here.", UIManager.BadColor);
        }
    }

    public override void ResetStation()
    {
        Count = startPlates;
        UpdateLabel();
    }
}
