using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Quản lý toàn bộ câu đố Bức ảnh nghịch lý (Paradox Photo) trong Zoom Panel.
/// Phiên bản nâng cấp hoàn chỉnh:
///  - Vòng lặp 4 trạng thái ảnh với Sprite riêng biệt
///  - Minigame Freeze-Frame có viền sáng gợi ý rõ ràng
///  - Rơi mảnh kính vỡ + chìa khóa nhỏ với hiệu ứng animation
///  - Hệ thống Đèn UV với ánh sáng tím và số phát quang
///  - Kính lúp soi chữ VOSS
///  - Đầy đủ âm thanh
///  - Hội thoại theo ngữ cảnh
/// </summary>
public class PhotoGlitchPuzzle : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
{
    [Header("=== 1. ẢNH HIỂN THỊ ===")]
    public Image photoDisplay;              // Image hiển thị ảnh cô bé
    public Sprite spriteAge5;               // Ảnh lúc 5 tuổi (ĐÍ CH ĐÚNG)
    public Sprite spriteAge15;              // Ảnh lúc 15 tuổi
    public Sprite spriteElderly;            // Ảnh bà lão da bọc xương
    public Sprite spriteGlitch;             // Ảnh nhiễu pixel

    [Header("=== 2. HIỆU ỨNG TIMING ===")]
    public Image timingRingIndicator;       // Vòng hào quang xanh báo hiệu mốc 5 tuổi
    public Image crackedGlassOverlay;       // Hình vết nứt kính (crack_overlay)
    public float frameDuration = 2.4f;      // Thời gian mỗi trạng thái (rộng rãi, dễ canh)
    public float shakeIntensity = 5f;
    public TextMeshProUGUI guideText;       // Hướng dẫn trực tiếp trên màn hình zoom

    [Header("=== 3. VẬT PHẨM RƠI RA ===")]
    public GameObject glassShardPickup;     // Mảnh kính vỡ (PickableItem)
    public GameObject smallKeyPickup;       // Chìa khóa nhỏ (PickableItem)

    [Header("=== 4. HỆ THỐNG ĐÈN UV ===")]
    public Button uvToggleButton;           // Nút bật/tắt đèn UV
    public GameObject uvBeamOverlay;        // Tia sáng tím (uv_beam_glow overlay)
    public GameObject uvSecretNumbers;      // Số 1-9-1-2 phát quang
    public Image uvButtonImage;             // Hình ảnh nút đèn UV (thay đổi màu khi bật/tắt)

    [Header("=== 5. KÍNH LÚP ===")]
    public Button magnifyingButton;         // Nút soi kính lúp
    public GameObject vossWatermark;        // Chữ VOSS ẩn ở góc ảnh

    [Header("=== 6. ÂM THANH ===")]
    public AudioSource audioSource;
    public AudioClip glitchLoopSfx;
    public AudioClip freezeSuccessSfx;
    public AudioClip freezeFailSfx;
    public AudioClip uvSwitchSfx;
    public AudioClip glassDropSfx;
    public AudioClip itemPickupSfx;

    [Header("=== 7. SỰ KIỆN ===")]
    public UnityEvent onPhotoFrozen;
    public UnityEvent onUvRevealed;

    // ---- Trạng thái nội bộ ----
    public enum PhotoState { Age5, Age15, Elderly, Glitch }
    private PhotoState currentState = PhotoState.Age5;
    private bool isFrozen = false;
    private bool isUvOn = false;
    private bool isMagnifyActive = false;
    private Coroutine cycleCoroutine;
    private Coroutine glitchSfxCoroutine;
    private Vector3 originalPhotoPos;
    private int failCount = 0;

    private void Awake()
    {
        if (photoDisplay != null)
            originalPhotoPos = photoDisplay.transform.localPosition;

        EnsureRuntimeUIAndCloseButton();
    }

