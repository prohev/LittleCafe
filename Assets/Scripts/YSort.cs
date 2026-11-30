using UnityEngine;

/// <summary>
/// Depth sorting for a top-down view: things lower on the screen draw in front of things higher up.
/// So you walk BEHIND a counter when you are above it, and IN FRONT of it when you are below it.
/// Put this on a SpriteRenderer object. Moving things (player, customers) set dynamic = true.
/// The orders used here (-1300 to -700) sit above the floor and below text, bubbles and held items.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    public const int BaseOrder = -1000;
    const float StepsPerUnit = 50f;

    public bool dynamic;
    public int offset;   // use -1 to sit just behind something at the same height (e.g. a chair behind its customer)

    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        Apply();
    }

    void Start()
    {
        Apply();
        if (!dynamic) enabled = false; // static things only need sorting once
    }

    void LateUpdate()
    {
        if (dynamic) Apply();
    }

    /// <summary>Draw above everything while this object is being carried.</summary>
    public void Carry(int order)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        enabled = false;
        sr.sortingOrder = order;
    }

    /// <summary>Re-sort after being moved.</summary>
    public void Release()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        Apply();
    }

    void Apply()
    {
        if (sr != null)
            sr.sortingOrder = BaseOrder - Mathf.RoundToInt(transform.position.y * StepsPerUnit) + offset;
    }
}
