using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class ValveItem : MonoBehaviour
{
    [Header("Cấu hình Van")]
    public int valveIndex = 0; // Tự động gán 0, 1, 2 từ ThreeValvesPuzzle
    [Tooltip("Để trống nếu vặn bằng tay; nhập ID (VD: co_le) nếu van bị kẹt cần dụng cụ")]
    public string requiredItemID = "co_le";
    public float openRotationAngle = -180f;
    public float rotateDuration = 0.45f;

    [Header("Sprite & Âm thanh (Tùy chọn)")]
    public Sprite closedSprite;
    public Sprite openedSprite;
    public AudioClip turnSound;
    public AudioClip stuckSound;

    [HideInInspector] public ThreeValvesPuzzle manager;

    private SpriteRenderer sr;
    private ItemHoverGlow glow;
    private Quaternion closedRot;
    private Quaternion openedRot;
    private Coroutine rotateRoutine;
    public bool IsOpen { get; private set; } = false;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        glow = GetComponent<ItemHoverGlow>();
        closedRot = transform.localRotation;
        openedRot = closedRot * Quaternion.Euler(0f, 0f, openRotationAngle);

        if (closedSprite != null)
            sr.sprite = closedSprite;
    }

    private void OnDisable()
    {
        if (rotateRoutine != null)
        {
            StopCoroutine(rotateRoutine);
            rotateRoutine = null;
            transform.localRotation = IsOpen ? openedRot : closedRot;
        }
    }

    private void OnMouseDown()
    {
        if (IsOpen || manager == null || manager.IsSolved) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (!string.IsNullOrEmpty(requiredItemID))
        {
            if (InventoryManager.Instance == null || !InventoryManager.Instance.IsHoldingItem(requiredItemID))
            {
                AudioManager.Play(stuckSound);
                StartCoroutine(ShakeStuckRoutine());
                return;
            }
        }

        manager.OnValveClicked(this);
    }

    public void OpenValve()
    {
        if (IsOpen) return;
        IsOpen = true;
        AudioManager.Play(turnSound);

        if (openedSprite != null)
            sr.sprite = openedSprite;

        if (glow != null)
        {
            glow.HideGlow();
            glow.enabled = false;
        }

        StartRotate(openedRot);
    }

    public void ResetValve()
    {
        if (!IsOpen) return;
        IsOpen = false;

        if (closedSprite != null)
            sr.sprite = closedSprite;

        if (glow != null)
            glow.enabled = true;

        StartRotate(closedRot);
    }

    private void StartRotate(Quaternion targetRot)
    {
        if (rotateRoutine != null)
            StopCoroutine(rotateRoutine);
        rotateRoutine = StartCoroutine(RotateRoutine(targetRot));
    }

    private IEnumerator RotateRoutine(Quaternion targetRot)
    {
        Quaternion startRot = transform.localRotation;
        float dur = Mathf.Max(0.05f, rotateDuration);

        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / dur);
            transform.localRotation = Quaternion.Slerp(startRot, targetRot, k);
            yield return null;
        }

        transform.localRotation = targetRot;
        rotateRoutine = null;
    }

    private IEnumerator ShakeStuckRoutine()
    {
        Quaternion baseRot = transform.localRotation;
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            float offset = Mathf.Sin(t * 60f) * 5f * (1f - t / 0.2f);
            transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, offset);
            yield return null;
        }
        transform.localRotation = baseRot;
    }
}