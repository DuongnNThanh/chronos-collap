using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase 3 - Câu đố 5: Bàn điều chế Vaccine cận cảnh kiểu Rusty Lake (3 trạm trực tiếp trên mặt bàn, không chia tab nút giả):
/// - Trạm 1 (Trái - Cối sứ): Bỏ Hoa Rễ Đỏ (hoa_re_do) vào cối -> Dùng Chày sứ (chay_gia) giã nát (6 nhịp) ->
///   Hiệu ứng Bột Hoa Rễ Đỏ (bot_hoa_do) rơi từ trên xuống mặt bàn cạnh cối để người chơi click nhặt!
/// - Trạm 2 (Giữa - Đèn cồn & Giá ống nghiệm): Bỏ Bột Hoa (bot_hoa_do) + Cồn Y Tế (con_y_te) vào ống nghiệm ->
///   Vặn lửa Đèn cồn giữ nhiệt trong vùng Vàng lý tưởng đủ 5 giây -> Click thu Ống nghiệm Dung dịch chiết xuất (dung_dich_chiet_xuat).
/// - Trạm 3 (Phải - Phễu lọc & Ống tiêm chia vạch): Kéo thả (hoặc click) Dung dịch chiết xuất vào Phễu lọc đủ 4 LẦN (4ml) ->
///   Mỗi lần rót nhỏ 1 giọt huyết thanh đỏ dâng thêm 1ml -> Đủ 4ml thì click thu Ống tiêm Vaccine (ong_tiem_vaccine)!
/// </summary>
public class VaccineCraftPuzzle : MonoBehaviour
{
    [Header("--- Mã vật phẩm ---")]
    public string flowerID = "hoa_re_do";
    public string pestleID = "chay_gia";
    public string powderID = "bot_hoa_do";
    public string alcoholID = "con_y_te";
    public string extractID = "dung_dich_chiet_xuat";
    public string emptySyringeID = "ong_tiem";
    public string vaccineID = "ong_tiem_vaccine";

    [Header("--- Trạm 1: Cối & Chày giã hoa (Bên trái) ---")]
    public Image mortarImage;
    public Sprite emptyMortarSprite;
    public Sprite crushedMortarSprite;       // coi_chay_hoa_do.png
    public GameObject flowerInMortarObj;     // Hoa rễ đỏ nằm trong cối trước khi nát
    public RectTransform pestleInMortarRect; // Chày sứ nện lên xuống khi giã
    public GameObject droppedPowderPickupObj;// Bột hoa rơi từ trên xuống mặt bàn để user nhặt!

    [Header("--- Trạm 2: Đèn cồn & Ống nghiệm đun sôi (Ở giữa) ---")]
    public GameObject tubePowderLayerObj;    // Lớp bột đỏ dưới đáy ống nghiệm
    public Image tubeLiquidFillImage;        // Mức cồn + thảo dược đỏ trong ống nghiệm
    public RectTransform burnerFlameRect;    // Ngọn lửa đèn cồn bập bùng
    public GameObject boilControlsGroup;     // Thanh nhiệt kế 3 vùng + núm chỉnh bấc lửa
    public RectTransform heatNeedle;         // Kim nhiệt kế (-110 .. +110)
    public TextMeshProUGUI boilStatusText;
    public GameObject boiledExtractPickupObj;// Ống nghiệm dung dịch đã đun xong để nhặt!

    [Header("--- Trạm 3: Phễu lọc & Ống tiêm 4ml (Bên phải) ---")]
    public RectTransform pourVialAnimRect;   // Hình ống nghiệm nghiêng rót vào miệng phễu
    public RectTransform filterDropletRect;  // Giọt đỏ rơi từ cuống phễu xuống
    public Image syringeFilteredFillImage;   // Cột vaccine đỏ dâng dần (0 -> 4ml)
    public TextMeshProUGUI mlCounterText;    // Hiển thị "0 / 4 ml"
    public GameObject finalVaccinePickupObj; // Ống tiêm Vaccine 4ml hoàn thiện để nhặt!

