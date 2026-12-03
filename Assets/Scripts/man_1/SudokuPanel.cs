using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Màn Sudoku 9x9 trên màn hình của cỗ máy thời gian (xây giao diện bằng code lúc mở lần đầu, nằm trong vùng màn hình tối của ảnh nền).
/// - Sudoku chuẩn (số 1-9), nhiều ô trống, nghiệm duy nhất (SudokuData). Chọn một ô trống rồi bấm số (bàn phím số hoặc bảng số).
///   Điền đúng thì ô được khóa; điền sai thì ô nháy đỏ.
/// - Số người chơi bấm hiện NGAY trong ô bằng một màu riêng (xanh lam) khác các ô có sẵn (xám). Đúng thì ô khóa lại (xanh lá), sai thì
///   nháy đỏ rồi xóa.
/// - Phía trên màn hình là chuỗi 12 ký tự của mốc thời gian 10:40 28/06/1914 (?-0-?-0-?-?-0-?-?-?-?-?). Ba số 0 hiện sẵn vì Sudoku
///   không có số 0. 9 chữ số còn lại MỞ KHÓA THEO CHỮ SỐ: giải đúng một ô có số d thì chữ số d mới hiện trong chuỗi (mỗi ô đúng mở
///   một vị trí còn ẩn của chữ số d, từ trái sang phải). Mở hết thì chuỗi biến thành ngày giờ đọc được và nút đỏ sáng lên.
/// </summary>
public class SudokuPanel : MonoBehaviour
{
    [Header("Vùng màn hình tối của ảnh nền (RectTransform)")]
    public RectTransform screenArea;
    public Button activateButton;
    public LeftRoomManager manager;

    [Header("Mốc thời gian, đúng 12 chữ số: giờ giờ phút phút ngày ngày tháng tháng năm năm năm năm")]
    public string codeDigits = "104028061914";

    [Header("Màu")]
    public Color gridLine = new Color(0.55f, 0.42f, 0.20f, 1f);
    public Color givenBg = new Color(0.16f, 0.18f, 0.20f, 1f);
    public Color blankBg = new Color(0.09f, 0.10f, 0.11f, 1f);
    public Color solvedBg = new Color(0.10f, 0.17f, 0.12f, 1f);
    public Color selectedBg = new Color(0.34f, 0.30f, 0.14f, 1f);
    public Color wrongBg = new Color(0.55f, 0.10f, 0.10f, 1f);
    public Color givenText = new Color(0.80f, 0.83f, 0.86f, 1f);
    [Tooltip("Màu số người chơi vừa bấm vào ô (khác màu ô có sẵn)")]
    public Color typedText = new Color(0.40f, 0.78f, 1.00f, 1f);
    public Color wrongText = new Color(1.00f, 0.38f, 0.34f, 1f);
    public Color solvedText = new Color(0.58f, 0.96f, 0.62f, 1f);
    public Color amber = new Color(0.98f, 0.78f, 0.30f, 1f);
    public Color dim = new Color(0.45f, 0.40f, 0.28f, 1f);

    public bool Solved { get; private set; }

    private bool built;
    private readonly int[] board = new int[81];
    private readonly bool[] given = new bool[81];
    private Image[] cellBg;
    private TMP_Text[] cellText;
    private TMP_Text[] slotText;
    private TMP_Text dateText;
    private GameObject slotRow;
    private int selected = -1, blanks, filled;
    private bool resolving;
    private List<int> unknown;
    private bool[] revealed;

    public void Open()
    {
        OpenZoomView.BringToFrontBelowInventory(transform);       // trên các panel khác, dưới túi đồ
        gameObject.SetActive(true);
    }
    public void Close() { gameObject.SetActive(false); }

    private void OnEnable()
    {
        if (!built) BuildUI();
        if (Solved) StartCoroutine(ShowFinal(true));          // mở lại sau khi đã giải xong: hiện thẳng ngày giờ + nút đỏ
    }

