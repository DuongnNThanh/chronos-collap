using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase 3 - Câu đố 5: Điều chế Vaccine từ Hoa Rễ Đỏ (room_center).
/// Quy trình theo nhomgame5.docx:
/// - Lắp đủ 3 nguyên liệu: Hoa Rễ Đỏ (hoa_re_do), Cồn y tế (con_y_te), Ống tiêm rỗng (ong_tiem).
/// - Bước 1 (Giã hoa): Click giã vào cối 10 lần.
/// - Bước 2 (Đun sôi): Giữ kim nhiệt trong Vùng Vàng (0.35 - 0.65) đủ 5 giây. (Vào Vùng Đỏ -> bay hơi làm lại bước đun).
/// - Bước 3 (Lọc 4 giọt): Nhỏ từng giọt qua phễu vào ống tiêm đủ ĐÚNG 4 giọt (theo 4 gai protein) -> Thu được Ống tiêm Vaccine (ong_tiem_vaccine).
/// </summary>
public class VaccineCraftPuzzle : MonoBehaviour
{
    [Header("--- Nguyên liệu yêu cầu ---")]
    public string flowerID = "hoa_re_do";
    public string alcoholID = "con_y_te";
    public string syringeID = "ong_tiem";

    [Header("--- UI Steps ---")]
    public GameObject step0PrepareLayer;
    public GameObject step1GrindLayer;
    public GameObject step2BoilLayer;
    public GameObject step3FilterLayer;
    public GameObject step4ResultLayer;

    [Header("--- Step 0 Labels ---")]
    public TextMeshProUGUI prepFlowerBtnText;
    public TextMeshProUGUI prepAlcoholBtnText;
    public TextMeshProUGUI prepSyringeBtnText;

    [Header("--- Step 1 Grind ---")]
    public RectTransform pestleTransform; // Chày giã di chuyển nện xuống
    public RectTransform mortarVisual;
    public TextMeshProUGUI grindCountText;

    [Header("--- Step 2 Boil ---")]
    public RectTransform heatNeedle;      // Chạy từ -150 đến +150 px
    public TextMeshProUGUI boilTimerText;

    [Header("--- Step 3 Filter ---")]
    public TextMeshProUGUI filterDropText;

    [Header("--- Result ---")]
    public GameObject vaccineSyringePickup;

