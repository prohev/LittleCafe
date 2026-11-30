using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for everything the player can interact with (crates, counters,
/// appliances, tables...). The object needs a Collider2D.
/// </summary>
public abstract class Station : MonoBehaviour
{
    public static readonly List<Station> All = new List<Station>();

    public string displayName = "Station";

    /// <summary>Can the player use this during the prep phase (before the day starts)?</summary>
    public virtual bool UsableInPrep { get { return false; } }

    /// <summary>Can the player use this while the café is open?</summary>
    public virtual bool UsableInDay { get { return true; } }

    /// <summary>Can the player pick this up and move it during prep? (kitchen stations only)</summary>
    public bool movable;
    public bool IsCarried { get; private set; }

    Vector3 homePosition;
    Transform homeParent;

    GameObject highlight;
    SpriteRenderer highlightRenderer;

    protected virtual void Awake()
    {
        homePosition = transform.position;
        homeParent = transform.parent;
        All.Add(this);

        // Yellow outline that shows which station the player is facing.
        highlight = new GameObject("Highlight");
        highlight.transform.SetParent(transform, false);
        highlight.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
        SpriteRenderer sr = highlight.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Square;
        sr.color = new Color(1f, 0.95f, 0.35f, 0.95f);
        sr.sortingOrder = -1;
        highlight.AddComponent<YSort>().offset = -1; // sorts just behind its station
        highlightRenderer = sr;
        highlight.SetActive(false);
    }

    protected virtual void OnDestroy()
    {
        All.Remove(this);
    }

    /// <summary>Lifts the station up so the player carries it above their head.</summary>
    public void PickUp(Transform holder)
    {
        IsCarried = true;
        SetHighlighted(false);
        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = false;
        transform.SetParent(holder, false);
        transform.localPosition = new Vector3(0f, 1.05f, 0f);
        transform.localScale = new Vector3(0.7f, 0.7f, 1f);
        YSort sort = GetComponent<YSort>();
        if (sort != null) sort.Carry(14);
    }

    /// <summary>Sets the station down on a tile (the tile center).</summary>
    public void PutDown(Vector2 tile)
    {
        IsCarried = false;
        transform.SetParent(homeParent, false);
        transform.position = new Vector3(tile.x, tile.y, 0f);
        transform.localScale = Vector3.one;
        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = true;
        foreach (YSort sort in GetComponentsInChildren<YSort>(true)) sort.Release();
    }

    /// <summary>Puts every movable station back where it started (used when a new game starts).</summary>
    public static void ResetLayoutAll()
    {
        foreach (Station s in All)
        {
            if (!s.movable) continue;
            if (s.IsCarried || (Vector2)s.transform.position != (Vector2)s.homePosition)
                s.PutDown(s.homePosition);
        }
    }

    public void SetHighlighted(bool on)
    {
        if (highlight != null) highlight.SetActive(on);
    }

    /// <summary>Makes the yellow outline gently pulse. Called every frame by the player while facing this station.</summary>
    public void PulseHighlight(float time)
    {
        if (highlight == null || !highlight.activeSelf) return;
        float p = 0.5f + 0.5f * Mathf.Sin(time * 6f);
        float scale = 1.16f + 0.08f * p;
        highlight.transform.localScale = new Vector3(scale, scale, 1f);
        highlightRenderer.color = new Color(1f, 0.9f, 0.3f, 0.6f + 0.35f * p);
    }

    /// <summary>Text shown at the bottom of the screen while the player faces this station.</summary>
    public virtual string GetPrompt(PlayerInteraction player) { return displayName; }

    /// <summary>E key: grab, place or serve.</summary>
    public virtual void Grab(PlayerInteraction player) { }

    /// <summary>F key, called every frame while it is held (chopping, washing).</summary>
    public virtual void Work(PlayerInteraction player) { }

    /// <summary>Called at the start of every day and when returning to the menu.</summary>
    public virtual void ResetStation() { }

    protected static void Say(string text, Color color)
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowMessage(text, color);
    }
}
