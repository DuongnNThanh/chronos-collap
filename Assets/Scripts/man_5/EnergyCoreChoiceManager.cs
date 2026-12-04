using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

public class EnergyCoreChoiceManager : MonoBehaviour
{
    [Header("Ẩn lõi - Chỉ phát sáng trước khi giải Tháp Hà Nội")]
    public bool hideCoreUntilHanoiSolved = true;
    [Tooltip("Kéo object hình lõi vào đây (để trống sẽ tự lấy SpriteRenderer trên Energy_core)")]
    public GameObject coreVisualObject;
    [Tooltip("Kéo object ánh sáng / quầng sáng của lõi vào đây để luôn phát sáng từ đầu")]
    public GameObject coreGlowObject;
    public float coreRevealFadeDuration = 0.6f;

    [Header("Khóa an toàn từ 3 Van Phòng Phải")]
    public MachineValveLock machineLock;

    [Header("Giao diện POV Hai Tay & Nền Mờ Phía Sau")]
    public GameObject handsOverlayPanel;
    public CanvasGroup dimBackdropGroup;
    [Range(0f, 1f)] public float dimTargetAlpha = 0.72f;
    public HandChoiceItem leftHammerHand;
    public HandChoiceItem rightWrenchHand;
    public GameObject[] hudObjectsToHide;     // Thanh Túi, mũi tên chuyển phòng...

    [Header("Chữ lựa chọn ở giữa màn hình")]
    public TextMeshProUGUI centerChoiceText;
    public CanvasGroup centerTextGroup;
    public float textFadeSpeed = 12f;

    [Header("Hiệu ứng đưa tay ra trước mặt")]
    public float raiseStartOffsetY = -480f;
    public float raiseDuration = 0.75f;

    [Header("Sân khấu Đen & Phóng to Lõi ra giữa màn hình")]
    [Tooltip("Tấm nền đen tuyền che toàn bộ phòng phía sau nhưng nằm DƯỚI lõi năng lượng")]
    public CanvasGroup blackVoidStageGroup;
    [Tooltip("Sorting Layer hoặc Order in Layer cao để lõi nổi lên trên nền đen")]
    public string focusSortingLayerName = "Default";
    public int focusSortingOrder = 200;
    public float coreFocusDuration = 0.85f;
    public float coreFocusScaleMultiplier = 2.4f;
    public Vector2 coreCenterViewportOffset = Vector2.zero;

    [Header("Nhánh Búa: Đập vỡ 3 lần -> Glow nhỏ & mờ dần -> Tối đen")]
    [Tooltip("3 sprite trạng thái lõi rạn nứt dần qua 3 cú đập (tùy chọn)")]
    public Sprite[] crackedCoreSprites = new Sprite[3];
    public AudioClip[] hammerHitCrackingSFX = new AudioClip[3];
    public AudioClip coreShatterFinalSFX;
    public float hitInterval = 0.75f;
    public ScreenFader blackScreenFader;      // Kéo FadeAwayPanel (nếu đã gắn ScreenFader) hoặc để trống dùng UnityEvent
    public float ending2PreRevealDelay = 0.25f;

    [Header("Ảnh & Quote Ending 2 sau khi tối đen")]
    public CanvasGroup ending2PanelGroup;      // Chứa Image hiển thị Ending2.jpg (mặc định tắt & Alpha = 0)
    public TextMeshProUGUI ending2QuoteText;
    public CanvasGroup ending2QuoteGroup;
    [TextArea(2, 4)]
    public string ending2QuoteContent = "Ending 2: Vận mệnh là bất biến\nĐôi khi, buông bỏ mới là sự lựa chọn tốt nhất";
    public float ending2ImageFadeDuration = 1.2f;
    public float ending2QuoteFadeDuration = 1.0f;
    public float ending2QuoteDelay = 0.35f;

    [Header("Nhánh Cờ lê: Tiếng vặn -> Lóe sáng trắng xóa & Giữ nền trắng")]
    [Tooltip("Tấm phủ màu trắng tinh toàn màn hình (UI Image trắng + CanvasGroup Alpha = 0)")]
    public CanvasGroup whiteFlashScreenGroup;
    public AudioClip wrenchTurnSFX;
    public AudioClip coreOverloadHumSFX;
    public AudioClip whiteoutBlastSFX;
    public float whiteFlashDuration = 1.4f;
    public float ending1PreRevealDelay = 0.2f;

