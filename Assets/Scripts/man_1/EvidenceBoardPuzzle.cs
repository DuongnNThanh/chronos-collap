using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Câu đố "Bảng điều tra" ở phòng chính (xem docs/Man1_BangDieuTra_ThietKe.md). Không có chữ hướng dẫn.
///   1. Chọn một kỷ vật trong túi (mảnh đạn, ruy băng y tá, cài tóc), bấm vào một ghim đỏ trên bảng -> kỷ vật được treo lên ghim.
///      Treo đủ cả 3 món thì hiện phụ đề (mặc định; có thể đổi sang "khi nối xong sợi thứ 3").
///   2. Chọn cuộn chỉ đỏ (kim_chi) trong túi, nhấn giữ trên một kỷ vật đã treo rồi kéo sang tờ báo: thả lên tờ báo thì sợi chỉ nối vào
///      chiếc ghim giữa báo; thả chỗ khác thì sợi chỉ biến mất. Cần đủ 3 sợi.
///   3. Sợi thứ 3 nối xong: dây căng, 3 kỷ vật quá nặng, tờ báo + 3 kỷ vật rơi xuống nền nhà (nằm lại, không lấy lại được), dây mờ đi.
///   4. Lõi Năng Lượng lộ ra phía sau tờ báo, rực sáng đỏ sẫm. Bấm để nhặt vào túi (EnergyCorePickup).
///   5. Nhặt Lõi: mất điện, ánh sáng giảm nhẹ (DarkenOverlay), người chơi sang phòng trái (sẽ thiết kế sau).
/// Trạng thái được giữ khi người chơi xoay sang phòng khác rồi quay lại.
/// </summary>
public class EvidenceBoardPuzzle : MonoBehaviour
{
    public enum Phase { Hanging, Connecting, Collapsing, Collapsed, CoreTaken }
    public enum SubtitleTiming { WhenAllHung, WhenLastThreadConnected }

    [Header("Vật phẩm")]
    [Tooltip("ID 3 kỷ vật, cùng thứ tự với hungSprites")]
    public string[] keepsakeIDs = { "manh_dan_vo", "ruy_bang", "cai_toc" };
    public Sprite[] hungSprites;
    [Tooltip("ID cuộn chỉ đỏ trong túi đồ (kim_chi.png)")]
    public string threadItemID = "kim_chi";

    [Header("Bảng điều tra")]
    [Tooltip("3 ghim đỏ bên trái bảng (gim_0, gim_0 (1), gim_0 (2))")]
    public Transform[] pins;
    [Tooltip("3 ảnh kỷ vật để treo (ẩn cho tới khi treo), cùng thứ tự với pins")]
    public SpriteRenderer[] hungVisuals;
    public SpriteRenderer newspaper;
    [Tooltip("Chiếc ghim cắm giữa tờ báo (con của tờ báo, rơi cùng tờ báo)")]
    public Transform centerPin;
    [Tooltip("Khoảng cách từ mép trên ảnh kỷ vật tới điểm treo (đỉnh dây treo)")]
    public float hangApexInset = 0.13f;
    public int hungSortingOrder = 2;

    [Header("Lõi Năng Lượng (ẩn cho tới khi tờ báo rơi)")]
    public GameObject core;
    public SpriteRenderer coreGlow;

    [Header("Phụ đề")]
    public string subtitleText = "Cả ba người họ đều bị giết bởi cùng một viên đạn ở Sarajevo.";
    public float subtitleSeconds = 6f;
    public SubtitleTiming subtitleTiming = SubtitleTiming.WhenAllHung;

    [Header("Rơi xuống nền nhà (toạ độ local của floorSpace, 100 px ảnh = 1 đơn vị)")]
    [Tooltip("Thường là nền phòng (can_phong_chinh_0)")]
    public Transform floorSpace;
    public float floorMinX = -8f;
    public float floorMaxX = 8f;
    [Tooltip("Mép trên và mép dưới của dải nền nhà mà đồ rơi xuống (toạ độ y của tâm vật)")]
    public float floorTopY = -6.75f;
    public float floorBottomY = -7.25f;
    public float gravity = 26f;
    public float landTime = 0.25f;
    public Vector3 newspaperFlatScale = new Vector3(0.78f, 0.2f, 1f);
    public Vector3 keepsakeFlatScale = new Vector3(0.85f, 0.4f, 1f);

