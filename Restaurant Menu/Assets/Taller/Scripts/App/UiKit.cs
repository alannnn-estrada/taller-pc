using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Procedural sprites for the UI (no art files): rounded rectangles, circles, soft shadows and a check mark.</summary>
public static class UiKit
{
    static Sprite rounded, circle, shadow, check, chevron;

    /// <summary>White rounded rectangle, 9-sliced. Corner radius in canvas units = 24 / Image.pixelsPerUnitMultiplier.</summary>
    public static Sprite Rounded => rounded ??= Make(64, 24, (x, y) =>
    {
        float cx = Mathf.Clamp(x, 24f, 40f), cy = Mathf.Clamp(y, 24f, 40f);
        return Mathf.Clamp01(24f - Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) + 0.5f);
    }, 24);

    public static Sprite Circle => circle ??= Make(128, 0, (x, y) =>
        Mathf.Clamp01(64f - Vector2.Distance(new Vector2(x, y), new Vector2(64f, 64f)) + 0.5f), 0);

    /// <summary>Blurred rounded rectangle for drop shadows, 9-sliced with a wide border.</summary>
    public static Sprite Shadow => shadow ??= Make(128, 56, (x, y) =>
    {
        float cx = Mathf.Clamp(x, 56f, 72f), cy = Mathf.Clamp(y, 56f, 72f);
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
        return 0.30f * (1f - Mathf.SmoothStep(0f, 56f, d));
    }, 56);

    public static Sprite Check => check ??= Make(128, 0, (x, y) =>
    {
        float a = Segment(x, y, 34, 66, 56, 40);
        float b = Segment(x, y, 56, 40, 98, 92);
        return Mathf.Clamp01(7f - Mathf.Min(a, b) + 0.5f);
    }, 0);

    /// <summary>Left-pointing chevron; flip with scale x = -1 for the right-pointing one.</summary>
    public static Sprite Chevron => chevron ??= Make(128, 0, (x, y) =>
    {
        float a = Segment(x, y, 82, 24, 44, 64);
        float b = Segment(x, y, 44, 64, 82, 104);
        return Mathf.Clamp01(7f - Mathf.Min(a, b) + 0.5f);
    }, 0);

    static float Segment(float px, float py, float ax, float ay, float bx, float by)
    {
        var p = new Vector2(px, py);
        var a = new Vector2(ax, ay);
        var ab = new Vector2(bx, by) - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    static Sprite Make(int size, int border, System.Func<float, float, float> alpha, int sliceBorder)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = new Color(1f, 1f, 1f, alpha(x + 0.5f, y + 0.5f));
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder));
    }
}

/// <summary>Shrinks a button a little while it is held.</summary>
public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    float target = 1f;

    public void OnPointerDown(PointerEventData e) => target = 0.96f;

    public void OnPointerUp(PointerEventData e) => target = 1f;

    public void OnPointerExit(PointerEventData e) => target = 1f;

    void Update()
    {
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
    }
}