    [Header("--- Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip grindSfx;

    // Giữ các trường cũ ẩn để tương thích nếu có tham chiếu cũ
    [HideInInspector] public GameObject step0PrepareLayer;
    [HideInInspector] public GameObject step1GrindLayer;
    [HideInInspector] public GameObject step2BoilLayer;
    [HideInInspector] public GameObject step3FilterLayer;
    [HideInInspector] public GameObject step4ResultLayer;
    [HideInInspector] public TextMeshProUGUI prepFlowerBtnText;
    [HideInInspector] public TextMeshProUGUI prepAlcoholBtnText;
    [HideInInspector] public TextMeshProUGUI prepSyringeBtnText;
    [HideInInspector] public RectTransform pestleTransform;
    [HideInInspector] public RectTransform mortarVisual;
    [HideInInspector] public TextMeshProUGUI grindCountText;
    [HideInInspector] public TextMeshProUGUI boilTimerText;
    [HideInInspector] public TextMeshProUGUI filterDropText;
    [HideInInspector] public GameObject vaccineSyringePickup;

    // Trạng thái Trạm 1 (Cối)
    private bool mortarHasFlower = false;
    private bool mortarHasPestle = false;
    private bool mortarFinished = false;
    private int grindClicks = 0;
    private const int RequiredGrinds = 6;
    private bool isMortarAnimating = false;

    // Trạng thái Trạm 2 (Đèn cồn & Ống nghiệm)
    private bool tubeHasPowder = false;
    private bool tubeHasAlcohol = false;
    private bool burnerLit = false;
    private bool boilFinished = false;
    private float heatNorm = 0.28f; // Vùng Vàng chuẩn: [0.36 .. 0.66], Quá lửa Đỏ: > 0.80
    private float boilSeconds = 0f;
    private const float RequiredBoilSeconds = 5.0f;

    // Trạng thái Trạm 3 (Phễu lọc 4 lần)
    private int pouredCount = 0;
    private bool isPouringAnim = false;
    private bool filterFinished = false;

    private Vector3 mortarOrigLocalPos;
    private bool hasCachedMortarPos = false;

    private void CacheMortarOrigPos()
    {
        if (!hasCachedMortarPos && mortarImage != null)
        {
            mortarOrigLocalPos = mortarImage.rectTransform.localPosition;
            hasCachedMortarPos = true;
        }
    }

    private void Awake()
    {
        CacheMortarOrigPos();
    }

    private void Start()
    {
        CacheMortarOrigPos();
        if (flowerInMortarObj != null) flowerInMortarObj.SetActive(false);
        if (pestleInMortarRect != null) pestleInMortarRect.gameObject.SetActive(false);
        if (droppedPowderPickupObj != null) droppedPowderPickupObj.SetActive(false);

        if (tubePowderLayerObj != null) tubePowderLayerObj.SetActive(false);
        if (tubeLiquidFillImage != null) tubeLiquidFillImage.gameObject.SetActive(false);
        if (burnerFlameRect != null) burnerFlameRect.gameObject.SetActive(false);
        if (boilControlsGroup != null) boilControlsGroup.SetActive(false);
        if (boiledExtractPickupObj != null) boiledExtractPickupObj.SetActive(false);

        if (pourVialAnimRect != null) pourVialAnimRect.gameObject.SetActive(false);
        if (filterDropletRect != null) filterDropletRect.gameObject.SetActive(false);
        if (syringeFilteredFillImage != null) syringeFilteredFillImage.fillAmount = 0f;
        if (finalVaccinePickupObj != null) finalVaccinePickupObj.SetActive(false);

        UpdateMlText();
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!isMortarAnimating && !isPouringAnim) gameObject.SetActive(false);
            return;
        }
#endif

        // Xử lý đun sôi trực tiếp ở Trạm 2 khi đèn cồn đang cháy
        if (burnerLit && !boilFinished)
        {
            // Lửa tự giảm nhẹ + dao động tự nhiên
            heatNorm += (-0.075f + Mathf.Sin(Time.time * 5f) * 0.045f) * Time.deltaTime;
            heatNorm = Mathf.Clamp(heatNorm, 0.08f, 0.96f);

            // Co giãn ngọn lửa theo độ lớn của bấc đèn cồn!
            if (burnerFlameRect != null)
            {
                float fScaleY = Mathf.Lerp(0.45f, 1.55f, heatNorm) + Mathf.Sin(Time.time * 18f) * 0.06f;
                float fScaleX = Mathf.Lerp(0.65f, 1.25f, heatNorm);
                burnerFlameRect.localScale = new Vector3(fScaleX, fScaleY, 1f);
            }

            if (heatNeedle != null)
            {
                heatNeedle.anchoredPosition = new Vector2(0f, (heatNorm - 0.5f) * 180f);
            }

            if (heatNorm > 0.80f)
            {
                // Lửa quá to vào vùng Đỏ -> sôi trào, hạ lửa về mức nhỏ đun lại 5s
                heatNorm = 0.25f;
                boilSeconds = 0f;
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Lửa lớn quá làm dung dịch sôi trào! Đã vặn nhỏ bấc lại — hãy giữ kim nhiệt ổn định trong VÙNG VÀNG đủ 5 giây!", 0f);
            }
            else if (heatNorm >= 0.36f && heatNorm <= 0.66f)
            {
                boilSeconds += Time.deltaTime;
                if (boilStatusText != null)
                    boilStatusText.text = $"Đang sôi chuẩn: {boilSeconds:F1} / 5.0s";

                if (boilSeconds >= RequiredBoilSeconds)
                {
                    CompleteBoilingStage();
                }
            }
            else
            {
                if (boilStatusText != null)
                    boilStatusText.text = heatNorm < 0.36f ? "Lửa còn yếu (Tăng bấc +)" : "Lửa hơi cao (Giảm bấc -)";
            }
        }
    }

