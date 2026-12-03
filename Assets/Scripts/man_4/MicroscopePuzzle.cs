using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Phase 2 - Câu đố 4: Kính hiển vi & Báo cáo Gen Virus X-1912 (Focus chuẩn Rusty Lake).
/// Tiến trình:
/// 1. Kính hiển vi đang bị thiếu 2 núm xoay ở 2 lỗ ren hai bên -> Lắp Núm xoay thô (trái) và Núm xoay tinh (phải).
/// 2. Đặt Lam kính trắng (lam_kinh_trang) lên thấu kính giữa -> Dùng Ống tiêm chứa máu (ong_tiem_mau) nhỏ giọt máu lên
///    chuyển thành Lam kính có mẫu máu (lam_kinh_co_mau), đồng thời trả Ống tiêm rỗng về túi đồ.
/// 3. Xoay trực tiếp 2 núm (Núm thô bước lớn, Núm tinh bước nhỏ) đưa Virus X-1912 vào vùng nét (viền xanh bật sáng).
/// 4. Hiện tờ Báo cáo Gen của Elias: người chơi nhập/chọn "Số gai: 4 gai" -> Hiện dòng chữ viết tay
///    "Vậy thì, liều vaccine phải: 4ml/người." -> Click thu tờ Báo cáo Gen (bao_cao_gen) vào túi đồ.
/// </summary>
public class MicroscopePuzzle : MonoBehaviour, IWorldItemDropTarget
{
    public string coarseKnobID = "num_xoay_tho";
    public string fineKnobID = "num_xoay_tinh";
    public string blankSlideID = "lam_kinh_trang";
    public string bloodSyringeID = "ong_tiem_mau";
    public string emptySyringeID = "ong_tiem";

    [Header("--- 1. Hai ổ lắp Núm xoay (Trái: Thô / Phải: Tinh) ---")]
    public RectTransform coarseKnobVisual;   // Núm bánh răng cưa bên trái
    public RectTransform fineKnobVisual;     // Núm vòng chia vạch bên phải
    public GameObject darkLensShutter;       // Màn tối che ống kính khi chưa lắp đủ 2 núm

    [Header("--- 2. Đặt Lam kính trắng & Nhỏ giọt máu ---")]
    public GameObject slideStageGroup;
    public Image slideDisplayImage;
    public Sprite blankSlideSprite;
    public Sprite bloodSlideSprite;
    public Sprite emptySyringeSprite;
    public RectTransform syringeDropperVisual;
    public RectTransform bloodDropletVisual;

    [Header("--- 3. Ống ngắm Virus & Viền xanh báo nét ---")]
    public GameObject virusScopeGroup;
    public RectTransform virusTransform;
    public Image virusImage;
    public Image greenFocusRingImage;        // vien_xanh_lay_net.png

    [Header("--- 4. Tờ Báo cáo Gen của Elias ---")]
    public GameObject genReportCardGroup;    // Khung tờ giấy bao_cao_gen_elias.png trượt lên
    public TextMeshProUGUI spikeInputValueText;
    public GameObject spikeAdjustButtonsRoot;
    public TextMeshProUGUI conclusionLineText;
    public Button collectReportButton;       // Click vào tờ báo cáo sau khi viết xong để nhặt vào túi đồ
    public Sprite genReportIconSprite;

    // Giữ các trường cũ để không lỗi nếu nơi khác tham chiếu
    [HideInInspector] public GameObject insertSlideLayer;
    [HideInInspector] public GameObject viewLayer;
    [HideInInspector] public Image focusRingImage;
    [HideInInspector] public TextMeshProUGUI focusStatusText;
    [HideInInspector] public Button[] spikeButtons = new Button[4];
    [HideInInspector] public TextMeshProUGUI[] spikeLabels = new TextMeshProUGUI[4];
    [HideInInspector] public GameObject genReportPickupObj;

    private bool hasCoarseKnob = false;
    private bool hasFineKnob = false;
    private bool hasBlankSlide = false;
    private bool hasBloodDrop = false;
    private bool isAnimating = false;
    private bool reportOpened = false;
    private bool reportSolved = false;
    private bool reportCollected = false;

