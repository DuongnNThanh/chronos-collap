using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Một bình hóa chất trong màn zoom bàn thí nghiệm. Kéo-thả được, có nhiều "giai đoạn" (stage) tương ứng với màu sắc.
/// Bình 1 (nước tiểu): 0 vàng -> 1 không màu (sau khi đun) -> 2 nâu đỏ (NO2)
/// Bình 2 (thuốc tím): 0 tím -> 1 trắng + đáy xanh (sau khi đun)
/// Bình 3 (nước):      0 trong -> 1 vàng nhạt (HNO3). Thả bình 3 lên khay để rỏ axit lên vỏ đạn.
/// </summary>
[RequireComponent(typeof(Image))]
public class ChemFlask : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Số hiệu bình (1, 2, 3)")]
    public int flaskNumber = 1;

    [Header("Ảnh theo từng giai đoạn (index = stage)")]
    public Sprite[] stageSprites;

    [Header("Điều phối (tự tìm nếu để trống)")]
    public ChemistryPuzzleManager manager;

    public int Stage { get; private set; }
    public Vector2 HomePosition { get; private set; }
    public RectTransform Rect { get; private set; }

    private Image image;
    private CanvasGroup canvasGroup;
    private RectTransform parentRect;
    private Vector2 dragOffset;
    private bool dragging;

    private void Awake()
    {
        Rect = (RectTransform)transform;
        image = GetComponent<Image>();
        image.preserveAspect = true;
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        parentRect = Rect.parent as RectTransform;
        HomePosition = Rect.anchoredPosition;
        if (manager == null) manager = GetComponentInParent<ChemistryPuzzleManager>();
        ApplyStage();
    }

    public void SetStage(int stage)
    {
        Stage = Mathf.Clamp(stage, 0, Mathf.Max(0, stageSprites.Length - 1));
        ApplyStage();
    }

    private void ApplyStage()
    {
        if (stageSprites != null && Stage < stageSprites.Length && stageSprites[Stage] != null)
            image.sprite = stageSprites[Stage];

        // đồng bộ lớp sáng của ItemHoverGlow (nó chụp sprite lúc Start) để không bị lệch màu khi bình đổi trạng thái
        Transform glow = transform.Find(gameObject.name + "_Glow");
        if (glow != null && glow.TryGetComponent(out Image glowImg)) glowImg.sprite = image.sprite;
    }

    // ---------- Kéo thả ----------
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (manager != null && manager.IsBusy) return;
        dragging = true;
        canvasGroup.blocksRaycasts = false; // để tia chuột xuyên qua, tránh chặn thả
        Rect.SetAsLastSibling();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out Vector2 local);
        dragOffset = Rect.anchoredPosition - local;
        if (manager != null) manager.PlayPickSound();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out Vector2 local);
        Rect.anchoredPosition = local + dragOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        dragging = false;
        canvasGroup.blocksRaycasts = true;
        if (manager != null) manager.OnFlaskDropped(this, eventData.position, eventData.pressEventCamera);
        else StartCoroutine(MoveRoutine(HomePosition, 0.25f));
    }

    // ---------- Hiệu ứng ----------
    public IEnumerator MoveRoutine(Vector2 target, float duration)
    {
        Vector2 start = Rect.anchoredPosition;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            Rect.anchoredPosition = Vector2.LerpUnclamped(start, target, k);
            yield return null;
        }
        Rect.anchoredPosition = target;
    }

    public IEnumerator RotateRoutine(float targetZ, float duration)
    {
        Quaternion start = Rect.localRotation;
        Quaternion end = Quaternion.Euler(0f, 0f, targetZ);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            Rect.localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        Rect.localRotation = end;
    }

    public IEnumerator ShakeRoutine()
    {
        Vector2 origin = Rect.anchoredPosition;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            Rect.anchoredPosition = origin + new Vector2(Mathf.Sin(t * 70f) * 12f * (1f - t / 0.35f), 0f);
            yield return null;
        }
        Rect.anchoredPosition = origin;
    }

    public void SetPulse(bool on)
    {
        if (!on) Rect.localScale = Vector3.one;
        else Rect.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.time * 4f));
    }
}
