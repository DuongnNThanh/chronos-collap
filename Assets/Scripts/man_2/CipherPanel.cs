using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Panel giải mã (Phase 2, câu đố 1), kiểu CRYPTOGRAM. Trái: lá thư mã hóa (mỗi chữ mã có một ô trống bên dưới); phải: tờ báo 12/11 kèm bảng THAY THẾ.
/// Bấm một chữ mã (hoặc để máy tự chọn chữ kế tiếp) rồi gõ chữ thật: ĐÚNG thì MỌI chữ mã giống nó trong thư cùng đổi thành chữ thật (khóa lại, màu xanh),
/// SAI thì chớp đỏ. Chỉ khoảng 17 chữ khác nhau cần tìm, không phải gõ cả câu. Mã Caesar dịch 3 (A->D...). Không có chữ hướng dẫn.</summary>
public class CipherPanel : MonoBehaviour
{
    public Man2Manager manager;
    public Sprite letterSprite, newsSprite;

    public const string Plain = "Richter is the son of Gregor. He plants a bomb at ten on November eleventh, nineteen eighteen, at Versailles.";
    private const int RowChars = 26;
    private const float CellW = 25f, RowH = 104f;

    private class Cell
    {
        public char cipher, plain;
        public bool isLetter;
        public TextMeshProUGUI cTxt, pTxt;
        public Image bg;
    }

    private string cipher;
    private readonly List<Cell> cells = new List<Cell>();
    private readonly bool[] solved = new bool[26];             // theo chữ mã (A..Z)
    private readonly Image[] keyBtn = new Image[26];
    private int selected = -1;                                // chữ mã đang chọn (0..25) hoặc -1
    private bool built, finished, flashing;
    private static readonly Color Ink = new Color(0.22f, 0.15f, 0.1f), Typed = new Color(0.1f, 0.4f, 0.15f);
    private static readonly Color Hilite = new Color(1f, 0.85f, 0.25f, 0.55f), HiliteWrong = new Color(0.95f, 0.15f, 0.15f, 0.6f);
    private static readonly Color NoHilite = new Color(1f, 1f, 1f, 0.004f);

