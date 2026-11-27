using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Quản lý Xác chết bác sĩ & Hoa Rễ Đỏ ở phòng bên phải (room_right) qua cả 3 Phase theo nhomgame5.docx:
/// - Phase 1 (Câu đố 2): Dùng Mảnh kính vỡ (manh_kinh) cạy sợi chỉ đỏ -> Mở túi áo lấy Cuộn phim (cuon_phim) & Ghi chú.
/// - Phase 2 (Câu đố 4): Dùng Ống tiêm (ong_tiem) hút mẫu máu tạo Lam kính mẫu máu (lam_kinh_mau) để soi Kính hiển vi.
/// - Phase 3 (Câu đố 5): Sau khi có Báo cáo gen, nhổ Bông Hoa Rễ Đỏ (mini-game kéo 3 lần) -> Lấy Hoa Rễ Đỏ (hoa_re_do).
/// </summary>
public class CorpseZipperPuzzle : MonoBehaviour
{
    [Header("--- 1. Vật phẩm ---")]
    public string glassShardID = "manh_kinh";
    public string syringeID = "ong_tiem";
    public bool consumeGlassShard = true;

    [Header("--- 2. Trạng thái Đồ họa ---")]
    public GameObject closedPocketVisual;
    public GameObject openedPocketVisual;
    public GameObject redFlowerSproutVisual;
    public TextMeshProUGUI flowerHintText;

    [Header("--- 3. Vật phẩm thu được ---")]
    public GameObject filmReelItem;          // cuon_phim
    public GameObject viralResearchNote;     // Tài liệu ghi chú
    public Sprite bloodSlideSprite;          // Lam kính mẫu máu (lam_kinh_mau)
    public Sprite redFlowerSprite;           // Bông hoa rễ đỏ (hoa_re_do)

    [Header("--- 4. Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip cutThreadSfx;
    public AudioClip zipperOpenSfx;
    public AudioClip eerieRevealSfx;

    [Header("--- 5. Sự kiện ---")]
    public UnityEvent onPhase1Completed;

    private bool isCutAndOpened = false;
    private bool isBloodTaken = false;
    private bool isFlowerPicked = false;
    private int flowerPullCount = 0;

    private void Start()
    {
        if (closedPocketVisual != null) closedPocketVisual.SetActive(true);
        if (openedPocketVisual != null) openedPocketVisual.SetActive(false);
        if (redFlowerSproutVisual != null) redFlowerSproutVisual.SetActive(false);
        if (filmReelItem != null) filmReelItem.SetActive(false);
        if (viralResearchNote != null) viralResearchNote.SetActive(false);
        UpdateFlowerHint();
    }

    private void OnEnable()
    {
        UpdateFlowerHint();
        if (!isCutAndOpened)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Elias: \"Anh ta chết khi đang cố mở túi... hoặc bị ai đó ngăn lại.\"", 0f);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            gameObject.SetActive(false);
        }
#endif
    }

