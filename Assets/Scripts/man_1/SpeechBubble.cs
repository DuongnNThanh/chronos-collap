using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Bóng thoại hiện ngay TRÊN ĐẦU nhân vật đang nói (Phase 3). Nằm trong Canvas, tự đi theo SpriteRenderer của người nói
/// (người nói bước đi / ngã thì bóng theo). Chỉ một bóng hiện tại một thời điểm. Lời kể + lời nhân vật chính vẫn là phụ đề ở cuối màn hình (SubtitleUI).
/// </summary>
public class SpeechBubble : MonoBehaviour
{
    public SpriteRenderer target;                 // người nói
    public TMP_Text text;
    public RectTransform box;                     // khung bóng (Image 9-slice), tâm-đáy làm gốc
    public CanvasGroup group;
    public float maxWidth = 620f;
    public Vector2 padding = new Vector2(36f, 22f);
    public float tailHeight = 30f;                // đuôi bóng chỉ xuống đầu người nói
    public float lift = 0.2f;                     // nhích lên trên đỉnh đầu (đơn vị world)
    public float fadeTime = 0.2f;

    private static readonly List<SpeechBubble> all = new List<SpeechBubble>();
    private RectTransform layer;
    private Canvas canvas;
    private Camera cam;
    private bool showing;
    private float hideAt;

    private void Awake()
    {
        all.Add(this);
        if (group != null) group.alpha = 0f;
        layer = box != null ? box.parent as RectTransform : null;
        canvas = GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;
    }

    private void OnDestroy() { all.Remove(this); }

    public void Show(string message, float seconds)
    {
        foreach (var b in all) if (b != this) b.HideNow();
        text.text = message;
        Vector2 pref = text.GetPreferredValues(message, maxWidth - 2f * padding.x, 0f);
        float w = Mathf.Min(maxWidth, pref.x + 2f * padding.x);
        float h = pref.y + 2f * padding.y;
        box.sizeDelta = new Vector2(Mathf.Max(w, 150f), Mathf.Max(h, 80f));
        var trt = (RectTransform)text.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(padding.x, padding.y); trt.offsetMax = new Vector2(-padding.x, -padding.y);
        showing = true;
        hideAt = Time.time + seconds;
        Follow();
        StopAllCoroutines();
        StartCoroutine(Fade(1f));
    }

    public void HideNow()
    {
        showing = false;
        StopAllCoroutines();
        if (group != null) group.alpha = 0f;
    }

    private IEnumerator Fade(float to)
    {
        float from = group.alpha;
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        group.alpha = to;
    }

    private void LateUpdate()
    {
        if (!showing) return;
        if (Time.time >= hideAt)
        {
            showing = false;
            StopAllCoroutines();
            StartCoroutine(Fade(0f));
            return;
        }
        Follow();
    }

    private void Follow()
    {
        if (target == null || layer == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Bounds b = target.bounds;
        Vector3 head = new Vector3(target.transform.position.x, b.max.y + lift, target.transform.position.z);
        Vector2 sp = cam.WorldToScreenPoint(head);
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 lp;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, sp, uiCam, out lp)) return;
        Rect r = layer.rect;
        float hw = box.sizeDelta.x * 0.5f;
        lp.x = Mathf.Clamp(lp.x, r.xMin + hw + 20f, r.xMax - hw - 20f);
        lp.y = Mathf.Min(lp.y + tailHeight, r.yMax - box.sizeDelta.y - 20f);
        box.anchoredPosition = lp;
    }
}
