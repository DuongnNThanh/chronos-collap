using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase 2 - Câu đố 4: Kính hiển vi & Gen Virus X-1912 (room_center).
/// Quy trình theo nhomgame5.docx:
/// 1. Đặt Lam kính mẫu máu (lam_kinh_mau) lấy từ xác bác sĩ lên bàn kính.
/// 2. Điều chỉnh 2 núm Tiêu cự: Núm Thô (+/- 18) và Núm Tinh (+/- 3) để đưa virus vào vùng nét XANH [-4, +4].
/// 3. Khi ảnh nét, click vào đủ 4 gai protein nhô ra (1 -> 2 -> 3 -> 4) -> Thu được Báo cáo gen (4ml).
/// </summary>
public class MicroscopePuzzle : MonoBehaviour
{
    public string requiredSlideID = "lam_kinh_mau";

    [Header("--- UI ---")]
    public GameObject insertSlideLayer;
    public GameObject viewLayer;
    public RectTransform virusTransform;
    public Image virusImage;
    public Image focusRingImage;
    public TextMeshProUGUI focusStatusText;
    public Button[] spikeButtons = new Button[4];
    public TextMeshProUGUI[] spikeLabels = new TextMeshProUGUI[4];
    public GameObject genReportPickupObj;

    private bool hasSlide = false;
    private bool isCompleted = false;
    private float focusOffset = 54f; // Cần đưa về trong [-4, +4]
    private bool[] spikeCounted = new bool[4];
    private int countedTotal = 0;

    private void Start()
    {
        if (genReportPickupObj != null) genReportPickupObj.SetActive(false);
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            if (spikeButtons != null && i < spikeButtons.Length && spikeButtons[i] != null)
            {
                spikeButtons[i].onClick.RemoveAllListeners();
                spikeButtons[i].onClick.AddListener(() => OnSpikeClicked(idx));
            }
        }
        RefreshView();
    }

    private void OnEnable()
    {
        RefreshView();
        if (!hasSlide)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Kính hiển vi đang trống. Dùng Ống tiêm rỗng hút máu từ xác bác sĩ (phòng phải) để lấy Lam kính mẫu máu!", 0f);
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

    public void OnInsertSlideClicked()
    {
        if (hasSlide) return;

        bool holdingSlide = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(requiredSlideID);
        if (holdingSlide)
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            hasSlide = true;
            focusOffset = 54f;
            RefreshView();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Đã đặt mẫu máu! Dùng Núm Thô (lớn) và Núm Tinh (nhỏ) chỉnh tiêu cự cho đến khi viền chuyển XANH LÁ rồi đếm các gai protein.", 0f);
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Hãy chọn Lam kính mẫu máu (lam_kinh_mau) trong túi đồ! (Nếu chưa có, dùng Ống tiêm bấm vào xác bác sĩ ở phòng phải).", 0f);
        }
    }

    public void AdjustCoarse(float delta) // +/- 18
    {
        if (!hasSlide || isCompleted) return;
        focusOffset = Mathf.Clamp(focusOffset + delta, -80f, 80f);
        ResetSpikeCountIfBlurred();
        RefreshView();
    }

    public void AdjustFine(float delta) // +/- 3
    {
        if (!hasSlide || isCompleted) return;
        focusOffset = Mathf.Clamp(focusOffset + delta, -80f, 80f);
        ResetSpikeCountIfBlurred();
        RefreshView();
    }

    private bool IsInFocus() => Mathf.Abs(focusOffset) <= 4.5f;

    private void ResetSpikeCountIfBlurred()
    {
        if (!IsInFocus())
        {
            countedTotal = 0;
            for (int i = 0; i < 4; i++) spikeCounted[i] = false;
        }
    }

    public void OnSpikeClicked(int idx)
    {
        if (!hasSlide || isCompleted) return;
        if (!IsInFocus())
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Hình ảnh vẫn còn mờ nhòe! Hãy chỉnh tiêu cự vào vùng nét XANH LÁ trước khi đếm gai.", 0f);
            return;
        }

        if (spikeCounted[idx]) return;
        spikeCounted[idx] = true;
        countedTotal++;
        RefreshView();

        if (countedTotal >= 4)
        {
            CompleteMicroscope();
        }
    }

    private void CompleteMicroscope()
    {
        isCompleted = true;
        Man4GameState.HasGenReport = true;
        if (genReportPickupObj != null) genReportPickupObj.SetActive(true);
        RefreshView();

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Elias: \"4 gai protein — liều lượng 4ml! Nhưng cấu trúc gen của nó... giống hệt ADN con gái tôi! Giờ hãy qua phòng phải hái Hoa Rễ Đỏ để điều chế Vaccine!\"", 0f);
    }

    private void RefreshView()
    {
        if (insertSlideLayer != null) insertSlideLayer.SetActive(!hasSlide);
        if (viewLayer != null) viewLayer.SetActive(hasSlide);
        if (!hasSlide) return;

        bool sharp = IsInFocus();
        float absErr = Mathf.Abs(focusOffset);

        if (virusTransform != null)
        {
            float scale = 1f + focusOffset * 0.008f;
            virusTransform.localScale = new Vector3(scale, scale, 1f);
            virusTransform.anchoredPosition = new Vector2(focusOffset * 0.6f, -focusOffset * 0.3f);
        }
        if (virusImage != null)
        {
            float alpha = sharp ? 1f : Mathf.Clamp(1f - absErr / 95f, 0.25f, 0.75f);
            virusImage.color = new Color(1f, 1f, 1f, alpha);
        }
        if (focusRingImage != null)
        {
            focusRingImage.color = sharp ? new Color(0.2f, 0.95f, 0.45f, 0.85f) : new Color(0.8f, 0.35f, 0.3f, 0.4f);
        }
        if (focusStatusText != null)
        {
            if (isCompleted)
                focusStatusText.text = "[HOÀN THÀNH] Đã xác định 4 gai protein (Liều Vaccine: 4ml)! Hãy nhặt Báo cáo gen.";
            else if (sharp)
                focusStatusText.text = $"[ĐÃ NÉT!] Hãy click đếm đủ 4 gai protein xung quanh virus ({countedTotal}/4)";
            else
                focusStatusText.text = $"Đang mờ (Độ lệch tiêu cự: {focusOffset:F0}). Chỉnh về gần 0!";
        }

        for (int i = 0; i < 4; i++)
        {
            if (spikeButtons != null && i < spikeButtons.Length && spikeButtons[i] != null)
            {
                spikeButtons[i].gameObject.SetActive(sharp);
            }
            if (spikeLabels != null && i < spikeLabels.Length && spikeLabels[i] != null)
            {
                spikeLabels[i].text = spikeCounted[i] ? "OK" : "?";
                spikeLabels[i].color = spikeCounted[i] ? new Color(0.3f, 1f, 0.5f, 1f) : Color.white;
            }
        }
    }
}
