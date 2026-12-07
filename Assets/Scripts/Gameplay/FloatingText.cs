using TMPro;
using UnityEngine;

/// <summary>
/// A short text that floats up and fades out in the world, like "+$7" when a customer pays.
/// </summary>
public class FloatingText : MonoBehaviour
{
    const float Life = 1.4f;

    TextMeshPro label;
    Color color;
    Vector3 start;
    float age;

    public static void Spawn(Vector3 position, string message, Color color, float fontSize = 5f)
    {
        GameObject go = new GameObject("Floating Text");
        go.transform.position = position;

        TextMeshPro t = go.AddComponent<TextMeshPro>();
        t.text = message;
        t.fontSize = fontSize;
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(60, 36, 28, 255);
        t.sortingOrder = 50;
        CafeTheme.Style(t);
        t.rectTransform.sizeDelta = new Vector2(4f, 1f);

        Billboard.Add(go);
        FloatingText f = go.AddComponent<FloatingText>();
        f.label = t;
        f.color = color;
        f.start = position;
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = age / Life;
        transform.position = start + Vector3.back * (k * 1.1f); // back = up in this 3D layout

        Color c = color;
        c.a = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
        label.color = c;

        if (age >= Life) Destroy(gameObject);
    }
}
