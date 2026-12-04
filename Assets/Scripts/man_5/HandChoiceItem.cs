using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform), typeof(Image))]
public class HandChoiceItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public enum HandType
    {
        Hammer, // Tay trái cầm búa - "Kết thúc tất cả"
        Wrench  // Tay phải cầm cờ lê - "Thêm một lần nữa thôi"
    }

    [Header("Loại lựa chọn & Câu thoại hiện giữa màn hình")]
    public HandType handType = HandType.Hammer;
    public string hoverPromptText = "Kết thúc tất cả";

    [Header("Hiệu ứng khi rê chuột vào tay")]
    public float hoverScale = 1.06f;
    public float hoverLiftY = 22f;
    public float animSpeed = 10f;
    [Range(0f, 1f)] public float alphaHitThreshold = 0.1f;

    [HideInInspector] public EnergyCoreChoiceManager manager;

    private RectTransform rectTransform;
    private Image handImage;
    private Vector2 baseAnchoredPos;
    private Vector3 baseScale;
    private bool isInitialized = false;
    private bool isHovered = false;
    private bool isInteractable = false;

    private void EnsureInitialized()
    {
        if (isInitialized) return;
        rectTransform = GetComponent<RectTransform>();
        handImage = GetComponent<Image>();
        if (rectTransform != null)
            baseScale = rectTransform.localScale;
        isInitialized = true;
    }

    private void Awake()
    {
        EnsureInitialized();

        // Cho phép bấm xuyên qua vùng trong suốt của ảnh tay (nếu Texture đã bật Read/Write)
        if (handImage != null && alphaHitThreshold > 0f)
        {
            try
            {
                handImage.alphaHitTestMinimumThreshold = alphaHitThreshold;
            }
            catch
            {
                // Bỏ qua an toàn nếu Texture chưa bật Read/Write Enabled
            }
        }
    }

    public void SetBasePosition(Vector2 restingPos)
    {
        EnsureInitialized();
        baseAnchoredPos = restingPos;
    }

    public void SetInteractable(bool state)
    {
        EnsureInitialized();
        isInteractable = state;
        if (handImage != null)
            handImage.raycastTarget = state;
        if (!state)
            isHovered = false;
    }

    public void SetDimmed(bool dimmed)
    {
        EnsureInitialized();
        if (handImage == null) return;
        Color c = handImage.color;
        c.a = dimmed ? 0.65f : 1f;
        handImage.color = c;
    }

    private void Update()
    {
        if (!isInteractable || rectTransform == null) return;

        Vector2 targetPos = isHovered ? baseAnchoredPos + new Vector2(0f, hoverLiftY) : baseAnchoredPos;
        Vector3 targetScale = isHovered ? baseScale * hoverScale : baseScale;

        rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPos, Time.deltaTime * animSpeed);
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, targetScale, Time.deltaTime * animSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isInteractable || manager == null) return;
        isHovered = true;
        manager.OnHandHoverEnter(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isInteractable || manager == null) return;
        isHovered = false;
        manager.OnHandHoverExit(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isInteractable || manager == null) return;
        isHovered = false;
        manager.OnHandSelected(this);
    }
}