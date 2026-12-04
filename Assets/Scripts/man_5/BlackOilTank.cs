using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class BlackOilTank : MonoBehaviour
{
    [Header("Hiển thị dầu đen (chọn 1 trong 2 hoặc dùng cả 2)")]
    [Tooltip("Object lớp dầu đen có Pivot đặt ở Bottom để rút xuống đáy")]
    public Transform oilLiquid;
    [Tooltip("Tùy chọn: đổi sang sprite bể rỗng sau khi xả xong")]
    public SpriteRenderer tankRenderer;
    public Sprite emptyTankSprite;

    [Header("Hiệu ứng xả dầu")]
    public float drainDuration = 1.2f;
    public AudioClip drainSound;

    [Header("Điều kiện mở khóa (tích bật khi ghép đủ các Phase)")]
    public bool isUnlocked = true; // Set false nếu chờ Phase 1 (van 0000) mở khóa

    [Header("Sự kiện sau khi xả xong (ví dụ: mở khóa Tháp Hà Nội)")]
    public UnityEvent onOilDrained;

    public bool IsDrained { get; private set; } = false;
    private bool isDraining = false;
    private ItemHoverGlow glow;

    private void Awake()
    {
        glow = GetComponent<ItemHoverGlow>();
    }

    // Gọi hàm này từ script 3 van áp suất ở room_right khi đạt 0000
    public void UnlockTank()
    {
        isUnlocked = true;
    }

    private void OnMouseDown()
    {
        if (IsDrained || isDraining) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (!isUnlocked)
        {
            // Chưa xả hết áp suất ở phòng phải -> có thể thêm âm thanh kẹt van tại đây
            return;
        }

        StartCoroutine(DrainRoutine());
    }

    private IEnumerator DrainRoutine()
    {
        isDraining = true;
        if (glow != null) glow.HideGlow();
        AudioManager.Play(drainSound);

        if (oilLiquid != null)
        {
            Vector3 startScale = oilLiquid.localScale;
            Vector3 endScale = new Vector3(startScale.x, 0f, startScale.z);

            for (float t = 0f; t < drainDuration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / drainDuration);
                oilLiquid.localScale = Vector3.Lerp(startScale, endScale, k);
                yield return null;
            }

            oilLiquid.localScale = endScale;
            oilLiquid.gameObject.SetActive(false);
        }

        if (tankRenderer != null && emptyTankSprite != null)
        {
            tankRenderer.sprite = emptyTankSprite;
        }

        IsDrained = true;
        isDraining = false;

        // Tắt collider van xả sau khi đã xả cạn dầu
        GetComponent<Collider2D>().enabled = false;
        onOilDrained?.Invoke();
    }
}