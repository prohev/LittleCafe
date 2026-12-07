using UnityEngine;

/// <summary>
/// PlateUp-style interaction: the player works with the station they are FACING.
/// E = grab / place / serve, hold F = work (chop, wash). Also stores the held item.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    public float reach = 0.6f;         // how far in front of the player we look
    public float probeRadius = 0.3f;

    [Header("Visuals (assigned by CafeBootstrap)")]
    public ItemView heldView;
    public Person person;
    public InteractionPopup popup;

    public Item Held { get; private set; }
    public bool IsHolding => Held != null;

    /// <summary>The kitchen station being carried during prep (null when not carrying one).</summary>
    public Station Carrying { get; private set; }

    Vector2 facing = Vector2.down;
    Station target;
    SpriteRenderer placeMarker;
    float bobTime;

    void Start()
    {
        RefreshHeld();
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        bool active = gm != null && gm.CanMove;
        if (!active)
        {
            SetTarget(null);
            HideMarker();
            if (popup != null) popup.Hide();
            return;
        }

        Vector2 move = InputHelper.GetMove();
        if (move.sqrMagnitude > 0.01f)
        {
            facing = Mathf.Abs(move.x) > Mathf.Abs(move.y)
                ? new Vector2(Mathf.Sign(move.x), 0f)
                : new Vector2(0f, Mathf.Sign(move.y));
        }
        // a little hop with every step, and the face turns the way you walk
        if (person != null)
        {
            if (move.sqrMagnitude > 0.01f)
            {
                bobTime += Time.deltaTime * 12f;
                person.Hop(Mathf.Abs(Mathf.Sin(bobTime)) * 0.06f);
            }
            else
            {
                bobTime = 0f;
                person.Hop(0f);
            }
            person.SetFacing(facing);
        }

        if (Carrying != null && !Carrying.IsCarried) Carrying = null; // the layout was reset

        // Prep: carrying a station around. F puts it down on the tile in front.
        if (gm.IsPrep && Carrying != null)
        {
            SetTarget(null);
            UpdateCarrying();
            return;
        }
        HideMarker();

        SetTarget(FindTarget(gm.IsPrep));

        // In prep the kitchen stations can only be moved (F), not used. The desks still work normally.
        bool layoutOnly = gm.IsPrep && target != null && !target.UsableInPrep;
        string prompt = target == null ? "" : layoutOnly ? "[F] Pick up" : target.GetPrompt(this);
        if (popup != null)
        {
            // The speech bubble above the station replaces the text at the bottom of the screen.
            // A plain station name (an empty counter, a free table) has nothing to say, so no bubble.
            if (target != null && prompt != target.displayName && prompt != "") popup.Show(target, prompt);
            else popup.Hide();
        }
        else if (UIManager.Instance != null)
        {
            UIManager.Instance.SetPrompt(prompt);
        }

        if (target == null) return;
        target.PulseHighlight(Time.time);
        if (gm.IsPrep)
        {
            if (layoutOnly && InputHelper.WorkPressed) PickUpStation(target);
            else if (!layoutOnly && InputHelper.InteractPressed) target.Grab(this);
            return;
        }
        if (InputHelper.InteractPressed) target.Grab(this);
        if (InputHelper.WorkHeld) target.Work(this);
    }

    // ---- Rearranging the kitchen (prep only)

    void PickUpStation(Station station)
    {
        SetTarget(null);
        Carrying = station;
        station.PickUp(transform);
    }

    void UpdateCarrying()
    {
        Vector2 tile = KitchenLayout.TileCenter(transform.position) + facing;
        bool ok = KitchenLayout.CanPlace(tile);
        ShowMarker(tile, ok);
        if (InputHelper.RotatePressed) Carrying.RotateStep();
        if (popup != null) popup.Show(Carrying, ok ? "[F] Put down   [R] Turn" : "No room there   [R] Turn");

        if (ok && InputHelper.WorkPressed)
        {
            Station placed = Carrying;
            Carrying = null;
            HideMarker();
            placed.PutDown(tile);
            if (popup != null) popup.Hide();
        }
    }

    /// <summary>A green / red square on the tile where the carried station would go.</summary>
    void ShowMarker(Vector2 tile, bool ok)
    {
        if (placeMarker == null)
        {
            GameObject go = new GameObject("Place Marker");
            go.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            placeMarker = go.AddComponent<SpriteRenderer>();
            placeMarker.sprite = SpriteFactory.Square; // lies flat on the floor tile
        }
        placeMarker.gameObject.SetActive(true);
        placeMarker.transform.position = new Vector3(tile.x, tile.y, -0.04f);
        placeMarker.color = ok ? new Color(0.45f, 0.85f, 0.5f, 0.5f) : new Color(0.9f, 0.4f, 0.35f, 0.5f);
    }

    void HideMarker()
    {
        if (placeMarker != null && placeMarker.gameObject.activeSelf) placeMarker.gameObject.SetActive(false);
    }

    Station FindTarget(bool prep)
    {
        Vector2 probe = (Vector2)transform.position + facing * reach;
        Collider2D[] hits = Physics2D.OverlapCircleAll(probe, probeRadius);

        Station best = null;
        float bestDistance = float.MaxValue;
        foreach (Collider2D hit in hits)
        {
            Station station = hit.GetComponent<Station>();
            if (station == null) continue;

            // Before the day: the desks work and kitchen stations can be moved.
            // During the day: everything except the desks.
            if (prep ? !(station.UsableInPrep || station.movable) : !station.UsableInDay) continue;
            if (station.IsCarried) continue;

            float distance = Vector2.Distance(probe, hit.ClosestPoint(probe));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = station;
            }
        }
        return best;
    }

    void SetTarget(Station next)
    {
        if (next == target) return;
        if (target != null) target.SetHighlighted(false);
        target = next;
        if (target != null) target.SetHighlighted(true);
        if (target == null && UIManager.Instance != null) UIManager.Instance.SetPrompt("");
    }

    public void SetHeld(Item item)
    {
        Held = item;
        if (heldView == null) return;
        if (item == null) heldView.Hide();
        else heldView.Show(item);
    }

    public void ClearHeld()
    {
        SetHeld(null);
    }

    /// <summary>Call after changing the held item's contents (for example adding to a plate).</summary>
    public void RefreshHeld()
    {
        SetHeld(Held);
    }
}