    // =========================================================== DỰNG GIAO DIỆN
    private void BuildUI()
    {
        built = true;
        Canvas.ForceUpdateCanvases();
        Rect r = screenArea.rect;
        float W = r.width, H = r.height;
        if (W < 300f || H < 300f) { W = 1205f; H = 595f; }          // dự phòng: kích thước màn hình tối của ảnh nền trên canvas 1920x1080
        float headerH = Mathf.Min(72f, H * 0.14f);
        const float gap = 2f, gapBox = 6f;
        float cell = Mathf.Floor((H - headerH - 36f - 6f * gap - 2f * gapBox) / 9f);
        float gridSize = 9f * cell + 6f * gap + 2f * gapBox;

        unknown = new List<int>();
        for (int i = 0; i < codeDigits.Length; i++) if (codeDigits[i] != '0') unknown.Add(i);
        revealed = new bool[codeDigits.Length];

        for (int i = 0; i < 81; i++)
        {
            board[i] = SudokuData.Puzzle[i];
            given[i] = board[i] != 0;
            if (!given[i]) blanks++;
        }

        // ---- hàng 12 ô ký tự phía trên màn hình
        slotRow = NewUI("CodeRow", screenArea);
        var srt = (RectTransform)slotRow.transform;
        srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = new Vector2(0f, H * 0.5f - headerH * 0.5f - 6f);
        float slotW = Mathf.Min(58f, (W - 60f) / 12f - 8f);
        float slotH = headerH - 10f;
        srt.sizeDelta = new Vector2(12f * (slotW + 8f), slotH);
        slotText = new TMP_Text[codeDigits.Length];
        for (int i = 0; i < codeDigits.Length; i++)
        {
            var s = NewUI("Slot_" + i, slotRow.transform);
            var rt = (RectTransform)s.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(i * (slotW + 8f), 0f);
            rt.sizeDelta = new Vector2(slotW, slotH);
            var img = s.AddComponent<Image>(); img.color = blankBg; img.raycastTarget = false;
            slotText[i] = MakeText(s.transform, "Text", slotH * 0.72f, amber);
            slotText[i].text = codeDigits[i] == '0' ? "0" : "?";
            slotText[i].color = codeDigits[i] == '0' ? amber : dim;
        }

        // ---- lưới 9x9
        var grid = NewUI("Grid", screenArea);
        var grt = (RectTransform)grid.transform;
        grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(0.5f, 0.5f);
        grt.anchoredPosition = new Vector2(-W * 0.17f, -headerH * 0.5f - 6f);
        grt.sizeDelta = new Vector2(gridSize, gridSize);
        var gimg = grid.AddComponent<Image>(); gimg.color = gridLine; gimg.raycastTarget = false;
        cellBg = new Image[81]; cellText = new TMP_Text[81];
        for (int i = 0; i < 81; i++)
        {
            int rr = i / 9, cc = i % 9;
            var c = NewUI("Cell_" + i, grid.transform);
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(cc * (cell + gap) + (cc / 3) * (gapBox - gap), -(rr * (cell + gap) + (rr / 3) * (gapBox - gap)));
            rt.sizeDelta = new Vector2(cell, cell);
            cellBg[i] = c.AddComponent<Image>();
            var btn = c.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            int idx = i;
            btn.onClick.AddListener(() => Select(idx));
            cellText[i] = MakeText(c.transform, "Text", cell * 0.62f, givenText);
            RefreshCell(i);
        }

        // ---- bảng số 3x3 bên phải
        float key = Mathf.Min(cell * 1.5f, 88f), kgap = 10f;
        var pad = NewUI("NumPad", screenArea);
        var prt = (RectTransform)pad.transform;
        prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = new Vector2(W * 0.30f, -headerH * 0.5f - 6f);
        prt.sizeDelta = new Vector2(3f * key + 2f * kgap, 3f * key + 2f * kgap);
        for (int n = 1; n <= 9; n++)
        {
            int rr = (n - 1) / 3, cc = (n - 1) % 3;
            var k = NewUI("Key_" + n, pad.transform);
            var rt = (RectTransform)k.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(cc * (key + kgap), -rr * (key + kgap));
            rt.sizeDelta = new Vector2(key, key);
            var img = k.AddComponent<Image>(); img.color = givenBg;
            var btn = k.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            int num = n;
            btn.onClick.AddListener(() => Enter(num));
            var t = MakeText(k.transform, "Text", key * 0.6f, amber);
            t.text = n.ToString();
        }

        if (activateButton != null)
        {
            activateButton.onClick.AddListener(() => { if (manager != null) manager.StartTimeTravel(); });
            activateButton.gameObject.SetActive(false);
        }
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TMP_Text MakeText(Transform parent, string name, float size, Color color)
    {
        var go = NewUI(name, parent);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.fontStyle = FontStyles.Bold;
        return t;
    }

    // =========================================================== CHƠI
    private void Update()
    {
        if (!built || Solved) return;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return;
        Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        Key[] pads = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
        for (int i = 0; i < 9; i++)
            if (kb[digits[i]].wasPressedThisFrame || kb[pads[i]].wasPressedThisFrame) Enter(i + 1);
#endif
    }

    private void Select(int idx)
    {
        if (Solved) return;
        int prev = selected;
        selected = idx;
        if (prev >= 0) RefreshCell(prev);
        RefreshCell(idx);
    }

    private void Enter(int n)
    {
        if (Solved || resolving || selected < 0 || given[selected] || board[selected] != 0) return;
        StartCoroutine(Resolve(selected, n));
    }

    /// <summary>Số vừa bấm hiện ngay trong ô (màu riêng); một nhịp sau mới chấm đúng/sai.</summary>
    private IEnumerator Resolve(int idx, int n)
    {
        resolving = true;
        cellText[idx].text = n.ToString();
        cellText[idx].color = typedText;
        yield return new WaitForSeconds(0.3f);

        if (SudokuData.Solution[idx] == n)
        {
            board[idx] = n;
            filled++;
            if (selected == idx) selected = -1;
            RefreshCell(idx);
            RevealDigit(n);
            SelectNextBlank(idx);
            if (CodeComplete()) StartCoroutine(Complete());
        }
        else
        {
            cellBg[idx].color = wrongBg;
            cellText[idx].color = wrongText;
            yield return new WaitForSeconds(0.45f);
            RefreshCell(idx);                                   // xóa số sai, trả ô về trạng thái cũ (vẫn đang được chọn)
        }
        resolving = false;
    }

    private void SelectNextBlank(int from)
    {
        for (int k = 1; k <= 81; k++)
        {
            int i = (from + k) % 81;
            if (!given[i] && board[i] == 0) { Select(i); return; }
        }
    }

    private void RefreshCell(int i)
    {
        bool solved = !given[i] && board[i] != 0;
        cellBg[i].color = (i == selected) ? selectedBg : given[i] ? givenBg : solved ? solvedBg : blankBg;
        cellText[i].text = board[i] == 0 ? "" : board[i].ToString();
        cellText[i].color = given[i] ? givenText : solvedText;
    }

    /// <summary>Giải đúng một ô có số d: mở một vị trí còn ẩn của chữ số d trong chuỗi mã (từ trái sang phải). Số không có trong mã thì không mở gì.</summary>
    private void RevealDigit(int d)
    {
        foreach (int slot in unknown)
        {
            if (revealed[slot] || codeDigits[slot] - '0' != d) continue;
            revealed[slot] = true;
            slotText[slot].text = codeDigits[slot].ToString();
            slotText[slot].color = amber;
            StartCoroutine(Pop(slotText[slot].rectTransform));
            return;
        }
    }

    private bool CodeComplete()
    {
        foreach (int slot in unknown) if (!revealed[slot]) return false;
        return true;
    }

    private IEnumerator Pop(RectTransform rt)
    {
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            rt.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, t / 0.3f);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    private IEnumerator Complete()
    {
        Solved = true;
        selected = -1;
        yield return new WaitForSeconds(0.8f);
        yield return ShowFinal(false);
    }

    private IEnumerator ShowFinal(bool instant)
    {
        // chuỗi 12 chữ số biến thành mốc thời gian đọc được: 10:40  28/06/1914
        slotRow.SetActive(false);
        if (dateText == null)
        {
            string d = codeDigits;
            string pretty = string.Format("{0}{1}:{2}{3}   {4}{5}/{6}{7}/{8}{9}{10}{11}", d[0], d[1], d[2], d[3], d[4], d[5], d[6], d[7], d[8], d[9], d[10], d[11]);
            var go = NewUI("Date", screenArea);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, screenArea.rect.height * 0.5f - 46f);
            rt.sizeDelta = new Vector2(screenArea.rect.width, 80f);
            dateText = go.AddComponent<TextMeshProUGUI>();
            dateText.text = pretty;
            dateText.fontSize = 64f;
            dateText.fontStyle = FontStyles.Bold;
            dateText.alignment = TextAlignmentOptions.Center;
            dateText.color = amber;
            dateText.raycastTarget = false;
        }
        dateText.gameObject.SetActive(true);
        if (!instant)
        {
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                dateText.alpha = t / 0.6f;
                yield return null;
            }
        }
        dateText.alpha = 1f;

        if (activateButton != null)
        {
            activateButton.gameObject.SetActive(true);
            var rtb = (RectTransform)activateButton.transform;
            while (true)                                                   // nút đỏ nhấp nháy chờ người chơi bấm
            {
                rtb.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.time * 4f));
                yield return null;
            }
        }
    }
}