    private float focusOffset = 51f; // Cần đưa vào [-4.5, +4.5] (51 = 3*18 - 3 -> buộc dùng cả Núm Thô & Núm Tinh!)
    private float coarseAngle = 0f;
    private float fineAngle = 0f;
    private int enteredSpikes = 0;

    public bool HasCoarseKnob => hasCoarseKnob;
    public bool HasFineKnob => hasFineKnob;
    public bool AreBothKnobsInstalled => hasCoarseKnob && hasFineKnob;
    public bool IsReadyToFocus => hasCoarseKnob && hasFineKnob && hasBlankSlide && hasBloodDrop && !isAnimating;

    private void Start()
    {
        if (syringeDropperVisual != null) syringeDropperVisual.gameObject.SetActive(false);
        if (bloodDropletVisual != null) bloodDropletVisual.gameObject.SetActive(false);
        if (genReportCardGroup != null) genReportCardGroup.SetActive(false);
        if (conclusionLineText != null) conclusionLineText.text = "";
        if (collectReportButton != null)
        {
            collectReportButton.gameObject.SetActive(false);
            collectReportButton.onClick.RemoveAllListeners();
            collectReportButton.onClick.AddListener(CollectCompletedReport);
        }

        RefreshVisuals();
    }

    private void OnEnable()
    {
        RefreshVisuals();
        if (!AreBothKnobsInstalled)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Kính hiển vi đang bị hỏng, hai ổ trục hai bên đều trống trơn. Cần tìm 2 núm xoay tiêu cự lắp vào trước!", 0f);
        }
        else if (!hasBlankSlide)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Hai núm xoay đã khớp! Giờ hãy đặt tấm Lam kính trắng lên bàn kính ở giữa.", 0f);
        }
        else if (!hasBloodDrop && !isAnimating)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Hãy dùng Ống tiêm chứa mẫu máu nhỏ một giọt máu lên tấm Lam kính trắng!", 0f);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame && !isAnimating)
            {
                gameObject.SetActive(false);
                return;
            }

            // Cho phép gõ trực tiếp phím số 0..9 khi tờ Báo cáo Gen đang mở!
            if (reportOpened && !reportSolved)
            {
                if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) SetEnteredSpikeCount(0);
                else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) SetEnteredSpikeCount(1);
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) SetEnteredSpikeCount(2);
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) SetEnteredSpikeCount(3);
                else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) SetEnteredSpikeCount(4);
                else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) SetEnteredSpikeCount(5);
                else if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) SetEnteredSpikeCount(6);
                else if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) SetEnteredSpikeCount(7);
                else if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) SetEnteredSpikeCount(8);
                else if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) SetEnteredSpikeCount(9);
            }
        }
