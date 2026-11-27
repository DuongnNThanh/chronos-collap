using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase 2 - Câu đố 3: Buồng tối (Darkroom ánh đèn đỏ) ở room_left.
/// Kịch bản chuẩn nhomgame5.docx:
/// 1. Chọn Cuộn phim (cuon_phim) đặt lên bàn phóng ảnh -> Tạo Giấy ảnh trắng.
/// 2. Click Kẹp gắp phim (kep_gap_phim) để kẹp tờ giấy ảnh vào đầu kẹp.
/// 3. Dùng Kẹp gắp phim nhúng giấy ảnh qua 3 khay đúng thứ tự & thời gian:
///    - Khay A (Hiện hình, 3s): Đúng -> giay_anh_mo_buoc1 | Quá giây -> giay_anh_chay_den | Sớm -> giay_anh_trang.
///    - Khay B (Nước sạch, 1s): Đúng -> giay_anh_hien_nhe_buoc2 | Bỏ qua -> sai thứ tự (trắng xóa).
///    - Khay C (Cố định, 2s): Đúng -> giay_anh_hoan_thien (ADN 4 gai + VOSS, E. + 4 mũi tên ↓ → ↑ ←).
/// 4. Nhặt Giấy ảnh đã rửa (giay_anh) vào túi đồ.
/// </summary>
public class DarkroomPuzzle : MonoBehaviour
{
    public string requiredPaperID = "giay_anh_trang";
    public string requiredFilmID = "cuon_phim";

    [Header("--- UI Layers ---")]
    public GameObject insertLayer;
    public Image insertPaperSlotImage;
    public Image insertFilmSlotImage;
    public TextMeshProUGUI insertPaperStatusText;
    public TextMeshProUGUI insertFilmStatusText;
    public GameObject traysLayer;
    public Button tongsGrabButton;
    public RectTransform tongsHolderTransform;
    public Image livePhotoPreview;
    public TextMeshProUGUI timerStatusText;
    public Image timerFillBar;
    public TextMeshProUGUI stepIndicatorText;
    public Button[] trayButtons = new Button[3];
    public TextMeshProUGUI[] trayButtonLabels = new TextMeshProUGUI[3];
    public GameObject developedPhotoResultObj;
    public GameObject retryPaperButtonObj;

    [Header("--- 5 Trạng thái Giấy Ảnh ---")]
    public Sprite spriteBlankPaper;        // giay_anh_trang
    public Sprite spriteStep1Blurred;      // giay_anh_mo_buoc1
    public Sprite spriteStep1Burned;       // giay_anh_chay_den
    public Sprite spriteStep2Faint;        // giay_anh_hien_nhe_buoc2
    public Sprite spriteStep3Final;        // giay_anh_hoan_thien

