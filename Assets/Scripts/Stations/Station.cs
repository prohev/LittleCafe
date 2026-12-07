using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for everything the player can interact with (crates, counters,
/// appliances, tables...). The object needs a Collider2D (the game logic runs on the flat floor).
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

    /// <summary>How tall the station is (items, bars and puffs appear above this height). Set by CafeBootstrap before Awake.</summary>
    public float topHeight = 0.9f;

    Vector3 homePosition;
    Transform homeParent;
    float rotation;       // turned around the vertical axis, in degrees (0 = front faces the camera / south)
    float homeRotation;

    GameObject highlight;
    SpriteRenderer highlightRenderer;
    Renderer[] glowRenderers;
    MaterialPropertyBlock glowBlock;
    static readonly int GlowId = Shader.PropertyToID("_Glow");

    protected virtual void Awake()
    {
        homePosition = transform.position;
        homeParent = transform.parent;
        All.Add(this);

        // Yellow glow ring on the floor around the station, plus the station itself glows (see SetHighlighted).
        highlight = new GameObject("Highlight");
        highlight.transform.SetParent(transform, false);
        highlight.transform.localPosition = new Vector3(0f, 0f, -0.03f);
        highlight.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
        SpriteRenderer sr = highlight.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Square;
        sr.color = new Color(1f, 0.95f, 0.35f, 0.6f);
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
        transform.localPosition = new Vector3(0f, 0f, -1.45f);
        transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
    }

    /// <summary>Turns the station a quarter turn (Q while carrying it in prep).</summary>
    public void RotateStep()
    {
        rotation = Mathf.Repeat(rotation + 90f, 360f);
        transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
    }

    /// <summary>Sets the starting direction: 0 = faces south (the camera), 90 = east, 180 = north, 270 = west.</summary>
    public void SetHomeRotation(float degrees)
    {
        rotation = Mathf.Repeat(degrees, 360f);
        homeRotation = rotation;
        transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
    }

    /// <summary>Sets the station down on a tile (the tile center).</summary>
    public void PutDown(Vector2 tile)
    {
        IsCarried = false;
        transform.SetParent(homeParent, false);
        transform.position = new Vector3(tile.x, tile.y, 0f);
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = true;
    }

    /// <summary>Puts every movable station back where it started (used when a new game starts).</summary>
    public static void ResetLayoutAll()
    {
        foreach (Station s in All)
        {
            if (!s.movable) continue;
            s.rotation = s.homeRotation;
            if (s.IsCarried || (Vector2)s.transform.position != (Vector2)s.homePosition || !Mathf.Approximately(s.transform.localEulerAngles.z, s.homeRotation))
                s.PutDown(s.homePosition);
        }
    }

    public void SetHighlighted(bool on)
    {
        if (highlight != null) highlight.SetActive(on);
        if (!on) SetGlow(0f);
    }

    void SetGlow(float amount)
    {
        if (glowRenderers == null)
        {
            // every box of the station model (not the flat highlight ring)
            System.Collections.Generic.List<Renderer> list = new System.Collections.Generic.List<Renderer>();
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
                if (r.GetComponent<TMPro.TMP_Text>() == null) list.Add(r); // skip the text meshes
            glowRenderers = list.ToArray();
            glowBlock = new MaterialPropertyBlock();
        }
        glowBlock.SetFloat(GlowId, amount);
        foreach (Renderer r in glowRenderers)
            if (r != null) r.SetPropertyBlock(glowBlock);
    }

    /// <summary>Makes the yellow outline gently pulse. Called every frame by the player while facing this station.</summary>
    public void PulseHighlight(float time)
    {
        if (highlight == null || !highlight.activeSelf) return;
        float p = 0.5f + 0.5f * Mathf.Sin(time * 6f);
        float scale = 1.35f + 0.1f * p;
        highlight.transform.localScale = new Vector3(scale, scale, 1f);
        highlightRenderer.color = new Color(1f, 0.9f, 0.3f, 0.45f + 0.35f * p);
        SetGlow(0.1f + 0.14f * p);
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