#endif
    }

    // =====================================================================
    //  NHẬN KÉO-THẢ TỪ TÚI ĐỒ
    // =====================================================================
    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (isAnimating) return false;

        if (!hasCoarseKnob && itemID == coarseKnobID)
        {
            InstallKnob(true);
            return true;
        }
        if (!hasFineKnob && itemID == fineKnobID)
        {
            InstallKnob(false);
            return true;
        }
        if (itemID == blankSlideID)
        {
            if (!AreBothKnobsInstalled)
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Hãy lắp đủ 2 núm xoay tiêu cự vào hai lỗ hai bên trước khi đặt tiêu bản!", 0f);
                return true;
            }
            if (!hasBlankSlide)
            {
                SelectAndConsumeItem(blankSlideID);
                PlaceBlankSlide();
                return true;
            }
        }
        if (itemID == bloodSyringeID)
        {
            if (!AreBothKnobsInstalled || !hasBlankSlide)
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Cần lắp 2 núm xoay và đặt tấm Lam kính trắng lên trước khi nhỏ mẫu máu!", 0f);
                return true;
            }
            if (!hasBloodDrop)
            {
                SelectAndConsumeItem(bloodSyringeID);
                StartCoroutine(DropBloodAndZoomInRoutine());
                return true;
            }
        }

        return false;
    }

    private void SelectAndConsumeItem(string itemID)
    {
        if (InventoryManager.Instance == null) return;
        if (InventoryManager.Instance.IsHoldingItem(itemID))
        {
            InventoryManager.Instance.ConsumeSelectedItem();
        }
        else
        {
            InventoryManager.Instance.RemoveItem(itemID);
        }
    }

    // =====================================================================
    //  BƯỚC 1: LẮP 2 NÚM XOAY TRÁI (THÔ) & PHẢI (TINH)
    // =====================================================================
    public void OnLeftSocketClicked()
    {
        if (isAnimating) return;
        if (!hasCoarseKnob)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(coarseKnobID))
            {
                InstallKnob(true);
            }
            else if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(fineKnobID))
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Ổ bên trái có bánh răng lớn — đây là lỗ của Núm xoay tiêu cự THÔ (bánh răng cưa)!", 0f);
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Ổ trục bên trái đang trống. Hãy tìm Núm xoay tiêu cự thô (bánh răng) lắp vào đây!", 0f);
            }
        }
    }

    public void OnRightSocketClicked()
    {
        if (isAnimating) return;
        if (!hasFineKnob)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(fineKnobID))
            {
                InstallKnob(false);
            }
            else if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(coarseKnobID))
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Ổ bên phải có ren mịn — đây là lỗ của Núm xoay tiêu cự TINH (vòng chia độ)!", 0f);
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Ổ trục bên phải đang trống. Hãy tìm Núm xoay tiêu cự tinh (vòng chia vạch) lắp vào đây!", 0f);
            }
        }
    }

    private void InstallKnob(bool isCoarse)
    {
        if (isCoarse)
        {
            SelectAndConsumeItem(coarseKnobID);
            hasCoarseKnob = true;
        }
        else
        {
            SelectAndConsumeItem(fineKnobID);
            hasFineKnob = true;
        }

        PlayClickSfx();
        RefreshVisuals();

        if (AreBothKnobsInstalled)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Cạch! Cả 2 núm xoay đã lắp khớp, đèn kính hiển vi sáng lên rồi! Hãy đặt tấm Lam kính trắng vào giữa.", 0f);
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã lắp được 1 núm xoay! Vẫn còn thiếu 1 núm xoay ở lỗ đối diện.", 0f);
        }
    }

    // =====================================================================
    //  BƯỚC 2: ĐẶT LAM KÍNH TRẮNG & NHỎ MẪU MÁU
    // =====================================================================
    public void OnCenterLensClicked()
    {
        if (isAnimating) return;

        if (!AreBothKnobsInstalled)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(coarseKnobID))
            {
                InstallKnob(true);
                return;
            }
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(fineKnobID))
            {
                InstallKnob(false);
                return;
            }
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Kính hiển vi đang thiếu 2 núm xoay ở 2 lỗ bên trái và bên phải nên chưa hoạt động được!", 0f);
            return;
        }

        if (!hasBlankSlide)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(blankSlideID))
            {
                SelectAndConsumeItem(blankSlideID);
                PlaceBlankSlide();
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Cần có lam kính và mẫu máu đặt lên kính!", 0f);
            }
            return;
        }

        if (!hasBloodDrop)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(bloodSyringeID))
            {
                SelectAndConsumeItem(bloodSyringeID);
                StartCoroutine(DropBloodAndZoomInRoutine());
            }
            else if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(emptySyringeID))
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Ống tiêm đang rỗng! Hãy mang qua phòng bệnh nhân rút mẫu máu ở vùng cổ xác bác sĩ trước.", 0f);
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Hãy dùng Ống tiêm chứa mẫu máu nhỏ giọt máu lên tấm Lam kính trắng!", 0f);
            }
            return;
        }

        // Nếu đã lấy nét chuẩn mà chưa mở tờ Báo cáo Gen thì mở lên
        if (IsInFocus() && !reportOpened && !reportCollected)
        {
            OpenGenReportCard();
        }
    }

    public void OnInsertSlideClicked() => OnCenterLensClicked();

    private void PlaceBlankSlide()
    {
        PlayClickSfx();
        hasBlankSlide = true;
        RefreshVisuals();
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Tấm Lam kính trắng đã đặt lên kính. Giờ hãy lấy Ống tiêm đã rút máu nhỏ mẫu lên lam kính!", 0f);
    }

    private IEnumerator DropBloodAndZoomInRoutine()
    {
        isAnimating = true;

        // Trả lại Ống tiêm rỗng vào túi đồ để lát điều chế Vaccine Phase 3
        if (InventoryManager.Instance != null && emptySyringeSprite != null && !InventoryManager.Instance.HasItem(emptySyringeID))
        {
            InventoryManager.Instance.AddItem(emptySyringeSprite, emptySyringeID);
        }

        if (syringeDropperVisual != null)
        {
            syringeDropperVisual.gameObject.SetActive(true);
            Vector2 sFrom = new Vector2(140f, 185f);
            Vector2 sTo = new Vector2(85f, 108f);
            float t = 0f;
            while (t < 0.28f)
            {
                t += Time.deltaTime;
                syringeDropperVisual.anchoredPosition = Vector2.Lerp(sFrom, sTo, t / 0.28f);
                yield return null;
            }
            syringeDropperVisual.anchoredPosition = sTo;
        }

        if (bloodDropletVisual != null)
        {
            bloodDropletVisual.gameObject.SetActive(true);
            Vector2 dFrom = new Vector2(24f, 65f);
            Vector2 dTo = new Vector2(24f, 8f);
            float dt = 0f;
            while (dt < 0.26f)
            {
                dt += Time.deltaTime;
                float u = dt / 0.26f;
                bloodDropletVisual.anchoredPosition = Vector2.Lerp(dFrom, dTo, u * u);
                yield return null;
            }
            bloodDropletVisual.gameObject.SetActive(false);
        }

        PlayClickSfx();

        // Đổi sang Lam kính có mẫu máu đỏ tươi!
        if (slideDisplayImage != null && bloodSlideSprite != null)
        {
            slideDisplayImage.sprite = bloodSlideSprite;
            slideDisplayImage.color = Color.white;
        }

        yield return new WaitForSeconds(0.65f);
        if (syringeDropperVisual != null) syringeDropperVisual.gameObject.SetActive(false);

        hasBloodDrop = true;
        isAnimating = false;
        focusOffset = 51f;
        RefreshVisuals();

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Mẫu máu đã hiện dưới ống kính nhưng đang rất mờ! Hãy xoay Núm Thô (bên trái) và Núm Tinh (bên phải) cho đến khi ảnh sắc nét.", 0f);
    }

    // =====================================================================
    //  BƯỚC 3: XOAY 2 NÚM TIÊU CỰ ĐƯA VIRUS VÀO VÙNG NÉT
    // =====================================================================
    public void RotateCoarseKnob(int direction) // direction: +1 hoặc -1
    {
        if (!IsReadyToFocus || reportSolved) return;

        coarseAngle -= direction * 28f;
        if (coarseKnobVisual != null)
            coarseKnobVisual.localRotation = Quaternion.Euler(0f, 0f, coarseAngle);

        focusOffset = Mathf.Clamp(focusOffset + direction * 18f, -90f, 90f);
        PlayClickSfx();
        RefreshVisuals();
        CheckAutoOpenReportWhenSharp();
    }

    public void RotateFineKnob(int direction) // direction: +1 hoặc -1
    {
        if (!IsReadyToFocus || reportSolved) return;

        fineAngle -= direction * 14f;
        if (fineKnobVisual != null)
            fineKnobVisual.localRotation = Quaternion.Euler(0f, 0f, fineAngle);

        focusOffset = Mathf.Clamp(focusOffset + direction * 3f, -90f, 90f);
        PlayClickSfx();
        RefreshVisuals();
        CheckAutoOpenReportWhenSharp();
    }

    public void AdjustCoarse(float delta) => RotateCoarseKnob(delta >= 0 ? 1 : -1);
    public void AdjustFine(float delta) => RotateFineKnob(delta >= 0 ? 1 : -1);

    private bool IsInFocus() => Mathf.Abs(focusOffset) <= 4.5f;

    private void CheckAutoOpenReportWhenSharp()
    {
        if (IsInFocus() && !reportOpened && !reportCollected)
        {
            StartCoroutine(OpenReportDelayedRoutine());
        }
    }

    private IEnumerator OpenReportDelayedRoutine()
    {
        reportOpened = true;
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Viền xanh bật sáng — hình ảnh Virus X-1912 đã sắc nét hoàn toàn! Hãy đếm số gai nhô ra rồi ghi vào tờ Báo cáo Gen.", 0f);
        yield return new WaitForSeconds(0.85f);
        OpenGenReportCard();
    }

    // =====================================================================
    //  BƯỚC 4: ĐIỀN SỐ GAI VÀO BÁO CÁO GEN CỦA ELIAS (4 GAI -> 4ML/NGƯỜI)
    // =====================================================================
    private void OpenGenReportCard()
    {
        reportOpened = true;
        if (genReportCardGroup != null)
        {
            genReportCardGroup.SetActive(true);
            StartCoroutine(SlideInReportCard(genReportCardGroup.GetComponent<RectTransform>()));
        }
        UpdateSpikeInputDisplay();
    }

    private IEnumerator SlideInReportCard(RectTransform rt)
    {
        if (rt == null) yield break;
        Vector2 target = new Vector2(265f, -15f);
        Vector2 start = new Vector2(265f, -420f);
        float t = 0f;
        while (t < 0.36f)
        {
            t += Time.deltaTime;
            float u = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.36f), 3f);
            rt.anchoredPosition = Vector2.Lerp(start, target, u);
            yield return null;
        }
        rt.anchoredPosition = target;
    }

    public void ChangeEnteredSpikeCount(int delta)
    {
        if (reportSolved) return;
        int next = (enteredSpikes + delta) % 10;
        if (next < 0) next += 10;
        SetEnteredSpikeCount(next);
    }

    public void SetEnteredSpikeCount(int value)
    {
        if (reportSolved) return;
        enteredSpikes = Mathf.Clamp(value, 0, 9);
        PlayClickSfx();
        UpdateSpikeInputDisplay();

        if (enteredSpikes == 4)
        {
            reportSolved = true;
            Man4GameState.HasGenReport = true;
            if (spikeAdjustButtonsRoot != null) spikeAdjustButtonsRoot.SetActive(false);
            UpdateSpikeInputDisplay();
            StartCoroutine(RevealConclusionTextRoutine());
        }
    }

    private void UpdateSpikeInputDisplay()
    {
        if (spikeInputValueText == null) return;
        if (reportSolved)
        {
            spikeInputValueText.text = "Số gai:   <u> 4 </u>   gai";
            spikeInputValueText.color = new Color(0.14f, 0.10f, 0.07f, 0.98f);
        }
        else
        {
            string valStr = enteredSpikes == 0 ? "..." : enteredSpikes.ToString();
            spikeInputValueText.text = $"Số gai:   [ {valStr} ]   gai";
            spikeInputValueText.color = new Color(0.22f, 0.15f, 0.10f, 0.95f);
        }
    }

    private IEnumerator RevealConclusionTextRoutine()
    {
        string fullLine = "Vậy thì, liều vaccine phải: 4ml/người.";
        if (conclusionLineText != null)
        {
            conclusionLineText.text = "";
            for (int i = 1; i <= fullLine.Length; i++)
            {
                conclusionLineText.text = fullLine.Substring(0, i);
                yield return new WaitForSeconds(0.028f);
            }
        }

        if (collectReportButton != null)
        {
            collectReportButton.gameObject.SetActive(true);
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Elias: \"4 gai protein — liều vaccine phải đúng 4ml/người! Hãy click thu lại tờ Báo cáo Gen này.\"", 0f);
    }

    private void CollectCompletedReport()
    {
        if (reportCollected) return;
        reportCollected = true;
        Man4GameState.HasGenReport = true;

        if (InventoryManager.Instance != null && !InventoryManager.Instance.HasItem("bao_cao_gen"))
        {
            InventoryManager.Instance.AddItem(genReportIconSprite, "bao_cao_gen");
        }
        else
        {
            PlayClickSfx();
        }
        if (genReportCardGroup != null)
        {
            genReportCardGroup.SetActive(false);
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Đã điền số 4 gai và cập nhật liều chuẩn 4ml/người vào Báo cáo Gen trong túi đồ! Giờ hãy hái Hoa Rễ Đỏ và qua Bàn điều chế để lọc đúng 4ml Vaccine.", 0f);
    }

    private void RefreshVisuals()
    {
        if (coarseKnobVisual != null) coarseKnobVisual.gameObject.SetActive(hasCoarseKnob);
        if (fineKnobVisual != null) fineKnobVisual.gameObject.SetActive(hasFineKnob);

        if (darkLensShutter != null) darkLensShutter.SetActive(!AreBothKnobsInstalled);

        bool showSlideOnStage = AreBothKnobsInstalled && !hasBloodDrop;
        if (slideStageGroup != null) slideStageGroup.SetActive(showSlideOnStage);
        if (showSlideOnStage && slideDisplayImage != null)
        {
            if (!hasBlankSlide)
            {
                slideDisplayImage.sprite = blankSlideSprite;
                slideDisplayImage.color = new Color(1f, 1f, 1f, 0.18f); // Bóng mờ gợi ý đặt lam kính
            }
            else
            {
                slideDisplayImage.sprite = blankSlideSprite;
                slideDisplayImage.color = Color.white;
            }
        }

        bool showVirusScope = AreBothKnobsInstalled && hasBlankSlide && hasBloodDrop;
        if (virusScopeGroup != null) virusScopeGroup.SetActive(showVirusScope);

        if (showVirusScope)
        {
            bool sharp = IsInFocus();
            float absErr = Mathf.Abs(focusOffset);

            if (virusTransform != null)
            {
                // Dịch và phóng mờ khi lệch tiêu cự, đứng chính giữa sắc nét khi chuẩn!
                float scale = sharp ? 1.0f : Mathf.Clamp(1.0f + focusOffset * 0.009f, 0.45f, 1.75f);
                virusTransform.localScale = new Vector3(scale, scale, 1f);
                Vector2 drift = sharp ? Vector2.zero : new Vector2(focusOffset * 1.15f, -focusOffset * 0.65f);
                virusTransform.anchoredPosition = drift;
            }

            if (virusImage != null)
            {
                float alpha = sharp ? 0.98f : Mathf.Clamp(0.88f - absErr / 95f, 0.14f, 0.72f);
                virusImage.color = new Color(1f, 1f, 1f, alpha);
            }

            if (greenFocusRingImage != null)
            {
                greenFocusRingImage.gameObject.SetActive(sharp);
            }
        }
        else
        {
            if (greenFocusRingImage != null) greenFocusRingImage.gameObject.SetActive(false);
        }
    }

    private void PlayClickSfx()
    {
        AudioClip clickClip = Resources.Load<AudioClip>("SFX/ui_click");
        if (clickClip != null) AudioManager.Play(clickClip);
    }
}

