using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Bộ não Màn 2 (xem docs/Man2_ThietKe.md). Giữ cờ trạng thái và nối các phòng, panel, vật nhặt.
///   Phase 1 (phòng A): bịt khe nứt cửa sổ bằng bông trong bụng gấu; Mikado mạch máu rồi cắm kim truyền nước.
///   Phase 2 (phòng B/A): giải mật mã trong hòm; băng vết thương; mật khẩu tủ ngăn kéo.
///   Phase 3: máy thời gian; dò mìn rada + đường ống; gỡ bom C4.
/// File này: lõi + Phase 1. Phase 2 / 3 nằm ở Man2Manager.Phase2.cs / Man2Manager.Phase3.cs (partial class).
/// </summary>
public partial class Man2Manager : MonoBehaviour
{
    public enum Spot { Wife, WifeArm, Window, Teddy, Chest, Drawer, Machine, ValveA, ValveB, ValveC, PipeA, PipeB, PipeC, Plate, Puddle }

    [Header("ID vật phẩm trong túi đồ")]
    public string knifeID = "dao";
    public string needleID = "kim_truyen";
    public string cottonID = "bong";
    public string urnID = "lo_tro_cot";
    public string mapID = "ban_do";
    public string radarID = "rada";
    public string gaugeID = "may_ap_suat";
    public Sprite cottonIcon;

    [Header("Phòng")]
    public GameObject roomA;
    public GameObject roomB;
    public GameObject roomC;
    public RoomManager roomManager;

    [Header("Panel Phase 1")]
    public TeddyPanel teddyPanel;
    public WindowPanel windowPanel;
    public VeinPanel veinPanel;

    [Header("Phòng A: hiệu ứng")]
    [Tooltip("Lớp khí vàng phủ phòng khi khí độc lọt vào")]
    public SpriteRenderer gasRoom;
    public float gasMaxAlpha = 0.42f;
    [Tooltip("Ảnh phủ lên nền để đổi trạng thái vợ (bật/tắt)")]
    public SpriteRenderer wifeHealthy;
    public SpriteRenderer wifeDead;
    public SpriteRenderer bloodWrist;
    public SpriteRenderer bloodPuddle;
    [Tooltip("Mũi kim truyền nước: ẩn cho tới khi bung ra khỏi tay vợ")]
    public Man2Pickup needlePickup;
    public Transform needleStart;
    public Transform needleLand;
    [Header("Vợ cựa quậy / kim rời tay: đổi ảnh nền phòng A (tuỳ chọn, thiếu ảnh thì bỏ qua bước đó)")]
    public SpriteRenderer bgA;
    [Tooltip("Ảnh nền lúc vợ ho, giật tay (kim còn dính tay, ống truyền căng)")]
    public Sprite bgCough;
    [Tooltip("Ảnh nền sau khi kim rời tay: ống truyền nước buông thõng khỏi tay vợ")]
    public Sprite bgNeedleOut;
    [Tooltip("Ảnh phủ CHỈ vùng vợ ở tư thế quằn quại (vo_quan, mép mềm): chớp bật/tắt trên nền nghỉ để vợ cử động, cả phòng đứng yên")]
    public SpriteRenderer wifeJitter;
    private Sprite bgOriginal;                                    // nền gốc: tay vợ còn gắn ống truyền nước (quay lại sau khi cắm kim)

    [Header("Chuyển màn / hiệu ứng toàn màn")]
    public Image whiteOverlay;
    public string nextSceneName = "Man_3";

