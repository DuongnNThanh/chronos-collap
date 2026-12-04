using UnityEngine;

/// <summary>
/// Sợi chỉ đỏ trong thế giới 2D: một chuỗi đoạn thẳng nhỏ (SpriteRenderer) nối từ A đến B theo đường cong võng xuống (sag).
/// Dùng SpriteRenderer thay cho LineRenderer để không cần material/shader riêng (không bị mất trong bản build).
/// </summary>
public class RedThread : MonoBehaviour
{
    public int segments = 22;
    public float thickness = 0.055f;
    public Color color = new Color(0.62f, 0.10f, 0.11f, 1f);
    public int sortingOrder = 6;

    private static Sprite pixel;
    private SpriteRenderer[] segs;
    private float alpha = 1f;

    private static Sprite Pixel()
    {
        if (pixel != null) return pixel;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);   // rộng đúng 1 đơn vị, gốc ở mép trái giữa
        pixel.hideFlags = HideFlags.HideAndDontSave;
        return pixel;
    }

    private void EnsureBuilt()
    {
        if (segs != null) return;
        segs = new SpriteRenderer[Mathf.Max(2, segments)];
        for (int i = 0; i < segs.Length; i++)
        {
            var go = new GameObject("seg_" + i);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel();
            sr.sortingOrder = sortingOrder;
            sr.color = color;
            segs[i] = sr;
        }
    }

    /// <summary>Đặt hai đầu (toạ độ world). sag = độ võng xuống ở giữa sợi (đơn vị world).</summary>
    public void SetEnds(Vector3 a, Vector3 b, float sag)
    {
        EnsureBuilt();
        gameObject.SetActive(true);
        Vector3 prev = a;
        for (int i = 0; i < segs.Length; i++)
        {
            float t1 = (i + 1) / (float)segs.Length;
            Vector3 p = Vector3.Lerp(a, b, t1);
            p.y -= sag * 4f * t1 * (1f - t1);
            Vector3 d = p - prev;
            float len = d.magnitude;
            var tr = segs[i].transform;
            tr.position = prev;
            tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            tr.localScale = new Vector3(len * 1.06f + 0.002f, thickness, 1f);       // chồng nhẹ để không hở giữa các đoạn
            prev = p;
        }
    }

    public void SetAlpha(float a)
    {
        EnsureBuilt();
        alpha = Mathf.Clamp01(a);
        Color c = color; c.a = alpha;
        foreach (var s in segs) s.color = c;
    }

    public void Hide() { gameObject.SetActive(false); }
}
