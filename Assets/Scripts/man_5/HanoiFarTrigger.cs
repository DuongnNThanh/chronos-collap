using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class HanoiFarTrigger : MonoBehaviour
{
    [Header("2 trạng thái sprite nhìn từ xa")]
    public Sprite unsolvedSprite; // Kéo Thap_ha_noi_1 vào đây
    public Sprite solvedSprite;   // Kéo Thap_ha_noi_2 vào đây

    [Header("Cửa sổ Zoom-in để giải")]
    public GameObject zoomViewPanel;

    [Header("Hiệu ứng trồi lên từ nóc máy sau khi xả dầu")]
    public bool startHiddenBelowRoof = true;
    public float hiddenLocalY = -2.2f;
    public float revealedLocalY = 0.0f;
    public float riseDuration = 1.0f;
    public AudioClip riseSound;

    private SpriteRenderer sr;
    private Collider2D col;
    private ItemHoverGlow glow;
    private bool isRevealed = false;
    private bool isRising = false;
    public bool IsSolved { get; private set; } = false;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        glow = GetComponent<ItemHoverGlow>();
    }

    private void Start()
    {
        if (unsolvedSprite != null)
            sr.sprite = unsolvedSprite;

        if (zoomViewPanel != null)
            zoomViewPanel.SetActive(false);

        Vector3 pos = transform.localPosition;
        if (startHiddenBelowRoof)
        {
            pos.y = hiddenLocalY;
            transform.localPosition = pos;
            isRevealed = false;
            SetInteractable(false); // Khóa Collider & ItemHoverGlow khi đang ẩn
        }
        else
        {
            pos.y = revealedLocalY;
            transform.localPosition = pos;
            isRevealed = true;
            SetInteractable(true);
        }
    }

    // Nối vào sự kiện On Oil Drained của BlackOilTank
    public void RevealFromRoof()
    {
        if (isRevealed || isRising) return;
        StartCoroutine(RiseRoutine());
    }

    private IEnumerator RiseRoutine()
    {
        isRising = true;
        SetInteractable(false); // Giữ khóa trong suốt lúc đang trượt lên
        AudioManager.Play(riseSound);

        Vector3 startPos = transform.localPosition;
        startPos.y = hiddenLocalY;
        Vector3 endPos = startPos;
        endPos.y = revealedLocalY;

        for (float t = 0f; t < riseDuration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / riseDuration);
            transform.localPosition = Vector3.Lerp(startPos, endPos, k);
            yield return null;
        }

        transform.localPosition = endPos;
        isRising = false;
        isRevealed = true;
        SetInteractable(true); // Chỉ bật Collider & ItemHoverGlow sau khi đã trồi lên xong
    }

    private void OnMouseDown()
    {
        if (!isRevealed || isRising || IsSolved) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (glow != null) glow.HideGlow();
        if (zoomViewPanel != null)
            zoomViewPanel.SetActive(true);
    }

    // Được HanoiGearPuzzle gọi tự động khi giải xong
    public void MarkAsSolved()
    {
        IsSolved = true;
        if (solvedSprite != null)
            sr.sprite = solvedSprite;

        SetInteractable(false);
    }

    private void SetInteractable(bool active)
    {
        if (col != null)
            col.enabled = active;

        if (glow != null)
        {
            if (!active) glow.HideGlow();
            glow.enabled = active;
        }
    }
}