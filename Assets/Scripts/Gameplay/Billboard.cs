using UnityEngine;

/// <summary>
/// Keeps a flat sprite or text facing the camera, so bars, bubbles and icons stay readable
/// even though the camera looks down at an angle.
/// </summary>
public class Billboard : MonoBehaviour
{
    /// <summary>
    /// Bubbles, bars, icons and text live on this layer. They are drawn by a second camera at full screen
    /// resolution (so text stays sharp) on top of the chunky low-res 3D world. See LowResView.
    /// </summary>
    public const int UiLayer = 30;

    static Transform cam;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cam = null;
    }

    void Start()
    {
        SetLayer(gameObject); // also catches children that were added after this component
    }

    static void SetLayer(GameObject go)
    {
        go.layer = UiLayer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject);
    }

    void LateUpdate()
    {
        if (cam == null)
        {
            Camera main = Camera.main;
            if (main == null) return;
            cam = main.transform;
        }
        transform.rotation = cam.rotation;
    }

    /// <summary>Adds a Billboard and snaps it to the camera right away (before the first LateUpdate).</summary>
    public static Billboard Add(GameObject go)
    {
        Billboard b = go.GetComponent<Billboard>();
        if (b == null) b = go.AddComponent<Billboard>();
        go.layer = UiLayer;
        return b;
    }
}
