using UnityEngine;

/// <summary>
/// The part of the café the player may rearrange during prep: a block of tiles in the top-right corner.
/// Tile centers sit on .5 coordinates (for example -1.5, 0.5, 3.5).
/// </summary>
public static class KitchenLayout
{
    public const float MinX = -1.5f;
    public const float MaxX = 5.5f;
    public const float MinY = 0.5f;
    public const float MaxY = 3.5f;

    /// <summary>The center of the tile that contains this world position.</summary>
    public static Vector2 TileCenter(Vector2 position)
    {
        return new Vector2(Mathf.Floor(position.x) + 0.5f, Mathf.Floor(position.y) + 0.5f);
    }

    public static bool Contains(Vector2 tile)
    {
        return tile.x >= MinX - 0.01f && tile.x <= MaxX + 0.01f && tile.y >= MinY - 0.01f && tile.y <= MaxY + 0.01f;
    }

    /// <summary>True when the tile is inside the kitchen and nothing solid (except the player) is on it.</summary>
    public static bool CanPlace(Vector2 tile)
    {
        if (!Contains(tile)) return false;
        Collider2D[] hits = Physics2D.OverlapBoxAll(tile, new Vector2(0.8f, 0.8f), 0f);
        foreach (Collider2D hit in hits)
        {
            if (hit.GetComponent<PlayerInteraction>() != null) continue; // the player just gets nudged aside
            return false;
        }
        return true;
    }
}
