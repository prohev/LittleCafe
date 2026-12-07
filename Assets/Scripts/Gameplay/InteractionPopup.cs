using TMPro;
using UnityEngine;

/// <summary>
/// The little speech bubble that floats above the station you are facing and tells you what E will do.
/// Built by CafeBootstrap; PlayerInteraction calls Show() every frame and Hide() when nothing is targeted.
/// </summary>
public class InteractionPopup : MonoBehaviour
{
    public SpriteRenderer background;
    public SpriteRenderer tail;
    public TextMeshPro text;
    public bool slicedBackground;   // true when the 9-sliced bubble sprite is available
    public float tailOffset = 0.4375f;

    const float MaxTextWidth = 4.6f;
    const string KeyStyleStart = "<b><color=#D2531F>";
    const string KeyStyleEnd = "</color></b>";

    Station current;
    string currentPrompt;
    Vector2 size = new Vector2(2f, 1f);

    public void Show(Station station, string prompt)
    {
        if (station == null) { Hide(); return; }

        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (station != current || prompt != currentPrompt)
        {
            current = station;
            currentPrompt = prompt;
            Rebuild();
        }
        Position();
    }

    public void Hide()
    {
        current = null;
        currentPrompt = null;
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    void Rebuild()
    {
        string body = currentPrompt
            .Replace("[E]", KeyStyleStart + "[E]" + KeyStyleEnd)
            .Replace("[Hold F]", KeyStyleStart + "[Hold F]" + KeyStyleEnd)
            .Replace("[F]", KeyStyleStart + "[F]" + KeyStyleEnd)
            .Replace("[R]", KeyStyleStart + "[R]" + KeyStyleEnd);

        // Small station name above the prompt (skipped when the prompt already is the name)
        string title = current.displayName;
        string content = string.IsNullOrEmpty(title) || title == currentPrompt
            ? body
            : "<size=72%><color=#8A6A4A>" + title + "</color></size>\n" + body;

        text.text = content;
        Vector2 preferred = text.GetPreferredValues(content, MaxTextWidth, 0f);
        text.rectTransform.sizeDelta = new Vector2(preferred.x + 0.2f, preferred.y + 0.05f);

        size = new Vector2(Mathf.Max(1.6f, preferred.x + 0.6f), Mathf.Max(0.85f, preferred.y + 0.4f));
        if (slicedBackground) background.size = size;
        else background.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    void Position()
    {
        Vector3 station = current.transform.position;
        float half = size.x * 0.5f;
        float bob = Mathf.Sin(Time.time * 3f) * 0.04f;

        // Keep the bubble inside the café walls, but keep the tail pointing at the station.
        float x = Mathf.Clamp(station.x, -6.6f + half, 6.6f - half);
        float height = current.topHeight + 0.65f + size.y * 0.5f + bob; // floats above the station (z is height)
        transform.position = new Vector3(x, station.y, -height);

        float tailX = Mathf.Clamp(station.x - x, -half + 0.4f, half - 0.4f);
        tail.transform.localPosition = new Vector3(tailX, -size.y * 0.5f - tailOffset, 0f);
    }
}
