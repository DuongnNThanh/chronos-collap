using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class LockWheel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler
{
    [Header("2 Text nối đuôi nhau trong Wheel")]
    public TextMeshProUGUI textA;
    public TextMeshProUGUI textB;

    [Header("Cài đặt độ nhạy & Lực hút")]
    [Tooltip("Chiều cao của 1 ô số (nhập bằng Height của Wheel trên Rect Transform)")]
    public float stepHeight = 80f;
    [Tooltip("Tốc độ kéo chuột")]
    public float dragSensitivity = 1.0f;
    [Tooltip("Tốc độ tự hút số vào chính giữa sau khi thả chuột")]
    public float snapSpeed = 15f;

    [Header("Âm thanh cơ khí (Tùy chọn)")]
    public AudioSource audioSource;
    public AudioClip tickSound;

    public int CurrentDigit { get; private set; } = 0;

    private float virtualPosition = 0f;
    private bool isDragging = false;
    private int lastTickIndex = 0;
    private LockBoxManager manager;

    void Start()
    {
        manager = GetComponentInParent<LockBoxManager>();
        UpdateVisuals();
    }

    void Update()
    {
        if (!isDragging)
        {
            float targetPos = Mathf.Round(virtualPosition);
            virtualPosition = Mathf.Lerp(virtualPosition, targetPos, Time.deltaTime * snapSpeed);

            if (Mathf.Abs(virtualPosition - targetPos) < 0.001f)
            {
                virtualPosition = targetPos;
            }
        }

        UpdateVisuals();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        virtualPosition += (eventData.delta.y * dragSensitivity) / stepHeight;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
        int snappedIndex = Mathf.RoundToInt(virtualPosition);
        CurrentDigit = ((snappedIndex % 10) + 10) % 10;

        if (manager != null) manager.CheckCode();
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (eventData.scrollDelta.y > 0)
            virtualPosition += 1f;
        else if (eventData.scrollDelta.y < 0)
            virtualPosition -= 1f;

        int snappedIndex = Mathf.RoundToInt(virtualPosition);
        CurrentDigit = ((snappedIndex % 10) + 10) % 10;

        if (manager != null) manager.CheckCode();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging) return;

        virtualPosition += 1f;
        int snappedIndex = Mathf.RoundToInt(virtualPosition);
        CurrentDigit = ((snappedIndex % 10) + 10) % 10;

        if (manager != null) manager.CheckCode();
    }

    private void UpdateVisuals()
    {
        if (textA == null || textB == null) return;

        int baseIndex = Mathf.FloorToInt(virtualPosition);
        float fraction = virtualPosition - baseIndex;

        int currentTick = Mathf.RoundToInt(virtualPosition);
        if (currentTick != lastTickIndex)
        {
            lastTickIndex = currentTick;
            PlayTickSound();
        }

        int digitA = ((baseIndex % 10) + 10) % 10;
        int digitB = (((baseIndex + 1) % 10) + 10) % 10;

        textA.text = digitA.ToString();
        textB.text = digitB.ToString();

        textA.rectTransform.anchoredPosition = new Vector2(0, fraction * stepHeight);
        textB.rectTransform.anchoredPosition = new Vector2(0, (fraction - 1f) * stepHeight);
    }

    private void PlayTickSound()
    {
        AudioManager.Play(tickSound);
    }
}