using UnityEngine;

/// <summary>
/// Creates a plain white 1x1 unit square sprite at runtime.
/// Everything placeholder in the alpha is this sprite, tinted and scaled.
/// </summary>
public static class SpriteFactory
{
    static Sprite square;

    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                Texture2D tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.filterMode = FilterMode.Point;
                tex.Apply();
                // 1 pixel per unit => the sprite is exactly 1x1 world units.
                square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }
            return square;
        }
    }
}
