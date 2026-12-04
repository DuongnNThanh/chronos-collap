using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class EnergyCore : MonoBehaviour
{
    [Header("1. Điều kiện mở khóa Lõi (Các Phase bắt buộc để Lõi hiện ra)")]
    [Tooltip("Liệt kê mã các phase phải xong trước khi lõi hiện ra, VD: xa_dau, thap_ha_noi")]
    public List<string> requiredPhaseIDs = new List<string> { "xa_dau", "thap_ha_noi" };
    public AudioClip coreRevealSound;

    [Header("2. Trạng thái 3 van bên phòng phải")]
    [Tooltip("Mã phase của cụm 3 van phòng phải (gọi qua CompletePhase hoặc OnRightValvesDrained)")]
    public string rightValvesPhaseID = "xa_3_van";
    [Tooltip("Tích chọn nếu bắt buộc xả xong 3 van phòng phải mới được dùng Cờ lê / Búa lên Lõi")]
    public bool blockInteractUntilValvesDrained = true;
    public AudioClip overheatWarningSound;

    [Header("3. Hiệu ứng quầng sáng (Core_Glow - bdt_loi_glow)")]
    public SpriteRenderer glowRenderer;
    [Min(0.1f)] public float revealDuration = 1.2f;
    public bool scaleUpOnReveal = true;
    public float revealShakeMagnitude = 0.04f;

    [Header("Nhịp nháy đỏ khi CHƯA xả 3 van phòng phải (Quá nhiệt)")]
    public float overheatPulseSpeed = 4.5f;
    [Range(0f, 1f)] public float overheatMinAlpha = 0.4f;
    [Range(0f, 1f)] public float overheatMaxAlpha = 0.95f;
    public float overheatScaleAmplitude = 0.08f;

    [Header("Nhịp sáng dịu SAU KHI đã xả 3 van phòng phải")]
    public float calmPulseSpeed = 1.6f;
    [Range(0f, 1f)] public float calmMinAlpha = 0.12f;
    [Range(0f, 1f)] public float calmMaxAlpha = 0.28f; // Đặt về 0 nếu muốn tắt hẳn quầng đỏ sau khi xả van

    [Header("4. ID vật phẩm trong InventoryManager")]
    public string wrenchItemID = "co_le";
    public string hammerItemID = "bua";
    public bool consumeItemOnFinish = true;

    [Header("5. Sprite các trạng thái của Lõi")]
    public Sprite intactSprite;
    public Sprite stabilizedSprite;
    public Sprite crackedStage1Sprite;
    public Sprite crackedStage2Sprite;
    public Sprite brokenStage3Sprite;

    [Header("6. Thông số tương tác Ending")]
    [Min(1)] public int wrenchTurnsNeeded = 1;
    [Min(1)] public int hammerHitsNeeded = 3;
    public bool lockWrenchAfterCracked = true;
    public float endingTransitionDelay = 0.9f;

    [Header("7. Âm thanh tương tác Lõi")]
    public AudioClip wrongItemSound;
    public AudioClip wrenchTurnSound;
    public AudioClip stabilizeDoneSound;
    public AudioClip hammerCrackSound;
    public AudioClip coreShatterSound;

    [Header("8. Kích hoạt Ending 1 (Cờ lê) & Ending 2 (Búa)")]
    public GameObject ending1Panel;
    public string ending1SceneName;
    public UnityEvent onEnding1Triggered;

    public GameObject ending2Panel;
    public string ending2SceneName;
    public UnityEvent onEnding2Triggered;

    private SpriteRenderer sr;
    private Collider2D col;
    private ItemHoverGlow hoverGlow;

    private Vector3 originalLocalPos;
    private Vector3 originalLocalScale;
    private Vector3 originalGlowScale;
    private Coroutine shakeCoroutine;

    private readonly HashSet<string> completedPhases = new HashSet<string>();
    private bool isUnlocked = false;
    private bool isRevealing = false;
    private bool isRevealed = false;
    private bool isRightValvesDrained = false;
    private bool isShattered = false;

    private int currentWrenchTurns = 0;
    private int currentHammerHits = 0;
    private bool isFinished = false;

    private void Awake()
    {
        CacheComponents();
        originalLocalPos = transform.localPosition;
        originalLocalScale = transform.localScale;
        if (glowRenderer != null)
            originalGlowScale = glowRenderer.transform.localScale;

        ApplyLockState();
    }

    private void OnEnable()
    {
        ApplyLockState();

        if (isUnlocked && !isRevealed && !isRevealing)
        {
            StartCoroutine(RevealCoreRoutine());
        }
    }

    private void OnDisable()
    {
        if (isRevealing)
        {
            isRevealing = false;
            isRevealed = true;
            SetSpriteAlpha(sr, 1f);
            transform.localPosition = originalLocalPos;
            transform.localScale = originalLocalScale;
        }
    }

    private void Start()
    {
        if (intactSprite != null && sr != null)
            sr.sprite = intactSprite;

        if (ending1Panel != null) ending1Panel.SetActive(false);
        if (ending2Panel != null) ending2Panel.SetActive(false);
    }

    private void Update()
    {
        // Chạy hiệu ứng nhấp nháy quầng sáng sau khi lõi đã xuất hiện và chưa bị đập vỡ
        if (!isUnlocked || !isRevealed || isRevealing || isShattered || glowRenderer == null)
            return;

        if (!isRightValvesDrained)
        {
            // Chưa xả 3 van phòng phải -> Nhấp nháy cảnh báo quá nhiệt
            float wave = (Mathf.Sin(Time.time * overheatPulseSpeed) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(overheatMinAlpha, overheatMaxAlpha, wave);
            SetSpriteAlpha(glowRenderer, alpha);

            float scaleFactor = 1f + (wave - 0.5f) * 2f * overheatScaleAmplitude;
            glowRenderer.transform.localScale = originalGlowScale * scaleFactor;
        }
        else
        {
            // Đã xả 3 van phòng phải -> Dịu xuống nhịp thở nhẹ nhàng
            float wave = (Mathf.Sin(Time.time * calmPulseSpeed) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(calmMinAlpha, calmMaxAlpha, wave);
            SetSpriteAlpha(glowRenderer, alpha);
            glowRenderer.transform.localScale = originalGlowScale;
        }
    }

    // Báo hoàn thành một phase bất kỳ
    public void CompletePhase(string phaseID)
    {
        if (string.IsNullOrWhiteSpace(phaseID)) return;
        string cleanID = phaseID.Trim();

        completedPhases.Add(cleanID);

        if (!string.IsNullOrEmpty(rightValvesPhaseID) && cleanID == rightValvesPhaseID.Trim())
        {
            MarkRightValvesDrained();
        }

        if (!isUnlocked && !isFinished && AreAllPhasesCompleted())
        {
            UnlockCore();
        }
    }

    // Hàm gọi trực tiếp từ sự kiện hoàn thành 3 van bên phòng phải
    public void MarkRightValvesDrained()
    {
        isRightValvesDrained = true;
        if (glowRenderer != null)
            glowRenderer.transform.localScale = originalGlowScale;
    }

    private bool AreAllPhasesCompleted()
    {
        if (requiredPhaseIDs == null || requiredPhaseIDs.Count == 0)
            return true;

        for (int i = 0; i < requiredPhaseIDs.Count; i++)
        {
            string req = requiredPhaseIDs[i];
            if (!string.IsNullOrWhiteSpace(req) && !completedPhases.Contains(req.Trim()))
                return false;
        }
        return true;
    }

    private void UnlockCore()
    {
        isUnlocked = true;

        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(RevealCoreRoutine());
        }
    }

    private IEnumerator RevealCoreRoutine()
    {
        isRevealing = true;
        ApplyLockState();
        AudioManager.Play(coreRevealSound);

        float duration = Mathf.Max(0.05f, revealDuration);
        Vector3 startScale = scaleUpOnReveal ? originalLocalScale * 0.85f : originalLocalScale;

        SetSpriteAlpha(sr, 0f);
        transform.localScale = startScale;

        if (glowRenderer != null)
        {
            glowRenderer.enabled = true;
            SetSpriteAlpha(glowRenderer, 0f);
            glowRenderer.transform.localScale = originalGlowScale * 0.8f;
        }

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float normalized = t / duration;
            float k = Mathf.SmoothStep(0f, 1f, normalized);

            SetSpriteAlpha(sr, k);
            transform.localScale = Vector3.Lerp(startScale, originalLocalScale, k);

            if (glowRenderer != null)
            {
                // Quầng sáng bùng lên lúc lõi xuất hiện rồi hạ về mức hoạt động
                float targetAlpha = isRightValvesDrained ? calmMaxAlpha : overheatMaxAlpha;
                float flare = Mathf.Sin(normalized * Mathf.PI) * 0.35f;
                SetSpriteAlpha(glowRenderer, Mathf.Clamp01(k * targetAlpha + flare));
                glowRenderer.transform.localScale = Vector3.Lerp(originalGlowScale * 0.8f, originalGlowScale * 1.1f, k);
            }

            if (revealShakeMagnitude > 0f)
            {
                float damper = 1f - normalized;
                Vector2 offset = Random.insideUnitCircle * (revealShakeMagnitude * damper);
                transform.localPosition = originalLocalPos + new Vector3(offset.x, offset.y, 0f);
            }

            yield return null;
        }

        SetSpriteAlpha(sr, 1f);
        transform.localScale = originalLocalScale;
        transform.localPosition = originalLocalPos;

        if (glowRenderer != null)
            glowRenderer.transform.localScale = originalGlowScale;

        isRevealing = false;
        isRevealed = true;
        ApplyLockState();
    }

    private void ApplyLockState()
    {
        CacheComponents();

        bool isVisible = isUnlocked && (isRevealing || isRevealed);
        bool canInteract = isUnlocked && isRevealed && !isFinished;

        if (sr != null)
        {
            sr.enabled = isVisible;
            if (!isVisible) SetSpriteAlpha(sr, 0f);
            else if (isRevealed) SetSpriteAlpha(sr, 1f);
        }

        if (glowRenderer != null)
        {
            bool showGlow = isVisible && !isShattered;
            glowRenderer.enabled = showGlow;
            if (!showGlow) SetSpriteAlpha(glowRenderer, 0f);
        }

        if (col != null)
            col.enabled = canInteract;

        if (hoverGlow != null)
        {
            if (!canInteract) hoverGlow.HideGlow();
            hoverGlow.enabled = canInteract;
        }
    }

    private void SetSpriteAlpha(SpriteRenderer renderer, float alpha)
    {
        if (renderer == null) return;
        Color c = renderer.color;
        c.a = Mathf.Clamp01(alpha);
        renderer.color = c;
    }

    private void CacheComponents()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (col == null) col = GetComponent<Collider2D>();
        if (hoverGlow == null) hoverGlow = GetComponent<ItemHoverGlow>();
    }

    private void OnMouseDown()
    {
        if (!isUnlocked || !isRevealed || isFinished) return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        // Nếu chưa xả 3 van phòng phải -> Lõi báo quá nhiệt và chưa cho dùng dụng cụ
        if (blockInteractUntilValvesDrained && !isRightValvesDrained)
        {
            AudioManager.Play(overheatWarningSound != null ? overheatWarningSound : wrongItemSound);
            PlayShake(0.3f, 0.08f);
            return;
        }

        if (InventoryManager.Instance != null)
        {
            if (InventoryManager.Instance.IsHoldingItem(wrenchItemID))
            {
                if (lockWrenchAfterCracked && currentHammerHits > 0)
                {
                    AudioManager.Play(wrongItemSound);
                    PlayShake(0.2f, 0.04f);
                    return;
                }

                HandleWrenchUse();
                return;
            }

            if (InventoryManager.Instance.IsHoldingItem(hammerItemID))
            {
                HandleHammerUse();
                return;
            }
        }

        AudioManager.Play(wrongItemSound);
        PlayShake(0.2f, 0.04f);
    }

    private void HandleWrenchUse()
    {
        currentWrenchTurns++;
        AudioManager.Play(wrenchTurnSound);
        PlayShake(0.25f, 0.05f);

        if (currentWrenchTurns >= wrenchTurnsNeeded)
        {
            isFinished = true;
            ApplyLockState();

            if (consumeItemOnFinish && InventoryManager.Instance != null)
                InventoryManager.Instance.ConsumeSelectedItem();

            if (stabilizedSprite != null)
                sr.sprite = stabilizedSprite;

            AudioManager.Play(stabilizeDoneSound);
            StartCoroutine(TriggerEndingRoutine(isEnding1: true));
        }
    }

    private void HandleHammerUse()
    {
        currentHammerHits++;

        if (currentHammerHits == 1)
        {
            if (crackedStage1Sprite != null) sr.sprite = crackedStage1Sprite;
            AudioManager.Play(hammerCrackSound);
            PlayShake(0.25f, 0.08f);
        }
        else if (currentHammerHits == 2)
        {
            if (crackedStage2Sprite != null) sr.sprite = crackedStage2Sprite;
            AudioManager.Play(hammerCrackSound);
            PlayShake(0.32f, 0.13f);
        }

        if (currentHammerHits >= hammerHitsNeeded)
        {
            isFinished = true;
            isShattered = true;
            ApplyLockState();

            if (consumeItemOnFinish && InventoryManager.Instance != null)
                InventoryManager.Instance.ConsumeSelectedItem();

            if (brokenStage3Sprite != null)
                sr.sprite = brokenStage3Sprite;

            AudioManager.Play(coreShatterSound);
            PlayShake(0.45f, 0.2f);
            StartCoroutine(TriggerEndingRoutine(isEnding1: false));
        }
    }

    private IEnumerator TriggerEndingRoutine(bool isEnding1)
    {
        yield return new WaitForSeconds(endingTransitionDelay);

        if (isEnding1)
        {
            onEnding1Triggered?.Invoke();
            if (ending1Panel != null) ending1Panel.SetActive(true);
            if (!string.IsNullOrEmpty(ending1SceneName))
                SceneManager.LoadScene(ending1SceneName);
        }
        else
        {
            onEnding2Triggered?.Invoke();
            if (ending2Panel != null) ending2Panel.SetActive(true);
            if (!string.IsNullOrEmpty(ending2SceneName))
                SceneManager.LoadScene(ending2SceneName);
        }
    }

    private void PlayShake(float duration, float magnitude)
    {
        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeRoutine(duration, magnitude));
    }

    private IEnumerator ShakeRoutine(float duration, float magnitude)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float damper = 1f - (t / duration);
            Vector2 offset = Random.insideUnitCircle * (magnitude * damper);
            transform.localPosition = originalLocalPos + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }
        transform.localPosition = originalLocalPos;
        shakeCoroutine = null;
    }
}