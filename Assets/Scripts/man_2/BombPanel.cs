using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Quả bom C4 (Phase 3, câu đố 3). Bấm nút GỠ -> màn nhập mã 4 số (4 dấu gạch dưới) + đồng hồ đếm ngược.
/// Cầm LỌ TRO CỐT bấm vào một phím: tro bám lên phím, hiện dấu vân tay ở phím 1 (hai lớp chồng), 8, 9 -> mã gồm 1,1,8,9 (12 cách xếp), đúng là 8191.
/// Nhập sai thì đồng hồ chạy nhanh hơn (mất 15 giây); hết giờ thì bom nổ và vẫn sang màn sau.</summary>
public class BombPanel : MonoBehaviour
{
    public Man2Manager manager;
    public string urnID = "lo_tro_cot";
    public string code = "8191";
    public float startSeconds = 300f;
    private const float penaltySeconds = 15f;                      // nhập sai trừ 15 giây (const: không lấy giá trị 60 cũ đã lưu trong scene)
    public Sprite ashSprite, print1Sprite, print2Sprite;
    [Tooltip("Khung màn hình nhỏ và khung bàn phím trên ảnh nền (px): x0,y0,x1,y1 - builder gán từ Man2Layout")]
    public Vector4 screenPx = new Vector4(1780f, 220f, 2500f, 480f);
    public Vector4 keysPx = new Vector4(1780f, 540f, 2500f, 1300f);

    private bool built, armed, defused, failing, dusted;
    private float remaining;
    private int lastSecond = -1;
    private readonly StringBuilder entry = new StringBuilder();
    private TextMeshProUGUI timerText, codeText;
    private GameObject defuseBtn, screenObj, keysObj;
    private readonly Image[] keyImg = new Image[10];