    [Header("Chữ Ending 1 trên nền trắng")]
    public TextMeshProUGUI ending1Text;
    public CanvasGroup ending1TextGroup;
    public string ending1Title = "Vô định và hư vô";
    public float ending1TextFadeDuration = 1.0f;

    [Header("Âm thanh POV & Dự phòng (Để trống None nếu chưa có file)")]
    public AudioClip coreRevealSFX;
    public AudioClip raiseHandsSFX;
    public AudioClip hoverTickSFX;
    public AudioClip hammerImpactSFX;

    [Header("Sự kiện chuyển sang Ending")]
    public UnityEvent onHammerEndingStart;    // Ending 2: Đập vỡ (Tối đen -> Ảnh Ending 2 -> Quote)
    public UnityEvent onWrenchEndingStart;    // Ending 1: Vặn ốc (Trắng xóa hư vô)

    private SpriteRenderer coreSpriteRenderer;
    private Collider2D coreCollider;
    private ItemHoverGlow hoverGlow;

    private SpriteRenderer glowSpriteRenderer;
    private Vector3 initialGlowScale = Vector3.one;
    private Color initialGlowColor = Color.white;

    private Vector2 leftRestingPos;
    private Vector2 rightRestingPos;
    private float targetTextAlpha = 0f;
    private bool isCoreRevealed = false;
    private bool isInteracting = false;
    private bool isChoiceLocked = false;

    private void Awake()
    {
        coreSpriteRenderer = coreVisualObject != null
            ? coreVisualObject.GetComponent<SpriteRenderer>()
            : GetComponent<SpriteRenderer>();
        coreCollider = GetComponent<Collider2D>();
        hoverGlow = GetComponent<ItemHoverGlow>();

        if (coreGlowObject != null)
        {
            initialGlowScale = coreGlowObject.transform.localScale;
            glowSpriteRenderer = coreGlowObject.GetComponent<SpriteRenderer>();
            if (glowSpriteRenderer != null)
                initialGlowColor = glowSpriteRenderer.color;
        }

        if (hideCoreUntilHanoiSolved)
        {
            isCoreRevealed = false;
            SetCoreVisibleState(false);
        }
        else
        {
            isCoreRevealed = true;
            SetCoreVisibleState(true);
        }

        if (leftHammerHand != null)
        {
            leftHammerHand.manager = this;
            leftHammerHand.handType = HandChoiceItem.HandType.Hammer;
            if (string.IsNullOrEmpty(leftHammerHand.hoverPromptText))
                leftHammerHand.hoverPromptText = "Kết thúc tất cả";
            leftRestingPos = leftHammerHand.GetComponent<RectTransform>().anchoredPosition;
            leftHammerHand.SetBasePosition(leftRestingPos);
            leftHammerHand.SetInteractable(false);
        }

        if (rightWrenchHand != null)
        {
            rightWrenchHand.manager = this;
            rightWrenchHand.handType = HandChoiceItem.HandType.Wrench;
            if (string.IsNullOrEmpty(rightWrenchHand.hoverPromptText))
                rightWrenchHand.hoverPromptText = "Thêm một lần nữa thôi";
            rightRestingPos = rightWrenchHand.GetComponent<RectTransform>().anchoredPosition;
            rightWrenchHand.SetBasePosition(rightRestingPos);
            rightWrenchHand.SetInteractable(false);
        }

        InitCanvasGroup(dimBackdropGroup, 0f, false);
        InitCanvasGroup(centerTextGroup, 0f, false);
        InitCanvasGroup(blackVoidStageGroup, 0f, false);
        InitCanvasGroup(ending2PanelGroup, 0f, false);
        InitCanvasGroup(ending2QuoteGroup, 0f, false);
        InitCanvasGroup(whiteFlashScreenGroup, 0f, false);
        InitCanvasGroup(ending1TextGroup, 0f, false);

        if (ending2PanelGroup != null)
            ending2PanelGroup.gameObject.SetActive(false);

        if (ending2QuoteText != null && !string.IsNullOrEmpty(ending2QuoteContent))
            ending2QuoteText.text = ending2QuoteContent;

        if (ending1Text != null && !string.IsNullOrEmpty(ending1Title))
            ending1Text.text = ending1Title;

        if (handsOverlayPanel != null) handsOverlayPanel.SetActive(false);
    }

