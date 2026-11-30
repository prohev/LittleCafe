using UnityEngine;

/// <summary>
/// Drop dirty plates in (E), then hold F to wash them. Clean plates go back to the plate stack.
/// </summary>
public class SinkStation : Station
{
    public PlateStack plateStack;
    public float washTime = 2.5f;

    int dirty;
    float progress;
    ItemView view;
    WorldBar bar;
    float puffTimer;

    protected override void Awake()
    {
        base.Awake();
        view = ItemView.Create(transform, 0.4f, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.12f, 0f), 2.6f, 3);
        view.SetLabelStyle(new Color32(60, 36, 28, 255), new Color32(255, 248, 235, 255)); // readable over the pale plate
        bar = WorldBar.Create(transform, new Vector3(0f, 0.52f, 0f), 0.9f, 0.14f, 6);
    }

    void Refresh()
    {
        if (dirty > 0) view.ShowCustom(MenuData.ItemColor(ItemType.DirtyPlate), "x" + dirty, "dirtyplate");
        else view.Hide();
    }

    public override string GetPrompt(PlayerInteraction player)
    {
        if (player.IsHolding)
            return player.Held.Type == ItemType.DirtyPlate ? player.Held.Count > 1 ? "[E] Put the dirty plates in the sink" : "[E] Put the dirty plate in the sink" : "Only dirty plates go in the sink";
        return dirty > 0 ? "[Hold F] Wash dishes" : "Sink - no dirty plates";
    }

    public override void Grab(PlayerInteraction player)
    {
        if (!player.IsHolding) return;
        if (player.Held.Type != ItemType.DirtyPlate)
        {
            Say("Only dirty plates go in the sink.", UIManager.BadColor);
            return;
        }
        dirty += player.Held.Count;
        player.ClearHeld();
        Refresh();
    }

    public override void Work(PlayerInteraction player)
    {
        if (dirty <= 0) return;

        puffTimer -= Time.deltaTime;
        if (puffTimer <= 0f)
        {
            puffTimer = 0.35f;
            Puff.Spawn(transform.position + new Vector3(Random.Range(-0.25f, 0.25f), 0.45f, 0f), new Color(0.75f, 0.9f, 1f, 0.9f));
        }

        progress += Time.deltaTime / washTime;
        bar.Show(true);
        bar.SetValue(progress);

        if (progress >= 1f)
        {
            progress = 0f;
            dirty--;
            if (plateStack != null) plateStack.Add(1);
            if (dirty <= 0) bar.Show(false);
            Refresh();
        }
    }

    public override void ResetStation()
    {
        dirty = 0;
        progress = 0f;
        if (view != null) view.Hide();
        if (bar != null) bar.Show(false);
    }
}