    public static string Shift3(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s)
        {
            if (ch >= 'a' && ch <= 'z') sb.Append((char)('a' + (ch - 'a' + 3) % 26));
            else if (ch >= 'A' && ch <= 'Z') sb.Append((char)('A' + (ch - 'A' + 3) % 26));
            else sb.Append(ch);
        }
        return sb.ToString();
    }

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
    }

    // ===================================================================== DỰNG
    private void Build()
    {
        if (built) return;
        built = true;
        cipher = Shift3(Plain);

        var letter = Man2Ui.Img(transform, "Letter", letterSprite, Color.white, false);
        var lrt = letter.rectTransform;
        lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(780f, 936f); lrt.anchoredPosition = new Vector2(-470f, 0f);
        var news = Man2Ui.Img(transform, "News", newsSprite, Color.white, false);
        var nrt = news.rectTransform;
        nrt.anchorMin = nrt.anchorMax = nrt.pivot = new Vector2(0.5f, 0.5f);
        nrt.sizeDelta = new Vector2(850f, 962f); nrt.anchoredPosition = new Vector2(430f, 0f);

        var date = Man2Ui.Text(lrt, "Date", "12/11", 30f, Ink, TextAlignmentOptions.TopRight);
        var drt = date.rectTransform;
        drt.anchorMin = drt.anchorMax = new Vector2(1f, 1f); drt.pivot = new Vector2(1f, 1f);
        drt.sizeDelta = new Vector2(200f, 50f); drt.anchoredPosition = new Vector2(-60f, -50f);

        BuildCells(lrt);
        BuildKeyboard(lrt);
        BuildNewspaper(nrt);
        SelectNext(-1);
        Man2Ui.KeepCloseOnTop(transform);
    }

    private void BuildCells(RectTransform paper)
    {
        // chia dòng theo từ, tối đa RowChars ô
        var rows = new List<int[]>();
        int i = 0;
        while (i < Plain.Length)
        {
            int end = Mathf.Min(Plain.Length, i + RowChars);
            if (end < Plain.Length) { int sp = Plain.LastIndexOf(' ', end - 1, end - i); if (sp > i) end = sp + 1; }
            rows.Add(new[] { i, end - i }); i = end;
        }
        var root = Man2Ui.New("Rows", paper).GetComponent<RectTransform>();
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f); root.pivot = new Vector2(0f, 1f);
        root.sizeDelta = new Vector2(RowChars * CellW, rows.Count * RowH); root.anchoredPosition = new Vector2(55f, -120f);

        for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < rows[r][1]; c++)
            {
                int idx = rows[r][0] + c;
                var cell = new Cell { cipher = cipher[idx], plain = Plain[idx], isLetter = char.IsLetter(Plain[idx]) };
                var holder = Man2Ui.New("Cell" + idx, root);
                var hrt = (RectTransform)holder.transform;
                hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0f, 1f);
                hrt.sizeDelta = new Vector2(CellW, RowH - 8f);
                hrt.anchoredPosition = new Vector2(c * CellW, -r * RowH);
                cell.bg = holder.AddComponent<Image>();
                cell.bg.color = NoHilite;
                cell.bg.raycastTarget = cell.isLetter;
                cell.cTxt = Man2Ui.Text(hrt, "C", cell.cipher.ToString(), 34f, Ink);
                var crt = cell.cTxt.rectTransform;
                crt.anchorMin = new Vector2(0f, 0.5f); crt.anchorMax = Vector2.one; crt.offsetMin = crt.offsetMax = Vector2.zero;
                cell.pTxt = Man2Ui.Text(hrt, "P", cell.isLetter ? "" : cell.plain.ToString(), 34f, Typed);
                var prt = cell.pTxt.rectTransform;
                prt.anchorMin = Vector2.zero; prt.anchorMax = new Vector2(1f, 0.5f); prt.offsetMin = prt.offsetMax = Vector2.zero;
                if (cell.isLetter)
                {
                    int letterIdx = char.ToUpperInvariant(cell.cipher) - 'A';
                    Man2Ui.MakeClickable(holder, delegate { Choose(letterIdx); });
                    var line = Man2Ui.Img(hrt, "Line", null, new Color(0.22f, 0.15f, 0.1f, 0.6f), false);      // gạch chân báo ô còn trống
                    var lnrt = line.rectTransform;
                    lnrt.anchorMin = new Vector2(0.1f, 0f); lnrt.anchorMax = new Vector2(0.9f, 0f); lnrt.pivot = new Vector2(0.5f, 0f);
                    lnrt.sizeDelta = new Vector2(0f, 2f); lnrt.anchoredPosition = new Vector2(0f, 6f);
                }
                cells.Add(cell);
            }
    }

    private void BuildKeyboard(RectTransform paper)
    {
        // bàn phím chữ cái trên giấy (dành cho người chơi dùng chuột): 2 hàng x 13
        var root = Man2Ui.New("Letters", paper).GetComponent<RectTransform>();
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f); root.pivot = new Vector2(0.5f, 0f);
        root.sizeDelta = new Vector2(13 * 50f, 2 * 54f); root.anchoredPosition = new Vector2(0f, 40f);
        for (int k = 0; k < 26; k++)
        {
            int col = k % 13, row = k / 13;
            var key = Man2Ui.Img(root, "Key" + (char)('A' + k), null, new Color(0.2f, 0.15f, 0.1f, 0.85f), true);
            var rt = key.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(44f, 46f); rt.anchoredPosition = new Vector2(col * 50f + 3f, -row * 54f);
            var t = Man2Ui.Text(key.transform, "T", ((char)('A' + k)).ToString(), 28f, new Color(0.95f, 0.9f, 0.75f));
            Man2Ui.Stretch(t.rectTransform);
            char typed = (char)('A' + k);
            Man2Ui.MakeClickable(key.gameObject, delegate { Guess(typed); });
            keyBtn[k] = key;
        }
    }

    private void BuildNewspaper(RectTransform news)
    {
        var mast = Man2Ui.Text(news, "Masthead", "NHẬT BÁO CHÂU ÂU  ·  12/11", 30f, Ink);
        Place(mast.rectTransform, new Vector2(0f, 1f), new Vector2(60f, -26f), new Vector2(730f, 60f));
        var head = Man2Ui.Text(news, "Headline", "THÁI TỬ BỊ NGUY HIỂM: HỘI NGHỊ HÒA BÌNH BỊ ĐÁNH BOM", 33f, Ink, TextAlignmentOptions.TopLeft);
        head.textWrappingMode = TextWrappingModes.Normal; head.fontStyle = FontStyles.Bold;
        Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(60f, -88f), new Vector2(730f, 110f));
        var body = Man2Ui.Text(news, "Body",
            "Thái tử Franz Ferdinand, người suýt bị ám sát năm 1914, đã dốc hết sức giữ hòa bình cho thế giới khi nhận ra các bên đang chạy đua vũ trang hóa học điên cuồng " +
            "và hậu quả của một cuộc xung đột sẽ rất lớn. Nhưng mọi nỗ lực của ông đã bất thành: tất cả những người dự hội nghị đều bị đánh bom, quả bom phát nổ dưới hệ thống lò sưởi.\n\n" +
            "Tất cả xảy ra bởi Richter Vance, cấp dưới của thái tử, ngay trước sự bất ngờ của chính thái tử. Richter từng yêu chuộng hòa bình, cùng tư tưởng với thái tử, nay đã trở nên tàn bạo " +
            "và mưu cầu chiến tranh. Tại sao lại thay đổi đột ngột như vậy?",
            17f, Ink, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(60f, -216f), new Vector2(400f, 560f));
        // bảng thay thế: A -> D ... Z -> C (26 cặp, 3 cột)
        var key = Man2Ui.Text(news, "KeyTitle", "THAY THẾ", 22f, Ink);
        Place(key.rectTransform, new Vector2(0f, 1f), new Vector2(480f, -676f), new Vector2(320f, 34f));
        for (int c = 0; c < 3; c++)
        {
            var sb = new StringBuilder();
            for (int r = 0; r < 9; r++)
            {
                int k = c * 9 + r;
                if (k >= 26) break;
                sb.Append((char)('A' + k)).Append(" → ").Append((char)('A' + (k + 3) % 26)).Append('\n');
            }
            var col = Man2Ui.Text(news, "Key" + c, sb.ToString(), 17f, Ink, TextAlignmentOptions.TopLeft);
            col.lineSpacing = 0f;
            Place(col.rectTransform, new Vector2(0f, 1f), new Vector2(488f + c * 102f, -712f), new Vector2(104f, 200f));
        }
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    // ===================================================================== CHỌN / ĐOÁN
    private void OnEnable()
    {
        if (Keyboard.current != null) Keyboard.current.onTextInput += OnChar;
        if (built) RefreshAll();
    }

    private void OnDisable()
    {
        if (Keyboard.current != null) Keyboard.current.onTextInput -= OnChar;
        flashing = false;
        if (built) RefreshAll();
    }

    private void OnChar(char ch)
    {
        if (char.IsLetter(ch)) Guess(char.ToUpperInvariant(ch));
    }

    /// <summary>Chọn một chữ mã (bấm vào ô trong thư).</summary>
    private void Choose(int cipherIdx)
    {
        if (finished || solved[cipherIdx]) return;
        selected = cipherIdx;
        RefreshAll();
    }

    private int FirstIndexOf(int cipherIdx)
    {
        if (cipherIdx < 0) return -1;
        for (int i = 0; i < cells.Count; i++)
            if (cells[i].isLetter && char.ToUpperInvariant(cells[i].cipher) - 'A' == cipherIdx) return i;
        return -1;
    }

    /// <summary>Tự chọn chữ mã chưa giải kế tiếp theo thứ tự trong thư (sau chữ mã `after`; -1 = từ đầu thư).</summary>
    private void SelectNext(int after)
    {
        selected = -1;
        int n = cells.Count, start = FirstIndexOf(after);
        for (int step = 1; step <= n; step++)
        {
            var c = cells[((start + step) % n + n) % n];
            if (!c.isLetter) continue;
            int k = char.ToUpperInvariant(c.cipher) - 'A';
            if (!solved[k]) { selected = k; break; }
        }
        RefreshAll();
    }

    private void Guess(char typed)
    {
        if (!built || finished || flashing || selected < 0) return;
        char truth = (char)('A' + (selected + 26 - 3) % 26);           // chữ thật = chữ mã lùi 3
        if (typed == truth)
        {
            int done = selected;
            solved[done] = true;
            Man2Ui.Sfx("ui_click");
            bool all = true;
            foreach (var c in cells) if (c.isLetter && !solved[char.ToUpperInvariant(c.cipher) - 'A']) all = false;
            if (all) { selected = -1; finished = true; RefreshAll(); StartCoroutine(Done()); return; }
            SelectNext(done);
        }
        else StartCoroutine(Flash(selected));
    }

    private IEnumerator Flash(int cipherIdx)
    {
        flashing = true;
        Man2Ui.Sfx("m2_sai|ui_click", 0.6f);
        foreach (var c in cells) if (c.isLetter && char.ToUpperInvariant(c.cipher) - 'A' == cipherIdx) c.bg.color = HiliteWrong;
        yield return new WaitForSeconds(0.3f);
        flashing = false;
        RefreshAll();
    }

    private IEnumerator Done()
    {
        Man2Ui.Sfx("m2_thanh_cong|ui_click");
        yield return new WaitForSeconds(1.0f);
        if (manager != null) manager.OnCipherSolved();
    }

    private void RefreshAll()
    {
        if (cells.Count == 0) return;
        foreach (var c in cells)
        {
            if (!c.isLetter) continue;
            int k = char.ToUpperInvariant(c.cipher) - 'A';
            bool ok = solved[k];
            c.pTxt.text = ok ? c.plain.ToString() : "";
            c.pTxt.color = Typed;
            c.cTxt.color = ok ? new Color(Ink.r, Ink.g, Ink.b, 0.45f) : Ink;
            c.bg.color = (k == selected && !ok) ? Hilite : NoHilite;
        }
        for (int k = 0; k < 26; k++)
            if (keyBtn[k] != null)
            {
                bool used = solved[(k + 3) % 26];                      // chữ thật k đã được dùng (chữ mã tương ứng k+3)
                keyBtn[k].color = used ? new Color(0.2f, 0.15f, 0.1f, 0.3f) : new Color(0.2f, 0.15f, 0.1f, 0.85f);
            }
    }
}
