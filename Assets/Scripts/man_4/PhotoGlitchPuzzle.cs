using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Quản lý câu đố Bức ảnh nghịch lý (Paradox Photo) trong màn hình Focus cận cảnh kiểu Rusty Lake:
///  - Khung cảnh cận cảnh riêng biệt: chỉ có mặt bàn gỗ + tường + khung ảnh đang glitch + đèn UV kèm công tắc trên tường.
///  - Không dùng nút UI "Đèn UV" / "Kính Lúp" thô:
///      + Người chơi tự click trực tiếp vào Công tắc đèn UV trên tường để bật/tắt tia tím (lộ số 1-9-1-2).
///      + Người chơi chọn hoặc kéo thả Kính Lúp (kinh_lup) từ Túi đồ vào bức ảnh để soi chữ ẩn "V O S S".
///  - Nút mũi tên tam giác chỉ xuống (▼) ở đáy màn hình để lùi ra phòng chính.
/// </summary>
public class PhotoGlitchPuzzle : MonoBehaviour, IPointerClickHandler, IWorldItemDropTarget
{
    [Header("=== 1. ẢNH HIỂN THỊ ===")]
    public Image photoDisplay;              // Image hiển thị ảnh cô bé trên mặt bàn
    public Sprite spriteAge5;               // Ảnh lúc 5 tuổi (ĐÍCH ĐÚNG)
    public Sprite spriteAge15;              // Ảnh lúc 15 tuổi
    public Sprite spriteElderly;            // Ảnh bà lão
    public Sprite spriteGlitch;             // Ảnh nhiễu pixel

    [Header("=== 2. HIỆU ỨNG TIMING ===")]
    public Image timingRingIndicator;       // Viền sáng dịu quanh khung ảnh ở mốc 5 tuổi
    public Image crackedGlassOverlay;       // Hình vết nứt kính (crack_overlay)
    public float frameDuration = 2.4f;
    public float shakeIntensity = 5f;
    public TextMeshProUGUI guideText;       // Tùy chọn (để trống trong chế độ Rusty Lake Focus thuần)

    [Header("=== 3. VẬT PHẨM RƠI RA TRÊN BÀN ===")]
    public GameObject glassShardPickup;     // Mảnh kính vỡ (PickableItem)
    public GameObject smallKeyPickup;       // Chìa khóa nhỏ (PickableItem)

    [Header("=== 4. ĐÈN UV & CÔNG TẮC TRÊN TƯỜNG ===")]
    public Button uvToggleButton;           // Hotspot công tắc đèn UV gắn tường
    public GameObject uvBeamOverlay;        // Luồng sáng tím chiếu chéo từ đèn xuống ảnh
    public GameObject uvSecretNumbers;      // Số 1-9-1-2 phát quang
    public Image uvButtonImage;             // Image hiển thị bộ đèn UV + công tắc trên tường
    public Sprite uvLampOffSprite;          // Hình đèn UV khi TẮT (công tắc gạt xuống, bóng xám)
    public Sprite uvLampOnSprite;           // Hình đèn UV khi BẬT (công tắc bật lên, bóng sáng tím)

    [Header("=== 5. KÍNH LÚP TỪ TÚI ĐỒ ===")]
    public Button magnifyingButton;         // Giữ tương thích cũ (không còn tạo nút UI)
    public GameObject magnifierLensVisual;  // Hình chiếc kính lúp áp sát góc dưới phải bức ảnh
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

    public enum PhotoState { Age5, Age15, Elderly, Glitch }
    private PhotoState currentState = PhotoState.Age5;
    private bool isFrozen = false;
    private bool isUvOn = false;
    private bool isMagnifyActive = false;
    private bool shownIntroLine = false;
    private Coroutine cycleCoroutine;
    private Coroutine glitchSfxCoroutine;
    private Vector3 originalPhotoPos;
    private int failCount = 0;

    private void Awake()
    {
        if (photoDisplay != null)
            originalPhotoPos = photoDisplay.transform.localPosition;

        EnsureRustyLakeFocusUI();
    }

