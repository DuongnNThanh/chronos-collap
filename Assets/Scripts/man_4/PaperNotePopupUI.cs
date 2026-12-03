using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Hiển thị tờ giấy ghi chú trực tiếp trên màn hình (phong cách Rusty Lake)
/// thay vì hiện hộp thoại ở đáy màn hình.
/// </summary>
public class PaperNotePopupUI : MonoBehaviour
{
    private static PaperNotePopupUI instance;

    private GameObject popupRoot;
    private TextMeshProUGUI headerText;
    private TextMeshProUGUI bodyText;

    public static void ShowNote(string header, string content, Sprite paperSprite, Sprite backArrowSprite = null)
    {
        EnsureInstance(paperSprite, backArrowSprite);
        if (instance == null || instance.popupRoot == null) return;

        if (instance.headerText != null) instance.headerText.text = header ?? "";
        if (instance.bodyText != null) instance.bodyText.text = content ?? "";

        // Ẩn hộp thoại nếu đang mở để tập trung hoàn toàn vào tờ giấy ghi chú
        if (Man4DialogueUI.Instance != null && Man4DialogueUI.Instance.dialogueBoxPanel != null)
        {
            Man4DialogueUI.Instance.dialogueBoxPanel.SetActive(false);
        }

        AudioClip clickClip = Resources.Load<AudioClip>("SFX/ui_click");
        if (clickClip != null) AudioManager.Play(clickClip);

        instance.popupRoot.transform.SetAsLastSibling();
        instance.popupRoot.SetActive(true);
    }

    public static void HideNote()
    {
        if (instance != null && instance.popupRoot != null && instance.popupRoot.activeSelf)
        {
            AudioClip clickClip = Resources.Load<AudioClip>("SFX/ui_click");
            if (clickClip != null) AudioManager.Play(clickClip);
            instance.popupRoot.SetActive(false);
        }
    }

    private void Update()
    {
        if (popupRoot == null || !popupRoot.activeSelf) return;

#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HideNote();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HideNote();
        }
#endif
    }

    private static void EnsureInstance(Sprite paperSprite, Sprite backArrowSprite)
    {
        if (instance != null && instance.popupRoot != null) return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject root = new GameObject("PaperNote_Overlay_Popup");
        root.transform.SetParent(canvas.transform, false);
        RectTransform rtRoot = root.AddComponent<RectTransform>();
        rtRoot.anchorMin = Vector2.zero;
        rtRoot.anchorMax = Vector2.one;
        rtRoot.offsetMin = Vector2.zero;
        rtRoot.offsetMax = new Vector2(-210f, 0f); // Chừa thanh túi đồ bên phải

        Image dimBg = root.AddComponent<Image>();
        dimBg.color = new Color(0.03f, 0.03f, 0.03f, 0.82f);
        Button bgCloseBtn = root.AddComponent<Button>();
        bgCloseBtn.transition = Selectable.Transition.None;
        bgCloseBtn.onClick.AddListener(HideNote);

        // Tờ giấy ghi chú ở chính giữa
        GameObject paperObj = new GameObject("Paper_Sheet");
        paperObj.transform.SetParent(root.transform, false);
        RectTransform rtPaper = paperObj.AddComponent<RectTransform>();
        rtPaper.anchoredPosition = new Vector2(0f, 18f);
        rtPaper.sizeDelta = new Vector2(510f, 615f);

        Image imgPaper = paperObj.AddComponent<Image>();
        if (paperSprite != null)
        {
            imgPaper.sprite = paperSprite;
            imgPaper.preserveAspect = true;
            imgPaper.color = Color.white;
        }
        else
        {
            imgPaper.color = new Color(0.89f, 0.84f, 0.72f, 1f);
        }

        // Click vào tờ giấy cũng đóng tờ giấy nhẹ nhàng
        Button paperBtn = paperObj.AddComponent<Button>();
        paperBtn.transition = Selectable.Transition.None;
        paperBtn.onClick.AddListener(HideNote);

        // Dòng tiêu đề nhỏ cạnh dấu thập y tế trên đầu tờ giấy
        GameObject hdrGo = new GameObject("Note_Header_Text");
        hdrGo.transform.SetParent(paperObj.transform, false);
        RectTransform rtHdr = hdrGo.AddComponent<RectTransform>();
        rtHdr.anchoredPosition = new Vector2(24f, 224f);
        rtHdr.sizeDelta = new Vector2(330f, 44f);
        rtHdr.localRotation = Quaternion.Euler(0f, 0f, 0.6f);
        TextMeshProUGUI tmpHdr = hdrGo.AddComponent<TextMeshProUGUI>();
        tmpHdr.fontSize = 20f;
        tmpHdr.fontStyle = FontStyles.Bold;
        tmpHdr.alignment = TextAlignmentOptions.Left;
        tmpHdr.color = new Color(0.38f, 0.22f, 0.18f, 0.92f);
        tmpHdr.raycastTarget = false;

        // Nội dung chữ viết trực tiếp trên mặt giấy
        GameObject bodyGo = new GameObject("Note_Body_Text");
        bodyGo.transform.SetParent(paperObj.transform, false);
        RectTransform rtBody = bodyGo.AddComponent<RectTransform>();
        rtBody.anchoredPosition = new Vector2(0f, 12f);
        rtBody.sizeDelta = new Vector2(375f, 350f);
        rtBody.localRotation = Quaternion.Euler(0f, 0f, 0.6f);
        TextMeshProUGUI tmpBody = bodyGo.AddComponent<TextMeshProUGUI>();
        tmpBody.fontSize = 26f;
        tmpBody.fontStyle = FontStyles.Bold | FontStyles.Italic;
        tmpBody.alignment = TextAlignmentOptions.TopLeft;
        tmpBody.lineSpacing = 18f;
        tmpBody.color = new Color(0.15f, 0.11f, 0.09f, 0.96f); // Màu mực bút tối cổ điển trên nền giấy ố vàng
        tmpBody.raycastTarget = false;

        // Mũi tên tam giác thu phóng xuống ở chính giữa cạnh dưới (chuẩn Rusty Lake)
        GameObject arrowGo = new GameObject("Btn_Close_Arrow");
        arrowGo.transform.SetParent(root.transform, false);
        RectTransform rtArr = arrowGo.AddComponent<RectTransform>();
        rtArr.anchorMin = new Vector2(0.5f, 0f);
        rtArr.anchorMax = new Vector2(0.5f, 0f);
        rtArr.pivot = new Vector2(0.5f, 0f);
        rtArr.anchoredPosition = new Vector2(0f, 18f);
        rtArr.sizeDelta = new Vector2(58f, 50f);
        Image imgArr = arrowGo.AddComponent<Image>();
        if (backArrowSprite != null)
        {
            imgArr.sprite = backArrowSprite;
            imgArr.preserveAspect = true;
        }
        else
        {
            imgArr.color = new Color(0.95f, 0.93f, 0.88f, 0.95f);
        }
        Button btnArr = arrowGo.AddComponent<Button>();
        btnArr.onClick.AddListener(HideNote);

        PaperNotePopupUI comp = root.AddComponent<PaperNotePopupUI>();
        comp.popupRoot = root;
        comp.headerText = tmpHdr;
        comp.bodyText = tmpBody;
        instance = comp;

        root.SetActive(false);
    }
}
