using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel sửa đồng hồ của tên sát thủ (Phase 3, câu đố 1). Không có chữ trên panel.
///   1. Mặt trước: kim giây quay đi rồi quay lại -> "hỏng rồi, tôi sẽ sửa" -> lật mặt sau, mở vỏ.
///   2. Mặt sau: 10 trục (trục 0 ở tâm, trục 1..9 xếp vòng quanh, kề nhau), 9 bánh răng khác cỡ, 1 trục trống.
///      Chỉ bấm được bánh răng nằm cạnh trục trống (trượt sang trục trống). Bánh bị trượt đi để lộ VẾT DẦU MỠ của bánh thật sự thuộc trục đó.
///      Mục tiêu: bánh k nằm đúng trục k -> trục trống dồn về tâm.
///   3. Cầm bánh răng rơi ra (túi đồ) bấm vào trục tâm: lắp vừa khít, đồng hồ chậm đi -> lật mặt trước.
///   4. Bấm núm vặn: lùi kim phút từ 10:45 về 10:44 -> panel đóng, đồng hồ vào túi đồ.
/// </summary>
public class WatchRepairPanel : MonoBehaviour
{
    public enum Stage { Inspect, Gears, Solved, SetTime, Done }

    public Man1914Manager manager;
    public string gearItemId = "banh_rang_dong_ho";

    [Header("Mặt trước")]
    public RectTransform frontRoot;
    public RectTransform handHour, handMinute, handSecond;
    public Button crownButton;

    [Header("Mặt sau (tâm ảnh = trục tâm)")]
    public RectTransform backRoot;
    [Tooltip("Vị trí 10 trục; phần tử 0 = tâm, 1..9 = vòng quanh theo chiều kim đồng hồ từ phía trên")]
    public RectTransform[] slotPoints = new RectTransform[10];
    [Tooltip("Bánh răng 1..9 (phần tử 0 bỏ trống)")]
    public RectTransform[] gears = new RectTransform[10];
    [Tooltip("Vết dầu mỡ của bánh k nằm ở trục k (1..9); [10] = vết ở trục tâm")]
    public Image[] imprints = new Image[11];
    public RectTransform hubGear;             // bánh răng thứ 10 (rơi ra), ẩn cho tới khi lắp
    public Button hubButton;

    [Header("Âm thanh (bỏ trống)")]
    public AudioSource sfxSource;
    public AudioClip sfxSlide, sfxClick, sfxFit;

    // trục -> bánh (0 = trống): xáo trộn ngắn nhất 10 bước (đã kiểm tra bằng máy)
    private readonly int[] gearAt = { 2, 1, 4, 5, 0, 6, 7, 8, 3, 9 };
    private readonly int[] slotOf = new int[10];
    private readonly bool[] revealed = new bool[10];     // theo trục
    private Stage stage = Stage.Inspect;
    private bool busy, spinning, hubPlaced;

    private void Awake()
    {
        for (int s = 0; s < 10; s++) if (gearAt[s] > 0) slotOf[gearAt[s]] = s;
        for (int g = 1; g <= 9; g++)
        {
            int gg = g;
            if (gears[g] == null) continue;
            var b = gears[g].GetComponent<Button>();
            if (b != null) b.onClick.AddListener(() => OnGear(gg));
        }
        if (hubButton != null) hubButton.onClick.AddListener(OnHub);
        if (crownButton != null) crownButton.onClick.AddListener(OnCrown);
        revealed[BlankSlot()] = true;
    }

    public void Open() { gameObject.SetActive(true); }

