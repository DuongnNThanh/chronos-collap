using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Phase 2 - phòng bên trái (xem docs/Man1_BangDieuTra_ThietKe.md). Không có chữ hướng dẫn; chỉ có phụ đề của nhân vật.
///
/// Phòng TỐI cho tới khi lắp Lõi Năng Lượng: chỉ vùng ổ cắm sáng, chưa bấm/nhặt được gì. Lắp Lõi xong đèn bật sáng, mọi thứ dùng được.
/// Câu đố 1 - Nhiên liệu sinh học:
///   1. Nhặt dao mổ, lọ rỗng (bên phải phòng, để cánh tay giơ lên không che).
///   2. Bấm kén -> phụ đề "Cần nuôi sống nó bằng máu tươi" + cánh tay giơ lên. Bấm cánh tay -> panel zoom (ArmZoomPanel):
///      dao mổ rạch mạch máu, lọ rỗng hứng máu -> lọ máu. Có lọ máu rồi thì cánh tay biến mất hẳn.
///   3. Cầm lọ máu bấm KÉN -> tưới máu lên kén -> kén đập như tim, nứt, bướm bung cánh rồi rơi, dầu đen chảy ra từ thân bướm.
///      Tưới xong lọ trở lại thành lọ rỗng trong túi đồ.
///   4. Cầm lọ rỗng bấm kén (chỗ dầu nhỏ giọt) -> hứng dầu như hứng máu -> lọ dầu đen.
///   5. Cầm bình dầu đen bấm PHỄU (trên bình thủy tinh) -> đổ vào; dầu dâng lên 15% bình thủy tinh.
/// Câu đố 2 - Tìm tọa độ thời gian:
///   6. Cầm Lõi Năng Lượng bấm ổ cắm tròn (bước này làm trước, vì phòng đang tối).
///   7. Đã có điện + đã đổ dầu: bấm bảng điều khiển -> màn Sudoku (SudokuPanel). Giải xong bấm nút đỏ: ánh sáng trắng nuốt cả phòng,
///      trắng xóa 2 giây rồi sang Phase 3 (onTimeTravel / nextSceneName).
/// </summary>
public class LeftRoomManager : MonoBehaviour
{
    public enum Spot { Cocoon, Funnel, CoreSocket, Console }

    [Header("ID vật phẩm trong túi đồ")]
    public string scalpelID = "dao_mo";
    [Tooltip("Một chiếc lọ duy nhất đựng cả máu lẫn dầu đen")]
    public string flaskID = "binh_rong";
    public string bloodFlaskID = "binh_mau";
    public string oilFlaskID = "binh_dau_den";
    public string coreID = "loi_nang_luong";
    [Tooltip("Icon lọ rỗng: trả lại vào túi đồ sau khi tưới máu lên kén, để hứng dầu đen")]
    public Sprite emptyFlaskSprite;
    [Tooltip("Icon của lọ đã có dầu đen (thay cho lọ rỗng)")]
    public Sprite oilFlaskSprite;

    [Header("Kén bướm: 4 trạng thái (kín, nứt, bướm bung cánh, bướm rơi) - cùng kích thước, cùng vị trí giá sắt")]
    public SpriteRenderer cocoon;
    public SpriteRenderer cocoonFade;
    public Sprite[] cocoonSprites;
    public Collider2D cocoonCollider;
    [Tooltip("Điểm trên thân kén nơi máu rơi xuống khi tưới")]
    public Transform cocoonPour;
    [Tooltip("Chỗ dầu đen rỉ ra từ thân bướm, và mặt bàn nơi giọt dầu rơi xuống")]
    public Transform oilLeak;
    public Transform oilLand;

    [Header("Phễu trên bình thủy tinh")]
    public Transform funnelMouth;
    public Transform funnelSpout;

    [Header("Hiệu ứng giọt (máu / dầu đen)")]
    public Sprite dropSprite;
    public int dropSortingOrder = 6;
    public float dropScale = 0.55f;
    public Color bloodColor = new Color(0.72f, 0.09f, 0.11f, 1f);
    public Color oilColor = new Color(0.08f, 0.07f, 0.10f, 1f);

    [Header("Bình thủy tinh: dầu đen dâng lên (gốc ở đáy bình, scale Y)")]
    public Transform oilRoot;
    [Tooltip("15% bình thủy tinh")]
    public float oilMaxScale = 0.15f;