    public void OnCorpsePocketClicked()
    {
        if (!isCutAndOpened)
        {
            bool holdingGlass = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(glassShardID);
            if (holdingGlass)
            {
                CutThreadAndOpen();
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Khóa kéo túi áo bị sợi chỉ đỏ quấn chặt. Hãy chọn Mảnh kính vỡ (manh_kinh) trong túi đồ để cạy đứt!", 0f);
            }
            return;
        }

        // Sau khi túi áo đã mở: Phase 2 cho phép dùng Ống tiêm hút máu để soi Kính hiển vi
        if (!isBloodTaken && InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(syringeID))
        {
            isBloodTaken = true;
            PlaySound(cutThreadSfx);
            // Giữ lại ống tiêm (không consume) và thêm Lam kính mẫu máu vào túi đồ!
            InventoryManager.Instance.DeselectAll();
            InventoryManager.Instance.AddItem(bloodSlideSprite, "lam_kinh_mau");
            UpdateFlowerHint();

            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã hút mẫu máu lên Lam kính! Hãy quay về bàn giữa và đặt Lam kính mẫu máu lên Kính hiển vi để soi cấu trúc gen virus.", 0f);
        }
        else if (!isBloodTaken && InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem("giay_anh"))
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Giấy ảnh chỉ rõ gen virus nằm trong máu người nhiễm. Mình cần dùng Ống tiêm rỗng (từ tủ thuốc) hút máu trên xác chết này!", 0f);
        }
    }

    public void OnRedFlowerClicked()
    {
        if (!isCutAndOpened) return;

        // Nếu đang cầm Ống tiêm và chưa lấy máu -> hút máu trước!
        if (!isBloodTaken && InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(syringeID))
        {
            OnCorpsePocketClicked();
            return;
        }

        // Phase 3: Chỉ cho phép nhổ hoa sau khi đã hoàn thành soi Kính hiển vi (HasGenReport)
        if (!Man4GameState.HasGenReport)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Một mầm Hoa Rễ Đỏ đang nhú lên qua lớp vải bảo hộ... Trước khi hái nó, mình cần rửa Cuộn phim ở Buồng tối (phòng trái) và dùng Ống tiêm lấy máu soi Kính hiển vi đã!", 0f);
            return;
        }

        if (isFlowerPicked) return;

        flowerPullCount++;
        PlaySound(cutThreadSfx);
        if (redFlowerSproutVisual != null)
        {
            // Hiệu ứng kéo giật nhổ lên dần
            redFlowerSproutVisual.transform.localPosition += new Vector3(0, 12f, 0);
        }

        if (flowerPullCount < 3)
        {
            UpdateFlowerHint();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate($"Rễ hoa bám chặt vào lồng ngực xác chết! Kéo mạnh thêm ({flowerPullCount}/3)...", 0f);
        }
        else
        {
            isFlowerPicked = true;
            if (redFlowerSproutVisual != null) redFlowerSproutVisual.SetActive(false);
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(redFlowerSprite, "hoa_re_do");
            }
            UpdateFlowerHint();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã nhổ được Bông Hoa Rễ Đỏ! Giờ quay lại Bàn điều chế (phòng giữa) để giã hoa và đun với Cồn y tế.", 0f);
        }
    }

    private void CutThreadAndOpen()
    {
        isCutAndOpened = true;
        if (consumeGlassShard && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.ConsumeSelectedItem();
        }
        PlaySound(cutThreadSfx);
        StartCoroutine(OpenPocketRoutine());
    }

    private IEnumerator OpenPocketRoutine()
    {
        yield return new WaitForSeconds(0.3f);
        PlaySound(zipperOpenSfx);
        if (closedPocketVisual != null) closedPocketVisual.SetActive(false);
        if (openedPocketVisual != null) openedPocketVisual.SetActive(true);

        yield return new WaitForSeconds(0.35f);
        PlaySound(eerieRevealSfx);
        if (redFlowerSproutVisual != null) redFlowerSproutVisual.SetActive(true);
        if (filmReelItem != null) filmReelItem.SetActive(true);
        if (viralResearchNote != null) viralResearchNote.SetActive(true);
        UpdateFlowerHint();

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Elias: \"Hoa Rễ Đỏ mọc trên xác người nhiễm bệnh... Trong túi có Cuộn phim và ghi chú! Giờ hãy mang Cuộn phim sang Buồng tối bên trái để rửa ảnh.\"", 0f);

        onPhase1Completed?.Invoke();
    }

    private void UpdateFlowerHint()
    {
        if (flowerHintText == null) return;
        if (!isCutAndOpened)
        {
            flowerHintText.text = "Dùng Mảnh kính vỡ cắt sợi chỉ đỏ trên túi áo";
        }
        else if (!isBloodTaken)
        {
            flowerHintText.text = "Nhặt Cuộn phim! (Phase 2: Chọn Ống tiêm rỗng bấm vào xác để lấy máu)";
        }
        else if (!Man4GameState.HasGenReport)
        {
            flowerHintText.text = "Đã có Lam kính máu -> Quay về phòng giữa soi Kính hiển vi!";
        }
        else if (!isFlowerPicked)
        {
            flowerHintText.text = $"Phase 3: Click kéo Hoa Rễ Đỏ 3 lần để nhổ ({flowerPullCount}/3)";
        }
        else
        {
            flowerHintText.text = "Đã thu thập đủ đồ từ xác bác sĩ -> Quay về bàn giữa điều chế Vaccine!";
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }
}
