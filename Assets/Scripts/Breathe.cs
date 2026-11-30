using UnityEngine;

/// <summary>Makes a sprite's opacity slowly pulse, like drifting sunlight or a warm lamp.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Breathe : MonoBehaviour
{
    public float amount = 0.2f;
    public float speed = 0.7f;

    SpriteRenderer sr;
    float phase;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        phase = Random.value * 6.28f;
    }

    void Update()
    {
        Color c = sr.color;
        c.a = Mathf.Clamp01(1f + amount * Mathf.Sin(Time.time * speed + phase));
        sr.color = c;
    }
}