    // ---------------------------------------------------------------- lời thoại (phụ đề)
    private const string WifeLine1 = "Vợ: \"Khi mù tạt lan ra khắp không khí... con bé đã không qua khỏi.\"";
    private const string WifeLineIdle = "Vợ thở rất yếu, ánh mắt nhìn về phía chiếc gấu bông.";
    private const string TeddyLine = "Người bạn nhỏ của con bé, nó đã bị rách.";
    private const string GasLine = "Kính cửa sổ nứt... khí độc đang tràn vào phòng!";
    private const string StirLine = "Vợ ho dữ dội, cựa quậy... mũi kim truyền nước bung ra khỏi tay cô ấy!";
    private const string TearLine = "Có thể dùng bông để bịt khe nứt.";
    private const string PlugLine = "Khí độc đã ngừng tràn vào phòng.";
    private const string HealedLine = "Vợ: \"Trong chiếc hòm có mật khẩu 1-1-1-1. Có tờ báo và một mật thư được mã hóa. Hãy đọc nó đi.\"";

    // ---------------------------------------------------------------- trạng thái
    public bool WifeTalked { get; private set; }
    public bool TeddyOpened { get; private set; }
    public bool TeddyTorn { get; private set; }
    public bool GasStarted { get; private set; }
    public bool NeedleDropped { get; private set; }
    public bool WindowPlugged { get; private set; }
    public bool WifeHealed { get; private set; }
    public bool GasActive { get { return GasStarted && !WindowPlugged; } }

    protected bool busy;

    private void Awake()
    {
#if UNITY_EDITOR
        // ảnh tuỳ chọn có thể thiếu trong scene nếu dựng trước khi có ảnh: tự nạp trong Editor để khỏi phải dựng lại
        if (bgCough == null) bgCough = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/man_2/phong_a/nen_phong_a_ho.png");
        if (bgNeedleOut == null) bgNeedleOut = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/man_2/phong_a/nen_phong_a_kim_roi.png");
#endif
        if (bgA != null) bgOriginal = bgA.sprite;
        if (wifeHealthy != null) wifeHealthy.gameObject.SetActive(false);
        if (wifeDead != null) wifeDead.gameObject.SetActive(false);
        if (wifeJitter != null) wifeJitter.gameObject.SetActive(false);
        if (bloodWrist != null) bloodWrist.gameObject.SetActive(false);
        if (bloodPuddle != null) bloodPuddle.gameObject.SetActive(false);
        if (bloodDrip != null) bloodDrip.gameObject.SetActive(false);
        if (needlePickup != null) needlePickup.gameObject.SetActive(false);
        if (gasRoom != null) { var c = gasRoom.color; c.a = 0f; gasRoom.color = c; }
        if (whiteOverlay != null) { var c = whiteOverlay.color; c.a = 0f; whiteOverlay.color = c; whiteOverlay.raycastTarget = false; }
        if (string.IsNullOrEmpty(nextSceneName)) nextSceneName = "Man_3";
        InitPhase2();
        InitPhase3();
    }

