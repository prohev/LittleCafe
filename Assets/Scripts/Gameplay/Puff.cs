using UnityEngine;

/// <summary>A little puff of steam (or a soap bubble) that rises and fades away, then removes itself.</summary>
public class Puff : MonoBehaviour
{
    const float Life = 1.1f;

    SpriteRenderer sr;
    Color tint;
    Vector3 start;
    float drift;
    float age;

    public static void Spawn(Vector3 position, Color tint)
    {
        Sprite sprite = SpriteLibrary.Get("puff");
        if (sprite == null) return; // no art, no puffs

        GameObject go = new GameObject("Puff");
        go.transform.position = position;
        Puff p = go.AddComponent<Puff>();
        Billboard.Add(go);
        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sprite = sprite;
        p.sr.sortingOrder = 20;
        p.tint = tint;
        p.start = position;
        p.drift = Random.Range(-0.25f, 0.25f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / Life;
        if (t >= 1f) { Destroy(gameObject); return; }

        transform.position = start + new Vector3(drift * t, 0f, -0.8f * t); // z is height
        transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.3f, t);
        Color c = tint;
        c.a = tint.a * (1f - t);
        sr.color = c;
    }
}