    private void Start()
    {
        SetActiveIfNotNull(crackedGlassOverlay?.gameObject, false);
        SetActiveIfNotNull(glassShardPickup, false);
        SetActiveIfNotNull(smallKeyPickup, false);
        SetActiveIfNotNull(uvBeamOverlay, false);
        SetActiveIfNotNull(uvSecretNumbers, false);
        SetActiveIfNotNull(magnifierLensVisual, false);
        SetActiveIfNotNull(vossWatermark, false);

        RefreshUvLampSprite();

        // Sự kiện click trực tiếp vào bức ảnh trên bàn
        Button btn = photoDisplay != null ? photoDisplay.GetComponent<Button>() : null;
        if (btn == null && photoDisplay != null) btn = photoDisplay.gameObject.AddComponent<Button>();
        if (btn != null)
        {
            btn.transition = Selectable.Transition.None;
            btn.onClick.RemoveListener(OnPhotoClicked);
            btn.onClick.AddListener(OnPhotoClicked);
        }

        // Sự kiện click vào công tắc đèn UV trên tường
        if (uvToggleButton != null)
        {
            uvToggleButton.onClick.RemoveListener(ToggleUvLight);
            uvToggleButton.onClick.AddListener(ToggleUvLight);
        }

        if (magnifyingButton != null)
        {
            magnifyingButton.gameObject.SetActive(false); // Ẩn hoàn toàn nếu còn tồn tại từ scene cũ
        }

        StartLoopsIfNeeded();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Chỉ bắt click nếu người chơi bấm trực tiếp vào đối tượng ảnh
        if (eventData != null && photoDisplay != null &&
            (eventData.pointerCurrentRaycast.gameObject == photoDisplay.gameObject))
        {
            OnPhotoClicked();
        }
    }

    private void OnEnable()
    {
        EnsureRustyLakeFocusUI();

        if (!isFrozen)
        {
            shownIntroLine = true;
            Man4DialogueUI dlg = Man4DialogueUI.EnsureInstance();
            if (dlg != null)
            {
                dlg.ShowImmediate("Con bé... không ổn định. Mình cần giữ lấy một khoảnh khắc.", 0f);
            }
        }

        // Mỗi lần mở lại PhotoZoom_Panel, đảm bảo vòng lặp chuyển ảnh luôn chạy tiếp (Unity tự dừng Coroutine khi SetActive(false))
        if (didStart)
        {
            StartLoopsIfNeeded();
        }
    }

    private bool didStart = false;

    private void StartLoopsIfNeeded()
    {
        didStart = true;
        if (isFrozen) return;

        if (cycleCoroutine != null) StopCoroutine(cycleCoroutine);
        if (glitchSfxCoroutine != null) StopCoroutine(glitchSfxCoroutine);

        cycleCoroutine = StartCoroutine(PhotoCycleRoutine());
        glitchSfxCoroutine = StartCoroutine(GlitchSoundLoop());
    }

    private void OnDisable()
    {
        if (cycleCoroutine != null) { StopCoroutine(cycleCoroutine); cycleCoroutine = null; }
        if (glitchSfxCoroutine != null) { StopCoroutine(glitchSfxCoroutine); glitchSfxCoroutine = null; }
        ShowTimingRing(false);
    }

