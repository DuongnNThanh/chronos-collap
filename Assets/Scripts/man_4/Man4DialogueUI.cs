using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Hệ thống hiển thị câu thoại phong cách Rusty Lake:
/// - Không tự tắt theo thời gian! Chờ người chơi CLICK vào màn hình (hoặc hộp thoại / phím Space) để chuyển câu tiếp theo hoặc đóng.
/// - Bong bóng thoại tối màu có mẩu đuôi nhọn và dấu "..." nhấp nháy.
/// </summary>
public class Man4DialogueUI : MonoBehaviour, IPointerClickHandler
{
    public static Man4DialogueUI Instance { get; private set; }

    [Header("--- UI References ---")]
    public GameObject dialogueBoxPanel;
    public TextMeshProUGUI dialogueText;
    public TextMeshProUGUI dotsText;
    public CanvasGroup canvasGroup;

    [Header("--- Cài đặt ---")]
    public float typingSpeed = 0.022f;

    [Header("--- Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip typingSfx;

    private Coroutine activeLineCoroutine;
    private Queue<string> dialogueQueue = new Queue<string>();
    private bool isShowing = false;
    private bool isTyping = false;
    private bool waitingForClick = false;
    private bool ignoreClickThisFrame = false;
    private string currentFullText = "";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (dialogueBoxPanel != null) dialogueBoxPanel.SetActive(false);
    }

    private void Update()
    {
        if (!isShowing || dialogueBoxPanel == null || !dialogueBoxPanel.activeSelf) return;

        // Hiệu ứng nhấp nháy dấu "..." khi đang chờ click
        if (dotsText != null)
        {
            float a = waitingForClick ? (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.time * 4f))) : 0.25f;
            dotsText.color = new Color(0.9f, 0.9f, 0.85f, a);
        }

