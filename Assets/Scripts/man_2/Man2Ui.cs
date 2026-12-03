using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Tiện ích dựng giao diện bằng code cho các panel Màn 2. Toạ độ "px" = toạ độ trên ảnh 2752x1536 (gốc ở góc trên-trái),
/// khớp với các ảnh nền panel (kéo giãn kín panel).</summary>
public static class Man2Ui
{
    public const float ImgW = 2752f, ImgH = 1536f;

    public static GameObject New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    /// <summary>Đặt rt phủ đúng vùng (x0,y0,x1,y1) px của ảnh nền.</summary>
    public static void PlaceBox(RectTransform rt, Vector4 px)
    {
        rt.anchorMin = new Vector2(px.x / ImgW, 1f - px.w / ImgH);
        rt.anchorMax = new Vector2(px.z / ImgW, 1f - px.y / ImgH);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    /// <summary>Đặt rt neo tại điểm px, kích thước sizePx (tính theo px ảnh nền, đổi theo tỉ lệ panel).</summary>
    public static void PlacePoint(RectTransform rt, Vector2 px, Vector2 sizePx)
    {
        Vector2 a = new Vector2(px.x / ImgW, 1f - px.y / ImgH);
        rt.anchorMin = rt.anchorMax = a;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = sizePx * (1920f / ImgW);
    }

    /// <summary>Px ảnh nền -> toạ độ cục bộ (gốc ở giữa panel) của panel stretch.</summary>
    public static Vector2 PxToLocal(RectTransform panel, Vector2 px)
    {
        Rect r = panel.rect;
        return new Vector2((px.x / ImgW - 0.5f) * r.width, (0.5f - px.y / ImgH) * r.height);
    }

    public static float PxScale(RectTransform panel) { return panel.rect.width / ImgW; }

    public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
    {
        var go = New(name, parent);
        var img = go.AddComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = raycast;
        if (sprite != null) img.preserveAspect = true;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = New(name, parent);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private static Sprite circle;
    /// <summary>Sprite hình tròn trắng (64x64) dùng cho các nút bấm tròn.</summary>
    public static Sprite Circle()
    {
        if (circle != null) return circle;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                float a = Mathf.Clamp01((n / 2f - 1f - d) + 1f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return circle;
    }

    public static Man2Click MakeClickable(GameObject go, Action<PointerEventData> onClick)
    {
        var c = go.GetComponent<Man2Click>();
        if (c == null) c = go.AddComponent<Man2Click>();
        c.onClick = onClick;
        return c;
    }

    /// <summary>Phát hiệu ứng theo tên file trong Resources/SFX ("a|b" = a, thiếu thì b). Thiếu file thì im lặng.</summary>
    public static void Sfx(string names, float volume = 1f) { AudioManager.Play(names, volume); }

    // ------------------------------------------------------------------ phụ đề / túi đồ
    /// <summary>Phụ đề hiện liên tục cho đến khi gọi Unpin.</summary>
    public static void Pin(string message) { if (SubtitleUI.Instance != null) SubtitleUI.Instance.Pin(message); }
    public static void Unpin() { if (SubtitleUI.Instance != null) SubtitleUI.Instance.Unpin(); }

    public static void Say(string message, float seconds = 5f)
    {
        if (SubtitleUI.Instance != null) SubtitleUI.Instance.Show(message, seconds);
        else Debug.Log("[Man2] " + message);
    }

    public static bool Holding(string id)
    {
        var inv = InventoryManager.Instance;
        return inv != null && inv.IsHoldingItem(id);
    }

    public static bool Has(string id)
    {
        var inv = InventoryManager.Instance;
        return inv != null && inv.HasItem(id);
    }

    public static void ConsumeHeld()
    {
        if (InventoryManager.Instance != null) InventoryManager.Instance.ConsumeSelectedItem();
    }

    /// <summary>Nút thoát (btn_close do tool dựng) luôn nằm trên cùng trong panel, không bị lớp chạy bằng code đè lên.</summary>
    public static void KeepCloseOnTop(Transform panel)
    {
        var c = panel.Find("btn_close");
        if (c != null) c.SetAsLastSibling();
    }

    /// <summary>Panel mở sau cùng nằm trên các panel khác nhưng dưới túi đồ.</summary>
    public static void Front(Transform panel)
    {
        OpenZoomView.BringToFrontBelowInventory(panel);
        AudioManager.Play(AudioManager.SfxZoom);                 // tiếng mở cận cảnh của Màn 1 (ui_mo_can_canh)
    }
}

/// <summary>Bấm vào một đối tượng UI (không cần Button).</summary>
public class Man2Click : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Action<PointerEventData> onClick;
    public Action onEnter, onExit;                       // rê chuột vào / ra (tuỳ chọn)
    public void OnPointerClick(PointerEventData e) { if (onClick != null) onClick(e); }
    public void OnPointerEnter(PointerEventData e) { if (onEnter != null) onEnter(); }
    public void OnPointerExit(PointerEventData e) { if (onExit != null) onExit(); }
}

/// <summary>Kéo thả một đối tượng UI (miếng băng gạc, tên nước...). Toạ độ cục bộ theo cha (cha có pivot giữa, neo giữa).</summary>
public class Man2Drag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Action<Man2Drag> onBegin, onEnd;
    public bool dragging { get; private set; }
    private RectTransform rt, parentRt;
    private Vector2 grab;
    private bool cancelled;

    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) { cancelled = true; return; }      // chuột phải dùng để xoay, không kéo
        cancelled = false;
        rt = (RectTransform)transform; parentRt = rt.parent as RectTransform;
        Vector2 lp;
        if (parentRt != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, e.position, e.pressEventCamera, out lp))
            grab = rt.anchoredPosition - lp;
        dragging = true;
        rt.SetAsLastSibling();
        var g = GetComponent<ItemHoverGlow>(); if (g != null) g.HideGlow();
        if (onBegin != null) onBegin(this);
    }

    public void OnDrag(PointerEventData e)
    {
        if (cancelled) return;
        Vector2 lp;
        if (parentRt != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, e.position, e.pressEventCamera, out lp))
            rt.anchoredPosition = lp + grab;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (cancelled) return;
        dragging = false;
        if (onEnd != null) onEnd(this);
    }
}