    private void EnsureRustyLakeFocusUI()
    {
        // Đảm bảo màn Focus chừa đúng 210px bên phải cho thanh Túi đồ
        RectTransform selfRt = GetComponent<RectTransform>();
        if (selfRt != null && selfRt.offsetMax.x > -190f)
        {
            selfRt.offsetMax = new Vector2(-210f, 0f);
        }

        // Ẩn các nút chữ thô cũ nếu có từ prefab/scene cũ
        Transform oldBack = transform.Find("Btn_Return_Room");
        if (oldBack != null) oldBack.gameObject.SetActive(false);
        Transform oldCloseX = transform.Find("Btn_Close_X") ?? transform.Find("Btn_Close");
        if (oldCloseX != null) oldCloseX.gameObject.SetActive(false);
        Transform oldGuide = transform.Find("Guide_Text");
        if (oldGuide != null) oldGuide.gameObject.SetActive(false);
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
            float shakeX, shakeY;
            if (currentState == PhotoState.Glitch)
            {
                shakeX = Random.Range(-shakeIntensity * 2f, shakeIntensity * 2f);
                shakeY = Random.Range(-shakeIntensity * 2f, shakeIntensity * 2f);
            }
            else
            {
                shakeX = Mathf.Sin(Time.time * 15f) * shakeIntensity * 0.3f;
                shakeY = Mathf.Cos(Time.time * 12f) * shakeIntensity * 0.2f;
            }
            photoDisplay.transform.localPosition = originalPhotoPos + new Vector3(shakeX, shakeY, 0);

            if (currentState == PhotoState.Glitch)
            {
                float flicker = Random.Range(0.45f, 1f);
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
            // Trạng thái 1: 5 tuổi (ĐÍCH cần bắt)
            SetPhotoState(PhotoState.Age5);
            ShowTimingRing(true);
            yield return new WaitForSeconds(frameDuration);
            ShowTimingRing(false);
            if (isFrozen) break;

            // Trạng thái 2: 15 tuổi
            SetPhotoState(PhotoState.Age15);
            yield return new WaitForSeconds(frameDuration * 0.9f);
            if (isFrozen) break;

            // Trạng thái 3: Bà lão
            SetPhotoState(PhotoState.Elderly);
            yield return new WaitForSeconds(frameDuration * 0.85f);
            if (isFrozen) break;

            // Trạng thái 4: Nhiễu pixel
            SetPhotoState(PhotoState.Glitch);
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
            StartCoroutine(PulseTimingRing());
        }
    }

    private IEnumerator PulseTimingRing()
    {
        while (timingRingIndicator != null && timingRingIndicator.gameObject.activeSelf)
        {
            float alpha = 0.22f + 0.42f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
            timingRingIndicator.color = new Color(0.35f, 0.95f, 1f, alpha);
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
    //  TƯƠNG TÁC CLICK & KÉO THẢ KÍNH LÚP
    // ===========================
    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (itemID == "kinh_lup")
        {
            TryUseMagnifyingGlass();
            return true;
        }
        return false;
    }

    public void OnPhotoClicked()
    {
        // Nếu người chơi đang cầm Kính Lúp từ Túi đồ và click vào ảnh
        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem("kinh_lup"))
        {
            TryUseMagnifyingGlass();
            return;
        }

        if (isFrozen)
        {
            // Nếu đang mở kính lúp trên ảnh và bấm lại vào ảnh thì cất kính lúp gọn gàng
            if (isMagnifyActive)
            {
                isMagnifyActive = false;
                UpdateSecrets();
            }
            return;
        }

        if (currentState == PhotoState.Age5)
        {
            FreezeSuccess();
        }
        else
        {
            FreezeFailed();
        }
    }

    private void TryUseMagnifyingGlass()
    {
        if (!isFrozen)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Bức ảnh đang biến dạng liên tục, phải giữ cho hình ảnh đứng yên trước khi soi kính lúp.", 0f);
            return;
        }

        isMagnifyActive = true;
        if (InventoryManager.Instance != null)
        {
            if (InventoryManager.Instance.IsHoldingItem("kinh_lup"))
                InventoryManager.Instance.ConsumeSelectedItem();
            else
                InventoryManager.Instance.RemoveItem("kinh_lup");
        }

        AudioClip clickClip = Resources.Load<AudioClip>("SFX/ui_click");
        if (clickClip != null) AudioManager.Play(clickClip);

