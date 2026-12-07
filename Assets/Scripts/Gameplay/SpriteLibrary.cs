using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Loads PNG sprites at runtime (no import settings needed) from Assets/StreamingAssets/Sprites/,
/// which works both in the editor and in builds.
/// World sprites are 32x32 pixels = 1 world unit. If a file is missing the game falls back
/// to a plain colored square, so you can replace or delete art freely.
/// </summary>
public static class SpriteLibrary
{
    public const float PixelsPerUnit = 32f;

    /// <summary>Corner size (in sprite pixels) kept sharp when slicing popup_bubble and ui_panel.</summary>
    public const int SliceBorder = 12;

    /// <summary>For UI sprites: each sprite pixel becomes 2.5 canvas pixels (canvas reference PPU is 100).</summary>
    public const float UIPixelsPerUnit = 100f / 2.5f;

    static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static readonly HashSet<string> missing = new HashSet<string>();
    static bool warned;
    static bool preloaded;

    // WebGL cannot list a folder, so every sprite file name is listed here. Add new sprite names to this list.
    static readonly string[] AllNames =
    {
        "bell_desk",
        "bin",
        "bread",
        "cat_bed",
        "chair",
        "cheese",
        "chop_board",
        "clock",
        "coffee",
        "coffee_machine",
        "counter",
        "crate_bread",
        "crate_cheese",
        "crate_cups",
        "crate_dough",
        "cup",
        "customer_1",
        "customer_2",
        "customer_3",
        "customer_4",
        "dirtyplate",
        "dirtyplate_stack",
        "dish_muffin",
        "dish_sandwich",
        "dough",
        "floor_dining_a",
        "floor_dining_b",
        "floor_kitchen_a",
        "floor_kitchen_b",
        "frame_a",
        "frame_b",
        "glow",
        "mat",
        "menu_board",
        "muffin",
        "oven",
        "plant",
        "plant_b",
        "plate",
        "plate_slicedcheese",
        "plate_stack",
        "plate_toastedbread",
        "player_down",
        "player_left",
        "player_right",
        "player_up",
        "popup_bubble",
        "popup_tail",
        "puff",
        "rug",
        "runner",
        "shelf",
        "shop_desk",
        "sink",
        "slicedcheese",
        "sunbeam",
        "table",
        "toastedbread",
        "toaster",
        "ui_panel",
        "wall",
        "window"
    };

    /// <summary>
    /// Downloads every sprite before the game is built. Needed for WebGL (files there are fetched over HTTP,
    /// File.ReadAllBytes does not work) and fine everywhere else. CafeBootstrap waits for this.
    /// </summary>
    public static IEnumerator Preload()
    {
        List<UnityWebRequest> requests = new List<UnityWebRequest>();
        List<string> keys = new List<string>();
        foreach (string n in AllNames)
        {
            if (textures.ContainsKey(n)) continue;
            string url = Path.Combine(Application.streamingAssetsPath, "Sprites", n + ".png");
            if (!url.Contains("://")) url = "file://" + url;
            UnityWebRequest req = UnityWebRequestTexture.GetTexture(url);
            req.SendWebRequest();
            requests.Add(req);
            keys.Add(n);
        }
        for (int i = 0; i < requests.Count; i++)
        {
            while (!requests[i].isDone) yield return null;
            if (requests[i].result == UnityWebRequest.Result.Success)
            {
                Texture2D tex = DownloadHandlerTexture.GetContent(requests[i]);
                tex.name = keys[i];
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                textures[keys[i]] = tex;
            }
            else
            {
                missing.Add(keys[i]);
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("SpriteLibrary: could not load '" + keys[i] + "': " + requests[i].error);
                }
            }
            requests[i].Dispose();
        }
        preloaded = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        textures.Clear();
        sprites.Clear();
        missing.Clear();
        warned = false;
    }

    public static bool Has(string name)
    {
        return Get(name) != null;
    }

    /// <summary>A normal sprite (32 pixels per unit).</summary>
    public static Sprite Get(string name)
    {
        return Create(name, 0, PixelsPerUnit);
    }

    /// <summary>
    /// A 9-sliced sprite: the corners (border pixels) stay sharp while the middle stretches.
    /// Used for the speech bubble and the UI panels.
    /// </summary>
    public static Sprite GetSliced(string name, int borderPixels, float pixelsPerUnit)
    {
        return Create(name, borderPixels, pixelsPerUnit);
    }

    static Sprite Create(string name, int border, float ppu)
    {
        if (string.IsNullOrEmpty(name)) return null;

        string key = name + "#" + border + "#" + ppu;
        Sprite sprite;
        if (sprites.TryGetValue(key, out sprite) && sprite != null) return sprite;

        Texture2D tex = LoadTexture(name);
        if (tex == null) return null;

        sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0,
                               SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.name = name;
        sprites[key] = sprite;
        return sprite;
    }

    static Texture2D LoadTexture(string name)
    {
        Texture2D tex;
        if (textures.TryGetValue(name, out tex) && tex != null) return tex;
        if (missing.Contains(name)) return null;
        if (preloaded) { missing.Add(name); return null; } // not in the list / failed to download

        string path = Path.Combine(Application.streamingAssetsPath, "Sprites", name + ".png");
        if (!File.Exists(path))
        {
            missing.Add(name);
            if (!warned)
            {
                warned = true;
                Debug.LogWarning("SpriteLibrary: sprite '" + name + "' not found at " + path +
                                 ". Placeholder shapes will be used for missing sprites.");
            }
            return null;
        }

        tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        if (!tex.LoadImage(File.ReadAllBytes(path)))
        {
            missing.Add(name);
            Debug.LogWarning("SpriteLibrary: could not read " + path);
            return null;
        }
        tex.filterMode = FilterMode.Point;
        tex.name = name;
        textures[name] = tex;
        return tex;
    }

    /// <summary>
    /// Puts the named sprite on the renderer (tinted white). If it does not exist the renderer
    /// gets the colored placeholder square instead. Returns true when real art was used.
    /// </summary>
    public static bool Apply(SpriteRenderer renderer, string name, Color fallbackColor)
    {
        Sprite sprite = Get(name);
        if (sprite != null)
        {
            renderer.sprite = sprite;
            renderer.color = Color.white;
            return true;
        }
        renderer.sprite = SpriteFactory.Square;
        renderer.color = fallbackColor;
        return false;
    }
}