/// <summary>
/// Hỗ trợ lắp núm xoay (khi chưa lắp) và click nửa trên/nửa dưới hoặc kéo chuột xoay tròn núm tiêu cự (khi đã lắp).
/// </summary>
public class MicroscopeFocusDialInteract : MonoBehaviour, IPointerClickHandler, IDragHandler, IWorldItemDropTarget
{
    public MicroscopePuzzle puzzle;
    public bool isCoarseKnob;
    private float dragAccum = 0f;

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (puzzle == null) return false;
        if (isCoarseKnob && !puzzle.HasCoarseKnob && itemID == puzzle.coarseKnobID)
            return puzzle.OnItemDroppedFromInventory(itemID);
        if (!isCoarseKnob && !puzzle.HasFineKnob && itemID == puzzle.fineKnobID)
            return puzzle.OnItemDroppedFromInventory(itemID);
        return false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (puzzle == null) return;

        bool installed = isCoarseKnob ? puzzle.HasCoarseKnob : puzzle.HasFineKnob;
        if (!installed)
        {
            if (isCoarseKnob) puzzle.OnLeftSocketClicked();
            else puzzle.OnRightSocketClicked();
            return;
        }

        // Nếu đã lắp núm: click nửa trên núm = xoay giảm độ lệch (-1), click nửa dưới núm = xoay tăng (+1)
        RectTransform rt = transform as RectTransform;
        int dir = -1;
        if (rt != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rt, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
        {
            dir = localPt.y >= 0f ? -1 : 1;
        }

        if (isCoarseKnob) puzzle.RotateCoarseKnob(dir);
        else puzzle.RotateFineKnob(dir);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (puzzle == null || !puzzle.IsReadyToFocus) return;

        dragAccum += eventData.delta.y - eventData.delta.x * 0.5f;
        float threshold = isCoarseKnob ? 26f : 18f;
        if (Mathf.Abs(dragAccum) >= threshold)
        {
            int dir = dragAccum > 0f ? -1 : 1;
            dragAccum = 0f;
            if (isCoarseKnob) puzzle.RotateCoarseKnob(dir);
            else puzzle.RotateFineKnob(dir);
        }
    }
}