    [Header("Ổ cắm Lõi Năng Lượng")]
    public SpriteRenderer coreInSocket;
    public SpriteRenderer socketGlow;

    [Header("Phòng tối cho tới khi lắp Lõi: chỉ vùng ổ cắm sáng, chưa bấm/nhặt được gì")]
    [Tooltip("Lớp tối phủ cả phòng, có lỗ sáng quanh ổ cắm (phong_trai_toi). Mờ dần rồi tắt khi lắp Lõi")]
    public SpriteRenderer darkness;
    [Tooltip("Mọi vùng bấm và vật nhặt được bị khóa cho tới khi lắp Lõi (không gồm ổ cắm và bảng điều khiển)")]
    public Collider2D[] lockedUntilPower;

    [Header("UI (Canvas)")]
    public RectTransform raisedArm;
    public ArmZoomPanel armZoom;
    public SudokuPanel sudokuPanel;
    public Image whiteOverlay;

    [Header("Phụ đề")]
    public string cocoonLine = "Cần nuôi sống nó bằng máu tươi.";
    public float subtitleSeconds = 4f;

    [Header("Kiểm thử")]
    [Tooltip("BẬT chỉ để thử: bấm bảng điều khiển là mở Sudoku ngay, bỏ qua yêu cầu lắp Lõi + đổ dầu. Nhớ TẮT khi chơi thật")]
    public bool unlockConsoleForTesting = false;

    [Header("Sang Phase 3 (Sarajevo 1914)")]
    [Tooltip("Tên scene của Phase 3. Để trống thì tự dùng Man_1_1914")]
    public string nextSceneName = "Man_1_1914";
    private const string DefaultNextScene = "Man_1_1914";
    public UnityEvent onTimeTravel;

    [Header("Âm thanh (BỎ TRỐNG - kéo clip vào sau)")]
    public AudioSource sfxSource;
    public AudioClip sfxArmRise;
    public AudioClip sfxPourBlood;
    public AudioClip sfxHeartbeat;
    public AudioClip sfxCrack;
    public AudioClip sfxButterflyFall;
    public AudioClip sfxOil;
    public AudioClip sfxCoreIn;
    public AudioClip sfxTimeTravel;

    public bool ArmOffered { get; private set; }
    public bool BloodCollected { get; private set; }
    public bool CocoonFed { get; private set; }
    public bool OilCollected { get; private set; }
    public bool OilPoured { get; private set; }
    public bool CorePlaced { get; private set; }
    public bool Traveling { get; private set; }

    private bool busy;
    private bool feedInProgress, collectInProgress, pourInProgress;
    private bool emptyFlaskReturned;
    private float baseScale = -1f;

    // =========================================================== KHỞI TẠO
    private void Awake()
    {
        if (oilRoot != null) SetScaleY(oilRoot, 0f);
        if (cocoonFade != null) SetAlpha(cocoonFade, 0f);
        if (coreInSocket != null) coreInSocket.enabled = false;
        if (socketGlow != null) socketGlow.enabled = true;               // quầng sáng đỏ nhỏ gọi người chơi tới ổ cắm
        if (raisedArm != null) raisedArm.gameObject.SetActive(false);
        if (whiteOverlay != null) SetImageAlpha(whiteOverlay, 0f);
        if (string.IsNullOrEmpty(nextSceneName)) nextSceneName = DefaultNextScene;   // scene cũ còn lưu tên trống: vẫn sang Phase 3
        KeepBelowCanvas();
    }

    /// <summary>Lớp tối, quầng sáng ổ cắm và Lõi phải vẽ DƯỚI Canvas (Screen Space - Camera): nếu thứ tự vẽ của chúng >= Canvas
    /// thì chúng đè lên mọi cửa sổ UI (Sudoku, tay, trắng xóa khi xuyên thời gian). Chừa 1 bậc cho lớp sáng ItemHoverGlow (+1).</summary>
    private void KeepBelowCanvas()
    {
        Canvas canvas = whiteOverlay != null ? whiteOverlay.canvas : null;
        if (canvas != null) canvas = canvas.rootCanvas;
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return;   // Overlay luôn vẽ trên mọi sprite
        int top = canvas.sortingOrder - 2;                                                   // Lõi; lớp sáng khi rê chuột = top + 1 < Canvas
        int highest = int.MinValue;
        foreach (var sr in new[] { darkness, socketGlow, coreInSocket })
            if (sr != null) highest = Mathf.Max(highest, sr.sortingOrder);
        if (highest <= top) return;
        if (darkness != null) darkness.sortingOrder = top - 2;
        if (socketGlow != null) socketGlow.sortingOrder = top - 1;
        if (coreInSocket != null) coreInSocket.sortingOrder = top;
    }