    private void InitCanvasGroup(CanvasGroup group, float alpha, bool blockRaycasts)
    {
        if (group == null) return;
        group.alpha = alpha;
        group.interactable = false;
        group.blocksRaycasts = blockRaycasts;
    }

    // Nối hàm này vào sự kiện hoàn thành của Tháp Hà Nội
    public void RevealCore()
    {
        if (isCoreRevealed) return;
        isCoreRevealed = true;

        AudioManager.Play(coreRevealSFX);

        if (!gameObject.activeInHierarchy || coreRevealFadeDuration <= 0.05f)
        {
            SetCoreVisibleState(true);
            return;
        }

        StartCoroutine(RevealCoreRoutine());
    }

    private IEnumerator RevealCoreRoutine()
    {
        if (coreGlowObject != null) coreGlowObject.SetActive(true);
        if (coreVisualObject != null) coreVisualObject.SetActive(true);

        if (coreSpriteRenderer != null)
        {
            coreSpriteRenderer.enabled = true;
            Color c = coreSpriteRenderer.color;
            c.a = 0f;
            coreSpriteRenderer.color = c;

            float dur = Mathf.Max(0.05f, coreRevealFadeDuration);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                c.a = Mathf.Clamp01(t / dur);
                coreSpriteRenderer.color = c;
                yield return null;
            }

            c.a = 1f;
            coreSpriteRenderer.color = c;
        }