    [Header("Âm thanh (BỎ TRỐNG - kéo clip vào sau)")]
    public AudioSource sfxSource;
    public AudioClip sfxHang;
    public AudioClip sfxThreadConnect;
    public AudioClip sfxStrain;
    public AudioClip sfxCollapse;
    public AudioClip sfxCoreTake;

    [Header("Sự kiện")]
    public UnityEvent onAllHung;
    public UnityEvent onCollapsed;
    public UnityEvent onCoreTaken;

    public Phase CurrentPhase { get; private set; } = Phase.Hanging;
    public bool CoreReady => CurrentPhase == Phase.Collapsed;

    private string[] hungIDs;
    private bool[] connected;
    private RedThread[] threads;
    private bool dragging;

    private struct Landing { public Transform tr; public Vector3 pos; public float angle; public Vector3 scale; public float delay; }
    private readonly List<Landing> plan = new List<Landing>();
    private int fallsRunning;

    private void Awake()
    {
        int n = pins != null ? pins.Length : 0;
        hungIDs = new string[n];
        connected = new bool[n];
        threads = new RedThread[n];
    }

    private void OnEnable()
    {
        // phòng bị tắt giữa lúc đang sụp: đặt mọi thứ vào chỗ cuối ngay
        if (CurrentPhase == Phase.Collapsing) SnapCollapsed();
    }

    private void OnDisable()
    {
        dragging = false;
        for (int i = 0; i < threads.Length; i++)
            if (threads[i] != null && !connected[i]) threads[i].Hide();
    }

    private bool AllHung { get { foreach (var id in hungIDs) if (string.IsNullOrEmpty(id)) return false; return hungIDs.Length > 0; } }
    private bool AllConnected { get { foreach (var c in connected) if (!c) return false; return connected.Length > 0; } }

    // =========================================================== 1. TREO KỶ VẬT
    public void OnPinClicked(int i)
    {
        if (CurrentPhase != Phase.Hanging || i < 0 || i >= pins.Length || !string.IsNullOrEmpty(hungIDs[i])) return;
        var inv = InventoryManager.Instance;
        if (inv == null) return;
        int k = System.Array.IndexOf(keepsakeIDs, inv.selectedItemID);
        if (k < 0) return;                                          // không cầm kỷ vật nào -> không có gì xảy ra

        inv.ConsumeSelectedItem();
        hungIDs[i] = keepsakeIDs[k];
        Hang(i, k);

        if (AllHung)
        {
            CurrentPhase = Phase.Connecting;
            onAllHung?.Invoke();
            if (subtitleTiming == SubtitleTiming.WhenAllHung) ShowSubtitle();
        }
    }

    private void Hang(int i, int k)
    {
        var vis = hungVisuals[i];
        vis.sprite = hungSprites[k];
        vis.sortingOrder = hungSortingOrder;
        Vector3 pin = pins[i].position;
        Vector3 offset = new Vector3(0f, -(vis.sprite.bounds.size.y * 0.5f - hangApexInset), 0f);   // tâm ảnh so với điểm treo
        vis.transform.position = pin + offset;
        vis.transform.rotation = Quaternion.identity;

        var bc = vis.GetComponent<BoxCollider2D>();
        if (bc != null) { bc.size = vis.sprite.bounds.size; bc.offset = vis.sprite.bounds.center; }
        vis.gameObject.SetActive(true);
        Play(sfxHang);
        StartCoroutine(SwingRoutine(vis.transform, pin, offset));
    }

    /// <summary>Kỷ vật đung đưa như vừa treo lên (quay quanh điểm ghim, tắt dần).</summary>
    private IEnumerator SwingRoutine(Transform tr, Vector3 pivot, Vector3 offset)
    {
        for (float t = 0f; t < 1.6f; t += Time.deltaTime)
        {
            float ang = 14f * Mathf.Exp(-3.2f * t) * Mathf.Sin(10f * t);
            var q = Quaternion.Euler(0f, 0f, ang);
            tr.position = pivot + q * offset;
            tr.rotation = q;
            yield return null;
        }
        tr.position = pivot + offset;
        tr.rotation = Quaternion.identity;
    }