    private void OnEnable()
    {
        // phòng bị tắt giữa lúc đang chạy hiệu ứng: hoàn tất ngay để không kẹt trạng thái
        if (feedInProgress) FinishFeed();
        if (collectInProgress) FinishCollect();
        if (pourInProgress) FinishPour();
        busy = false;
        ApplyPowerState(CorePlaced);
        if (CocoonFed && !OilCollected) StartCoroutine(OilDrips());       // dầu tiếp tục rỉ ra cho tới khi hứng
    }

    // =========================================================== BẤM VÀO CÁC BỘ PHẬN
    public void OnSpot(Spot spot)
    {
        if (busy || Traveling) return;
        if (!CorePlaced && spot != Spot.CoreSocket && spot != Spot.Console) return;     // chưa có điện: chỉ ổ cắm (và bảng điều khiển, tự kiểm tra bên dưới)
        switch (spot)
        {
            case Spot.Cocoon: ClickCocoon(); break;
            case Spot.Funnel: TryPourIntoFunnel(); break;
            case Spot.CoreSocket: TryPlaceCore(); break;
            case Spot.Console: ClickConsole(); break;
        }
    }

    private bool Holding(string id)
    {
        var inv = InventoryManager.Instance;
        return inv != null && inv.IsHoldingItem(id);
    }

    private void ClickConsole()
    {
        if (sudokuPanel == null) { Debug.LogWarning("[LeftRoom] Bảng điều khiển: chưa gán SudokuPanel (chạy lại menu Build Phong Trai)."); return; }
        if (unlockConsoleForTesting || (CorePlaced && OilPoured)) { sudokuPanel.Open(); return; }
        Debug.Log("[LeftRoom] Bảng điều khiển chưa mở được: Lõi đã lắp = " + CorePlaced + ", đã đổ dầu vào phễu = " + OilPoured + ".");
    }