        if (coreCollider != null) coreCollider.enabled = true;
        if (hoverGlow != null) hoverGlow.enabled = true;
    }

    private void SetCoreVisibleState(bool visible)
    {
        if (coreGlowObject != null) coreGlowObject.SetActive(true);
        if (coreVisualObject != null) coreVisualObject.SetActive(visible);

        if (coreSpriteRenderer != null)
        {
            coreSpriteRenderer.enabled = visible;
            if (visible)
            {
                Color c = coreSpriteRenderer.color;
                c.a = 1f;
                coreSpriteRenderer.color = c;
            }
        }

        if (coreCollider != null) coreCollider.enabled = visible;
        if (hoverGlow != null)
        {
            if (!visible) hoverGlow.HideGlow();
            hoverGlow.enabled = visible;
        }
    }

    private void HideCoreCompletely()
    {
        if (hoverGlow != null)
        {
            hoverGlow.HideGlow();
            hoverGlow.enabled = false;
        }

        if (coreCollider != null)
            coreCollider.enabled = false;

        if (coreGlowObject != null)
            coreGlowObject.SetActive(false);

        if (coreVisualObject != null)
            coreVisualObject.SetActive(false);

        if (coreSpriteRenderer != null)
            coreSpriteRenderer.enabled = false;
    }

    private void Update()
    {
        if (centerTextGroup != null && !Mathf.Approximately(centerTextGroup.alpha, targetTextAlpha))
        {
            centerTextGroup.alpha = Mathf.MoveTowards(centerTextGroup.alpha, targetTextAlpha, Time.deltaTime * textFadeSpeed);
        }
    }

    private void OnMouseDown()
    {
        if (!isCoreRevealed) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        OnCoreInteract();
    }

    public void OnCoreInteract()
    {
        if (!isCoreRevealed || isInteracting) return;

        if (machineLock != null && !machineLock.IsUnlocked)
        {
            machineLock.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
            return;
        }

        isInteracting = true;
        StartCoroutine(RaiseHandsSequenceRoutine());
    }

    private IEnumerator RaiseHandsSequenceRoutine()
    {
        if (hudObjectsToHide != null)
        {
            for (int i = 0; i < hudObjectsToHide.Length; i++)
            {
                if (hudObjectsToHide[i] != null)
                    hudObjectsToHide[i].SetActive(false);
            }
        }

        AudioManager.Play(raiseHandsSFX);

        RectTransform leftRect = leftHammerHand != null ? leftHammerHand.GetComponent<RectTransform>() : null;
        RectTransform rightRect = rightWrenchHand != null ? rightWrenchHand.GetComponent<RectTransform>() : null;

        Vector2 leftStart = leftRestingPos + new Vector2(0f, raiseStartOffsetY);
        Vector2 rightStart = rightRestingPos + new Vector2(0f, raiseStartOffsetY);

        if (leftRect != null) leftRect.anchoredPosition = leftStart;
        if (rightRect != null) rightRect.anchoredPosition = rightStart;

        if (dimBackdropGroup != null)
        {
            dimBackdropGroup.alpha = 0f;
            dimBackdropGroup.blocksRaycasts = true;
        }

        if (handsOverlayPanel != null)
            handsOverlayPanel.SetActive(true);

        float dur = Mathf.Max(0.1f, raiseDuration);
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float raw = Mathf.Clamp01(t / dur);
            float ease = 1f - Mathf.Pow(1f - raw, 3f);

            if (leftRect != null) leftRect.anchoredPosition = Vector2.Lerp(leftStart, leftRestingPos, ease);
            if (rightRect != null) rightRect.anchoredPosition = Vector2.Lerp(rightStart, rightRestingPos, ease);
            if (dimBackdropGroup != null) dimBackdropGroup.alpha = Mathf.Lerp(0f, dimTargetAlpha, ease);

            yield return null;
        }

        if (leftRect != null) leftRect.anchoredPosition = leftRestingPos;
        if (rightRect != null) rightRect.anchoredPosition = rightRestingPos;
        if (dimBackdropGroup != null) dimBackdropGroup.alpha = dimTargetAlpha;

        if (leftHammerHand != null) leftHammerHand.SetInteractable(true);
        if (rightWrenchHand != null) rightWrenchHand.SetInteractable(true);
    }

    public void OnHandHoverEnter(HandChoiceItem hoveredHand)
    {
        if (isChoiceLocked) return;

        AudioManager.Play(hoverTickSFX);

        if (centerChoiceText != null)
            centerChoiceText.text = hoveredHand.hoverPromptText;

        targetTextAlpha = 1f;

        if (leftHammerHand != null) leftHammerHand.SetDimmed(hoveredHand != leftHammerHand);
        if (rightWrenchHand != null) rightWrenchHand.SetDimmed(hoveredHand != rightWrenchHand);
    }

    public void OnHandHoverExit(HandChoiceItem exitedHand)
    {
        if (isChoiceLocked) return;

        targetTextAlpha = 0f;
        if (leftHammerHand != null) leftHammerHand.SetDimmed(false);
        if (rightWrenchHand != null) rightWrenchHand.SetDimmed(false);
    }

    public void OnHandSelected(HandChoiceItem selectedHand)
    {
        if (isChoiceLocked) return;
        isChoiceLocked = true;

        if (leftHammerHand != null) leftHammerHand.SetInteractable(false);
        if (rightWrenchHand != null) rightWrenchHand.SetInteractable(false);
        targetTextAlpha = 0f;

        StartCoroutine(IsolateAndZoomCoreRoutine(selectedHand.handType == HandChoiceItem.HandType.Hammer));
    }

    private IEnumerator IsolateAndZoomCoreRoutine(bool choseHammer)
    {
        if (hoverGlow != null)
        {
            hoverGlow.HideGlow();
            hoverGlow.enabled = false;
        }

        transform.SetParent(null, true);
        BringCoreRenderersToFront();

        Vector3 startPos = transform.position;
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = startScale * coreFocusScaleMultiplier;

        Camera cam = Camera.main;
        Vector3 centerWorld = startPos;
        if (cam != null)
        {
            float distZ = Mathf.Abs(startPos.z - cam.transform.position.z);
            centerWorld = cam.ViewportToWorldPoint(new Vector3(
                0.5f + coreCenterViewportOffset.x,
                0.5f + coreCenterViewportOffset.y,
                distZ
            ));
            centerWorld.z = startPos.z;
        }

        if (blackVoidStageGroup != null)
        {
            blackVoidStageGroup.gameObject.SetActive(true);
            blackVoidStageGroup.blocksRaycasts = true;
        }

        CanvasGroup handsGroup = handsOverlayPanel != null ? handsOverlayPanel.GetComponent<CanvasGroup>() : null;
        if (handsOverlayPanel != null && handsGroup == null)
            handsGroup = handsOverlayPanel.AddComponent<CanvasGroup>();

        float dur = Mathf.Max(0.15f, coreFocusDuration);
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float raw = Mathf.Clamp01(t / dur);
            float ease = Mathf.SmoothStep(0f, 1f, raw);

            if (handsGroup != null)
                handsGroup.alpha = 1f - ease;

            if (blackVoidStageGroup != null)
                blackVoidStageGroup.alpha = ease;

            transform.position = Vector3.Lerp(startPos, centerWorld, ease);
            transform.localScale = Vector3.Lerp(startScale, targetScale, ease);

            yield return null;
        }

        if (handsOverlayPanel != null)
            handsOverlayPanel.SetActive(false);

        if (blackVoidStageGroup != null)
            blackVoidStageGroup.alpha = 1f;

        transform.position = centerWorld;
        transform.localScale = targetScale;

        yield return new WaitForSeconds(0.25f);

        if (choseHammer)
            yield return StartCoroutine(HammerThreeHitsSequence(centerWorld, targetScale));
        else
            yield return StartCoroutine(WrenchWhiteoutSequence(centerWorld, targetScale));
    }

    private void BringCoreRenderersToFront()
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (!string.IsNullOrEmpty(focusSortingLayerName))
                renderers[i].sortingLayerName = focusSortingLayerName;
            renderers[i].sortingOrder = focusSortingOrder + i;
        }
    }

    private IEnumerator HammerThreeHitsSequence(Vector3 centerPos, Vector3 baseScale)
    {
        float[] glowRatios = { 0.65f, 0.25f, 0f };

        for (int hit = 0; hit < 3; hit++)
        {
            AudioClip clip = (hammerHitCrackingSFX != null && hit < hammerHitCrackingSFX.Length && hammerHitCrackingSFX[hit] != null)
                ? hammerHitCrackingSFX[hit]
                : hammerImpactSFX;
            AudioManager.Play(clip);

            if (coreSpriteRenderer != null && crackedCoreSprites != null && hit < crackedCoreSprites.Length && crackedCoreSprites[hit] != null)
            {
                coreSpriteRenderer.sprite = crackedCoreSprites[hit];
            }

            float shakeMag = (hit == 2) ? 0.28f : 0.14f;
            float shakeDur = (hit == 2) ? 0.45f : 0.28f;
            StartCoroutine(PunchScaleRoutine(baseScale, hit == 2 ? 0.88f : 0.93f, 0.2f));
            StartCoroutine(ShrinkAndFadeGlowRoutine(glowRatios[hit], shakeDur + 0.1f, hit == 2));
            yield return StartCoroutine(ShakeCoreAtPosition(centerPos, shakeDur, shakeMag));

            if (hit < 2)
                yield return new WaitForSeconds(Mathf.Max(0.1f, hitInterval - shakeDur));
        }

        yield return StartCoroutine(ShrinkAndFadeGlowRoutine(0f, 0.2f, true));

        AudioManager.Play(coreShatterFinalSFX);
        HideCoreCompletely();
        yield return new WaitForSeconds(0.25f);

        if (blackScreenFader != null)
        {
            blackScreenFader.FadeOut();
            yield return new WaitForSeconds(blackScreenFader.defaultDuration + 0.2f);
        }

        if (ending2PreRevealDelay > 0f)
            yield return new WaitForSeconds(ending2PreRevealDelay);

        // Hiện dần bức ảnh Ending 2 sau khi lõi đã biến mất hoàn toàn
        if (ending2PanelGroup != null)
        {
            ending2PanelGroup.gameObject.SetActive(true);
            float imgDur = Mathf.Max(0.1f, ending2ImageFadeDuration);
            for (float t = 0f; t < imgDur; t += Time.deltaTime)
            {
                ending2PanelGroup.alpha = Mathf.Clamp01(t / imgDur);
                yield return null;
            }
            ending2PanelGroup.alpha = 1f;
        }

        if (ending2QuoteDelay > 0f)
            yield return new WaitForSeconds(ending2QuoteDelay);

        // Hiện dần quote Ending 2
        if (ending2QuoteText != null && !string.IsNullOrEmpty(ending2QuoteContent))
            ending2QuoteText.text = ending2QuoteContent;

        if (ending2QuoteGroup != null)
        {
            ending2QuoteGroup.gameObject.SetActive(true);
            float quoteDur = Mathf.Max(0.1f, ending2QuoteFadeDuration);
            for (float t = 0f; t < quoteDur; t += Time.deltaTime)
            {
                ending2QuoteGroup.alpha = Mathf.Clamp01(t / quoteDur);
                yield return null;
            }
            ending2QuoteGroup.alpha = 1f;
        }

        onHammerEndingStart?.Invoke();
        gameObject.SetActive(false);
    }

    private IEnumerator ShrinkAndFadeGlowRoutine(float targetRatio, float duration, bool disableWhenZero)
    {
        if (coreGlowObject == null) yield break;

        Vector3 startScale = coreGlowObject.transform.localScale;
        Vector3 endScale = initialGlowScale * targetRatio;

        float startAlpha = glowSpriteRenderer != null ? glowSpriteRenderer.color.a : 1f;
        float endAlpha = initialGlowColor.a * targetRatio;

        float dur = Mathf.Max(0.05f, duration);
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / dur);
            coreGlowObject.transform.localScale = Vector3.Lerp(startScale, endScale, k);

            if (glowSpriteRenderer != null)
            {
                Color c = glowSpriteRenderer.color;
                c.a = Mathf.Lerp(startAlpha, endAlpha, k);
                glowSpriteRenderer.color = c;
            }

            yield return null;
        }

        coreGlowObject.transform.localScale = endScale;
        if (glowSpriteRenderer != null)
        {
            Color c = glowSpriteRenderer.color;
            c.a = endAlpha;
            glowSpriteRenderer.color = c;
        }

        if (disableWhenZero && Mathf.Approximately(targetRatio, 0f))
            coreGlowObject.SetActive(false);
    }

    private IEnumerator WrenchWhiteoutSequence(Vector3 centerPos, Vector3 baseScale)
    {
        AudioManager.Play(wrenchTurnSFX);
        yield return StartCoroutine(ShakeCoreAtPosition(centerPos, 0.55f, 0.05f));

        AudioManager.Play(coreOverloadHumSFX);

        if (whiteFlashScreenGroup != null)
        {
            whiteFlashScreenGroup.gameObject.SetActive(true);
            whiteFlashScreenGroup.alpha = 0f;
            whiteFlashScreenGroup.blocksRaycasts = true;
        }

        AudioManager.Play(whiteoutBlastSFX);

        float dur = Mathf.Max(0.2f, whiteFlashDuration);
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float raw = Mathf.Clamp01(t / dur);
            float flashCurve = raw * raw;

            if (whiteFlashScreenGroup != null)
                whiteFlashScreenGroup.alpha = flashCurve;

            float shake = Mathf.Lerp(0.03f, 0.18f, raw);
            Vector2 offset = Random.insideUnitCircle * shake;
            transform.position = centerPos + new Vector3(offset.x, offset.y, 0f);
            transform.localScale = baseScale * Mathf.Lerp(1f, 1.35f, flashCurve);

            yield return null;
        }

        // Giữ nguyên màn trắng xóa và làm lõi biến mất trước khi hiện chữ Ending 1
        if (whiteFlashScreenGroup != null)
            whiteFlashScreenGroup.alpha = 1f;

        transform.position = centerPos;
        HideCoreCompletely();

        if (ending1PreRevealDelay > 0f)
            yield return new WaitForSeconds(ending1PreRevealDelay);

        if (ending1Text != null && !string.IsNullOrEmpty(ending1Title))
            ending1Text.text = ending1Title;

        if (ending1TextGroup != null)
        {
            ending1TextGroup.gameObject.SetActive(true);
            float textDur = Mathf.Max(0.1f, ending1TextFadeDuration);
            for (float t = 0f; t < textDur; t += Time.deltaTime)
            {
                ending1TextGroup.alpha = Mathf.Clamp01(t / textDur);
                yield return null;
            }
            ending1TextGroup.alpha = 1f;
        }

        onWrenchEndingStart?.Invoke();
        gameObject.SetActive(false);
    }

    private IEnumerator ShakeCoreAtPosition(Vector3 origin, float duration, float magnitude)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float damper = 1f - (elapsed / duration);
            Vector2 offset = Random.insideUnitCircle * (magnitude * damper);
            transform.position = origin + new Vector3(offset.x, offset.y, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = origin;
    }

    private IEnumerator PunchScaleRoutine(Vector3 baseScale, float squashFactor, float duration)
    {
        Vector3 squashed = baseScale * squashFactor;
        float half = duration * 0.5f;
        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(baseScale, squashed, t / half);
            yield return null;
        }
        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(squashed, baseScale, t / half);
            yield return null;
        }
        transform.localScale = baseScale;
    }
}