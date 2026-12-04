using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Màn hình rada dò bom (Phase 3, câu đố 2): dò mìn 8x8. Chuột trái mở ô, chuột phải cắm cờ; lần mở đầu luôn an toàn.
/// Trúng bom = tín hiệu nhiễu, ván làm lại. Mở hết ô an toàn thì rada chỉ ra quả bom ĐẦU TIÊN của chuỗi nổ (nhấp nháy) -> Man2Manager.OnRadarSolved. Không có chữ.</summary>
public class RadarPanel : MonoBehaviour
{
    public Man2Manager manager;
    public const int N = 8, Bombs = 9;
    public float cell = 104f;

    private class Cell
    {
        public bool bomb, open, flag;
        public int near;
        public Image img, mark;
        public TextMeshProUGUI txt;
    }

    private Cell[,] grid;
    private bool built, generated, over, solved;
    private RectTransform board;
    private Image pulse;
    private static readonly Color Closed = new Color(0.1f, 0.3f, 0.18f, 1f), Opened = new Color(0.03f, 0.1f, 0.06f, 1f);
    private static readonly Color[] NumCol =
    {
        Color.clear, new Color(0.5f, 0.95f, 0.6f), new Color(0.7f, 0.95f, 0.4f), new Color(0.95f, 0.9f, 0.4f), new Color(1f, 0.7f, 0.3f),
        new Color(1f, 0.5f, 0.3f), new Color(1f, 0.4f, 0.4f), new Color(1f, 0.3f, 0.5f), new Color(1f, 0.3f, 0.7f),
    };

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
    }

    private void Build()
    {
        if (built) return;
        built = true;
        var bgImg = GetComponent<Image>();
        if (bgImg != null) { bgImg.sprite = null; bgImg.color = new Color(0.02f, 0.06f, 0.04f, 1f); }

        board = Man2Ui.New("Board", transform).GetComponent<RectTransform>();
        board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0.5f);
        board.sizeDelta = new Vector2(N * cell, N * cell);
        board.anchoredPosition = new Vector2(0f, 0f);
        var frame = Man2Ui.Img(board, "Frame", null, new Color(0.05f, 0.18f, 0.1f, 1f), false);
        Man2Ui.Stretch(frame.rectTransform);
        frame.rectTransform.sizeDelta = new Vector2(24f, 24f);
        var fo = frame.gameObject.AddComponent<Outline>();
        fo.effectColor = new Color(0.3f, 0.8f, 0.45f, 1f); fo.effectDistance = new Vector2(4f, -4f);

        grid = new Cell[N, N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var c = new Cell();
                int cx = x, cy = y;
                c.img = Man2Ui.Img(board, "C" + x + "_" + y, null, Closed, true);
                var rt = c.img.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(cell - 4f, cell - 4f);
                rt.anchoredPosition = new Vector2(x * cell + 2f, -(y * cell) - 2f);
                c.txt = Man2Ui.Text(c.img.transform, "N", "", 58f, Color.white);
                Man2Ui.Stretch(c.txt.rectTransform);
                c.mark = Man2Ui.Img(c.img.transform, "Mark", Man2Ui.Circle(), Color.clear, false);
                var mrt = c.mark.rectTransform;
                mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0.5f, 0.5f);
                mrt.sizeDelta = new Vector2(cell * 0.45f, cell * 0.45f); mrt.anchoredPosition = Vector2.zero;
                Man2Ui.MakeClickable(c.img.gameObject, delegate (PointerEventData e) { OnCell(cx, cy, e); });
                grid[x, y] = c;
            }

        pulse = Man2Ui.Img(board, "Pulse", Man2Ui.Circle(), new Color(1f, 0.2f, 0.2f, 0f), false);
        pulse.rectTransform.anchorMin = pulse.rectTransform.anchorMax = pulse.rectTransform.pivot = new Vector2(0f, 1f);
        pulse.gameObject.SetActive(false);
        Man2Ui.KeepCloseOnTop(transform);
    }

    private void ResetBoard()
    {
        generated = false; over = false;
        foreach (var c in grid)
        {
            c.bomb = c.open = c.flag = false; c.near = 0;
            c.img.color = Closed; c.txt.text = ""; c.mark.color = Color.clear;
        }
        if (pulse != null) pulse.gameObject.SetActive(false);
    }

    private void Generate(int sx, int sy)
    {
        generated = true;
        int placed = 0, guard = 0;
        while (placed < Bombs && guard++ < 2000)
        {
            int x = Random.Range(0, N), y = Random.Range(0, N);
            if (grid[x, y].bomb || (Mathf.Abs(x - sx) <= 1 && Mathf.Abs(y - sy) <= 1)) continue;   // ô bấm đầu và hàng xóm luôn an toàn
            grid[x, y].bomb = true; placed++;
        }
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int n = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if ((dx != 0 || dy != 0) && nx >= 0 && ny >= 0 && nx < N && ny < N && grid[nx, ny].bomb) n++;
                    }
                grid[x, y].near = n;
            }
    }

    private void OnCell(int x, int y, PointerEventData e)
    {
        if (solved || over) return;
        var c = grid[x, y];
        if (e.button == PointerEventData.InputButton.Right)
        {
            if (c.open) return;
            c.flag = !c.flag;
            c.mark.color = c.flag ? new Color(1f, 0.8f, 0.2f, 1f) : Color.clear;
            return;
        }
        if (c.open || c.flag) return;
        Man2Ui.Sfx("ui_click", 0.8f);
        if (!generated) Generate(x, y);
        if (c.bomb) { StartCoroutine(Fail(c)); return; }
        Reveal(x, y);
        if (CheckWin()) StartCoroutine(Win());
    }

    private void Reveal(int x, int y)
    {
        var stack = new Stack<Vector2Int>();
        stack.Push(new Vector2Int(x, y));
        while (stack.Count > 0)
        {
            var p = stack.Pop();
            if (p.x < 0 || p.y < 0 || p.x >= N || p.y >= N) continue;
            var c = grid[p.x, p.y];
            if (c.open || c.flag || c.bomb) continue;
            c.open = true;
            c.img.color = Opened;
            if (c.near > 0) { c.txt.text = c.near.ToString(); c.txt.color = NumCol[Mathf.Min(c.near, 8)]; }
            else
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++) stack.Push(new Vector2Int(p.x + dx, p.y + dy));
        }
    }

    private bool CheckWin()
    {
        foreach (var c in grid) if (!c.bomb && !c.open) return false;
        return true;
    }

    private IEnumerator Fail(Cell hit)
    {
        over = true;
        Man2Ui.Sfx("m2_radar_nhieu");
        foreach (var c in grid) if (c.bomb) { c.mark.color = new Color(1f, 0.15f, 0.15f, 1f); c.img.color = new Color(0.35f, 0.06f, 0.06f, 1f); }
        yield return new WaitForSeconds(1.3f);
        ResetBoard();
    }

    private IEnumerator Win()
    {
        solved = true;
        Man2Ui.Sfx("m2_radar_ping");
        // chỉ ra quả bom đầu tiên: quả nằm xa nhất về bên phải (gần đường ống bên phải), nhấp nháy
        Cell first = null; int fx = 0, fy = 0;
        for (int x = N - 1; x >= 0 && first == null; x--)
            for (int y = 0; y < N; y++) if (grid[x, y].bomb) { first = grid[x, y]; fx = x; fy = y; break; }
        foreach (var c in grid) if (c.bomb) c.mark.color = new Color(1f, 0.3f, 0.3f, 0.5f);
        if (first != null)
        {
            pulse.gameObject.SetActive(true);
            var prt = pulse.rectTransform;
            prt.sizeDelta = new Vector2(cell * 0.9f, cell * 0.9f);
            prt.anchoredPosition = new Vector2(fx * cell + cell * 0.5f, -(fy * cell) - cell * 0.5f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                float k = Mathf.PingPong(t * 3f, 1f);
                pulse.color = new Color(1f, 0.2f, 0.2f, 0.3f + 0.6f * k);
                prt.localScale = Vector3.one * (1f + 0.5f * k);
                yield return null;
            }
        }
        if (manager != null) manager.OnRadarSolved();
    }

    private void OnDisable()
    {
        // đóng panel giữa lúc chớp: vẫn coi đã dò xong
        if (solved && manager != null && !manager.RadarSolved) manager.OnRadarSolved();
    }
}