        UpdateSecrets();
        StartCoroutine(HideMagnifierLensAfterReveal());

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Dưới kính lúp hiện lên dòng chữ hơi mờ: \"VOSS, con gái yêu 5 tuổi\"...", 0f);
    }

    private IEnumerator HideMagnifierLensAfterReveal()
    {
        yield return new WaitForSeconds(1.1f);
        SetActiveIfNotNull(magnifierLensVisual, false);
    }

    private void FreezeSuccess()
    {
        isFrozen = true;
        if (cycleCoroutine != null) StopCoroutine(cycleCoroutine);
        if (glitchSfxCoroutine != null) StopCoroutine(glitchSfxCoroutine);

        if (photoDisplay != null)
        {
            photoDisplay.transform.localPosition = originalPhotoPos;
            photoDisplay.color = Color.white;
            if (spriteAge5 != null) photoDisplay.sprite = spriteAge5;
        }
        ShowTimingRing(false);

        // Đồng bộ bức ảnh ngoài phòng chính dừng glitch luôn
        GameObject roomPhoto = GameObject.Find("Khung_Anh_ConGai");
        if (roomPhoto != null)
        {
            BackgroundPhotoGlitch bgGlitch = roomPhoto.GetComponent<BackgroundPhotoGlitch>();
            if (bgGlitch != null)
            {
                bgGlitch.disableGlitch = true;
                if (spriteAge5 != null) bgGlitch.spriteNormal = spriteAge5;
            }
        }

        PlaySound(freezeSuccessSfx);
        if (crackedGlassOverlay != null)
        {
            crackedGlassOverlay.gameObject.SetActive(true);
            crackedGlassOverlay.color = new Color(1f, 1f, 1f, 0.72f);
        }

        UpdateSecrets();
        StartCoroutine(DropItemsSequence());

        onPhotoFrozen?.Invoke();
    }

    private IEnumerator DropItemsSequence()
    {
        yield return new WaitForSeconds(0.35f);

        PlaySound(glassDropSfx);
        if (glassShardPickup != null)
        {
            glassShardPickup.SetActive(true);
            yield return StartCoroutine(AnimateItemDrop(glassShardPickup));
        }

        yield return new WaitForSeconds(0.22f);

        PlaySound(glassDropSfx);
        if (smallKeyPickup != null)
        {
            smallKeyPickup.SetActive(true);
            yield return StartCoroutine(AnimateItemDrop(smallKeyPickup));
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Con bé chết vì cúm năm 1918... trong dòng thời gian gốc. Nhưng ở đây, nó chưa từng được sinh ra. Vậy tại sao nó lại ở đây?", 0f);

        if (isUvOn)
        {
            UpdateSecrets();
            onUvRevealed?.Invoke();
        }
    }

    private IEnumerator AnimateItemDrop(GameObject item)
    {
        RectTransform rt = item.GetComponent<RectTransform>();
        if (rt == null) yield break;

        Vector2 targetPos = rt.anchoredPosition;
        Vector2 startPos = targetPos + new Vector2(0, 110f);
        float duration = 0.38f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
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

        if (failCount == 2 || failCount == 4)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Trượt mất... Phải chạm đúng lúc hình con bé lúc 5 tuổi vừa hiện lên.", 0f);
        }
    }

    private IEnumerator FailFlashRoutine()
    {
        if (photoDisplay != null)
        {
            Color orig = photoDisplay.color;
            for (int i = 0; i < 3; i++)
            {
                photoDisplay.color = new Color(1f, 0.22f, 0.18f, 0.92f);
                yield return new WaitForSeconds(0.06f);
                photoDisplay.color = orig;
                yield return new WaitForSeconds(0.06f);
            }
        }
    }

    // ===========================
    //  CÔNG TẮC ĐÈN UV TRÊN TƯỜNG
    // ===========================
    public void ToggleUvLight()
    {
        isUvOn = !isUvOn;
        PlaySound(uvSwitchSfx);

        RefreshUvLampSprite();
        SetActiveIfNotNull(uvBeamOverlay, isUvOn);
        UpdateSecrets();

        if (isUvOn && isFrozen)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Ánh đèn UV làm lộ ra 4 con số huỳnh quang trên mép ảnh: 1 - 9 - 1 - 7.", 0f);
            onUvRevealed?.Invoke();
        }
        else if (isUvOn && !isFrozen)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đèn UV đã bật, nhưng bức ảnh đang nhấp nháy quá nhanh chưa đọc rõ được gì.", 0f);
        }
    }

    private void RefreshUvLampSprite()
    {
        if (uvButtonImage == null) return;

        if (isUvOn && uvLampOnSprite != null)
        {
            uvButtonImage.sprite = uvLampOnSprite;
            uvButtonImage.color = Color.white;
        }
        else if (!isUvOn && uvLampOffSprite != null)
        {
            uvButtonImage.sprite = uvLampOffSprite;
            uvButtonImage.color = Color.white;
        }
    }

    public void ToggleMagnifyingGlass()
    {
        TryUseMagnifyingGlass();
    }

    private void UpdateSecrets()
    {
        SetActiveIfNotNull(uvSecretNumbers, isUvOn && isFrozen);
        SetActiveIfNotNull(magnifierLensVisual, isMagnifyActive && isFrozen);
        SetActiveIfNotNull(vossWatermark, isMagnifyActive && isFrozen);
    }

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
