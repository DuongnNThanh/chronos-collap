using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tiện ích dựng giao diện menu / pause bằng code (không cần ảnh): canvas, chữ, nút, thanh trượt.</summary>
public static class MenuUi
{
    public static readonly Color Ink = new Color(0.05f, 0.045f, 0.04f, 0.82f);
    public static readonly Color Gold = new Color(0.86f, 0.68f, 0.36f, 1f);
    public static readonly Color Paper = new Color(0.94f, 0.9f, 0.8f, 1f);

    public static GameObject New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    public static Canvas MakeCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var cv = go.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = sortingOrder;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        sc.matchWidthOrHeight = 0.5f;
        return cv;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    /// <summary>Đặt rt neo tại điểm anchor (0..1) với kích thước và vị trí lệch cho trước.</summary>
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 offset)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = offset;
    }

    public static Image Box(Transform parent, string name, Color color, bool raycast = false)
    {
        var img = New(name, parent).AddComponent<Image>();
        img.color = color; img.raycastTarget = raycast;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var t = New(name, parent).AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private static void Click() { AudioManager.Play("ui_click", 0.8f); }

    /// <summary>Nút chữ: nền tối trong, viền vàng, đổi màu khi rê chuột / bấm.</summary>
    public static Button MakeButton(Transform parent, string label, Vector2 size, Action onClick, float fontSize = 44f)
    {
        var img = Box(parent, "Btn_" + label, Ink, true);
        img.rectTransform.sizeDelta = size;
        var ol = img.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.55f); ol.effectDistance = new Vector2(2f, -2f);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.9f, 1.55f, 1.0f, 1f);
        cb.pressedColor = new Color(1.3f, 1.0f, 0.65f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(1f, 1f, 1f, 0.35f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        var t = Text(img.transform, "Label", label, fontSize, Paper);
        Stretch(t.rectTransform);
        btn.onClick.AddListener(delegate { Click(); if (onClick != null) onClick(); });
        return btn;
    }

    public static void SetLabel(Button b, string text)
    {
        var t = b.GetComponentInChildren<TextMeshProUGUI>();
        if (t != null) t.text = text;
    }

    /// <summary>Thanh trượt 0..1 dựng bằng Image: rãnh tối, phần đã đầy màu vàng, núm sáng.</summary>
    public static Slider MakeSlider(Transform parent, Vector2 size, float value, Action<float> onChange)
    {
        var root = New("Slider", parent);
        var rrt = (RectTransform)root.transform; rrt.sizeDelta = size;
        var bg = Box(root.transform, "Rail", new Color(0.02f, 0.02f, 0.02f, 0.9f), true);
        var brt = bg.rectTransform; brt.anchorMin = new Vector2(0f, 0.5f); brt.anchorMax = new Vector2(1f, 0.5f);
        brt.sizeDelta = new Vector2(0f, 16f); brt.anchoredPosition = Vector2.zero;
        var area = New("FillArea", root.transform);
        var art = (RectTransform)area.transform; art.anchorMin = new Vector2(0f, 0.5f); art.anchorMax = new Vector2(1f, 0.5f);
        art.sizeDelta = new Vector2(-24f, 16f); art.anchoredPosition = Vector2.zero;
        var fill = Box(area.transform, "Fill", Gold);
        var frt = fill.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f); frt.sizeDelta = new Vector2(0f, 0f);
        var slide = New("HandleArea", root.transform);
        var srt = (RectTransform)slide.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(12f, 0f); srt.offsetMax = new Vector2(-12f, 0f);
        var handle = Box(slide.transform, "Handle", Paper, true);
        handle.rectTransform.sizeDelta = new Vector2(26f, 48f);
        var s = root.AddComponent<Slider>();
        s.fillRect = frt; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight; s.minValue = 0f; s.maxValue = 1f;
        s.SetValueWithoutNotify(value);
        s.onValueChanged.AddListener(delegate (float v) { if (onChange != null) onChange(v); });
        return s;
    }

    /// <summary>Khối "Nhạc nền / Hiệu ứng" (hai thanh trượt nối với AudioManager). Trả về đối tượng gốc, cao khoảng 250.</summary>
    public static GameObject BuildVolumeBlock(Transform parent)
    {
        var root = New("VolumeBlock", parent);
        var rt = (RectTransform)root.transform; rt.sizeDelta = new Vector2(760f, 250f);
        AddSliderRow(root.transform, "Nhạc nền", 70f, AudioManager.MusicVolume, delegate (float v) { AudioManager.MusicVolume = v; });
        AddSliderRow(root.transform, "Hiệu ứng", -70f, AudioManager.SfxVolume, delegate (float v) { AudioManager.SfxVolume = v; });
        return root;
    }

    private static void AddSliderRow(Transform parent, string label, float y, float value, Action<float> onChange)
    {
        var t = Text(parent, "L_" + label, label, 38f, Paper, TextAlignmentOptions.MidlineLeft);
        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(240f, 60f), new Vector2(-260f, y));
        var s = MakeSlider(parent, new Vector2(440f, 60f), value, onChange);
        Place((RectTransform)s.transform, new Vector2(0.5f, 0.5f), new Vector2(440f, 60f), new Vector2(120f, y));
    }

    /// <summary>Thoát game (trong Editor thì dừng Play).</summary>
    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