    [Header("--- Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip waterSplashSfx;

    private bool hasPaperInserted = false;
    private bool hasFilmInserted = false;
    private bool isHoldingWithTongs = false;
    private bool isFailedBurnedOrRuined = false;
    private bool isCompleted = false;

    private int currentStep = 0;       // 0 = cần Khay A, 1 = cần Khay B, 2 = cần Khay C
    private int activeTrayIndex = -1;  // -1 = nhấc lên, 0/1/2 = đang ngâm
    private float soakTimer = 0f;

    private readonly float[] minTimes = { 2.2f, 0.5f, 1.3f };
    private readonly float[] maxTimes = { 3.8f, 1.8f, 2.7f };
    private readonly float[] targetTimes = { 3f, 1f, 2f };
    private readonly string[] trayNames = { "Khay A: Hiện hình (3s)", "Khay B: Nước sạch (1s)", "Khay C: Cố định (2s)" };
    private readonly float[] trayPositionsX = { -240f, 0f, 240f };

    private void OnEnable()
    {
        RefreshUI();
        if (!hasPaperInserted || !hasFilmInserted)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Máy phóng ảnh Buồng tối: Hãy đặt Giấy ảnh trắng (nhặt trên mặt bàn bên phải buồng tối) và lắp Cuộn phim vào để rọi ảnh!", 0f);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            gameObject.SetActive(false);
            return;
        }
#endif

        if (activeTrayIndex >= 0 && !isCompleted && !isFailedBurnedOrRuined)
        {
            soakTimer += Time.deltaTime;
            float maxWindow = maxTimes[activeTrayIndex] + 0.6f;
            if (timerFillBar != null)
            {
                timerFillBar.fillAmount = Mathf.Clamp01(soakTimer / maxWindow);
                bool inZone = soakTimer >= minTimes[activeTrayIndex] && soakTimer <= maxTimes[activeTrayIndex];
                timerFillBar.color = inZone
                    ? new Color(0.25f, 0.95f, 0.45f, 1f)
                    : (soakTimer > maxTimes[activeTrayIndex] ? new Color(0.95f, 0.2f, 0.2f, 1f) : new Color(0.95f, 0.75f, 0.25f, 1f));
            }
            if (timerStatusText != null)
            {
                timerStatusText.text = $"Đang nhúng {trayNames[activeTrayIndex]}: {soakTimer:F1}s (Bấm lại để NHẤC LÊN!)";
            }

            // Quá giây ở Khay A -> ảnh cháy đen ngay!
            if (soakTimer > maxTimes[activeTrayIndex] + 0.8f)
            {
                FailAndRuined(
                    activeTrayIndex == 0 ? spriteStep1Burned : spriteBlankPaper,
                    activeTrayIndex == 0
                        ? "Quá 3 giây! Ảnh bị CHÁY ĐEN trong dung dịch hiện hình. Hãy bấm Lấy giấy ảnh mới!"
                        : "Ngâm quá lâu khiến hóa chất làm hỏng ảnh! Hãy lấy giấy ảnh mới để rửa lại."
                );
            }
        }
    }

    public void OnInsertPaperClicked()
    {
        if (hasPaperInserted) return;

        bool holdingPaper = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(requiredPaperID);
        if (holdingPaper)
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            hasPaperInserted = true;
            CheckReadyToDevelop();
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Chưa cầm Giấy ảnh trắng! Hãy nhìn trên mặt bàn bên phải của Buồng tối (gần máy phóng ảnh) để nhặt Giấy ảnh trắng vào túi đồ rồi chọn đặt vào đây.", 0f);
        }
    }