    // =========================================================== 2. KÉO SỢI CHỈ
    public void OnHungItemPressed(int i)
    {
        if (CurrentPhase != Phase.Connecting || dragging || i < 0 || i >= pins.Length || connected[i]) return;
        var inv = InventoryManager.Instance;
        if (inv == null || !inv.IsHoldingItem(threadItemID)) return;      // phải đang cầm cuộn chỉ đỏ
        StartCoroutine(DragThread(i));
    }

    private IEnumerator DragThread(int i)
    {
        dragging = true;
        var th = GetThread(i);
        th.SetAlpha(1f);
        Vector3 start = pins[i].position;
        while (WorldPointer.Held())
        {
            th.SetEnds(start, WorldPointer.World(start), 0.06f);
            yield return null;
        }

        Vector3 end = WorldPointer.World(start);
        if (OverNewspaper(end))
        {
            connected[i] = true;
            th.SetEnds(start, centerPin.position, ConnectedSag(start, centerPin.position));
            Play(sfxThreadConnect);
            dragging = false;
            if (AllConnected) StartCoroutine(Collapse());
        }
        else
        {
            th.Hide();
            dragging = false;
        }
    }

    private bool OverNewspaper(Vector3 p)
    {
        if (newspaper == null) return false;
        Bounds b = newspaper.bounds;
        return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
    }

    private RedThread GetThread(int i)
    {
        if (threads[i] == null)
        {
            var go = new GameObject("red_thread_" + i);
            go.transform.SetParent(transform, false);
            threads[i] = go.AddComponent<RedThread>();
        }
        return threads[i];
    }

    private static float ConnectedSag(Vector3 a, Vector3 b) { return Mathf.Min(0.5f, 0.07f * Vector3.Distance(a, b)); }

    // =========================================================== 3. SỤP ĐỔ
    private IEnumerator Collapse()
    {
        CurrentPhase = Phase.Collapsing;
        if (subtitleTiming == SubtitleTiming.WhenLastThreadConnected) ShowSubtitle();
        Play(sfxStrain);
        BuildPlan();

        // dây căng dần, mọi thứ rung nhẹ vì quá nặng
        var baseNews = newspaper.transform.position;
        var baseVis = new Vector3[hungVisuals.Length];
        for (int i = 0; i < hungVisuals.Length; i++) baseVis[i] = hungVisuals[i].transform.position;
        const float strain = 0.9f;
        for (float t = 0f; t < strain; t += Time.deltaTime)
        {
            float k = t / strain;
            float shake = Mathf.Sin(t * 70f) * 0.015f * k;
            newspaper.transform.position = baseNews + new Vector3(shake, -0.05f * k, 0f);
            for (int i = 0; i < hungVisuals.Length; i++)
            {
                hungVisuals[i].transform.position = baseVis[i] + new Vector3(-shake, -0.03f * k, 0f);
                var th = threads[i];
                if (th != null) th.SetEnds(pins[i].position, centerPin.position, Mathf.Lerp(ConnectedSag(pins[i].position, centerPin.position), 0f, k));
            }
            yield return null;
        }

        // rơi xuống nền nhà; lõi lộ ra phía sau tờ báo
        Play(sfxCollapse);
        if (core != null) core.SetActive(true);
        fallsRunning = 0;
        foreach (var p in plan) StartCoroutine(FallToFloor(p));
        StartCoroutine(FadeThreads(0.6f));
        while (fallsRunning > 0) yield return null;

        CurrentPhase = Phase.Collapsed;
        onCollapsed?.Invoke();
    }

    /// <summary>Quyết định trước chỗ đáp của từng món (để có thể đặt ngay nếu phòng bị tắt giữa chừng).</summary>
    private void BuildPlan()
    {
        plan.Clear();
        Vector3 ns = newspaper.transform.position;
        plan.Add(MakeLanding(newspaper.transform, ns, newspaperFlatScale, 0.05f));
        for (int i = 0; i < hungVisuals.Length; i++)
            plan.Add(MakeLanding(hungVisuals[i].transform, hungVisuals[i].transform.position, keepsakeFlatScale, 0.12f * (i + 1)));
    }

    private Landing MakeLanding(Transform tr, Vector3 from, Vector3 flat, float delay)
    {
        Transform space = floorSpace != null ? floorSpace : transform;
        float lx = Mathf.Clamp(space.InverseTransformPoint(from).x + Random.Range(-0.5f, 0.5f), floorMinX, floorMaxX);
        float ly = Random.Range(floorBottomY, floorTopY);
        Vector3 pos = space.TransformPoint(new Vector3(lx, ly, 0f));
        pos.z = from.z;
        return new Landing { tr = tr, pos = pos, angle = Random.Range(-12f, 12f), scale = flat, delay = delay };
    }

