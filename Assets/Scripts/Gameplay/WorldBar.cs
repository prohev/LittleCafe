using UnityEngine;

/// <summary>
/// A small progress bar drawn in the world (patience, cooking, chopping, washing).
/// Fields are [SerializeField] so cloned customers keep their bar.
/// </summary>
public class WorldBar : MonoBehaviour
{
    [SerializeField] Transform fill;
    [SerializeField] SpriteRenderer fillRenderer;
    [SerializeField] float width = 1f;
    [SerializeField] float height = 0.15f;

    /// <summary>localPos = (x, y on the floor, HEIGHT above the floor). The bar faces the camera.</summary>
    public static WorldBar Create(Transform parent, Vector3 localPos, float width, float height, int order)
    {
        GameObject root = new GameObject("Bar");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(localPos.x, localPos.y, -localPos.z);
        Billboard.Add(root);
        WorldBar bar = root.AddComponent<WorldBar>();
        bar.width = width;
        bar.height = height;
        root.AddComponent<PopIn>();

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(root.transform, false);
        bg.transform.localScale = new Vector3(width + 0.06f, height + 0.06f, 1f);
        SpriteRenderer bgRenderer = bg.AddComponent<SpriteRenderer>();
        bgRenderer.sprite = SpriteFactory.Square;
        bgRenderer.color = new Color(0.3f, 0.2f, 0.16f);
        bgRenderer.sortingOrder = order;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(root.transform, false);
        bar.fill = fillObj.transform;
        bar.fillRenderer = fillObj.AddComponent<SpriteRenderer>();
        bar.fillRenderer.sprite = SpriteFactory.Square;
        bar.fillRenderer.sortingOrder = order + 1;

        bar.SetValue(0f);
        root.SetActive(false);
        return bar;
    }

    public void SetValue(float value)
    {
        SetValue(value, new Color(0.35f, 0.8f, 1f));
    }

    public void SetValue(float value, Color color)
    {
        value = Mathf.Clamp01(value);
        fill.localScale = new Vector3(Mathf.Max(0.001f, width * value), height, 1f);
        fill.localPosition = new Vector3(-width * 0.5f + width * value * 0.5f, 0f, 0f);
        fillRenderer.color = color;
    }

    public void Show(bool visible)
    {
        gameObject.SetActive(visible);
    }
}