    public bool Defused { get { return defused; } }

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
        RefreshView();
    }

    private void Build()
    {
        if (built) return;
        built = true;
        remaining = startSeconds;

        // nút GỠ (đỏ) dưới khối thuốc nổ
        var btn = Man2Ui.Img(transform, "DefuseButton", Man2Ui.Circle(), new Color(0.75f, 0.1f, 0.1f, 1f), true);
        Man2Ui.PlacePoint(btn.rectTransform, new Vector2(1460f, 1240f), new Vector2(230f, 230f));
        var t = Man2Ui.Text(btn.transform, "T", "GỠ", 56f, new Color(1f, 0.95f, 0.9f));
        Man2Ui.Stretch(t.rectTransform); t.fontStyle = FontStyles.Bold;
        Man2Ui.MakeClickable(btn.gameObject, delegate { Arm(); });
        var g = btn.gameObject.AddComponent<ItemHoverGlow>(); g.glowColor = new Color(1f, 1f, 1f, 0.3f);
        defuseBtn = btn.gameObject;

        // màn hình nhỏ: đồng hồ đếm ngược + 4 dấu gạch dưới
        screenObj = Man2Ui.New("Screen", transform);
        Man2Ui.PlaceBox((RectTransform)screenObj.transform, screenPx);
        timerText = Man2Ui.Text(screenObj.transform, "Timer", "05:00", 58f, new Color(1f, 0.3f, 0.25f));
        var trt = timerText.rectTransform; trt.anchorMin = new Vector2(0f, 0.5f); trt.anchorMax = new Vector2(1f, 1f); trt.offsetMin = trt.offsetMax = Vector2.zero;
        codeText = Man2Ui.Text(screenObj.transform, "Code", "_ _ _ _", 66f, new Color(0.6f, 1f, 0.7f));
        var crt = codeText.rectTransform; crt.anchorMin = new Vector2(0f, 0f); crt.anchorMax = new Vector2(1f, 0.5f); crt.offsetMin = crt.offsetMax = Vector2.zero;

        // bàn phím 3x4
        keysObj = Man2Ui.New("Keys", transform);
        Man2Ui.Stretch((RectTransform)keysObj.transform);
        string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "" };
        float kw = (keysPx.z - keysPx.x - 40f) / 3f, kh = (keysPx.w - keysPx.y - 50f) / 4f;
        for (int i = 0; i < 12; i++)
        {
            if (labels[i] == "") continue;
            int col = i % 3, row = i / 3;
            float x0 = keysPx.x + 10f + col * (kw + 10f), y0 = keysPx.y + 10f + row * (kh + 10f);
            var key = Man2Ui.Img(keysObj.transform, "Key" + labels[i], null, new Color(0.2f, 0.21f, 0.25f, 1f), true);
            Man2Ui.PlaceBox(key.rectTransform, new Vector4(x0, y0, x0 + kw, y0 + kh));
            var kt = Man2Ui.Text(key.transform, "T", labels[i], 70f, new Color(0.92f, 0.9f, 0.82f));
            Man2Ui.Stretch(kt.rectTransform);
            string lab = labels[i];
            Man2Ui.MakeClickable(key.gameObject, delegate { Press(lab); });
            key.gameObject.AddComponent<ItemHoverGlow>();
            if (lab != "C") { keyImg[lab[0] - '0'] = key; AddSmudge(key, lab[0] - '0'); }
        }

        Man2Ui.KeepCloseOnTop(transform);
    }

    private void RefreshView()
    {
        defuseBtn.SetActive(!armed && !defused);
        screenObj.SetActive(armed);
        keysObj.SetActive(armed);
        UpdateCode(false);
    }

    private void Arm()
    {
        if (armed || defused) return;
        armed = true;
        remaining = startSeconds;
        entry.Length = 0;
        RefreshView();
    }

    // ===================================================================== ĐẾM NGƯỢC / NHẬP MÃ
    private void Update()
    {
        if (!armed || defused || failing) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0f) { remaining = 0f; StartCoroutine(Fail()); }
        int s = Mathf.CeilToInt(remaining);
        if (s != lastSecond) { lastSecond = s; Man2Ui.Sfx("ui_click", remaining < 60f ? 0.8f : 0.4f); }
        timerText.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        timerText.color = remaining < 60f ? new Color(1f, 0.15f + 0.3f * Mathf.PingPong(Time.time * 3f, 1f), 0.15f) : new Color(1f, 0.3f, 0.25f);
    }

    private void OnEnable() { if (Keyboard.current != null) Keyboard.current.onTextInput += OnChar; if (built) RefreshView(); }
    private void OnDisable() { if (Keyboard.current != null) Keyboard.current.onTextInput -= OnChar; }

    private void OnChar(char ch)
    {
        if (ch >= '0' && ch <= '9') Press(ch.ToString());
    }

    private void Press(string k)
    {
        if (!armed || defused || failing) return;
        if (!dusted && Man2Ui.Holding(urnID)) { Dust(); return; }     // cầm lọ tro bấm vào bàn phím LẦN ĐẦU: rắc tro thay vì nhập số
        if (Man2Ui.Holding(urnID)) { if (InventoryManager.Instance != null) InventoryManager.Instance.DeselectAll(); }   // đã rắc rồi: bỏ chọn lọ tro để nhập số bình thường
        if (k == "C") entry.Length = 0;
        else if (entry.Length < 4) entry.Append(k);
        UpdateCode(false);
        Man2Ui.Sfx("ui_click", 0.7f);
        if (entry.Length == 4)
        {
            if (entry.ToString() == code) StartCoroutine(Success());
            else StartCoroutine(Wrong());
        }
    }

    private void UpdateCode(bool wrong)
    {
        if (codeText == null) return;
        var sb = new StringBuilder();
        for (int i = 0; i < 4; i++) sb.Append(i < entry.Length ? entry[i] : '_').Append(i < 3 ? " " : "");
        codeText.text = sb.ToString();
        codeText.color = wrong ? new Color(1f, 0.25f, 0.25f) : new Color(0.6f, 1f, 0.7f);
    }

    private IEnumerator Wrong()
    {
        failing = true;
        Man2Ui.Sfx("m2_sai|ui_click");
        UpdateCode(true);
        remaining = Mathf.Max(1f, remaining - penaltySeconds);       // sai thì đồng hồ chạy nhanh hơn
        yield return new WaitForSeconds(0.6f);
        entry.Length = 0;
        UpdateCode(false);
        failing = false;
    }

    /// <summary>Hết giờ: bom nổ, không chơi lại mà đi tiếp sang màn sau.</summary>
    private IEnumerator Fail()
    {
        failing = true;
        codeText.text = "- - - -";
        if (manager != null) manager.OnBombExploded();         // báo TRƯỚC khi tắt panel (tắt panel làm dừng coroutine)
        yield return new WaitForSeconds(0.4f);
        gameObject.SetActive(false);
    }

    private IEnumerator Success()
    {
        defused = true;
        codeText.color = new Color(0.4f, 1f, 0.5f);
        timerText.color = new Color(0.4f, 1f, 0.5f);
        yield return new WaitForSeconds(1.2f);
        if (manager != null) manager.OnBombDefused();
        gameObject.SetActive(false);
    }

    // ===================================================================== RẮC TRO
    private void Dust()
    {
        if (dusted || !armed || defused) return;
        dusted = true;
        Man2Ui.Sfx("cham_giay");
        if (InventoryManager.Instance != null) InventoryManager.Instance.DeselectAll();      // rắc xong thì bỏ chọn lọ tro, không bị nuốt các phím sau đó
        StartCoroutine(DustRoutine());
    }

    private IEnumerator DustRoutine()
    {
        // tro phủ lên cả 10 phím; dấu vân tay hiện ở phím 1 (hai lớp), 8, 9
        for (int d = 0; d < 10; d++)
        {
            var key = keyImg[d];
            if (key == null) continue;
            var ash = Man2Ui.Img(key.transform, "Ash", ashSprite, new Color(1f, 1f, 1f, 0f), false);
            Man2Ui.Stretch(ash.rectTransform);
            ash.preserveAspect = false;
            StartCoroutine(FadeIn(ash, 0.8f, 0.7f));
            if (d == 1 || d == 8 || d == 9)
            {
                var pr = Man2Ui.Img(key.transform, "Print", d == 1 ? print2Sprite : print1Sprite, new Color(1f, 1f, 1f, 0f), false);
                var prt = pr.rectTransform;
                prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = d == 1 ? new Vector2(130f, 140f) : new Vector2(96f, 120f);
                prt.anchoredPosition = new Vector2(0f, -4f);
                StartCoroutine(FadeIn(pr, 1.4f, 1f));
            }
            yield return new WaitForSeconds(0.05f);
        }
        yield return new WaitForSeconds(1.2f);
    }

    // ===================================================================== VẾT MỠ MỜ TRÊN PHÍM (gợi ý bằng hình: bàn phím có dấu tay, hãy rắc bột lên)
    private static readonly Sprite[] smudgeSprites = new Sprite[3];

    private static Sprite SmudgeSprite(int variant)
    {
        if (smudgeSprites[variant] != null) return smudgeSprites[variant];
        const int n = 64;
        var rnd = new System.Random(1000 + variant * 77);
        var px = new Color[n * n];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(1f, 0.97f, 0.85f, 0f);
        // vài vệt mỡ tròn mềm + một đường quẹt cong ngắn
        int blobs = 4 + variant;
        for (int b = 0; b < blobs; b++)
        {
            float cx = 12f + (float)rnd.NextDouble() * 40f, cy = 12f + (float)rnd.NextDouble() * 40f;
            float r = 5f + (float)rnd.NextDouble() * 9f, str = 0.35f + (float)rnd.NextDouble() * 0.4f;
            Stamp(px, n, cx, cy, r, str);
        }
        float sx = 10f + (float)rnd.NextDouble() * 12f, sy = 14f + (float)rnd.NextDouble() * 30f, ang = (float)rnd.NextDouble() * 6.28f;
        for (int k = 0; k < 14; k++)
        {
            Stamp(px, n, sx + k * 2.6f * Mathf.Cos(ang + k * 0.06f), sy + k * 2.6f * Mathf.Sin(ang + k * 0.06f), 3.2f, 0.28f);
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(px); tex.Apply();
        smudgeSprites[variant] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return smudgeSprites[variant];
    }

    private static void Stamp(Color[] px, int n, float cx, float cy, float r, float strength)
    {
        for (int y = Mathf.Max(0, (int)(cy - r)); y < Mathf.Min(n, (int)(cy + r) + 1); y++)
            for (int x = Mathf.Max(0, (int)(cx - r)); x < Mathf.Min(n, (int)(cx + r) + 1); x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                if (d >= 1f) continue;
                float a = strength * (1f - d) * (1f - d);
                var c = px[y * n + x];
                c.a = Mathf.Clamp01(c.a + a * (1f - c.a));
                px[y * n + x] = c;
            }
    }

    /// <summary>Cả 10 phím đều có vệt mỡ mờ (không lộ phím nào đúng); chỉ rắc tro mới hiện dấu vân tay thật.</summary>
    private void AddSmudge(Image key, int digit)
    {
        var sm = Man2Ui.Img(key.transform, "Smudge", SmudgeSprite(digit % 3), new Color(1f, 0.97f, 0.85f, 0.32f), false);
        Man2Ui.Stretch(sm.rectTransform);
        sm.preserveAspect = false;
        sm.transform.SetSiblingIndex(0);                      // nằm dưới chữ số
    }

    private IEnumerator FadeIn(Image img, float seconds, float alpha)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            var c = img.color; c.a = alpha * t / seconds; img.color = c;
            yield return null;
        }
        var cc = img.color; cc.a = alpha; img.color = cc;
    }
}