    private void ClickCocoon()
    {
        if (!CocoonFed)
        {
            if (Holding(bloodFlaskID))                                     // cầm lọ máu bấm kén: tưới máu lên kén
            {
                InventoryManager.Instance.ConsumeSelectedItem();
                StartCoroutine(FeedRoutine());
                return;
            }
            if (BloodCollected) return;                                     // đã có máu rồi: không hiện cánh tay nữa
            Say(cocoonLine);
            if (!ArmOffered) StartCoroutine(RaiseArm());
            return;
        }
        if (!OilCollected && Holding(flaskID))                              // cầm lọ rỗng bấm kén: hứng dầu đen
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            StartCoroutine(CollectOilRoutine());
        }
    }

    // =========================================================== CÁNH TAY
    private IEnumerator RaiseArm()
    {
        ArmOffered = true;
        if (raisedArm == null) yield break;
        Play(sfxArmRise);
        raisedArm.gameObject.SetActive(true);
        float h = raisedArm.rect.height > 1f ? raisedArm.rect.height : 700f;
        Vector2 home = raisedArm.anchoredPosition;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            if (BloodCollected) yield break;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.8f);
            raisedArm.anchoredPosition = new Vector2(home.x, Mathf.Lerp(-h, home.y, k));
            yield return null;
        }
        raisedArm.anchoredPosition = home;
    }

    /// <summary>Gọi từ nút (Button) trên cánh tay giơ lên.</summary>
    public void OnArmClicked()
    {
        if (CocoonFed || BloodCollected || armZoom == null) return;
        armZoom.Open();
    }

    /// <summary>Gọi từ ArmZoomPanel khi đã hứng được máu vào lọ: cánh tay không hiện ra nữa.</summary>
    public void OnBloodCollected()
    {
        BloodCollected = true;
        if (raisedArm != null) raisedArm.gameObject.SetActive(false);
    }

    // =========================================================== 1. TƯỚI MÁU LÊN KÉN
    private IEnumerator FeedRoutine()
    {
        busy = true; feedInProgress = true; CocoonFed = true;
        BloodCollected = true;
        if (raisedArm != null) raisedArm.gameObject.SetActive(false);
        if (armZoom != null) armZoom.gameObject.SetActive(false);

        // đổ lọ máu lên kén: giọt máu rơi từ phía trên xuống thân kén
        Play(sfxPourBlood);
        Vector3 pour = cocoonPour != null ? cocoonPour.position : cocoon.transform.position;
        for (int i = 0; i < 16; i++)
        {
            StartCoroutine(DropFall(pour + new Vector3(Random.Range(-0.15f, 0.15f), 2.2f, 0f), pour.y, bloodColor, 0.55f));
            yield return new WaitForSeconds(0.1f);
        }
        ReturnEmptyFlask();                                                  // đổ hết máu: lọ rỗng về túi đồ để hứng dầu đen
        yield return new WaitForSeconds(0.5f);

        // kén hút máu, đập thình thịch như quả tim
        const int beats = 4;
        for (int b = 0; b < beats; b++)
        {
            Play(sfxHeartbeat);
            float amp = 0.03f + 0.025f * b;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                float pulse = Mathf.Sin(k * Mathf.PI) * amp;
                cocoon.transform.localScale = Vector3.one * (BaseScale() * (1f + pulse));
                cocoon.color = Color.Lerp(Color.white, new Color(1f, 0.78f, 0.78f, 1f), Mathf.Sin(k * Mathf.PI) * (0.3f + 0.15f * b));
                yield return null;
            }
        }
        cocoon.transform.localScale = Vector3.one * BaseScale();
        cocoon.color = Color.white;

        // vỏ kén nứt toác
        Play(sfxCrack);
        yield return Shake(cocoon.transform, 0.35f, 0.04f);
        yield return Crossfade(1, 0.35f);
        yield return new WaitForSeconds(0.5f);

        // bướm rực rỡ chuẩn bị bung cánh
        yield return Crossfade(2, 0.6f);
        yield return new WaitForSeconds(1.0f);

        // ngay lúc cánh vừa xòe ra, bướm rơi xuống, dầu đen túa ra từ thân bướm
        Play(sfxButterflyFall);
        yield return Crossfade(3, 0.25f);
        yield return Shake(cocoon.transform, 0.25f, 0.03f);

        FinishFeed();
        StartCoroutine(OilDrips());
        busy = false;
    }

    private void FinishFeed()
    {
        feedInProgress = false;
        CocoonFed = true;
        BloodCollected = true;
        if (cocoon != null && cocoonSprites != null && cocoonSprites.Length > 3)
        {
            cocoon.sprite = cocoonSprites[3];
            cocoon.color = Color.white;
            cocoon.transform.localScale = Vector3.one * BaseScale();
        }
        if (cocoonFade != null) SetAlpha(cocoonFade, 0f);
        if (raisedArm != null) raisedArm.gameObject.SetActive(false);
        ReturnEmptyFlask();
    }

    /// <summary>Lọ máu đã đổ hết lên kén: trả lọ rỗng vào túi đồ (chỉ một lần).</summary>
    private void ReturnEmptyFlask()
    {
        if (emptyFlaskReturned) return;
        emptyFlaskReturned = true;
        var inv = InventoryManager.Instance;
        if (inv != null) inv.AddItem(emptyFlaskSprite, flaskID);
    }

    private float BaseScale()
    {
        if (baseScale < 0f) baseScale = cocoon.transform.localScale.x;
        return baseScale;
    }

    private IEnumerator Crossfade(int index, float duration)
    {
        if (cocoonSprites == null || index >= cocoonSprites.Length) yield break;
        cocoonFade.sprite = cocoonSprites[index];
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetAlpha(cocoonFade, t / duration);
            yield return null;
        }
        cocoon.sprite = cocoonSprites[index];
        SetAlpha(cocoonFade, 0f);
    }

    private IEnumerator Shake(Transform tr, float duration, float amount)
    {
        Vector3 home = tr.localPosition;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = 1f - t / duration;
            tr.localPosition = home + new Vector3(Mathf.Sin(t * 90f) * amount * k, 0f, 0f);
            yield return null;
        }
        tr.localPosition = home;
    }

    /// <summary>Dầu đen rỉ ra từ thân con bướm, nhỏ xuống mặt bàn, cho tới khi người chơi hứng.</summary>
    private IEnumerator OilDrips()
    {
        while (CocoonFed && !OilCollected && oilLeak != null)
        {
            float landY = oilLand != null ? oilLand.position.y : oilLeak.position.y - 1.5f;
            StartCoroutine(DropFall(oilLeak.position, landY, oilColor, 0.35f));
            yield return new WaitForSeconds(0.55f);
        }
    }

    // =========================================================== 2. HỨNG DẦU ĐEN (như hứng máu)
    private IEnumerator CollectOilRoutine()
    {
        busy = true; collectInProgress = true;
        Play(sfxOil);
        Vector3 from = oilLeak != null ? oilLeak.position : transform.position;
        float landY = oilLand != null ? oilLand.position.y : from.y - 1.5f;
        for (int i = 0; i < 6; i++)
        {
            StartCoroutine(DropFall(from, landY, oilColor, 0.4f));
            yield return new WaitForSeconds(0.14f);
        }
        yield return new WaitForSeconds(0.3f);
        FinishCollect();
        busy = false;
    }

    private void FinishCollect()
    {
        collectInProgress = false;
        if (OilCollected) return;
        OilCollected = true;
        ApplyPowerState(CorePlaced);                                         // kén xong việc: không bấm nữa
        var inv = InventoryManager.Instance;
        if (inv != null) inv.AddItem(oilFlaskSprite, oilFlaskID);
    }

    // =========================================================== 3. ĐỔ DẦU VÀO PHỄU
    private void TryPourIntoFunnel()
    {
        if (!OilCollected || OilPoured || !Holding(oilFlaskID)) return;
        InventoryManager.Instance.ConsumeSelectedItem();
        StartCoroutine(PourRoutine());
    }

    private IEnumerator PourRoutine()
    {
        busy = true; pourInProgress = true;
        Play(sfxOil);
        Vector3 mouth = funnelMouth != null ? funnelMouth.position : transform.position;
        Vector3 spout = funnelSpout != null ? funnelSpout.position : mouth + Vector3.down * 1.5f;
        float surfaceY = oilRoot != null ? oilRoot.position.y + 4.65f * oilMaxScale * 1.0f : spout.y - 4f;
        Coroutine rise = StartCoroutine(RiseOil(oilRoot, oilMaxScale, 2.4f));
        for (int i = 0; i < 14; i++)
        {
            StartCoroutine(DropFall(mouth + new Vector3(0f, 1.3f, 0f), spout.y, oilColor, 0.5f));      // rót vào phễu
            StartCoroutine(DropFall(spout, surfaceY, oilColor, 0.4f));                                     // nhỏ xuống bình
            yield return new WaitForSeconds(0.16f);
        }
        yield return rise;
        FinishPour();
        busy = false;
    }

    private void FinishPour()
    {
        pourInProgress = false;
        OilPoured = true;
        if (oilRoot != null) SetScaleY(oilRoot, oilMaxScale);
    }

    // =========================================================== 4. LẮP LÕI NĂNG LƯỢNG
    private void TryPlaceCore()
    {
        if (CorePlaced || !Holding(coreID)) return;
        InventoryManager.Instance.ConsumeSelectedItem();
        CorePlaced = true;
        Play(sfxCoreIn);
        if (coreInSocket != null) coreInSocket.enabled = true;
        if (socketGlow != null) socketGlow.enabled = true;
        StartCoroutine(LightsOnRoutine());
    }

    /// <summary>Đèn chập chờn rồi bật sáng cả phòng; sau đó mọi vật mới bấm/nhặt được.</summary>
    private IEnumerator LightsOnRoutine()
    {
        busy = true;
        float[] levels = { 0.55f, 1f, 0.35f, 0.8f, 0.15f, 0.6f, 0f };
        float[] times = { 0.10f, 0.12f, 0.10f, 0.12f, 0.10f, 0.18f, 0.9f };
        float cur = 1f;
        for (int i = 0; i < levels.Length; i++)
        {
            for (float t = 0f; t < times[i]; t += Time.deltaTime)
            {
                SetDark(Mathf.Lerp(cur, levels[i], Mathf.Clamp01(t / times[i])));
                yield return null;
            }
            cur = levels[i];
        }
        ApplyPowerState(true);
        busy = false;
    }

    /// <summary>Đặt trạng thái cho cả phòng: chưa có điện = tối + khóa mọi thứ; có điện = sáng + mở khóa.</summary>
    private void ApplyPowerState(bool powered)
    {
        SetDark(powered ? 0f : 1f);
        if (lockedUntilPower == null) return;
        foreach (var col in lockedUntilPower)
        {
            if (col == null) continue;
            bool on = powered && !(col == cocoonCollider && OilCollected);    // kén hết việc sau khi đã hứng dầu
            if (col.enabled != on) col.enabled = on;
        }
    }

    private void SetDark(float k)
    {
        if (darkness == null) return;
        darkness.enabled = k > 0.001f;
        Color c = darkness.color; c.a = Mathf.Clamp01(k); darkness.color = c;
    }

    private void Update()
    {
        if (!Traveling && socketGlow != null)
        {
            float t = Time.time;
            float a = CorePlaced ? 0.5f + 0.25f * Mathf.Sin(t * 2.4f) : 0.28f + 0.14f * Mathf.Sin(t * 1.6f);   // chưa lắp Lõi: sáng nhẹ, thở chậm
            Color c = socketGlow.color; c.a = a; socketGlow.color = c;
        }
    }

    // =========================================================== 5. SANG PHASE 3
    /// <summary>Gọi từ nút đỏ trong màn Sudoku khi đã giải xong.</summary>
    public void StartTimeTravel()
    {
        if (Traveling) return;
        StartCoroutine(TimeTravelRoutine());
    }

    private IEnumerator TimeTravelRoutine()
    {
        Traveling = true; busy = true;
        if (sudokuPanel != null) sudokuPanel.Close();
        Play(sfxTimeTravel);

        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        Vector3 camHome = cam != null ? cam.transform.position : Vector3.zero;
        const float build = 3.2f;
        for (float t = 0f; t < build; t += Time.deltaTime)
        {
            float k = t / build;
            if (cam != null)
                cam.transform.position = camHome + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * (0.05f + 0.35f * k * k);
            if (whiteOverlay != null) SetImageAlpha(whiteOverlay, Mathf.SmoothStep(0f, 1f, k * k));
            yield return null;
        }
        if (cam != null) cam.transform.position = camHome;
        if (whiteOverlay != null) SetImageAlpha(whiteOverlay, 1f);
        yield return new WaitForSeconds(2f);                       // màn hình trắng xóa 2 giây

        onTimeTravel?.Invoke();
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            if (GameManager.Instance != null) GameManager.Instance.LoadLevel(nextSceneName);
            else SceneManager.LoadScene(nextSceneName);
        }
    }

    // =========================================================== HIỆU ỨNG DÙNG CHUNG
    private IEnumerator DropFall(Vector3 from, float toY, Color color, float scale)
    {
        SpriteRenderer sr = NewDrop(from, color, scale);
        float v = 0f;
        while (sr != null && sr.transform.position.y > toY)
        {
            v += 14f * Time.deltaTime;
            sr.transform.position += new Vector3(0f, -v * Time.deltaTime, 0f);
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }

    private SpriteRenderer NewDrop(Vector3 pos, Color color, float scale)
    {
        var go = new GameObject("drop");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = dropSprite;
        sr.color = color;
        sr.sortingOrder = dropSortingOrder;
        return sr;
    }

    private IEnumerator RiseOil(Transform root, float target, float duration)
    {
        if (root == null) yield break;
        float start = root.localScale.y;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetScaleY(root, Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration)));
            yield return null;
        }
        SetScaleY(root, target);
    }

    private static void SetScaleY(Transform t, float y) { Vector3 s = t.localScale; t.localScale = new Vector3(s.x, y, s.z); }
    private static void SetAlpha(SpriteRenderer sr, float a) { Color c = sr.color; c.a = a; sr.color = c; }
    private static void SetImageAlpha(Image img, float a) { Color c = img.color; c.a = a; img.color = c; }

    private void Say(string text)
    {
        if (SubtitleUI.Instance != null) SubtitleUI.Instance.Show(text, subtitleSeconds);
    }

    private void Play(AudioClip clip)
    {
        AudioManager.Play(clip);
    }
}