    private void Update()
    {
        if (gasRoom != null)
        {
            float target = GasActive ? gasMaxAlpha + 0.06f * Mathf.Sin(Time.time * 1.8f) : 0f;
            var c = gasRoom.color;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 0.12f);
            gasRoom.color = c;
        }
        UpdatePhase2();
        UpdatePhase3();
    }

    // ================================================================ BẤM VÀO CÁC BỘ PHẬN TRONG PHÒNG
    public void OnSpot(Spot spot)
    {
        if (busy) return;
        switch (spot)
        {
            case Spot.Wife: ClickWife(); break;
            case Spot.WifeArm: ClickWifeArm(); break;
            case Spot.Window: ClickWindow(); break;
            case Spot.Teddy: ClickTeddy(); break;
            case Spot.Puddle: ClickPuddle(); break;
            case Spot.Chest: ClickChest(); break;
            case Spot.Drawer: ClickDrawer(); break;
            case Spot.Machine: ClickMachine(); break;
            case Spot.ValveA: ClickValve(0); break;
            case Spot.ValveB: ClickValve(1); break;
            case Spot.ValveC: ClickValve(2); break;
            case Spot.PipeA: ClickPipe(0); break;
            case Spot.PipeB: ClickPipe(1); break;
            case Spot.PipeC: ClickPipe(2); break;
            case Spot.Plate: ClickPlate(); break;
        }
    }

    public void OnPickup(Man2Pickup p)
    {
        var inv = InventoryManager.Instance;
        if (inv == null) return;
        if (!inv.AddItem(p.itemIcon, p.itemID)) { Man2Ui.Say("Túi đồ đã đầy.", 3f); return; }
        p.gameObject.SetActive(false);
        if (!string.IsNullOrEmpty(p.pickLine)) Man2Ui.Say(p.pickLine, 5f);
        TriggerGas(2.2f);                                             // đầu màn: nhặt BẤT KỲ đồ nào lần đầu là khí độc lọt vào luôn
    }

    // ================================================================ PHASE 1
    private void ClickWife()
    {
        if (WifeDead) return;
        if (WifeBleeding) return;
        if (WifeHealed) { Man2Ui.Say(HealedLine, 9f); return; }                  // luôn nhắc lại mật khẩu 1-1-1-1 để người chơi không bỏ lỡ
        if (!WifeTalked) { WifeTalked = true; Man2Ui.Say(WifeLine1, 6f); return; }
        Man2Ui.Say(WifeLineIdle, 4f);
    }

    private void ClickWifeArm()
    {
        if (WifeDead) return;
        if (WifeBleeding) { if (!WoundBandaged) OpenGauze(); return; }
        if (WifeHealed) { Man2Ui.Say("Cô ấy đã tỉnh táo hơn. Tay cô ấy đang ấm dần.", 4f); return; }
        if (!WindowPlugged)
        {
            Man2Ui.Say(GasStarted ? "Khí độc vẫn đang tràn vào. Phải bịt khe nứt trước!" : "Cánh tay cô ấy chi chít sẹo kim tiêm.", 4.5f);
            return;
        }
        if (!NeedleDropped) { Man2Ui.Say("Cô ấy cần được truyền nước, nhưng kim đâu rồi?", 4f); return; }
        if (veinPanel != null) veinPanel.Open();                    // mở màn zoom không cần cầm dao; dao dùng bên trong để rạch da và cắt mạch
    }

    private void ClickWindow()
    {
        if (windowPanel != null) windowPanel.Open();
    }

    private void ClickTeddy()
    {
        if (teddyPanel != null) teddyPanel.Open();
    }

    // ---- gấu bông -> khí độc -> kim bung ra
    public void OnTeddyOpened()
    {
        if (TeddyOpened) return;
        TeddyOpened = true;
        Man2Ui.Say(TeddyLine, 6f);
        TriggerGas(6.5f);                                             // (nếu chưa nhặt gì thì xem gấu cũng làm khí độc lọt vào)
    }

    private bool gasTriggered;

    /// <summary>Bắt đầu chuỗi khí độc lọt vào -> vợ ho -> kim bung ra (chỉ một lần).</summary>
    private void TriggerGas(float delay)
    {
        if (gasTriggered) return;
        gasTriggered = true;
        StartCoroutine(GasSequence(delay));
    }

    private IEnumerator GasSequence(float delay)
    {
        yield return new WaitForSeconds(delay);
        GasStarted = true;
        Man2Ui.Sfx("m2_khi_xi");
        Man2Ui.Say(GasLine, 4.5f);
        yield return new WaitForSeconds(5f);
        yield return PopNeedle();
    }

    private IEnumerator PopNeedle()
    {
        Man2Ui.Sfx("m2_tim_dap");
        // vợ ho, giật tay (ảnh ho nếu có) rồi kim bật khỏi tay (ảnh ống truyền buông thõng nếu có)
        StartCoroutine(ShakeCamera(1.1f, 0.1f));
        yield return CrossfadeBg(bgCough, 0.3f);                      // hòa trộn mượt sang ảnh vợ ho (không đổi cứng, tránh giật)
        yield return new WaitForSeconds(0.8f);
        Man2Ui.Sfx("m2_tim_dap");
        StartCoroutine(CrossfadeBg(bgNeedleOut, 0.35f));              // kim bật khỏi tay: ống truyền buông thõng
        if (needlePickup != null && needleStart != null && needleLand != null)
        {
            var t = needlePickup.transform;
            var col = needlePickup.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            t.position = needleStart.position;
            needlePickup.gameObject.SetActive(true);
            Vector3 a = needleStart.position, b = needleLand.position;
            for (float e = 0f; e < 0.8f; e += Time.deltaTime)
            {
                float k = e / 0.8f;
                var p = Vector3.Lerp(a, b, k);
                p.y = Mathf.Lerp(a.y, b.y, k * k) + Mathf.Sin(k * Mathf.PI) * 0.6f;
                t.position = p;
                t.rotation = Quaternion.Euler(0f, 0f, -200f * k);
                yield return null;
            }
            t.position = b;
            Man2Ui.Sfx("cham_kim_loai|ui_click");
            t.rotation = Quaternion.Euler(0f, 0f, -12f);
            if (col != null) col.enabled = true;
        }
        NeedleDropped = true;
        StartCoroutine(WritheRoutine());                              // vợ quằn quại cho tới khi cắm kim
    }

    /// <summary>Từ lúc kim rơi tới lúc cắm kim xong (WifeHealed): vợ liên tục cựa quậy, quằn quại. CHỈ vợ cử động: ảnh phủ vùng vợ ở tư thế quằn quại
    /// (vo_quan, mép mềm, đã căn chỉnh khớp nền) chớp bật/tắt trên nền nghỉ; nền và cả phòng đứng yên, không xê dịch gì.</summary>
    private IEnumerator WritheRoutine()
    {
        Transform jt = wifeJitter != null ? wifeJitter.transform : null;
        if (jt == null) yield break;
        Vector3 home = jt.localPosition;
        var white = Color.white; var clear = new Color(1f, 1f, 1f, 0f);
        wifeJitter.gameObject.SetActive(true);
        wifeJitter.color = clear;
        bool on = false; float nextFlip = 0f, nextSound = 0f;
        while (!WifeHealed)
        {
            if (Time.time >= nextFlip)
            {
                on = !on;
                nextFlip = Time.time + (on ? Random.Range(0.22f, 0.45f) : Random.Range(0.15f, 0.35f));
                wifeJitter.color = on ? white : clear;                       // KHÔNG xê dịch/xoay ảnh phủ: làm vậy sẽ kéo cả nền trong vùng phủ lệch theo
                if (on)
                {
                    StartCoroutine(ShakeCamera(0.18f, 0.04f));
                    if (Time.time >= nextSound) { nextSound = Time.time + 1.8f; Man2Ui.Sfx("m2_tim_dap", 0.5f); }
                }
            }
            yield return null;
        }
        jt.localPosition = home; jt.localRotation = Quaternion.identity;
        wifeJitter.color = clear;
        wifeJitter.gameObject.SetActive(false);
    }

    private SpriteRenderer bgFade;

    /// <summary>Hòa trộn ảnh nền phòng A sang ảnh khác trong secs giây (thay cho đổi cứng gây giật).</summary>
    private IEnumerator CrossfadeBg(Sprite next, float secs)
    {
        if (bgA == null || next == null || bgA.sprite == next) yield break;
        if (bgFade == null)
        {
            var go = new GameObject("bg_hoa_tron");
            go.transform.SetParent(bgA.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.01f);          // gần camera hơn nền một chút để vẽ sau cùng thứ tự
            bgFade = go.AddComponent<SpriteRenderer>();
            bgFade.sortingLayerID = bgA.sortingLayerID;
            bgFade.sortingOrder = bgA.sortingOrder;
        }
        bgFade.sprite = next;
        bgFade.color = new Color(1f, 1f, 1f, 0f);
        for (float t = 0f; t < secs; t += Time.deltaTime)
        {
            bgFade.color = new Color(1f, 1f, 1f, t / secs);
            yield return null;
        }
        bgA.sprite = next;
        bgFade.sprite = null;
    }

    /// <summary>TeddyPanel gọi khi người chơi bấm vết rách. Trả true nếu lấy được bông.</summary>
    public bool TryTearTeddy()
    {
        if (TeddyTorn) return false;
        if (!GasStarted) return false;
        var inv = InventoryManager.Instance;
        if (inv == null || !inv.AddItem(cottonIcon, cottonID)) { Man2Ui.Say("Túi đồ đã đầy.", 3f); return false; }
        TeddyTorn = true;
        Man2Ui.Sfx("cham_giay");
        Man2Ui.Say(TearLine, 5f);
        return true;
    }

    /// <summary>WindowPanel gọi khi người chơi bấm vết nứt.</summary>
    public void OnWindowCrackClicked()
    {
        if (WindowPlugged) return;
        if (Man2Ui.Holding(cottonID))
        {
            Man2Ui.ConsumeHeld();
            WindowPlugged = true;
            Man2Ui.Sfx("cham_giay");
            if (windowPanel != null) windowPanel.ShowPlug();
            return;
        }
        if (GasStarted) Man2Ui.Say("Khí độc lọt qua khe nứt. Cần thứ gì đó mềm để nhét vào.", 4.5f);
    }

    /// <summary>VeinPanel gọi khi đã cắm kim vào mạch máu sống.</summary>
    public void OnWifeHealed()
    {
        if (WifeHealed) return;
        WifeHealed = true;
        MarkProgress(2);
        if (bgOriginal != null) StartCoroutine(CrossfadeBg(bgOriginal, 0.5f));  // kim truyền nước gắn lại vào tay vợ (nền gốc), hòa trộn mượt
        if (wifeHealthy != null) wifeHealthy.gameObject.SetActive(true);
        Man2Ui.Sfx("m2_thanh_cong|ui_click");
        Man2Ui.Say(HealedLine, 9f);
    }

    // ================================================================ TIỆN ÍCH
    private IEnumerator ShakeCamera(float seconds, float amount)
    {
        var cam = Camera.main;
        if (cam == null) yield break;
        Vector3 home = cam.transform.position;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = 1f - t / seconds;
            cam.transform.position = home + new Vector3(Mathf.Sin(t * 60f), Mathf.Cos(t * 53f), 0f) * amount * k;
            yield return null;
        }
        cam.transform.position = home;
    }

    protected IEnumerator FadeWhite(float to, float seconds)
    {
        if (whiteOverlay == null) yield break;
        whiteOverlay.raycastTarget = to > 0.01f;
        float from = whiteOverlay.color.a;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            var c = whiteOverlay.color; c.a = Mathf.Lerp(from, to, t / seconds); whiteOverlay.color = c;
            yield return null;
        }
        var cc = whiteOverlay.color; cc.a = to; whiteOverlay.color = cc;
        whiteOverlay.raycastTarget = to > 0.01f;
    }

    private void LoadNext()
    {
        UnlockNextLevel();
        if (GameManager.Instance != null) GameManager.Instance.LoadLevel(nextSceneName);
        else SceneManager.LoadScene(nextSceneName);
    }

    // ---- móc cho Phase 2 / 3 (cài đặt ở các file partial)
    partial void InitPhase2();
    partial void InitPhase3();
    partial void UpdatePhase2();
    partial void UpdatePhase3();
    partial void ClickChest();
    partial void ClickDrawer();
    partial void ClickPuddle();
    partial void ClickMachine();
    partial void ClickValve(int index);
    partial void ClickPipe(int index);
    partial void ClickPlate();
    partial void OpenGauze();
    public bool WifeBleeding { get; protected set; }
    public bool WifeDead { get; protected set; }
}
