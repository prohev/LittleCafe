using UnityEngine;

/// <summary>
/// Counter for cheese. Hold F to slice it.
/// </summary>
public class ChopBoard : CounterStation
{
    public float chopTime = 2f;

    WorldBar bar;
    float progress;

    protected override void Awake()
    {
        base.Awake();
        bar = WorldBar.Create(transform, new Vector3(0f, 0f, topHeight + 0.2f), 0.9f, 0.14f, 6);
    }

    protected override bool CanStore(Item item)
    {
        return item.Type == ItemType.Cheese || item.Type == ItemType.SlicedCheese;
    }

    protected override void OnTaken()
    {
        progress = 0f;
        if (bar != null) bar.Show(false);
    }

    public override string GetPrompt(PlayerInteraction player)
    {
        if (Stored != null && Stored.Type == ItemType.Cheese) return "[Hold F] Chop the cheese   [E] Pick up";
        return base.GetPrompt(player);
    }

    public override void Work(PlayerInteraction player)
    {
        if (Stored == null || Stored.Type != ItemType.Cheese) return;

        progress += Time.deltaTime / chopTime;
        bar.Show(true);
        bar.SetValue(progress);

        if (progress >= 1f)
        {
            Stored = new Item(ItemType.SlicedCheese);
            progress = 0f;
            bar.Show(false);
            Refresh();
        }
    }
}
