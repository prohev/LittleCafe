using UnityEngine;

/// <summary>Every few seconds a little "z" floats up from a sleeping cat.</summary>
public class SleepyZ : MonoBehaviour
{
    float timer = 2f;

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.IsPaused) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(2.5f, 4f);
        FloatingText.Spawn(transform.position + new Vector3(0.25f, 0.45f, 0f), "z", CafeTheme.Cream, 3.5f);
    }
}
