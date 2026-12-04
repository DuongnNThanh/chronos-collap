using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class ThreeValvesPuzzle : MonoBehaviour
{
    [Header("Danh sách 3 Van xả (kéo Van_1 -> Van_3 vào đây)")]
    public ValveItem[] valves;

    [Header("Chuyển trạng thái nền Phòng Phải")]
    public SpriteRenderer roomBackgroundRenderer;
    public Sprite glitchedRoomSprite; // Kéo man_phai vào đây
    public Sprite normalRoomSprite;   // Kéo Phong_phai_1 vào đây

    [Header("3 Bóng ma & Âm thanh thì thầm")]
    public GameObject ghostsGroup;          // Kéo Ghosts_Group vào đây
    public AudioSource whisperAudioSource;  // Kéo AudioSource trên Ghosts_Group vào đây

    [Header("Hiệu ứng tối màn hình đổi phòng")]
    public CanvasGroup screenFadeGroup;     // Kéo Fade_Panel (có CanvasGroup) vào đây
    public float fadeToBlackDuration = 0.8f;
    public float holdBlackDuration = 0.3f;
    public float fadeFromBlackDuration = 0.9f;

    [Header("4 Ô số trên thùng sắt (giảm dần về 0000)")]
    public TextMeshProUGUI[] counterDigits = new TextMeshProUGUI[4];
    public int initialCounterValue = 1914;
    public float countRollDuration = 0.45f;

    [Header("Chế độ giải đố")]
    public bool requireSpecificOrder = false;
    public int[] correctOrder = new int[] { 0, 1, 2 };

    [Header("Âm thanh & Sự kiện hoàn thành")]
    public AudioClip wrongOrderResetSound;
    public AudioClip allValvesDrainedSound;
    public UnityEvent onAllValvesDrained;

    private readonly List<int> currentSequence = new List<int>();
    private Coroutine counterRoutine;
    private int displayedValue;
    private int targetCounterValue;
    private bool isResetting = false;
    private bool isTransitioning = false;
    public bool IsSolved { get; private set; } = false;

    private void Awake()
    {
        if (valves != null)
        {
            for (int i = 0; i < valves.Length; i++)
            {
                if (valves[i] != null)
                {
                    valves[i].valveIndex = i;
                    valves[i].manager = this;
                }
            }
        }

        if (roomBackgroundRenderer != null && glitchedRoomSprite != null)
            roomBackgroundRenderer.sprite = glitchedRoomSprite;

        if (ghostsGroup != null)
            ghostsGroup.SetActive(true);

        if (screenFadeGroup != null)
        {
            screenFadeGroup.alpha = 0f;
            screenFadeGroup.blocksRaycasts = false;
        }

        displayedValue = initialCounterValue;
        targetCounterValue = initialCounterValue;
        UpdateCounterDisplay(displayedValue);
    }

    private void OnEnable()
    {
        // Khi người chơi ở trong phòng phải và chưa xả xong van: 3 bóng ma tiếp tục thì thầm
        if (!IsSolved && !isTransitioning)
        {
            if (ghostsGroup != null && !ghostsGroup.activeSelf)
                ghostsGroup.SetActive(true);

            if (whisperAudioSource != null && whisperAudioSource.clip != null && !whisperAudioSource.isPlaying)
                whisperAudioSource.Play();
        }
    }

    private void OnDisable()
    {
        if (whisperAudioSource != null && whisperAudioSource.isPlaying)
            whisperAudioSource.Stop();

        if (counterRoutine != null)
        {
            StopCoroutine(counterRoutine);
            counterRoutine = null;
            displayedValue = targetCounterValue;
            UpdateCounterDisplay(displayedValue);
        }

        if (isResetting)
        {
            isResetting = false;
            currentSequence.Clear();
            if (valves != null)
            {
                for (int i = 0; i < valves.Length; i++)
                {
                    if (valves[i] != null)
                        valves[i].ResetValve();
                }
            }
            displayedValue = initialCounterValue;
            targetCounterValue = initialCounterValue;
            UpdateCounterDisplay(displayedValue);
        }

        // Chốt trạng thái nếu bị tắt giữa lúc đang tối màn hình
        if (isTransitioning)
        {
            isTransitioning = false;
            ApplyRestoredRoomState();
            if (screenFadeGroup != null)
            {
                screenFadeGroup.alpha = 0f;
                screenFadeGroup.blocksRaycasts = false;
            }
        }
    }

    public void OnValveClicked(ValveItem valve)
    {
        if (IsSolved || isResetting || isTransitioning || valve == null || valve.IsOpen)
            return;

        valve.OpenValve();
        currentSequence.Add(valve.valveIndex);

        if (requireSpecificOrder)
        {
            int step = currentSequence.Count - 1;
            if (step >= correctOrder.Length || currentSequence[step] != correctOrder[step])
            {
                StartCoroutine(WrongOrderResetRoutine());
                return;
            }
        }

        int openedCount = CountOpenedValves();
        int totalValves = Mathf.Max(1, valves != null ? valves.Length : 3);
        int remainingSteps = Mathf.Max(0, totalValves - openedCount);
        int nextValue = Mathf.RoundToInt((float)initialCounterValue * remainingSteps / totalValves);

        AnimateCounterTo(nextValue);

        if (openedCount >= totalValves)
        {
            StartCoroutine(FadeAndRestoreRoomRoutine());
        }
    }

    private int CountOpenedValves()
    {
        if (valves == null) return 0;
        int count = 0;
        for (int i = 0; i < valves.Length; i++)
        {
            if (valves[i] != null && valves[i].IsOpen)
                count++;
        }
        return count;
    }

    private IEnumerator WrongOrderResetRoutine()
    {
        isResetting = true;
        yield return new WaitForSeconds(0.55f);

        AudioManager.Play(wrongOrderResetSound);
        currentSequence.Clear();

        for (int i = 0; i < valves.Length; i++)
        {
            if (valves[i] != null)
                valves[i].ResetValve();
        }

        AnimateCounterTo(initialCounterValue);
        isResetting = false;
    }

    private IEnumerator FadeAndRestoreRoomRoutine()
    {
        IsSolved = true;
        isTransitioning = true;
        AudioManager.Play(allValvesDrainedSound);

        // Chờ nhẹ để người chơi thấy tay van thứ 3 xoay xong và số nhảy về 0000
        yield return new WaitForSeconds(0.35f);

        // 1. Tối dần màn hình và khóa thao tác chuột trong lúc chuyển cảnh
        if (screenFadeGroup != null)
        {
            screenFadeGroup.blocksRaycasts = true;
            float durOut = Mathf.Max(0.05f, fadeToBlackDuration);
            for (float t = 0f; t < durOut; t += Time.deltaTime)
            {
                screenFadeGroup.alpha = Mathf.Clamp01(t / durOut);
                yield return null;
            }
            screenFadeGroup.alpha = 1f;
        }

        // 2. Lúc màn hình tối đen: tắt tiếng thì thầm, ẩn 3 bóng ma, đổi phòng thường và mở khóa máy
        ApplyRestoredRoomState();

        yield return new WaitForSeconds(holdBlackDuration);

        // 3. Sáng dần màn hình trở lại
        if (screenFadeGroup != null)
        {
            float durIn = Mathf.Max(0.05f, fadeFromBlackDuration);
            for (float t = 0f; t < durIn; t += Time.deltaTime)
            {
                screenFadeGroup.alpha = 1f - Mathf.Clamp01(t / durIn);
                yield return null;
            }
            screenFadeGroup.alpha = 0f;
            screenFadeGroup.blocksRaycasts = false;
        }

        isTransitioning = false;
    }

    private void ApplyRestoredRoomState()
    {
        if (whisperAudioSource != null)
            whisperAudioSource.Stop();

        if (ghostsGroup != null)
            ghostsGroup.SetActive(false);

        if (roomBackgroundRenderer != null && normalRoomSprite != null)
            roomBackgroundRenderer.sprite = normalRoomSprite;

        onAllValvesDrained?.Invoke();
    }

    private void AnimateCounterTo(int targetValue)
    {
        targetCounterValue = targetValue;
        if (counterRoutine != null)
            StopCoroutine(counterRoutine);
        counterRoutine = StartCoroutine(RollCounterRoutine(targetValue));
    }

    private IEnumerator RollCounterRoutine(int targetValue)
    {
        int startVal = displayedValue;
        float dur = Mathf.Max(0.05f, countRollDuration);

        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / dur);
            displayedValue = Mathf.RoundToInt(Mathf.Lerp(startVal, targetValue, k));
            UpdateCounterDisplay(displayedValue);
            yield return null;
        }

        displayedValue = targetValue;
        UpdateCounterDisplay(displayedValue);
        counterRoutine = null;
    }

    private void UpdateCounterDisplay(int value)
    {
        if (counterDigits == null || counterDigits.Length == 0) return;

        string formatted = Mathf.Clamp(value, 0, 9999).ToString("D4");
        for (int i = 0; i < counterDigits.Length && i < formatted.Length; i++)
        {
            if (counterDigits[i] != null)
                counterDigits[i].text = formatted[i].ToString();
        }
    }
}