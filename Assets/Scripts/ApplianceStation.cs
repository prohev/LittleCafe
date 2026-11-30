using UnityEngine;

/// <summary>
/// Toaster, oven and coffee machine: put the input item in, wait, take the output.
/// </summary>
public class ApplianceStation : Station
{
    public ItemType input;
    public ItemType output;
    public float cookTime = 5f;
    public float speedMultiplier = 1f; // set by the Quick Hands upgrade

    Item stored;
    bool cooking;
    float progress;
    ItemView view;
    WorldBar bar;
    float puffTimer;

    protected override void Awake()
    {
        base.Awake();
        view = ItemView.Create(transform, 0.5f, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.78f, 0f), 1.8f, 3);
        bar = WorldBar.Create(transform, new Vector3(0f, 0.52f, 0f), 0.9f, 0.14f, 6);
    }

    void Update()
    {
        if (!cooking) return;
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        progress += Time.deltaTime / (cookTime * speedMultiplier);
        bar.SetValue(progress);

        puffTimer -= Time.deltaTime;
        if (puffTimer <= 0f)
        {
            puffTimer = 0.4f;
            Puff.Spawn(transform.position + new Vector3(Random.Range(-0.2f, 0.2f), 0.55f, 0f), new Color(1f, 1f, 1f, 0.85f));
        }

        if (progress >= 1f)
        {
            cooking = false;
            stored = new Item(output);
            bar.Show(false);
            view.Show(stored);
        }
    }

    public override string GetPrompt(PlayerInteraction player)
    {
        if (cooking) return $"{displayName}: cooking...";
        if (stored != null)
        {
            if (!player.IsHolding) return $"[E] Take {MenuData.ItemName(stored.Type)}";
            return player.Held.IsPlate && player.Held.CanAddToPlate(stored) ? $"[E] Put {MenuData.ItemName(stored.Type)} on your plate" : "Your hands are full";
        }
        if (!player.IsHolding) return $"{displayName} needs: {MenuData.ItemName(input)}";
        return player.Held.Type == input ? $"[E] Put {MenuData.ItemName(input)} in" : $"{displayName} needs: {MenuData.ItemName(input)}";
    }

    public override void Grab(PlayerInteraction player)
    {
        if (cooking) return;

        if (stored != null)
        {
            if (player.IsHolding)
            {
                // Holding a plate: the finished item goes straight onto it
                if (player.Held.IsPlate && player.Held.CanAddToPlate(stored))
                {
                    player.Held.AddToPlate(stored);
                    stored = null;
                    view.Hide();
                    player.RefreshHeld();
                    return;
                }
                Say("Your hands are full!", UIManager.BadColor);
                return;
            }
            player.SetHeld(stored);
            stored = null;
            view.Hide();
            return;
        }

        if (!player.IsHolding) return;
        if (player.Held.Type != input)
        {
            Say($"The {displayName} needs {MenuData.ItemName(input)}.", UIManager.BadColor);
            return;
        }

        stored = player.Held;
        player.ClearHeld();
        cooking = true;
        progress = 0f;
        view.Show(stored);
        bar.Show(true);
        bar.SetValue(0f);
    }

    public override void ResetStation()
    {
        stored = null;
        cooking = false;
        progress = 0f;
        if (view != null) view.Hide();
        if (bar != null) bar.Show(false);
    }
}
