using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Nhật ký của em trai: lật trang trước/sau. Đọc tới trang cuối -> onFinished (ghi sổ tay, mở cảnh kết phụ).
public class M3Diary : MonoBehaviour
{
    public GameObject panelRoot;
    public TMP_Text dateText;
    public TMP_Text pageText;
    public TMP_Text pageNumberText;
    public Button prevButton;
    public Button nextButton;

    [System.Serializable]
    public class Page
    {
        public string date;
        [TextArea(4, 10)] public string text;
    }

    public Page[] pages;
    public string flipSound = "m3_lat_trang|cham_giay";
    public UnityEvent onFinished = new UnityEvent();

    private int index;
    private bool finished;

    private void Awake()
    {
        if (prevButton != null) prevButton.onClick.AddListener(Prev);
        if (nextButton != null) nextButton.onClick.AddListener(Next);
    }

    public void Open()
    {
        if (panelRoot != null) panelRoot.SetActive(true);
        M3Sound.Play(flipSound);
        Refresh();
    }

    public void Close()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void Next()
    {
        if (pages == null || index >= pages.Length - 1) return;
        index++;
        M3Sound.Play(flipSound);
        Refresh();
    }

    public void Prev()
    {
        if (index <= 0) return;
        index--;
        M3Sound.Play(flipSound);
        Refresh();
    }

    private void Update()
    {
        if (panelRoot == null || !panelRoot.activeInHierarchy || Keyboard.current == null) return;
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame) Next();
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame) Prev();
        if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    private void Refresh()
    {
        if (pages == null || pages.Length == 0) return;
        Page p = pages[index];
        if (dateText != null) dateText.text = p.date;
        if (pageText != null) pageText.text = p.text;
        if (pageNumberText != null) pageNumberText.text = (index + 1) + " / " + pages.Length;
        if (prevButton != null) prevButton.interactable = index > 0;
        if (nextButton != null) nextButton.interactable = index < pages.Length - 1;

        if (!finished && index == pages.Length - 1)
        {
            finished = true;
            onFinished?.Invoke();
        }
    }
}