    // =====================================================================
    //  TRẠM 1: CỐI SỨ & CHÀY GIÃ HOA RỄ ĐỎ -> BỘT HOA RƠI XUỐNG BÀN
    // =====================================================================
    public bool HandleMortarItemDrop(string itemID)
    {
        if (mortarFinished || isMortarAnimating) return false;

        if (!mortarHasFlower && itemID == flowerID)
        {
            ConsumeItemFromInventory(flowerID);
            mortarHasFlower = true;
            if (flowerInMortarObj != null) flowerInMortarObj.SetActive(true);
            PlayClick();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã đặt Hoa Rễ Đỏ vào lòng cối sứ! Hãy lấy Cái chày giã nhuyễn bông hoa.", 0f);
            return true;
        }

        if (mortarHasFlower && itemID == pestleID)
        {
            if (!mortarHasPestle)
            {
                ConsumeItemFromInventory(pestleID);
                mortarHasPestle = true;
                if (pestleInMortarRect != null) pestleInMortarRect.gameObject.SetActive(true);
            }
            PerformOneGrindHit();
            return true;
        }

        return false;
    }

    public void OnMortarStationClicked()
    {
        if (mortarFinished || isMortarAnimating) return;

        if (!mortarHasFlower)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(flowerID))
            {
                HandleMortarItemDrop(flowerID);
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Cối sứ đang trống. Cho nguyên liệu cần thiết vào", 0f);
            }
            return;
        }

        if (!mortarHasPestle)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(pestleID))
            {
                HandleMortarItemDrop(pestleID);
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Cần có Cái chày sứ để giã hoa! (Hãy nhặt Cái chày nằm trên mặt bàn phòng thí nghiệm).", 0f);
            }
            return;
        }

        PerformOneGrindHit();
    }

    private void PerformOneGrindHit()
    {
        CacheMortarOrigPos();
        grindClicks++;
        if (audioSource != null && grindSfx != null) audioSource.PlayOneShot(grindSfx, 0.9f);
        else PlayClick();

        StartCoroutine(PestlePoundAnimRoutine(grindClicks >= RequiredGrinds));
    }

    private IEnumerator PestlePoundAnimRoutine(bool finishAfterHit)
    {
        isMortarAnimating = true;

        if (pestleInMortarRect != null)
        {
            Vector2 upPos = new Vector2(36f, 68f);
            Vector2 downPos = new Vector2(10f, 18f);
            float t = 0f;
            while (t < 0.14f)
            {
                t += Time.deltaTime;
                float u = Mathf.Sin((t / 0.14f) * Mathf.PI);
                pestleInMortarRect.anchoredPosition = Vector2.Lerp(upPos, downPos, u);
                if (mortarImage != null)
                {
                    mortarImage.rectTransform.localPosition = mortarOrigLocalPos + new Vector3(Random.Range(-3f, 3f), Random.Range(-2f, 2f), 0f);
                }
                yield return null;
            }
            pestleInMortarRect.anchoredPosition = upPos;
        }

        if (mortarImage != null) mortarImage.rectTransform.localPosition = mortarOrigLocalPos;

        // Nửa chừng giã nát chuyển cối sang hình cối đầy bã hoa đỏ (coi_chay_hoa_do.png)
        if (grindClicks >= 3 && crushedMortarSprite != null && mortarImage != null)
        {
            if (flowerInMortarObj != null) flowerInMortarObj.SetActive(false);
            if (pestleInMortarRect != null) pestleInMortarRect.gameObject.SetActive(false); // Vì coi_chay_hoa_do.png đã vẽ sẵn chày trong cối!
            mortarImage.sprite = crushedMortarSprite;
        }

        if (finishAfterHit)
        {
            mortarFinished = true;
            // Hiệu ứng Bột Hoa Rễ Đỏ rơi từ trên xuống mặt bàn cạnh cối để người chơi click nhặt!
            if (droppedPowderPickupObj != null)
            {
                droppedPowderPickupObj.SetActive(true);
                droppedPowderPickupObj.transform.SetAsLastSibling();
                RectTransform pRt = droppedPowderPickupObj.GetComponent<RectTransform>();
                if (pRt != null)
                {
                    Vector2 targetPos = pRt.anchoredPosition;
                    Vector2 startPos = targetPos + new Vector2(-45f, 145f);
                    float dElapsed = 0f;
                    float dDur = 0.44f;
                    while (dElapsed < dDur)
                    {
                        dElapsed += Time.deltaTime;
                        float u = Mathf.Clamp01(dElapsed / dDur);
                        float bounce = 1f - Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2.2f)) * (1f - u);
                        pRt.anchoredPosition = Vector2.Lerp(startPos, targetPos, bounce);
                        yield return null;
                    }
                    pRt.anchoredPosition = targetPos;
                }
            }

            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Hoa Rễ Đỏ đã giã mịn thành bột và rơi ra đĩa bên cạnh cối! Hãy click nhặt Bột Hoa Rễ Đỏ rồi cho vào Ống nghiệm trên Đèn cồn.", 0f);
        }

        isMortarAnimating = false;
    }

    // =====================================================================
    //  TRẠM 2: ĐÈN CỒN & GIÁ ỐNG NGHIỆM (BỘT HOA + CỒN Y TẾ -> ĐUN SÔI)
    // =====================================================================
    public bool HandleBurnerItemDrop(string itemID)
    {
        if (boilFinished) return false;

        if (!tubeHasPowder && itemID == powderID)
        {
            ConsumeItemFromInventory(powderID);
            tubeHasPowder = true;
            if (tubePowderLayerObj != null) tubePowderLayerObj.SetActive(true);
            PlayClick();
            CheckReadyToLightBurner();
            return true;
        }

        if (!tubeHasAlcohol && itemID == alcoholID)
        {
            ConsumeItemFromInventory(alcoholID);
            tubeHasAlcohol = true;
            if (tubeLiquidFillImage != null)
            {
                tubeLiquidFillImage.gameObject.SetActive(true);
                tubeLiquidFillImage.color = tubeHasPowder
                    ? new Color(0.72f, 0.12f, 0.18f, 0.88f)
                    : new Color(0.78f, 0.88f, 0.92f, 0.65f);
            }
            PlayClick();
            CheckReadyToLightBurner();
            return true;
        }

        return false;
    }

    public void OnBurnerStationClicked()
    {
        if (boilFinished) return;

        if (InventoryManager.Instance != null)
        {
            if (!tubeHasPowder && InventoryManager.Instance.IsHoldingItem(powderID))
            {
                HandleBurnerItemDrop(powderID);
                return;
            }
            if (!tubeHasAlcohol && InventoryManager.Instance.IsHoldingItem(alcoholID))
            {
                HandleBurnerItemDrop(alcoholID);
                return;
            }
        }

        if (!tubeHasPowder || !tubeHasAlcohol)
        {
            string missing = (!tubeHasPowder && !tubeHasAlcohol)
                ? "Bột Hoa Rễ Đỏ và Cồn y tế"
                : (!tubeHasPowder ? "Bột Hoa Rễ Đỏ" : "Cồn y tế");
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                $"Ống nghiệm chưa đủ nguyên liệu để đun! Xem lại công thức", 0f);
            return;
        }

        if (!burnerLit)
        {
            LightBurner();
        }
        else
        {
            // Click trực tiếp vào thân/núm đèn cồn cũng vặn nhích bấc lửa lên!
            OnAdjustHeat(0.14f);
        }
    }

    private void CheckReadyToLightBurner()
    {
        if (tubeHasPowder && tubeHasAlcohol && tubeLiquidFillImage != null)
        {
            tubeLiquidFillImage.color = new Color(0.72f, 0.12f, 0.18f, 0.90f);
        }

        if (tubeHasPowder && tubeHasAlcohol)
        {
            LightBurner();
        }
        else if (tubeHasPowder)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã cho Bột Hoa Rễ Đỏ vào ống nghiệm! Hãy đổ thêm Cồn y tế vào để đun chiết xuất.", 0f);
        }
        else if (tubeHasAlcohol)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã rót Cồn y tế vào ống nghiệm! Hãy cho thêm Bột Hoa Rễ Đỏ (giã từ cối) vào.", 0f);
        }
    }

    private void LightBurner()
    {
        burnerLit = true;
        heatNorm = 0.34f;
        boilSeconds = 0f;
        if (burnerFlameRect != null) burnerFlameRect.gameObject.SetActive(true);
        if (boilControlsGroup != null) boilControlsGroup.SetActive(true);
        PlayClick();

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Đèn cồn đã cháy! Hãy vặn bấc (Lửa - / Lửa +) giữ kim nhiệt ổn định ở VÙNG VÀNG trong 5 giây để chiết xuất kháng thể.", 0f);
    }

    public void OnAdjustHeat(float delta)
    {
        if (!burnerLit || boilFinished) return;
        heatNorm = Mathf.Clamp(heatNorm + delta, 0.08f, 0.95f);
        PlayClick();
    }

    private void CompleteBoilingStage()
    {
        burnerLit = false;
        boilFinished = true;

        if (burnerFlameRect != null) burnerFlameRect.gameObject.SetActive(false);
        if (boilControlsGroup != null) boilControlsGroup.SetActive(false);
        if (tubePowderLayerObj != null) tubePowderLayerObj.SetActive(false);
        if (tubeLiquidFillImage != null) tubeLiquidFillImage.gameObject.SetActive(false);

        if (boiledExtractPickupObj != null)
        {
            boiledExtractPickupObj.SetActive(true);
        }

        PlayClick();
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Chiết xuất đã sôi chín hoàn hảo! Hãy click nhấc Ống nghiệm Dung dịch chiết xuất ra rồi rót vào Phễu lọc bên phải (4 lần = 4ml).", 0f);
    }

    // =====================================================================
    //  TRẠM 3: PHỄU LỌC & ỐNG TIÊM (KÉO/CLICK DUNG DỊCH 4 LẦN -> VACCINE 4ML)
    // =====================================================================
    public bool HandleFunnelItemDrop(string itemID)
    {
        if (filterFinished || isPouringAnim) return false;

        if (itemID == extractID)
        {
            PourOneMilliliterIntoFunnel();
            return true;
        }

        if (itemID == emptySyringeID)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Ống đong chia vạch đã sẵn sàng dưới phễu lọc! Hãy rót Dung dịch chiết xuất (đã đun sôi) vào miệng phễu đủ 4 lần.", 0f);
            return true;
        }

        return false;
    }

    public void OnFunnelStationClicked()
    {
        if (filterFinished || isPouringAnim) return;

        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(extractID))
        {
            PourOneMilliliterIntoFunnel();
            return;
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            $"Phễu lọc tinh khiết: cần cho đủ liệu lượng ml dung dịch đã đun để vacine ở trạng thái tốt nhất!", 0f);
    }

    private void PourOneMilliliterIntoFunnel()
    {
        if (!Man4GameState.HasGenReport && pouredCount == 0)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Khoan đã! Mình cần soi Kính hiển vi và hoàn thành Báo cáo Gen của Elias trước để biết chính xác liều lượng bao nhiêu ml!", 0f);
            return;
        }

        StartCoroutine(PourSingleDropRoutine());
    }

    private IEnumerator PourSingleDropRoutine()
    {
        isPouringAnim = true;
        pouredCount++;

        // 1. Ống nghiệm nghiêng rót dung dịch đỏ vào miệng phễu
        if (pourVialAnimRect != null)
        {
            pourVialAnimRect.gameObject.SetActive(true);
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                float u = t / 0.25f;
                pourVialAnimRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-20f, -68f, u));
                yield return null;
            }
        }

        PlayClick();

        // 2. Giọt huyết thanh đỏ rơi từ cuống phễu xuống lòng ống tiêm bên dưới
        if (filterDropletRect != null)
        {
            filterDropletRect.gameObject.SetActive(true);
            Vector2 dFrom = new Vector2(0f, 18f);
            Vector2 dTo = new Vector2(0f, -95f);
            float dt = 0f;
            while (dt < 0.28f)
            {
                dt += Time.deltaTime;
                float u = dt / 0.28f;
                filterDropletRect.anchoredPosition = Vector2.Lerp(dFrom, dTo, u * u);
                yield return null;
            }
            filterDropletRect.gameObject.SetActive(false);
        }

        if (pourVialAnimRect != null) pourVialAnimRect.gameObject.SetActive(false);

        // 3. Mức Vaccine trong thân ống tiêm dưới phễu dâng lên (1ml -> 2ml -> 3ml -> 4ml)
        if (syringeFilteredFillImage != null)
        {
            syringeFilteredFillImage.fillAmount = Mathf.Clamp01(pouredCount / 5f);
        }
        UpdateMlText();

        if (pouredCount >= 4)
        {
            filterFinished = true;
            // Tiêu thụ ống nghiệm chiết xuất (và ống tiêm rỗng nếu có trong túi)
            ConsumeItemFromInventory(extractID);
            if (InventoryManager.Instance != null && InventoryManager.Instance.HasItem(emptySyringeID))
            {
                InventoryManager.Instance.RemoveItem(emptySyringeID);
            }

            if (finalVaccinePickupObj != null)
            {
                finalVaccinePickupObj.SetActive(true);
            }

            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đúng chuẩn 4ml Vaccine tinh khiết! Hãy click thu lấy Ống tiêm Vaccine (4ml) rồi mang sang Hệ thống thông gió ở phòng bệnh nhân!", 0f);
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                $"Đã lọc được {pouredCount} ml / 4 ml. Hãy rót tiếp vào phễu lọc thêm {4 - pouredCount} lần nữa!", 0f);
        }

        isPouringAnim = false;
    }

    private void UpdateMlText()
    {
        if (mlCounterText != null)
        {
            mlCounterText.text = $"{pouredCount} ml";
            mlCounterText.color = pouredCount == 4
                ? new Color(0.35f, 1f, 0.55f, 1f)
                : new Color(0.95f, 0.90f, 0.78f, 0.95f);
        }
    }

    // Các hàm cũ giữ lại làm cầu nối an toàn
    public void OnAddFlower() => HandleMortarItemDrop(flowerID);
    public void OnAddAlcohol() => HandleBurnerItemDrop(alcoholID);
    public void OnAddSyringe() => OnFunnelStationClicked();
    public void OnGrindClick() => OnMortarStationClicked();
    public void OnAddDropClick() => OnFunnelStationClicked();
    public void OnConfirmFilter() => OnFunnelStationClicked();

    private void ConsumeItemFromInventory(string id)
    {
        if (InventoryManager.Instance == null) return;
        if (InventoryManager.Instance.IsHoldingItem(id))
            InventoryManager.Instance.ConsumeSelectedItem();
        else
            InventoryManager.Instance.RemoveItem(id);
    }

    private void PlayClick()
    {
        AudioClip clickClip = Resources.Load<AudioClip>("SFX/ui_click");
        if (clickClip != null) AudioManager.Play(clickClip);
    }
}

/// <summary>
/// Bộ nhận kéo-thả cho từng Trạm (Cối / Đèn cồn / Phễu lọc) trên Bàn điều chế Vaccine.
/// </summary>
public class VaccineStationDropZone : MonoBehaviour, IWorldItemDropTarget
{
    public enum StationType { Mortar, Burner, Funnel }
    public VaccineCraftPuzzle puzzle;
    public StationType stationType;

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (puzzle == null) return false;
        switch (stationType)
        {
            case StationType.Mortar:
                return puzzle.HandleMortarItemDrop(itemID);
            case StationType.Burner:
                return puzzle.HandleBurnerItemDrop(itemID);
            case StationType.Funnel:
                return puzzle.HandleFunnelItemDrop(itemID);
        }
        return false;
    }
}