    private void Start()
    {
        // Ẩn tất cả các chi tiết bí mật ban đầu
        SetActiveIfNotNull(crackedGlassOverlay?.gameObject, false);
        SetActiveIfNotNull(glassShardPickup, false);
        SetActiveIfNotNull(smallKeyPickup, false);
        SetActiveIfNotNull(uvBeamOverlay, false);
        SetActiveIfNotNull(uvSecretNumbers, false);
        SetActiveIfNotNull(vossWatermark, false);

        // Đảm bảo gán sự kiện click vào ảnh trực tiếp tại runtime
        Button btn = photoDisplay != null ? photoDisplay.GetComponent<Button>() : GetComponent<Button>();
        if (btn == null && photoDisplay != null) btn = photoDisplay.gameObject.AddComponent<Button>();
        if (btn != null)
        {
            btn.transition = Selectable.Transition.None;
            btn.onClick.RemoveListener(OnPhotoClicked);
            btn.onClick.AddListener(OnPhotoClicked);
        }

        // Gán sự kiện nút
        if (uvToggleButton != null)
        {
            uvToggleButton.onClick.RemoveListener(ToggleUvLight);
            uvToggleButton.onClick.AddListener(ToggleUvLight);
        }
        if (magnifyingButton != null)
        {
            magnifyingButton.onClick.RemoveListener(ToggleMagnifyingGlass);
            magnifyingButton.onClick.AddListener(ToggleMagnifyingGlass);
        }

        if (guideText != null)
        {
            guideText.text = "Canh lúc có VIỀN XANH HÀO QUANG (5 tuổi) rồi CLICK VÀO ẢNH!";
            guideText.color = new Color(1f, 0.95f, 0.4f, 1f);
        }

        // Bắt đầu vòng lặp glitch
        cycleCoroutine = StartCoroutine(PhotoCycleRoutine());
        glitchSfxCoroutine = StartCoroutine(GlitchSoundLoop());
    }

    /// <summary>
    /// Bắt sự kiện click chuột trực tiếp qua EventSystem
    /// </summary>
    public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
    {
        OnPhotoClicked();
    }

    private void OnEnable()
    {
        EnsureRuntimeUIAndCloseButton();

        if (guideText != null)
        {
            if (isFrozen)
            {
                guideText.text = "[OK] BỨC ẢNH ĐÃ ĐỨNG YÊN! Hãy click nhặt Mảnh Kính Vỡ & Chìa Khóa trên bàn!";
                guideText.color = new Color(0.2f, 1f, 0.4f, 1f);
            }
            else
            {
                guideText.text = "Canh lúc có VIỀN XANH HÀO QUANG (5 tuổi) rồi CLICK VÀO ẢNH!";
                guideText.color = new Color(1f, 0.95f, 0.4f, 1f);
            }
        }

        // Khi mở zoom panel, hiện ngay lời tự thoại chuẩn phong cách Rusty Lake
        Man4DialogueUI dlg = Man4DialogueUI.EnsureInstance();
        if (dlg != null && !isFrozen)
        {
            dlg.ShowImmediate("Con bé... không ổn định. Mình cần giữ lấy một khoảnh khắc.", 4.5f);
        }
    }

    private void EnsureRuntimeUIAndCloseButton()
    {
        // 1. Sửa nút Đóng (Btn_Close / Btn_Close_X) để không bị thanh inventory bar (200px) che khuất
        Transform closeTr = transform.Find("Btn_Close_X") ?? transform.Find("Btn_Close");
        if (closeTr != null)
        {
            RectTransform rt = closeTr.GetComponent<RectTransform>();
            if (rt != null && rt.anchoredPosition.x > -180f)
            {
                rt.anchoredPosition = new Vector2(-230f, -35f);
            }
            TextMeshProUGUI tmp = closeTr.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "X";
                tmp.raycastTarget = false;
            }
            CloseZoomButton czb = closeTr.GetComponent<CloseZoomButton>();
            if (czb == null) czb = closeTr.gameObject.AddComponent<CloseZoomButton>();
            czb.targetPanel = gameObject;
        }