    [Header("--- Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip grindSfx;

    private bool hasFlower = false;
    private bool hasAlcohol = false;
    private bool hasSyringe = false;

    private int stage = 0; // 0: Chuẩn bị, 1: Giã, 2: Đun, 3: Lọc, 4: Xong
    private int grindCount = 0;
    private float heatNorm = 0.25f; // 0..1 (Vàng: 0.36..0.64, Đỏ: > 0.78)
    private float boilProgress = 0f;
    private int dropCount = 0;
    private Vector3 mortarOrigPos;

    private void Awake()
    {
        if (mortarVisual != null) mortarOrigPos = mortarVisual.localPosition;
    }

    private void Start()
    {
        if (vaccineSyringePickup != null) vaccineSyringePickup.SetActive(false);
        RefreshStage();
    }

    private void OnEnable()
    {
        RefreshStage();
        if (stage == 0)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Bàn điều chế Vaccine. Cần lắp đủ: Hoa Rễ Đỏ (hái từ ngực xác bác sĩ), Cồn y tế, và Ống tiêm rỗng.", 0f);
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

        if (stage == 2)
        {
            // Kim nhiệt có xu hướng nguội dần + dao động nhẹ do lửa bập bùng
            heatNorm += (-0.09f + Mathf.Sin(Time.time * 4.5f) * 0.05f) * Time.deltaTime;
            heatNorm = Mathf.Clamp01(heatNorm);

            if (heatNeedle != null)
            {
                heatNeedle.anchoredPosition = new Vector2((heatNorm - 0.5f) * 300f, 0f);
            }

            if (heatNorm > 0.78f)
            {
                // Quá nóng (Vùng Đỏ) -> bay hơi làm lại bước đun
                heatNorm = 0.25f;
                boilProgress = 0f;
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Nhiệt vào VÙNG ĐỎ! Dung dịch bay hơi hết rồi, hãy giữ lửa vừa phải ở VÙNG VÀNG!", 0f);
            }
            else if (heatNorm >= 0.36f && heatNorm <= 0.64f)
            {
                boilProgress += Time.deltaTime;
                if (boilProgress >= 5.0f)
                {
                    stage = 3;
                    dropCount = 0;
                    RefreshStage();
                    Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                        "Chiết xuất hoàn tất! Bây giờ lọc nhỏ đúng 4 giọt (4ml theo 4 gai protein) vào ống tiêm!", 0f);
                }
            }

            if (boilTimerText != null)
            {
                string zone = heatNorm < 0.36f ? "Quá nguội (Xanh)" : (heatNorm <= 0.64f ? "LÝ TƯỞNG (Vàng)" : "NGUY HIỂM (Đỏ)");
                boilTimerText.text = $"Trạng thái: {zone} | Tiến độ đun: {boilProgress:F1}s / 5.0s";
            }
        }
    }

    public void OnAddFlower()
    {
        if (hasFlower || stage != 0) return;
        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(flowerID))
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            hasFlower = true;
            CheckReadyToStart();
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Chọn Hoa Rễ Đỏ (hoa_re_do) trong túi đồ! (Hái trên ngực xác bác sĩ sau khi soi xong Kính hiển vi).", 0f);
        }
    }

    public void OnAddAlcohol()
    {
        if (hasAlcohol || stage != 0) return;
        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(alcoholID))
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            hasAlcohol = true;
            CheckReadyToStart();
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Chọn Cồn y tế (con_y_te) trong túi đồ (lấy từ Tủ thuốc)!", 0f);
        }
    }

    public void OnAddSyringe()
    {
        if (hasSyringe || stage != 0) return;
        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(syringeID))
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            hasSyringe = true;
            CheckReadyToStart();
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Chọn Ống tiêm rỗng (ong_tiem) trong túi đồ!", 0f);
        }
    }

    private void CheckReadyToStart()
    {
        RefreshStage();
        if (hasFlower && hasAlcohol && hasSyringe)
        {
            stage = 1;
            grindCount = 0;
            RefreshStage();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Đã đủ nguyên liệu! Bước 1: Click liên tục 10 lần để giã nát Hoa Rễ Đỏ trong cối.", 0f);
        }
    }

    public void OnGrindClick()
    {
        if (stage != 1) return;
        grindCount++;
        if (audioSource != null && grindSfx != null) audioSource.PlayOneShot(grindSfx);
        if (pestleTransform != null)
        {
            pestleTransform.anchoredPosition = (grindCount % 2 == 1)
                ? new Vector2(12f, 20f)
                : new Vector2(-6f, 52f);
        }
        if (mortarVisual != null)
        {
            mortarVisual.localPosition = mortarOrigPos + new Vector3(Random.Range(-6f, 6f), -5f, 0f);
        }
        if (grindCount >= 10)
        {
            if (mortarVisual != null) mortarVisual.localPosition = mortarOrigPos;
            stage = 2;
            heatNorm = 0.25f;
            boilProgress = 0f;
            RefreshStage();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Hoa đã nát mịn! Bước 2: Dùng nút Tăng/Giảm lửa để giữ kim nhiệt trong VÙNG VÀNG suốt 5 giây.", 0f);
        }
        else
        {
            RefreshStage();
        }
    }

    public void OnAdjustHeat(float delta)
    {
        if (stage != 2) return;
        heatNorm = Mathf.Clamp01(heatNorm + delta);
    }

    public void OnAddDropClick()
    {
        if (stage != 3) return;
        dropCount++;
        if (dropCount > 4)
        {
            dropCount = 0;
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Quá liều rồi! Dung dịch tràn ra ngoài (chỉ được nhỏ đúng 4 giọt tương ứng 4ml). Hãy lọc lại!", 0f);
        }
        RefreshStage();
    }

    public void OnConfirmFilter()
    {
        if (stage != 3) return;
        if (dropCount == 4)
        {
            stage = 4;
            if (vaccineSyringePickup != null) vaccineSyringePickup.SetActive(true);
            RefreshStage();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Elias: \"Đây là thứ duy nhất có thể cứu thế giới này. Nhưng liệu nó có cứu được con gái tôi?\" Hãy nhặt Ống tiêm Vaccine và mang ra Hệ thống thông gió (phòng phải)!", 0f);
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate($"Hiện mới có {dropCount} giọt! Theo Báo cáo gen, liều chuẩn phải đúng 4ml (4 giọt).", 0f);
        }
    }

    private void RefreshStage()
    {
        if (step0PrepareLayer != null) step0PrepareLayer.SetActive(stage == 0);
        if (step1GrindLayer != null) step1GrindLayer.SetActive(stage == 1);
        if (step2BoilLayer != null) step2BoilLayer.SetActive(stage == 2);
        if (step3FilterLayer != null) step3FilterLayer.SetActive(stage == 3);
        if (step4ResultLayer != null) step4ResultLayer.SetActive(stage == 4);

        if (prepFlowerBtnText != null) prepFlowerBtnText.text = hasFlower ? "[OK] Hoa Rễ Đỏ" : "Đặt Hoa Rễ Đỏ";
        if (prepAlcoholBtnText != null) prepAlcoholBtnText.text = hasAlcohol ? "[OK] Cồn Y Tế" : "Đặt Cồn Y Tế";
        if (prepSyringeBtnText != null) prepSyringeBtnText.text = hasSyringe ? "[OK] Ống Tiêm" : "Đặt Ống Tiêm";

        if (grindCountText != null) grindCountText.text = $"Click giã nát hoa: {grindCount} / 10";
        if (filterDropText != null) filterDropText.text = $"Số giọt đã lọc: {dropCount} ml (Mục tiêu: 4 ml)";
    }
}