    private void OnEnable()
    {
        busy = false;
        spinning = false;
        if (frontRoot != null) frontRoot.localScale = Vector3.one;
        if (backRoot != null) backRoot.localScale = Vector3.one;
        ApplyLayout();
        if (stage == Stage.Inspect) StartCoroutine(InspectRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        busy = false;
        // Đã lắp bánh răng rơi ra = đồng hồ đã sửa xong (ND chốt 2026-12-01). Thoát panel lúc này (chưa kịp vặn kim về 10:44)
        // thì vẫn tính là xong: không mở lại panel được nữa, bấm đồng hồ trong túi chỉ chọn như đồ thường, rồi trả cho tên sát thủ.
        if (hubPlaced && stage != Stage.Done)
        {
            stage = Stage.Done;
            spinning = false;
            if (manager != null && manager.isActiveAndEnabled) manager.OnWatchRepaired();
        }
    }

    // ===================================================================== HIỂN THỊ
    private void ApplyLayout()
    {
        bool front = stage == Stage.Inspect || stage == Stage.SetTime || stage == Stage.Done;
        if (frontRoot != null) frontRoot.gameObject.SetActive(front);
        if (backRoot != null) backRoot.gameObject.SetActive(!front);
        for (int g = 1; g <= 9; g++)
            if (gears[g] != null) gears[g].anchoredPosition = slotPoints[slotOf[g]].anchoredPosition;
        for (int s = 0; s < 10; s++)
        {
            Image im = ImprintOfSlot(s);
            if (im == null) continue;
            Color c = im.color; c.a = revealed[s] ? 1f : 0f; im.color = c;
        }
        if (hubGear != null) hubGear.gameObject.SetActive(hubPlaced);
        if (hubButton != null) hubButton.gameObject.SetActive(stage == Stage.Solved);
        if (crownButton != null) crownButton.gameObject.SetActive(stage == Stage.SetTime);
        if (front) SetHands(10, 45, stage == Stage.Done ? 44 : 45);
    }

    private Image ImprintOfSlot(int s) { return s == 0 ? imprints[10] : imprints[s]; }

    private void SetHands(int hour, int minuteShown, int minuteReal)
    {
        SetAngle(handMinute, minuteReal * 6f);
        SetAngle(handHour, (hour % 12) * 30f + minuteReal * 0.5f);
    }

    private static void SetAngle(RectTransform rt, float clockwiseDeg)
    {
        if (rt != null) rt.localEulerAngles = new Vector3(0f, 0f, -clockwiseDeg);
    }

    private void Update()
    {
        // kim giây: lúc kiểm tra thì quay đi quay lại (hỏng); sau khi sửa thì nhích chậm (đồng hồ chạy chậm)
        if (handSecond != null && frontRoot != null && frontRoot.gameObject.activeInHierarchy)
        {
            float a = stage == Stage.Inspect ? 100f * Mathf.Sin(Time.time * 2.3f) : Mathf.Floor(Time.time / 1.7f) * 6f;
            SetAngle(handSecond, a);
        }
        if (spinning)
        {
            for (int g = 1; g <= 9; g++)
                if (gears[g] != null) gears[g].Rotate(0f, 0f, (g % 2 == 0 ? 1f : -1f) * (95f - g * 4f) * Time.deltaTime);
            if (hubGear != null) hubGear.Rotate(0f, 0f, -45f * Time.deltaTime);
        }
    }

    // ===================================================================== MẶT TRƯỚC: HỎNG -> LẬT SANG MẶT SAU
    private IEnumerator InspectRoutine()
    {
        busy = true;
        yield return new WaitForSeconds(3.0f);                       // kim giây quay đi rồi quay lại (hỏng), không có chữ
        yield return Flip(frontRoot, backRoot, Stage.Gears);
        busy = false;
    }

    private IEnumerator Flip(RectTransform from, RectTransform to, Stage newStage)
    {
        for (float e = 0f; e < 0.25f; e += Time.deltaTime)
        {
            from.localScale = new Vector3(1f - e / 0.25f, 1f, 1f);
            yield return null;
        }
        stage = newStage;
        from.gameObject.SetActive(false);
        from.localScale = Vector3.one;
        ApplyLayout();
        to.gameObject.SetActive(true);
        for (float e = 0f; e < 0.25f; e += Time.deltaTime)
        {
            to.localScale = new Vector3(e / 0.25f, 1f, 1f);
            yield return null;
        }
        to.localScale = Vector3.one;
    }

    // ===================================================================== MẶT SAU: TRƯỢT BÁNH RĂNG
    private int BlankSlot()
    {
        for (int s = 0; s < 10; s++) if (gearAt[s] == 0) return s;
        return -1;
    }

    /// <summary>Hai trục kề nhau? Tâm kề cả 9 trục vòng; trục vòng k kề tâm và hai trục vòng bên cạnh.</summary>
    private static bool Adjacent(int a, int b)
    {
        if (a == b) return false;
        if (a == 0 || b == 0) return true;
        int d = Mathf.Abs(a - b);
        return d == 1 || d == 8;
    }

    private void OnGear(int g)
    {
        if (stage != Stage.Gears || busy) return;
        int from = slotOf[g], to = BlankSlot();
        if (!Adjacent(from, to)) return;
        StartCoroutine(Slide(g, from, to));
    }

    private IEnumerator Slide(int g, int from, int to)
    {
        busy = true;
        Play(sfxSlide);
        revealed[from] = true;                                       // trục vừa bị bỏ trống lộ ra vết dầu mỡ
        Image im = ImprintOfSlot(from);
        Vector2 a = slotPoints[from].anchoredPosition, b = slotPoints[to].anchoredPosition;
        for (float e = 0f; e < 0.3f; e += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, e / 0.3f);
            gears[g].anchoredPosition = Vector2.Lerp(a, b, k);
            if (im != null) { Color c = im.color; c.a = k; im.color = c; }
            yield return null;
        }
        gears[g].anchoredPosition = b;
        if (im != null) { Color c = im.color; c.a = 1f; im.color = c; }
        gearAt[from] = 0; gearAt[to] = g; slotOf[g] = to;

        if (IsSolved())
        {
            stage = Stage.Solved;
            if (hubButton != null) hubButton.gameObject.SetActive(true);
            spinning = true;
            yield return new WaitForSeconds(2.2f);
            spinning = false;
            for (int k2 = 1; k2 <= 9; k2++) gears[k2].localEulerAngles = Vector3.zero;
        }
        busy = false;
    }