        // 2. Tạo nút Quay Lại Phòng ở đáy nếu chưa có
        if (transform.Find("Btn_Return_Room") == null)
        {
            GameObject btnBack = new GameObject("Btn_Return_Room");
            btnBack.transform.SetParent(transform, false);
            RectTransform rtBack = btnBack.AddComponent<RectTransform>();
            rtBack.anchorMin = new Vector2(0.45f, 0f);
            rtBack.anchorMax = new Vector2(0.45f, 0f);
            rtBack.pivot = new Vector2(0.5f, 0f);
            rtBack.anchoredPosition = new Vector2(0, 165);
            rtBack.sizeDelta = new Vector2(260, 46);

            Image imgBack = btnBack.AddComponent<Image>();
            imgBack.color = new Color(0.2f, 0.22f, 0.28f, 0.95f);

            btnBack.AddComponent<Button>();
            CloseZoomButton czb2 = btnBack.AddComponent<CloseZoomButton>();
            czb2.targetPanel = gameObject;

            GameObject txtBack = new GameObject("Txt");
            txtBack.transform.SetParent(btnBack.transform, false);
            RectTransform rtTxt = txtBack.AddComponent<RectTransform>();
            rtTxt.anchorMin = Vector2.zero;
            rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = Vector2.zero;
            rtTxt.offsetMax = Vector2.zero;
            TextMeshProUGUI tmpBack = txtBack.AddComponent<TextMeshProUGUI>();
            tmpBack.text = "< QUAY LẠI PHÒNG";
            tmpBack.fontSize = 20;
            tmpBack.fontStyle = FontStyles.Bold;
            tmpBack.alignment = TextAlignmentOptions.Center;
            tmpBack.color = Color.white;
            tmpBack.raycastTarget = false;
        }

        // 3. Tự tạo Guide_Text phía trên bức ảnh nếu scene cũ chưa có
        if (guideText == null)
        {
            Transform existingGuide = transform.Find("Guide_Text");
            if (existingGuide != null)
            {
                guideText = existingGuide.GetComponent<TextMeshProUGUI>();
            }
            else
            {
                GameObject guideObj = new GameObject("Guide_Text");
                guideObj.transform.SetParent(transform, false);
                RectTransform rtGuide = guideObj.AddComponent<RectTransform>();
                rtGuide.anchoredPosition = new Vector2(0, 275);
                rtGuide.sizeDelta = new Vector2(850, 50);

                guideText = guideObj.AddComponent<TextMeshProUGUI>();
                guideText.fontSize = 24;
                guideText.fontStyle = FontStyles.Bold;
                guideText.alignment = TextAlignmentOptions.Center;
                guideText.raycastTarget = false;
            }
        }

        // 4. Sửa text nút Đèn UV & Kính Lúp để xóa emoji gây warning font
        if (uvToggleButton != null)
        {
            TextMeshProUGUI tmpUv = uvToggleButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpUv != null) tmpUv.text = "Đèn UV";
        }
        if (magnifyingButton != null)
        {
            TextMeshProUGUI tmpMag = magnifyingButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpMag != null) tmpMag.text = "Kính Lúp";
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
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            gameObject.SetActive(false);
            return;
        }
