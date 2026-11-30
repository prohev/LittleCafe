using System.IO;
using TMPro;
using UnityEngine.TextCore.LowLevel;
using UnityEngine;

/// <summary>
/// The cozy look in one place: a warm paper / cocoa / terracotta palette, plus the font.
///
/// Font: put ComicRelief-Bold.ttf in Assets/Resources/Fonts/ (rounded and friendly, OFL licence). The game turns it
/// into a TextMeshPro font at runtime (works in WebGL). To use another font, drop a .ttf there and change
/// FontFileName below. If it is missing, it falls back to Resources/CafeFont.asset, then the default TMP font.
/// </summary>
public static class CafeTheme
{
    // Paper and wood
    public static readonly Color Cream = new Color32(255, 248, 235, 255);
    public static readonly Color Paper = new Color32(255, 243, 222, 255);
    public static readonly Color PaperDeep = new Color32(240, 220, 190, 255);
    public static readonly Color Border = new Color32(201, 150, 106, 255);
    public static readonly Color Backdrop = new Color32(62, 42, 38, 255);
    public static readonly Color Dim = new Color(0.24f, 0.14f, 0.1f, 0.6f);

    // Text
    public static readonly Color Cocoa = new Color32(90, 58, 43, 255);
    public static readonly Color CocoaSoft = new Color32(150, 114, 92, 255);

    // Accents
    public static readonly Color Terracotta = new Color32(214, 125, 95, 255);
    public static readonly Color TerracottaDark = new Color32(168, 88, 64, 255);
    public static readonly Color TerracottaText = new Color32(200, 105, 74, 255);
    public static readonly Color Butter = new Color32(246, 205, 120, 255);
    public static readonly Color ButterDark = new Color32(208, 160, 70, 255);
    public static readonly Color Sage = new Color32(163, 190, 140, 255);
    public static readonly Color SageDark = new Color32(78, 128, 74, 255);
    public static readonly Color Berry = new Color32(184, 80, 70, 255);

    public const string FontFileName = "ComicRelief-Bold.ttf";

    // Comic Relief is bigger and taller than the default font, so every text is shrunk a bit and its
    // lines are packed closer. Raise FontScale if the text feels too small, lower it if it still overflows.
    public const float FontScale = 0.8f;
    public const float LineSpacingAdjust = -18f;

    static TMP_FontAsset font;
    static bool tried;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        font = null;
        tried = false;
    }

    /// <summary>Gives a text the café font (if you added one). Safe to call on any TMP text.</summary>
    public static void Style(TMP_Text text)
    {
        if (text == null) return;
        if (!tried)
        {
            tried = true;
            font = LoadFontFromStreamingAssets();
            if (font == null) font = Resources.Load<TMP_FontAsset>("CafeFont");
        }
        if (font == null) return;
        text.font = font;
        text.fontSize *= FontScale;       // call Style once per text, right after setting fontSize
        text.lineSpacing = LineSpacingAdjust;
    }

    static TMP_FontAsset LoadFontFromStreamingAssets()
    {
        try
        {
            // Best for WebGL: a normal Unity font imported at Assets/Resources/Fonts/ComicRelief-Bold.ttf
            Font source = Resources.Load<Font>("Fonts/" + System.IO.Path.GetFileNameWithoutExtension(FontFileName));
#if !UNITY_WEBGL
            if (source == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, "Fonts", FontFileName);
                if (File.Exists(path)) source = new Font(path);
            }
#endif
            if (source == null)
            {
                Debug.LogWarning("Little Café: font not found (Assets/Resources/Fonts/" + FontFileName + "), using the default font");
                return null;
            }
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, 72, 6, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            if (asset != null) asset.name = "CafeFontRuntime";
            return asset;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Little Café: could not load the font, using the default. " + e.Message);
            return null;
        }
    }
}