    private IEnumerator FallToFloor(Landing p)
    {
        fallsRunning++;
        if (p.delay > 0f) yield return new WaitForSeconds(p.delay);

        PrepareToFall(p.tr);
        Vector3 start = p.tr.position;
        float startAngle = NormalizeAngle(p.tr.eulerAngles.z);
        Vector3 startScale = p.tr.localScale;

        float dist = Mathf.Max(0f, start.y - p.pos.y);
        float fallTime = dist > 0.01f ? Mathf.Sqrt(2f * dist / gravity) : 0f;
        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float k = t / fallTime;
            p.tr.position = new Vector3(Mathf.Lerp(start.x, p.pos.x, k), Mathf.Max(start.y - 0.5f * gravity * t * t, p.pos.y), start.z);
            p.tr.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startAngle, p.angle, k));
            yield return null;
        }
        p.tr.position = p.pos;
        for (float t = 0f; t < landTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / landTime);
            p.tr.localScale = Vector3.Lerp(startScale, p.scale, k);
            p.tr.rotation = Quaternion.Euler(0f, 0f, p.angle);
            yield return null;
        }
        p.tr.localScale = p.scale;
        p.tr.rotation = Quaternion.Euler(0f, 0f, p.angle);
        fallsRunning--;
    }

    private readonly HashSet<Transform> prepared = new HashSet<Transform>();

    /// <summary>Tắt tương tác, tắt lớp sáng hover và đưa lên trên các vật khác (một lần cho mỗi vật).</summary>
    private void PrepareToFall(Transform tr)
    {
        if (!prepared.Add(tr)) return;
        foreach (var c in tr.GetComponentsInChildren<Collider2D>()) c.enabled = false;
        var glow = tr.GetComponent<ItemHoverGlow>();
        if (glow != null) glow.HideGlow();
        foreach (var sr in tr.GetComponentsInChildren<SpriteRenderer>()) sr.sortingOrder += 3;
    }

    private IEnumerator FadeThreads(float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            foreach (var th in threads) if (th != null) th.SetAlpha(1f - t / duration);
            yield return null;
        }
        foreach (var th in threads) if (th != null) th.Hide();
    }

    /// <summary>Đặt ngay vị trí cuối (dùng khi phòng bị tắt rồi bật lại giữa lúc đang sụp).</summary>
    private void SnapCollapsed()
    {
        if (plan.Count == 0) BuildPlan();
        foreach (var p in plan)
        {
            PrepareToFall(p.tr);
            p.tr.position = p.pos;
            p.tr.rotation = Quaternion.Euler(0f, 0f, p.angle);
            p.tr.localScale = p.scale;
        }
        foreach (var th in threads) if (th != null) th.Hide();
        if (core != null) core.SetActive(true);
        fallsRunning = 0;
        CurrentPhase = Phase.Collapsed;
    }

    // =========================================================== 4-5. LÕI NĂNG LƯỢNG
    private void Update()
    {
        if (core != null && core.activeSelf)
        {
            float t = Time.time;
            core.transform.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(t * 3f));
            if (coreGlow != null)
            {
                Color c = coreGlow.color;
                c.a = 0.6f + 0.3f * Mathf.Sin(t * 2.2f);
                coreGlow.color = c;
            }
        }
    }

    /// <summary>Gọi từ EnergyCorePickup khi người chơi nhặt lõi.</summary>
    public void OnCoreTaken()
    {
        if (CurrentPhase != Phase.Collapsed) return;
        CurrentPhase = Phase.CoreTaken;
        if (core != null) core.SetActive(false);
        Play(sfxCoreTake);
        if (DarkenOverlay.Instance != null) DarkenOverlay.Instance.PowerOut();
        onCoreTaken?.Invoke();
    }

    // =========================================================== PHỤ TRỢ
    private void ShowSubtitle()
    {
        if (SubtitleUI.Instance != null) SubtitleUI.Instance.Show(subtitleText, subtitleSeconds);
    }

    private void Play(AudioClip clip)
    {
        AudioManager.Play(clip);
    }

    private static float NormalizeAngle(float a) { return a > 180f ? a - 360f : a; }
}
