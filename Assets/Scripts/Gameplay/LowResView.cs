using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The low-res look: the 3D world is drawn into a small texture (default 360 pixels tall) and that texture
/// is stretched over the screen with point filtering, so you see big chunky pixels. The menus and HUD are
/// drawn on top at full sharpness. Put this on the world camera (CafeBootstrap does it).
/// Lower renderHeight = chunkier. 270 is very chunky, 360 matches the 32-pixel sprites, 540 is crisp.
/// </summary>
[RequireComponent(typeof(Camera))]
public class LowResView : MonoBehaviour
{
    public int renderHeight = 360;

    Camera cam;
    Camera uiCam;
    RenderTexture rt;
    RenderTexture uiRt;
    RawImage image;
    RawImage uiImage;
    int lastWidth, lastHeight;

    void Awake()
    {
        cam = GetComponent<Camera>();

        GameObject canvasObj = new GameObject("World View Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100; // behind the HUD canvas

        GameObject imageObj = new GameObject("World View", typeof(RectTransform));
        imageObj.transform.SetParent(canvasObj.transform, false);
        RectTransform rect = imageObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        image = imageObj.AddComponent<RawImage>();
        image.raycastTarget = false;

        // Sharp layer: bubbles, bars, icons and text are drawn by a second camera at full resolution
        // (with a see-through background) and shown above the pixelated world.
        cam.cullingMask &= ~(1 << Billboard.UiLayer);
        GameObject uiCamObj = new GameObject("World UI Camera");
        uiCamObj.transform.SetParent(transform, false);
        uiCam = uiCamObj.AddComponent<Camera>();
        uiCam.CopyFrom(cam);
        uiCam.cullingMask = 1 << Billboard.UiLayer;
        uiCam.clearFlags = CameraClearFlags.SolidColor;
        uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        uiCam.depth = cam.depth + 1f;
        uiCam.allowMSAA = false;

        GameObject uiCanvasObj = new GameObject("World UI Canvas");
        Canvas uiCanvas = uiCanvasObj.AddComponent<Canvas>();
        uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        uiCanvas.sortingOrder = -90; // above the pixelated world, below the HUD
        GameObject uiImageObj = new GameObject("World UI", typeof(RectTransform));
        uiImageObj.transform.SetParent(uiCanvasObj.transform, false);
        RectTransform uiRect = uiImageObj.GetComponent<RectTransform>();
        uiRect.anchorMin = Vector2.zero;
        uiRect.anchorMax = Vector2.one;
        uiRect.offsetMin = Vector2.zero;
        uiRect.offsetMax = Vector2.zero;
        uiImage = uiImageObj.AddComponent<RawImage>();
        uiImage.raycastTarget = false;

        // The world camera draws into a texture, so no camera draws to the screen itself and Unity would print
        // "No cameras rendering". This empty camera only paints the background colour; the HUD canvases draw on top.
        GameObject screenCam = new GameObject("Screen Camera");
        screenCam.transform.SetParent(transform, false);
        Camera sc = screenCam.AddComponent<Camera>();
        sc.cullingMask = 0;
        sc.clearFlags = CameraClearFlags.SolidColor;
        sc.backgroundColor = cam.backgroundColor;
        sc.depth = cam.depth - 10f;
        sc.orthographic = true;

        Apply();
    }

    void LateUpdate()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight) Apply();
    }

    void Apply()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        int h = Mathf.Max(64, renderHeight);
        int w = Mathf.Max(64, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));

        // both cameras use the screen's shape so the sharp layer lines up exactly with the pixelated world
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        cam.ResetAspect();
        cam.aspect = aspect;
        uiCam.aspect = aspect;

        int uw = Mathf.Min(Screen.width, 1920);
        int uh = Mathf.Max(64, Mathf.RoundToInt(uw / aspect));
        RenderTexture oldUi = uiRt;
        uiRt = new RenderTexture(uw, uh, 24, RenderTextureFormat.ARGB32);
        uiRt.filterMode = FilterMode.Bilinear;
        uiRt.antiAliasing = 1;
        uiRt.name = "World UI";
        uiCam.targetTexture = uiRt;
        uiImage.texture = uiRt;
        if (oldUi != null) oldUi.Release();

        RenderTexture old = rt;
        rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Point;
        rt.antiAliasing = 1;
        rt.name = "Low Res World";
        cam.targetTexture = rt;
        image.texture = rt;
        if (old != null) old.Release();
    }

    void OnDestroy()
    {
        if (cam != null) cam.targetTexture = null;
        if (uiCam != null) uiCam.targetTexture = null;
        if (rt != null) rt.Release();
        if (uiRt != null) uiRt.Release();
    }
}
