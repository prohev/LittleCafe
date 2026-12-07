using UnityEngine;

/// <summary>
/// A little "pop": every time this object is switched on it springs up from small to full size.
/// Used for speech bubbles and progress bars.
/// </summary>
public class PopIn : MonoBehaviour
{
    const float Duration = 0.22f;
    const float StartScale = 0.4f;

    Vector3 baseScale = Vector3.one;
    float time = 1f;
    bool ready;

    void Awake()
    {
        baseScale = transform.localScale;
        ready = true;
    }

    void OnEnable()
    {
        if (!ready) return;
        time = 0f;
        transform.localScale = baseScale * StartScale;
    }

    void Update()
    {
        if (time >= 1f) return;
        time += Time.deltaTime / Duration;
        float k = Mathf.Clamp01(time);
        float eased = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f); // ease-out-back
        transform.localScale = baseScale * Mathf.LerpUnclamped(StartScale, 1f, eased);
        if (k >= 1f) transform.localScale = baseScale;
    }
}