#endif

        if (!isFrozen && photoDisplay != null)
        {
            // Rung lắc liên tục
            float shakeX, shakeY;
            if (currentState == PhotoState.Glitch)
            {
                // Rung mạnh ở trạng thái Glitch
                shakeX = Random.Range(-shakeIntensity * 2f, shakeIntensity * 2f);
                shakeY = Random.Range(-shakeIntensity * 2f, shakeIntensity * 2f);
            }
            else
            {
                // Rung nhẹ ở các trạng thái khác
                shakeX = Mathf.Sin(Time.time * 15f) * shakeIntensity * 0.3f;
                shakeY = Mathf.Cos(Time.time * 12f) * shakeIntensity * 0.2f;
            }
            photoDisplay.transform.localPosition = originalPhotoPos + new Vector3(shakeX, shakeY, 0);

            // Hiệu ứng nhấp nháy alpha
            if (currentState == PhotoState.Glitch)
            {
                float flicker = Random.Range(0.4f, 1f);
                photoDisplay.color = new Color(1f, 1f, 1f, flicker);
            }
            else
            {
                photoDisplay.color = Color.white;
            }
        }
    }

    // ===========================
    //  VÒNG LẶP CHU KỲ GLITCH
    // ===========================

    private IEnumerator PhotoCycleRoutine()
    {
        while (!isFrozen)
        {
            // === Trạng thái 1: 5 tuổi (ĐÍCH cần bắt) ===
            SetPhotoState(PhotoState.Age5);
            ShowTimingRing(true);
            if (guideText != null)
            {
                guideText.text = "[!] ĐÚNG MỐC 5 TUỔI! HÃY BẤM VÀO ẢNH NGAY!";
                guideText.color = new Color(0.2f, 1f, 1f, 1f);
            }
            yield return new WaitForSeconds(frameDuration);
            ShowTimingRing(false);
            if (isFrozen) break;

            // === Trạng thái 2: 15 tuổi ===
            SetPhotoState(PhotoState.Age15);
            if (guideText != null)
            {
                guideText.text = "(15 tuổi - Chờ quay lại mốc 5 tuổi...)";
                guideText.color = new Color(0.8f, 0.8f, 0.8f, 0.7f);
            }
            yield return new WaitForSeconds(frameDuration * 0.9f);
            if (isFrozen) break;

            // === Trạng thái 3: Bà lão ===
            SetPhotoState(PhotoState.Elderly);
            if (guideText != null)
            {
                guideText.text = "(Bà lão - Chờ quay lại mốc 5 tuổi...)";
                guideText.color = new Color(0.8f, 0.8f, 0.8f, 0.7f);
            }
            yield return new WaitForSeconds(frameDuration * 0.85f);
            if (isFrozen) break;

            // === Trạng thái 4: Nhiễu pixel ===
            SetPhotoState(PhotoState.Glitch);
            if (guideText != null)
            {
                guideText.text = "(Nhiễu hạt - Chuẩn bị sang mốc 5 tuổi!)";
                guideText.color = new Color(1f, 0.5f, 0.3f, 0.8f);
            }
            yield return new WaitForSeconds(frameDuration * 0.7f);
        }
    }

    private void SetPhotoState(PhotoState state)
    {
        currentState = state;
        if (photoDisplay == null) return;

        switch (state)
        {
            case PhotoState.Age5:
                if (spriteAge5 != null) photoDisplay.sprite = spriteAge5;
                break;
            case PhotoState.Age15:
                if (spriteAge15 != null) photoDisplay.sprite = spriteAge15;
                break;
            case PhotoState.Elderly:
                if (spriteElderly != null) photoDisplay.sprite = spriteElderly;
                break;
            case PhotoState.Glitch:
                if (spriteGlitch != null) photoDisplay.sprite = spriteGlitch;
                break;
        }
    }

    private void ShowTimingRing(bool show)
    {
        if (timingRingIndicator == null) return;
        timingRingIndicator.gameObject.SetActive(show);
        if (show)
        {
            // Hiệu ứng pulse nhấp nháy vòng hào quang
            StartCoroutine(PulseTimingRing());
        }
    }

    private IEnumerator PulseTimingRing()
    {
        while (timingRingIndicator != null && timingRingIndicator.gameObject.activeSelf)
        {
            float alpha = 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
            timingRingIndicator.color = new Color(0.3f, 0.95f, 1f, alpha);
            yield return null;
        }
    }

    private IEnumerator GlitchSoundLoop()
    {
        while (!isFrozen)
        {
            if (currentState == PhotoState.Glitch && audioSource != null && glitchLoopSfx != null)
            {
                audioSource.PlayOneShot(glitchLoopSfx, 0.3f);
            }
            yield return new WaitForSeconds(frameDuration * 0.7f + 0.5f);
        }
    }

    // ===========================
    //  TƯƠNG TÁC CLICK
    // ===========================

    /// <summary>
    /// Người chơi click vào bức ảnh để cố dừng hình
    /// </summary>
    public void OnPhotoClicked()
    {
        Debug.Log($"[PhotoGlitch] CLICK NHẬN ĐƯỢC! Trạng thái hiện tại: {currentState}, isFrozen = {isFrozen}");
        if (isFrozen) return;

        if (currentState == PhotoState.Age5)
        {
            FreezeSuccess();
        }
        else
        {
            FreezeFailed();
        }
    }

    private void FreezeSuccess()
    {
        isFrozen = true;
        if (cycleCoroutine != null) StopCoroutine(cycleCoroutine);
        if (glitchSfxCoroutine != null) StopCoroutine(glitchSfxCoroutine);

        if (guideText != null)
        {
            guideText.text = "[OK] BỨC ẢNH ĐÃ ĐỨNG YÊN! Hãy click nhặt Mảnh Kính Vỡ & Chìa Khóa trên bàn!";
            guideText.color = new Color(0.2f, 1f, 0.4f, 1f);
        }

        // Dừng ảnh ở mốc 5 tuổi
        if (photoDisplay != null)
        {
            photoDisplay.transform.localPosition = originalPhotoPos;
            photoDisplay.color = Color.white;
            if (spriteAge5 != null) photoDisplay.sprite = spriteAge5;
        }
        ShowTimingRing(false);

        // Hiệu ứng vỡ kính
        PlaySound(freezeSuccessSfx);
        if (crackedGlassOverlay != null)
        {
            crackedGlassOverlay.gameObject.SetActive(true);
            crackedGlassOverlay.color = new Color(1f, 1f, 1f, 0.7f);
        }

        // Rơi vật phẩm
        StartCoroutine(DropItemsSequence());

        // Hội thoại
        if (Man4DialogueUI.Instance != null)
        {
            Man4DialogueUI.Instance.ShowDialogue("Elias: \"Đã bắt được! Bức ảnh nứt vỡ, nhưng hình con bé 5 tuổi đã ổn định rồi...\"", 4f);
        }

        onPhotoFrozen?.Invoke();
    }

    private IEnumerator DropItemsSequence()
    {
        yield return new WaitForSeconds(0.5f);

        // Mảnh kính vỡ
        PlaySound(glassDropSfx);
        if (glassShardPickup != null)
        {
            glassShardPickup.SetActive(true);
            yield return StartCoroutine(AnimateItemDrop(glassShardPickup));
        }

        yield return new WaitForSeconds(0.3f);

        // Chìa khóa nhỏ
        PlaySound(glassDropSfx);
        if (smallKeyPickup != null)
        {
            smallKeyPickup.SetActive(true);
            yield return StartCoroutine(AnimateItemDrop(smallKeyPickup));
        }

        // Hội thoại gợi ý
        yield return new WaitForSeconds(1f);
        if (Man4DialogueUI.Instance != null)
        {
            Man4DialogueUI.Instance.ShowDialogue("Elias: \"Có mảnh kính vỡ và một chìa khóa nhỏ rơi ra từ khung ảnh. Dưới góc ảnh hình như có gì đó... thử dùng Kính Lúp hoặc Đèn UV xem!\"", 5.5f);
        }
    }

    /// <summary>
    /// Animation vật phẩm rơi xuống (bouncing effect)
    /// </summary>
    private IEnumerator AnimateItemDrop(GameObject item)
    {
        RectTransform rt = item.GetComponent<RectTransform>();
        if (rt == null) yield break;

        Vector2 targetPos = rt.anchoredPosition;
        Vector2 startPos = targetPos + new Vector2(0, 120);
        float duration = 0.4f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Bounce easing
            float bounce = 1f - Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.5f)) * (1f - t);
            rt.anchoredPosition = Vector2.Lerp(startPos, targetPos, bounce);
            yield return null;
        }
        rt.anchoredPosition = targetPos;
    }

    private void FreezeFailed()
    {
        failCount++;
        PlaySound(freezeFailSfx);
        StartCoroutine(FailFlashRoutine());

        if (Man4DialogueUI.Instance != null)
        {
            if (failCount <= 2)
            {
                Man4DialogueUI.Instance.ShowDialogue("Elias: \"Trượt mất! Phải click đúng lúc hình con bé 5 tuổi xuất hiện — khi có viền sáng xanh nhấp nháy!\"", 3.5f);
            }
            else if (failCount <= 4)
            {
                Man4DialogueUI.Instance.ShowDialogue("[Mẹo]: Chờ viền hào quang xanh nhẹ nhấp nháy quanh ảnh rồi click ngay. Đó là mốc 5 tuổi.", 3f);
            }
            else
            {
                Man4DialogueUI.Instance.ShowDialogue("[Mẹo]: Trạng thái đầu tiên trong mỗi vòng lặp luôn là ảnh 5 tuổi (tông ấm). Click ngay khi vòng mới bắt đầu!", 4f);
            }
        }
    }

    private IEnumerator FailFlashRoutine()
    {
        if (photoDisplay != null)
        {
            Color orig = photoDisplay.color;
            for (int i = 0; i < 3; i++)
            {
                photoDisplay.color = new Color(1f, 0.2f, 0.15f, 0.9f);
                yield return new WaitForSeconds(0.07f);
                photoDisplay.color = orig;
                yield return new WaitForSeconds(0.07f);
            }
        }
    }

    // ===========================
    //  HỆ THỐNG ĐÈN UV
    // ===========================

    public void ToggleUvLight()
    {
        isUvOn = !isUvOn;
        PlaySound(uvSwitchSfx);

        // Hiệu ứng tia sáng tím
        SetActiveIfNotNull(uvBeamOverlay, isUvOn);

        // Nút đèn UV đổi màu khi bật/tắt
        if (uvButtonImage != null)
        {
            uvButtonImage.color = isUvOn
                ? new Color(0.6f, 0.2f, 1f, 1f)   // Tím sáng khi BẬT
                : new Color(0.35f, 0.15f, 0.5f, 0.9f); // Tím tối khi TẮT
        }

        UpdateSecrets();

        if (isUvOn && isFrozen)
        {
            if (Man4DialogueUI.Instance != null)
            {
                Man4DialogueUI.Instance.ShowDialogue("Elias: \"Ánh tím huỳnh quang! Có 4 con số phát sáng trên mép ảnh: 1 - 9 - 1 - 2! Năm 1912... năm con bé được sinh ra trong dòng thời gian gốc!\"", 5.5f);
            }
            StartCoroutine(DelayedUvHint());
            onUvRevealed?.Invoke();
        }
        else if (isUvOn && !isFrozen)
        {
            if (Man4DialogueUI.Instance != null)
            {
                Man4DialogueUI.Instance.ShowDialogue("Elias: \"Đèn UV bật rồi nhưng bức ảnh đang nhấp nháy quá mạnh. Mình cần ổn định hình ảnh trước đã!\"", 3.5f);
            }
        }
    }

    private IEnumerator DelayedUvHint()
    {
        yield return new WaitForSeconds(6f);
        if (Man4DialogueUI.Instance != null)
        {
            Man4DialogueUI.Instance.ShowDialogue("[Mẹo]: Con số 1-9-1-2... Có phải mật mã để mở tủ thuốc bên phải? Hãy thử nhập vào ổ khóa 4 số!", 4f);
        }
    }

    // ===========================
    //  KÍNH LÚP
    // ===========================

    public void ToggleMagnifyingGlass()
    {
        isMagnifyActive = !isMagnifyActive;
        UpdateSecrets();

        if (isMagnifyActive && isFrozen && Man4DialogueUI.Instance != null)
        {
            Man4DialogueUI.Instance.ShowDialogue("Elias: \"Dưới kính lúp... góc dưới bên phải có nét vẽ nguệch ngoạc và dòng chữ mờ 'VOSS'. Họ gia đình tôi. Con bé đã vẽ tên nhà mình...\"", 5f);
        }
    }

    private void UpdateSecrets()
    {
        // Số 1912 chỉ hiện khi UV bật + ảnh đã freeze
        SetActiveIfNotNull(uvSecretNumbers, isUvOn && isFrozen);

        // Chữ VOSS hiện khi kính lúp bật + ảnh đã freeze
        SetActiveIfNotNull(vossWatermark, isMagnifyActive && isFrozen);
    }

    // ===========================
    //  TIỆN ÍCH
    // ===========================

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }

    private static void SetActiveIfNotNull(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}
