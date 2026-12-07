using UnityEngine;

/// <summary>
/// Sits on the root of a model prefab (Resources/Prefabs/...) and says how tall the model is,
/// so items, bars and speech bubbles float at the right height above it.
/// </summary>
public class ModelInfo : MonoBehaviour
{
    public float topHeight = 0.9f;
}