    public void OnInsertFilmClicked()
    {
        if (hasFilmInserted) return;

        bool holdingFilm = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(requiredFilmID);
        if (holdingFilm)
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            hasFilmInserted = true;
            CheckReadyToDevelop();
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Hãy chọn Cuộn phim (cuon_phim) trong thanh túi đồ rồi bấm vào đây!", 0f);
        }
    }

    private void CheckReadyToDevelop()
    {
        if (hasPaperInserted && hasFilmInserted)
        {
            isHoldingWithTongs = false;
            currentStep = 0;
            if (livePhotoPreview != null) livePhotoPreview.sprite = spriteBlankPaper;
            RefreshUI();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã rọi Cuộn phim lên Giấy ảnh trắng! Bây giờ hãy bấm vào KẸP GẮP PHIM để kẹp tờ giấy ảnh trước khi nhúng hóa chất.", 0f);
        }
        else
        {
            RefreshUI();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                hasPaperInserted ? "Đã đặt Giấy ảnh trắng! Giờ chọn Cuộn phim (cuon_phim) lắp vào máy rọi." : "Đã lắp Cuộn phim! Giờ chọn Giấy ảnh trắng đặt xuống bên dưới.", 0f);
        }
    }

    public void OnGrabWithTongsClicked()
    {
        if (!hasPaperInserted || !hasFilmInserted || isCompleted || isHoldingWithTongs) return;

        isHoldingWithTongs = true;
        RefreshUI();
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Đã kẹp giấy ảnh vào Kẹp gắp phim! Nhúng theo thứ tự bảng trên tường: Khay A (3s) -> Khay B (1s) -> Khay C (2s).", 0f);
    }

    public void OnRetryBlankPaper()
    {
        isFailedBurnedOrRuined = false;
        activeTrayIndex = -1;
        currentStep = 0;
        soakTimer = 0f;
        if (livePhotoPreview != null) livePhotoPreview.sprite = spriteBlankPaper;
        if (timerFillBar != null) timerFillBar.fillAmount = 0f;
        if (tongsHolderTransform != null) tongsHolderTransform.anchoredPosition = new Vector2(0f, 80f);
        RefreshUI();
    }

    public void OnTrayClicked(int trayIdx)
    {
        if (!hasPaperInserted || !hasFilmInserted || isCompleted || isFailedBurnedOrRuined) return;

        if (!isHoldingWithTongs)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Không được chạm tay trần vào hóa chất! Hãy bấm vào KẸP GẮP PHIM để kẹp tờ ảnh trước.", 0f);
            return;
        }

        // Đang nhúng ở khay này -> Nhấc kẹp gắp lên & kiểm tra thời gian
        if (activeTrayIndex == trayIdx)
        {
            float t = soakTimer;
            activeTrayIndex = -1;
            if (tongsHolderTransform != null) tongsHolderTransform.anchoredPosition = new Vector2(trayPositionsX[trayIdx], 80f);

            if (t < minTimes[trayIdx])
            {
                FailAndRuined(spriteBlankPaper, $"Nhấc quá sớm ({t:F1}s, cần ~{targetTimes[trayIdx]}s)! Ảnh vẫn trắng xóa, hãy lấy giấy mới.");
            }
            else if (t > maxTimes[trayIdx])
            {
                FailAndRuined(
                    trayIdx == 0 ? spriteStep1Burned : spriteBlankPaper,
                    trayIdx == 0
                        ? $"Ngâm quá lâu ({t:F1}s > 3s)! Ảnh đã CHÁY ĐEN. Bấm Lấy giấy mới để thử lại!"
                        : $"Ngâm quá thời gian ({t:F1}s)! Ảnh bị hỏng, hãy lấy giấy mới."
                );
            }
            else
            {
                currentStep++;
                // Cập nhật hình ảnh giấy ảnh tương ứng sau từng khay!
                if (livePhotoPreview != null)
                {
                    if (currentStep == 1) livePhotoPreview.sprite = spriteStep1Blurred;      // Sau Khay A: Mờ tối
                    else if (currentStep == 2) livePhotoPreview.sprite = spriteStep2Faint;   // Sau Khay B: Hiện mờ ADN & hoa đỏ
                    else if (currentStep == 3) livePhotoPreview.sprite = spriteStep3Final;   // Sau Khay C: Hoàn thiện
                }

                if (currentStep >= 3)
                {
                    CompleteDeveloping();
                }
                else
                {
                    if (timerStatusText != null)
                    {
                        timerStatusText.text = currentStep == 1
                            ? "Bước 1 đạt! Ảnh hiện mảng mờ. Tiếp theo nhúng vào Khay B (Nước sạch - 1s)!"
                            : "Bước 2 đạt! Hình ảnh đã mờ hiện ra. Tiếp theo nhúng vào Khay C (Cố định - 2s)!";
                    }
                    RefreshUI();
                }
            }
            return;
        }

        if (activeTrayIndex >= 0)
        {
            FailAndRuined(spriteBlankPaper, "Chưa nhấc kẹp phim khỏi khay cũ! Ảnh bị hỏng trắng xóa.");
            return;
        }

        // Sai thứ tự khay -> giấy ảnh trắng xóa!
        if (trayIdx != currentStep)
        {
            FailAndRuined(spriteBlankPaper, "Sai thứ tự khay hóa chất! Tờ ảnh trở nên trắng xóa. Phải theo thứ tự: A -> B -> C.");
            return;
        }

        // Bắt đầu nhúng kẹp gắp xuống khay
        activeTrayIndex = trayIdx;
        soakTimer = 0f;
        if (tongsHolderTransform != null) tongsHolderTransform.anchoredPosition = new Vector2(trayPositionsX[trayIdx], 22f);
        if (audioSource != null && waterSplashSfx != null) audioSource.PlayOneShot(waterSplashSfx);
        RefreshUI();
    }

    private void FailAndRuined(Sprite ruinedSprite, string msg)
    {
        isFailedBurnedOrRuined = true;
        activeTrayIndex = -1;
        soakTimer = 0f;
        if (livePhotoPreview != null && ruinedSprite != null) livePhotoPreview.sprite = ruinedSprite;
        if (timerStatusText != null) timerStatusText.text = msg;
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(msg, 0f);
        RefreshUI();
    }

    private void CompleteDeveloping()
    {
        isCompleted = true;
        Man4GameState.HasDevelopedPhoto = true;
        if (developedPhotoResultObj != null) developedPhotoResultObj.SetActive(true);
        if (traysLayer != null) traysLayer.SetActive(false);

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Elias: \"VOSS, E... đó là tên viết tắt của con gái tôi. Con bé là nguồn gốc của virus này! Hãy nhặt Giấy ảnh đã rửa và mang mẫu máu đi soi Kính hiển vi.\"", 0f);
    }

    private void RefreshUI()
    {
        bool readyToWash = hasPaperInserted && hasFilmInserted;
        if (insertLayer != null) insertLayer.SetActive(!readyToWash);
        if (traysLayer != null) traysLayer.SetActive(readyToWash && !isCompleted);

        if (insertPaperSlotImage != null)
            insertPaperSlotImage.color = hasPaperInserted ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        if (insertFilmSlotImage != null)
            insertFilmSlotImage.color = hasFilmInserted ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        if (insertPaperStatusText != null)
            insertPaperStatusText.text = hasPaperInserted ? "[OK] Đã đặt Giấy ảnh trắng" : "1. Đặt Giấy ảnh trắng";
        if (insertFilmStatusText != null)
            insertFilmStatusText.text = hasFilmInserted ? "[OK] Đã lắp Cuộn phim" : "2. Lắp Cuộn phim";

        if (tongsGrabButton != null)
        {
            tongsGrabButton.gameObject.SetActive(!isHoldingWithTongs && !isFailedBurnedOrRuined);
        }
        if (tongsHolderTransform != null)
        {
            tongsHolderTransform.gameObject.SetActive(isHoldingWithTongs || isFailedBurnedOrRuined);
        }
        if (retryPaperButtonObj != null)
        {
            retryPaperButtonObj.SetActive(isFailedBurnedOrRuined);
        }

        if (stepIndicatorText != null && !isCompleted)
        {
            if (isFailedBurnedOrRuined)
                stepIndicatorText.text = "Giấy ảnh đã hỏng! Bấm 'Lấy giấy ảnh mới' để làm lại.";
            else if (!isHoldingWithTongs)
                stepIndicatorText.text = "Bấm vào KẸP GẮP PHIM bên phải để kẹp tờ Giấy ảnh trắng";
            else
                stepIndicatorText.text = currentStep < 3
                    ? $"Bước {currentStep + 1}/3: {(activeTrayIndex == currentStep ? "Đang ngâm... Canh vùng XANH để nhấc!" : "Bấm " + trayNames[currentStep])}"
                    : "Hoàn thành!";
        }

        for (int i = 0; i < 3; i++)
        {
            if (trayButtonLabels != null && i < trayButtonLabels.Length && trayButtonLabels[i] != null)
            {
                if (activeTrayIndex == i)
                    trayButtonLabels[i].text = "NHẤC KẸP LÊN!";
                else if (i < currentStep)
                    trayButtonLabels[i].text = "[XONG] " + trayNames[i];
                else
                    trayButtonLabels[i].text = trayNames[i];
            }
        }
    }
}