    private bool IsSolved()
    {
        if (gearAt[0] != 0) return false;
        for (int g = 1; g <= 9; g++) if (slotOf[g] != g) return false;
        return true;
    }

    // ===================================================================== LẮP BÁNH RĂNG RƠI RA
    private void OnHub()
    {
        if (stage != Stage.Solved || busy) return;
        var inv = InventoryManager.Instance;
        if (inv == null || !inv.IsHoldingItem(gearItemId))
        {
            Say("Còn thiếu một bánh răng ở trục giữa. Hắn đã làm văng nó ra ngoài khi đánh rơi đồng hồ.", 5f);
            return;
        }
        inv.ConsumeSelectedItem();
        StartCoroutine(FitHub());
    }

    private IEnumerator FitHub()
    {
        busy = true;
        stage = Stage.SetTime;
        hubPlaced = true;
        Play(sfxFit);
        if (hubButton != null) hubButton.gameObject.SetActive(false);
        hubGear.anchoredPosition = slotPoints[0].anchoredPosition;
        hubGear.gameObject.SetActive(true);
        for (float e = 0f; e < 0.35f; e += Time.deltaTime)
        {
            float k = e / 0.35f;
            hubGear.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.08f, k);
            yield return null;
        }
        hubGear.localScale = Vector3.one;
        spinning = true;
        yield return new WaitForSeconds(3.4f);
        spinning = false;
        yield return Flip(backRoot, frontRoot, Stage.SetTime);
        busy = false;
    }

    // ===================================================================== LÙI KIM VỀ 10:44
    private void OnCrown()
    {
        if (stage != Stage.SetTime || busy) return;
        StartCoroutine(SetBack());
    }

    private IEnumerator SetBack()
    {
        busy = true;
        Play(sfxClick);
        float m0 = 45f * 6f, m1 = 44f * 6f;
        for (float e = 0f; e < 0.6f; e += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, e / 0.6f);
            float m = Mathf.Lerp(m0, m1, k);
            SetAngle(handMinute, m);
            SetAngle(handHour, 10f * 30f + (m / 6f) * 0.5f);
            yield return null;
        }
        stage = Stage.Done;
        ApplyLayout();
        yield return new WaitForSeconds(0.9f);
        busy = false;
        if (manager != null) manager.OnWatchRepaired();              // báo TRƯỚC khi tắt panel để chắc chắn luồng tiếp theo chạy
        gameObject.SetActive(false);
    }

    // ===================================================================== TIỆN ÍCH
    private static void Say(string msg, float seconds)
    {
        if (SubtitleUI.Instance != null) SubtitleUI.Instance.Show(msg, seconds);
    }

    private void Play(AudioClip c) { AudioManager.Play(c); }
}