        // Bắt sự kiện click chuột bất kỳ trên màn hình hoặc phím Space để chuyển thoại
        bool clicked = false;
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            clicked = true;
        }
        else if (UnityEngine.InputSystem.Keyboard.current != null &&
                 UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            clicked = true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
        {
            clicked = true;
        }
#endif

        if (ignoreClickThisFrame)
        {
            ignoreClickThisFrame = false;
            return;
        }

        if (clicked)
        {
            HandleAdvanceClick();
        }
    }

    /// <summary>
    /// Đảm bảo luôn có Man4DialogueUI hoạt động trong Scene ngay cả khi chưa chạy tool setup.
    /// </summary>
    public static Man4DialogueUI EnsureInstance()
    {
        if (Instance != null) return Instance;

        Man4DialogueUI existing = FindFirstObjectByType<Man4DialogueUI>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject mgr = new GameObject("Dialogue_Manager");
        mgr.transform.SetParent(canvas.transform, false);
        RectTransform rtMgr = mgr.AddComponent<RectTransform>();
        rtMgr.anchorMin = Vector2.zero;
        rtMgr.anchorMax = Vector2.one;
        rtMgr.offsetMin = Vector2.zero;
        rtMgr.offsetMax = Vector2.zero;

        AudioSource aud = mgr.AddComponent<AudioSource>();

        GameObject box = new GameObject("Dialogue_Box");
        box.transform.SetParent(mgr.transform, false);
        RectTransform rtBox = box.AddComponent<RectTransform>();
        rtBox.anchorMin = new Vector2(0.45f, 0.05f);
        rtBox.anchorMax = new Vector2(0.45f, 0.05f);
        rtBox.pivot = new Vector2(0.5f, 0f);
        rtBox.anchoredPosition = Vector2.zero;
        rtBox.sizeDelta = new Vector2(760, 88);

        Image borderImg = box.AddComponent<Image>();
        borderImg.color = new Color(0.05f, 0.05f, 0.05f, 0.98f);

        GameObject inner = new GameObject("Inner_Bg");
        inner.transform.SetParent(box.transform, false);
        RectTransform rtInner = inner.AddComponent<RectTransform>();
        rtInner.anchorMin = Vector2.zero;
        rtInner.anchorMax = Vector2.one;
        rtInner.offsetMin = new Vector2(3, 3);
        rtInner.offsetMax = new Vector2(-3, -3);
        Image innerImg = inner.AddComponent<Image>();
        innerImg.color = new Color(0.16f, 0.17f, 0.16f, 0.96f);
        innerImg.raycastTarget = false;

        GameObject tail = new GameObject("Speech_Tail");
        tail.transform.SetParent(box.transform, false);
        RectTransform rtTail = tail.AddComponent<RectTransform>();
        rtTail.anchorMin = new Vector2(0.5f, 0f);
        rtTail.anchorMax = new Vector2(0.5f, 0f);
        rtTail.pivot = new Vector2(0.5f, 0.5f);
        rtTail.anchoredPosition = new Vector2(0, -4);
        rtTail.sizeDelta = new Vector2(18, 18);
        rtTail.localRotation = Quaternion.Euler(0, 0, 45f);
        Image tailImg = tail.AddComponent<Image>();
        tailImg.color = new Color(0.16f, 0.17f, 0.16f, 0.96f);
        tailImg.raycastTarget = false;

        CanvasGroup cg = box.AddComponent<CanvasGroup>();

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(box.transform, false);
        RectTransform rtTxt = txtObj.AddComponent<RectTransform>();
        rtTxt.anchorMin = Vector2.zero;
        rtTxt.anchorMax = Vector2.one;
        rtTxt.offsetMin = new Vector2(28, 12);
        rtTxt.offsetMax = new Vector2(-45, -12);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "";
        tmp.fontSize = 22;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.96f, 0.96f, 0.94f, 1f);
        tmp.raycastTarget = false;

        GameObject dotsObj = new GameObject("Dots");
        dotsObj.transform.SetParent(box.transform, false);
        RectTransform rtDots = dotsObj.AddComponent<RectTransform>();
        rtDots.anchorMin = new Vector2(1f, 0f);
        rtDots.anchorMax = new Vector2(1f, 0f);
        rtDots.pivot = new Vector2(1f, 0f);
        rtDots.anchoredPosition = new Vector2(-12, 6);
        rtDots.sizeDelta = new Vector2(40, 24);
        TextMeshProUGUI tmpDots = dotsObj.AddComponent<TextMeshProUGUI>();
        tmpDots.text = "...";
        tmpDots.fontSize = 22;
        tmpDots.alignment = TextAlignmentOptions.BottomRight;
        tmpDots.color = new Color(0.85f, 0.85f, 0.82f, 0.9f);
        tmpDots.raycastTarget = false;

        Man4DialogueUI ui = mgr.AddComponent<Man4DialogueUI>();
        ui.dialogueBoxPanel = box;
        ui.dialogueText = tmp;
        ui.dotsText = tmpDots;
        ui.canvasGroup = cg;
        ui.audioSource = aud;

        box.SetActive(false);
        Instance = ui;
        return ui;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        HandleAdvanceClick();
    }

    public void HandleBoxClicked()
    {
        HandleAdvanceClick();
    }

    private void HandleAdvanceClick()
    {
        if (isTyping)
        {
            // Tua nhanh: hiện đầy đủ câu hiện tại và chờ click lần nữa để đóng/sang câu sau
            isTyping = false;
            if (dialogueText != null) dialogueText.text = currentFullText;
            waitingForClick = true;
        }
        else if (waitingForClick)
        {
            waitingForClick = false;
        }
    }

    /// <summary>
    /// Hiển thị ngay lập tức 1 câu thoại (xóa hàng đợi cũ), đứng chờ người chơi click để đóng/tiếp tục.
    /// Tham số duration giữ lại để tương thích chữ ký cũ nhưng không tự đóng theo thời gian.
    /// </summary>
    public void ShowImmediate(string text, float duration = 0f)
    {
        dialogueQueue.Clear();
        if (activeLineCoroutine != null) StopCoroutine(activeLineCoroutine);
        isShowing = false;
        isTyping = false;
        waitingForClick = false;

        ShowDialogue(text, duration);
    }

    public void ShowDialogue(string text, float duration = 0f)
    {
        ignoreClickThisFrame = true;
        dialogueQueue.Enqueue(text);
        if (!isShowing)
        {
            activeLineCoroutine = StartCoroutine(ProcessDialogueQueue());
        }
    }

    private IEnumerator ProcessDialogueQueue()
    {
        isShowing = true;
        if (transform != null) transform.SetAsLastSibling();

        while (dialogueQueue.Count > 0)
        {
            string line = dialogueQueue.Dequeue();
            currentFullText = line;

            if (dialogueBoxPanel != null) dialogueBoxPanel.SetActive(true);
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            if (dialogueText != null)
            {
                // Hiện chữ ngay lập tức, không chạy từng ký tự
                dialogueText.text = line;
                isTyping = false;
                waitingForClick = false;
            }

            // Chờ 1 frame để tránh cú click vừa mở panel/tua chữ làm đóng luôn hộp thoại
            yield return null;
            waitingForClick = true;
            while (waitingForClick)
            {
                yield return null;
            }
        }

        if (dialogueBoxPanel != null) dialogueBoxPanel.SetActive(false);
        isShowing = false;
    }
}
