#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 1 > Build Phong Trai (Phase 2)
/// Dựng phòng bên trái (cỗ máy thời gian, kén bướm, hiến máu, dầu đen, Sudoku) vào object "room_left" của scene đang mở,
/// cùng các panel UI (cánh tay, Sudoku, cánh tay giơ lên, lớp trắng chuyển cảnh) trong Canvas. Xem docs/Man1_BangDieuTra_ThietKe.md.
/// Chạy lại được nhiều lần (xóa bản cũ rồi dựng lại). Cần chạy trước: python tools/gen_phase2_assets.py (đã chạy sẵn).
/// Toạ độ đặt vật trong phòng tính theo ảnh nền man_trai.png (2752x1536 px, tâm ảnh = 1376,768; 100 px = 1 đơn vị).
/// </summary>
public static class BuildLeftRoom
{
    private const string PT = "Assets/Sprites/man_1/phong_trai/";
    private const string M1 = "Assets/Sprites/man_1/";
    private const float ImgW = 2752f, ImgH = 1536f;

    private static readonly string[] SpriteNames =
    {
        "man_trai", "ken_1_kin", "ken_2_nut", "ken_3_buom", "ken_4_roi", "canh_tay_gio", "canh_tay_zoom", "canh_tay_mach", "ban_dieu_kien",
        "dao_mo", "binh_rong", "binh_mau", "binh_dau_den", "dau_den_day", "dau_den_ong", "fx_giot", "mau_vung",
        "btn_kich_hoat", "hotspot_rect", "hotspot_circle", "phong_trai_toi",
    };

    // ---- bố trí trong phòng (px của man_trai.png) ----
    private static readonly Vector2 TablePoint = new Vector2(772f, 1118f);      // mặt bàn nhỏ bên trái: chân giá sắt của kén chạm đây
    private const float CocoonScale = 0.62f;
    private static readonly Vector2 FunnelMouth = new Vector2(1348f, 322f);       // miệng phễu trên bình thủy tinh
    private static readonly Vector2 FunnelSpout = new Vector2(1348f, 478f);       // đáy phễu nhỏ xuống bình
    private static readonly Vector2 TankBottom = new Vector2(1341f, 1000f);       // đáy lòng bình thủy tinh
    private static readonly Vector2 Socket = new Vector2(1760f, 823f);            // ổ cắm tròn cho Lõi Năng Lượng
    private static readonly Vector2 Console = new Vector2(1757f, 1200f);          // bảng điều khiển có màn hình + nút đỏ

    // các vùng bấm + vật nhặt bị khóa khi phòng còn tối (chưa lắp Lõi); LeftRoomManager.lockedUntilPower
    private static readonly System.Collections.Generic.List<Collider2D> locked = new System.Collections.Generic.List<Collider2D>();

    private static Vector3 P(float x, float y, float z = 0f) { return new Vector3((x - 1376f) / 100f, (768f - y) / 100f, z); }
    private static Vector3 P(Vector2 v, float z = 0f) { return P(v.x, v.y, z); }

    [MenuItem("Chronos/Man 1/Build Phong Trai (Phase 2)")]
    public static void Build()
    {
        ImportSprites();

        GameObject roomLeft = FindInScene("room_left");
        Canvas canvas = FindCanvas();
        if (roomLeft == null || canvas == null)
        {
            string msg = "Không thấy 'room_left' hoặc Canvas trong scene đang mở. Hãy mở scene có 3 phòng (Man_1_Chem hoặc Man_1) rồi chạy lại.";
            if (Application.isBatchMode) Debug.LogError("[BuildLeftRoom] " + msg);
            else EditorUtility.DisplayDialog("Thiếu đối tượng", msg, "OK");
            return;
        }

        // sao lưu scene trước khi xóa/dựng lại phòng trái (SceneBackups/<tên scene>/)
        string scenePath = EditorSceneManager.GetActiveScene().path;
        if (!string.IsNullOrEmpty(scenePath)) SceneLayoutKeeper.Backup(scenePath, "truoc_build_phong_trai");

        foreach (string n in new[] { "phong_trai_bg", "ArmZoom_Panel", "Sudoku_Panel", "RaisedArm", "TimeTravel_Overlay" }) DestroyAll(n);

        // ---------- nền phòng trái: giống phòng chính (không phóng, thấy trọn sàn nhà vì dao mổ/lọ nằm trên sàn) ----------
        // Muốn cận hơn như phòng phải: đổi thành localPosition (-1.23, -0.386, 0) + localScale 1.2 (nhưng khi đó phần sàn bị cắt, phải dời vật nhặt lên).
        GameObject bg = new GameObject("phong_trai_bg");
        bg.transform.SetParent(roomLeft.transform, false);
        bg.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        bg.transform.localScale = Vector3.one;
        var bgr = bg.AddComponent<SpriteRenderer>();
        bgr.sprite = Spr("man_trai");
        bgr.sortingOrder = 0;

        GameObject root = new GameObject("phase2");
        root.transform.SetParent(bg.transform, false);
        var mgr = root.AddComponent<LeftRoomManager>();
        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        mgr.sfxSource = audio;
        mgr.dropSprite = Spr("fx_giot");
        mgr.emptyFlaskSprite = Spr("binh_rong");
        mgr.oilFlaskSprite = Spr("binh_dau_den");
        mgr.nextSceneName = "Man_1_1914";                        // Phase 3: dựng bằng menu "Chronos/Man 1/Build Man 1914 (Phase 3)"

        locked.Clear();
        BuildCocoon(bg.transform, root.transform, mgr);
        BuildMachine(bg.transform, root.transform, mgr);
        BuildPickups(bg.transform);
        locked.Add(mgr.cocoonCollider);

        // lớp tối phủ cả phòng, chỉ chừa lỗ sáng quanh ổ cắm Lõi; mờ dần khi lắp Lõi (LeftRoomManager.LightsOnRoutine)
        var dark = new GameObject("phong_trai_toi");
        dark.transform.SetParent(bg.transform, false);
        dark.transform.localPosition = Vector3.zero;
        var dsr = dark.AddComponent<SpriteRenderer>();
        dsr.sprite = Spr("phong_trai_toi");
        dsr.sortingOrder = 6;                                    // PHẢI < 10: Canvas của scene là Screen Space - Camera, Sorting Order 10; sprite có thứ tự >= 10 sẽ đè lên mọi panel UI
        mgr.darkness = dsr;
        mgr.lockedUntilPower = locked.ToArray();

        // ---------- UI ----------
        Transform cv = canvas.rootCanvas.transform;
        GameObject arm = BuildRaisedArm(cv, mgr);
        GameObject armPanel = BuildArmPanel(cv, mgr);
        GameObject sudokuPanel = BuildSudokuPanel(cv, mgr);
        GameObject white = NewUI("TimeTravel_Overlay", cv);
        Stretch(white);
        var wimg = white.AddComponent<Image>();
        wimg.color = new Color(1f, 1f, 1f, 0f);
        wimg.raycastTarget = false;
        mgr.whiteOverlay = wimg;
        EnsureSubtitle(cv);

        // thứ tự: nằm dưới thanh túi đồ ("inventory bar"); lớp trắng chuyển cảnh nằm trên cùng
        GameObject bar = FindInScene("inventory bar");
        int idx = bar != null ? bar.transform.GetSiblingIndex() : cv.childCount;
        foreach (GameObject g in new[] { arm, armPanel, sudokuPanel }) g.transform.SetSiblingIndex(idx++);
        white.transform.SetAsLastSibling();

        arm.SetActive(false);
        armPanel.SetActive(false);
        sudokuPanel.SetActive(false);

        EditorUtility.SetDirty(roomLeft);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[BuildLeftRoom] Xong. Lưu scene (Ctrl+S) rồi Play thử. Sang phòng trái bằng mũi tên.");
    }

    // =====================================================================  KÉN BƯỚM + SỢI TƠ
    private static void BuildCocoon(Transform bg, Transform root, LeftRoomManager mgr)
    {
        float cx = TablePoint.x + (Phase2Layout.CocoonW * 0.5f - Phase2Layout.AnchorX) * CocoonScale;
        float cy = TablePoint.y + (Phase2Layout.CocoonH * 0.5f - Phase2Layout.AnchorY) * CocoonScale;
        GameObject k = new GameObject("ken_buom");
        k.transform.SetParent(bg, false);
        k.transform.localPosition = P(cx, cy);
        k.transform.localScale = Vector3.one * CocoonScale;
        var sr = k.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("ken_1_kin");
        sr.sortingOrder = 2;
        var poly = k.AddComponent<PolygonCollider2D>();                   // vùng bấm bám theo hình kén (trạng thái kín)
        var hs = k.AddComponent<LeftRoomHotspot>(); hs.manager = mgr; hs.spot = LeftRoomManager.Spot.Cocoon;
        k.AddComponent<ItemHoverGlow>();

        GameObject fade = new GameObject("ken_fade");
        fade.transform.SetParent(k.transform, false);
        var fsr = fade.AddComponent<SpriteRenderer>();
        fsr.sprite = Spr("ken_2_nut");
        fsr.sortingOrder = 3;
        fsr.color = new Color(1f, 1f, 1f, 0f);

        mgr.cocoon = sr;
        mgr.cocoonFade = fsr;
        mgr.cocoonCollider = poly;
        mgr.cocoonSprites = new[] { Spr("ken_1_kin"), Spr("ken_2_nut"), Spr("ken_3_buom"), Spr("ken_4_roi") };

        // điểm tưới máu (thân kén, ngay dưới nút thắt phía trên), chỗ dầu đen rỉ ra từ thân bướm, và mặt bàn nơi giọt dầu rơi xuống
        mgr.cocoonPour = NewPoint(root, "cocoon_pour", new Vector2(TablePoint.x, TablePoint.y + (215f - Phase2Layout.AnchorY) * CocoonScale));
        mgr.oilLeak = NewPoint(root, "oil_leak", new Vector2(TablePoint.x + 8f, TablePoint.y + (797f - Phase2Layout.AnchorY) * CocoonScale));
        mgr.oilLand = NewPoint(root, "oil_land", new Vector2(TablePoint.x + 8f, TablePoint.y - 14f));
        mgr.funnelMouth = NewPoint(root, "funnel_mouth", FunnelMouth);
        mgr.funnelSpout = NewPoint(root, "funnel_spout", FunnelSpout);
    }

    // =====================================================================  CỖ MÁY: phễu, bình dầu, ống, ổ cắm, bảng điều khiển
    private static void BuildMachine(Transform bg, Transform root, LeftRoomManager mgr)
    {
        // dầu đen trong bình thủy tinh: gốc ở đáy bình, scale Y từ 0 tới oilMaxScale (15% bình)
        mgr.oilRoot = MakeLiquid(root, "dau_den_binh", "dau_den_day", TankBottom, 465f, 1);

        // Lõi cắm trong ổ + quầng sáng đỏ (ẩn cho tới khi lắp Lõi)
        var glow = new GameObject("o_cam_sang");
        glow.transform.SetParent(bg, false);
        glow.transform.localPosition = P(Socket, 0.01f);
        glow.transform.localScale = Vector3.one * 0.9f;
        var gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = SprM1("bdt_loi_glow");
        gsr.sortingOrder = 7;                                    // trên lớp tối (order 6) để thấy quầng đỏ trong bóng tối, nhưng vẫn dưới Canvas (order 10)
        gsr.color = new Color(1f, 1f, 1f, 0.3f);
        mgr.socketGlow = gsr;

        var core = new GameObject("loi_trong_o_cam");
        core.transform.SetParent(bg, false);
        core.transform.localPosition = P(Socket, -0.01f);
        core.transform.localScale = Vector3.one * 0.72f;
        var csr = core.AddComponent<SpriteRenderer>();
        csr.sprite = SprM1("loi_nang_luong");
        csr.sortingOrder = 8;                                    // dưới Canvas (order 10), kể cả lớp sáng khi rê chuột (+1 = 9)
        mgr.coreInSocket = csr;

        // vùng bấm trên các bộ phận của máy (hình trong suốt đè lên ảnh nền; có ItemHoverGlow nhạt khi rê chuột)
        locked.Add(Hotspot(bg, mgr, LeftRoomManager.Spot.Funnel, "bam_phieu", new Vector2(1350f, 390f), new Vector2(230f, 190f), false));
        Hotspot(bg, mgr, LeftRoomManager.Spot.CoreSocket, "bam_o_cam_loi", Socket, new Vector2(290f, 290f), true);     // ổ cắm KHÔNG bị khóa
        // bảng điều khiển KHÔNG bị khóa cứng: LeftRoomManager tự kiểm tra (đã lắp Lõi + đã đổ dầu) và ghi log lý do nếu chưa mở được
        Hotspot(bg, mgr, LeftRoomManager.Spot.Console, "bam_bang_dieu_khien", Console, new Vector2(400f, 215f), false);
    }

    private static Transform MakeLiquid(Transform parent, string name, string spriteName, Vector2 bottomPx, float heightPx, int order)
    {
        var rootGo = new GameObject(name);
        rootGo.transform.SetParent(parent.parent != null ? parent.parent : parent, false);   // con của nền để scale cùng nền
        rootGo.transform.localPosition = P(bottomPx);
        var s = new GameObject("chat_long");
        s.transform.SetParent(rootGo.transform, false);
        s.transform.localPosition = new Vector3(0f, heightPx * 0.5f / 100f, 0f);              // gốc ở đáy: nâng nửa chiều cao
        var sr = s.AddComponent<SpriteRenderer>();
        sr.sprite = Spr(spriteName);
        sr.sortingOrder = order;
        sr.color = new Color(1f, 1f, 1f, 0.95f);
        return rootGo.transform;
    }

    private static Transform NewPoint(Transform parent, string name, Vector2 px)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent.parent != null ? parent.parent : parent, false);
        g.transform.localPosition = P(px);
        return g.transform;
    }

    private static Collider2D Hotspot(Transform bg, LeftRoomManager mgr, LeftRoomManager.Spot spot, string name, Vector2 centerPx, Vector2 sizePx, bool circle)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bg, false);
        go.transform.localPosition = P(centerPx);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr(circle ? "hotspot_circle" : "hotspot_rect");
        sr.color = new Color(1f, 1f, 1f, 0f);                    // tàng hình; ItemHoverGlow tự vẽ lớp sáng khi rê chuột
        sr.sortingOrder = 5;
        go.transform.localScale = circle ? new Vector3(sizePx.x / 128f, sizePx.x / 128f, 1f) : new Vector3(sizePx.x / 128f, sizePx.y / 128f, 1f);
        Collider2D col = circle ? (Collider2D)go.AddComponent<CircleCollider2D>() : go.AddComponent<BoxCollider2D>();
        var h = go.AddComponent<LeftRoomHotspot>(); h.manager = mgr; h.spot = spot;
        var glow = go.AddComponent<ItemHoverGlow>();
        glow.glowColor = new Color(1f, 1f, 1f, 0.2f);
        return col;
    }

    // =====================================================================  VẬT NHẶT ĐƯỢC TRÊN SÀN: dao mổ, lọ rỗng
    // Cả hai nằm trên sàn BÊN PHẢI (trước/cạnh cỗ máy): cánh tay giơ lên ở đáy màn hình bên trái sẽ không che mất.
    // Một chiếc lọ dùng cho cả máu lẫn dầu đen (đã bỏ ống thủy tinh).
    private static void BuildPickups(Transform bg)
    {
        locked.Add(MakePickup(bg, "nhat_dao_mo", "dao_mo", "dao_mo", new Vector2(2195f, 1482f), 1.0f));
        locked.Add(MakePickup(bg, "nhat_binh_rong", "binh_rong", "binh_rong", new Vector2(2420f, 1430f), 0.85f));
    }

    private static Collider2D MakePickup(Transform bg, string name, string itemId, string spriteName, Vector2 px, float scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bg, false);
        go.transform.localPosition = P(px);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr(spriteName);
        sr.sortingOrder = 2;
        var col = go.AddComponent<BoxCollider2D>();
        var pick = go.AddComponent<PickableItem>();
        pick.itemID = itemId;
        pick.itemIcon = Spr(spriteName);
        go.AddComponent<ItemHoverGlow>();
        return col;
    }

    // =====================================================================  UI: CÁNH TAY GIƠ LÊN
    private static GameObject BuildRaisedArm(Transform cv, LeftRoomManager mgr)
    {
        GameObject arm = NewUI("RaisedArm", cv);
        var rt = (RectTransform)arm.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        float h = 720f, w = h * Phase2Layout.ArmW / Phase2Layout.ArmH;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(-560f, 0f);
        var img = arm.AddComponent<Image>();
        img.sprite = Spr("canh_tay_gio");
        img.preserveAspect = true;
        var btn = arm.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(btn.onClick, mgr.OnArmClicked);
        arm.AddComponent<ItemHoverGlow>();
        mgr.raisedArm = rt;
        return arm;
    }

    // =====================================================================  UI: PANEL ZOOM CÁNH TAY (rạch mạch máu, hứng máu)
    private static GameObject BuildArmPanel(Transform cv, LeftRoomManager mgr)
    {
        GameObject panel = NewUI("ArmZoom_Panel", cv);
        Stretch(panel);
        var bg = panel.AddComponent<Image>();
        bg.sprite = Spr("canh_tay_zoom");
        var azp = panel.AddComponent<ArmZoomPanel>();
        azp.manager = mgr;
        azp.bloodFlaskSprite = Spr("binh_mau");
        var audio = panel.AddComponent<AudioSource>(); audio.playOnAwake = false; azp.sfxSource = audio;
        mgr.armZoom = azp;

        // vùng mạch máu: bbox trong ảnh 2752x1536
        Vector4 vein = new Vector4(Phase2Layout.VeinX0, Phase2Layout.VeinY0, Phase2Layout.VeinX1, Phase2Layout.VeinY1);

        GameObject fill = NewUI("BloodFill", panel.transform);
        AnchorBox(fill, vein);
        var fimg = fill.AddComponent<Image>();
        fimg.sprite = Spr("canh_tay_mach");
        fimg.color = new Color(0.72f, 0.09f, 0.11f, 1f);
        fimg.type = Image.Type.Filled;
        fimg.fillMethod = Image.FillMethod.Vertical;
        fimg.fillOrigin = (int)Image.OriginVertical.Top;
        fimg.fillAmount = 0f;
        fimg.raycastTarget = false;
        azp.bloodFill = fimg;

        GameObject veinGo = NewUI("VeinButton", panel.transform);
        AnchorBox(veinGo, vein);
        var vimg = veinGo.AddComponent<Image>();
        vimg.sprite = Spr("canh_tay_mach");
        vimg.color = new Color(1f, 1f, 1f, 0.004f);
        var vbtn = veinGo.AddComponent<Button>(); vbtn.transition = Selectable.Transition.None;
        veinGo.AddComponent<ItemHoverGlow>();
        azp.veinButton = vbtn;

        // vũng máu trên mặt bàn dưới đầu mút của mạch máu + vùng bấm hứng máu
        GameObject poolGo = NewUI("BloodPool", panel.transform);
        AnchorBox(poolGo, new Vector4(960f, 1000f, 1260f, 1095f));
        var pimg = poolGo.AddComponent<Image>();
        pimg.sprite = Spr("mau_vung");
        pimg.color = new Color(1f, 1f, 1f, 0f);
        pimg.raycastTarget = false;
        azp.pool = pimg;

        GameObject poolBtnGo = NewUI("PoolButton", panel.transform);
        AnchorBox(poolBtnGo, new Vector4(930f, 960f, 1290f, 1115f));
        var bimg = poolBtnGo.AddComponent<Image>();
        bimg.sprite = Spr("hotspot_rect");
        bimg.color = new Color(1f, 1f, 1f, 0.004f);
        var pbtn = poolBtnGo.AddComponent<Button>(); pbtn.transition = Selectable.Transition.None;
        var pglow = poolBtnGo.AddComponent<ItemHoverGlow>(); pglow.glowColor = new Color(1f, 1f, 1f, 0.16f);
        azp.poolButton = pbtn;

        // giọt máu rơi từ mép cánh tay xuống vũng
        azp.dripStart = PxPoint(panel.transform, "DripStart", new Vector2(1078f, 938f));
        azp.dripEnd = PxPoint(panel.transform, "DripEnd", new Vector2(1105f, 1040f));
        GameObject drop = NewUI("DropTemplate", panel.transform);
        var drt = (RectTransform)drop.transform;
        drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
        drt.sizeDelta = new Vector2(24f, 34f);
        var dimg = drop.AddComponent<Image>();
        dimg.sprite = Spr("fx_giot");
        dimg.raycastTarget = false;
        drop.SetActive(false);
        azp.dropTemplate = dimg;

        MakeCloseButton(panel.transform, panel);
        return panel;
    }

    // =====================================================================  UI: PANEL SUDOKU TRÊN MÀN HÌNH CỖ MÁY
    private static GameObject BuildSudokuPanel(Transform cv, LeftRoomManager mgr)
    {
        GameObject panel = NewUI("Sudoku_Panel", cv);
        Stretch(panel);
        var bg = panel.AddComponent<Image>();
        bg.sprite = Spr("ban_dieu_kien");
        var sp = panel.AddComponent<SudokuPanel>();
        sp.manager = mgr;
        mgr.sudokuPanel = sp;

        // vùng màn hình tối của ảnh nền (trong ảnh 2752x1536: x 511..2238, y 237..1084)
        GameObject screen = NewUI("Screen", panel.transform);
        AnchorBox(screen, new Vector4(511f, 237f, 2238f, 1084f));
        sp.screenArea = (RectTransform)screen.transform;

        // nút đỏ kích hoạt (hiện khi đã giải xong), nằm giữa phần đồng hồ phía dưới
        GameObject btn = NewUI("Btn_Activate", panel.transform);
        var brt = (RectTransform)btn.transform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, -318f);
        brt.sizeDelta = new Vector2(150f, 150f);
        var img = btn.AddComponent<Image>();
        img.sprite = Spr("btn_kich_hoat");
        var b = btn.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        btn.AddComponent<ItemHoverGlow>();
        btn.SetActive(false);
        sp.activateButton = b;

        MakeCloseButton(panel.transform, panel);
        return panel;
    }

    // =====================================================================  PHỤ ĐỀ (tạo nếu chưa có)
    internal static void EnsureSubtitle(Transform cv)
    {
        if (FindInScene("Subtitle") != null) return;
        GameObject sub = NewUI("Subtitle", cv);
        var srt = (RectTransform)sub.transform;
        srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, 70f);
        srt.sizeDelta = new Vector2(1500f, 120f);
        var bgImg = sub.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.6f);
        bgImg.raycastTarget = false;
        var group = sub.AddComponent<CanvasGroup>();
        group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
        GameObject textGO = NewUI("Text (TMP)", sub.transform);
        Stretch(textGO);
        ((RectTransform)textGO.transform).offsetMin = new Vector2(30f, 10f);
        ((RectTransform)textGO.transform).offsetMax = new Vector2(-30f, -10f);
        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 40;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.96f, 0.93f, 0.85f);
        tmp.raycastTarget = false;
        tmp.text = "";
        var s = sub.AddComponent<SubtitleUI>();
        s.text = tmp;
        s.group = group;
        sub.transform.SetAsLastSibling();
    }

    // =====================================================================  HELPERS
    internal static void MakeCloseButton(Transform parent, GameObject target)
    {
        GameObject btn = NewUI("btn_close", parent);
        var rt = (RectTransform)btn.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(30, -30);
        rt.sizeDelta = new Vector2(90, 90);
        var bg = btn.AddComponent<Image>(); bg.color = new Color(0.1f, 0.09f, 0.1f, 0.85f);
        btn.AddComponent<Button>();
        btn.AddComponent<PanelButton>().target = target;
        btn.AddComponent<ItemHoverGlow>();
        GameObject label = NewUI("Text (TMP)", btn.transform);
        Stretch(label);
        var t = label.AddComponent<TextMeshProUGUI>();
        t.text = "X"; t.fontSize = 48; t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.95f, 0.92f, 0.85f); t.raycastTarget = false;
    }

    /// <summary>Đặt một RectTransform phủ đúng vùng (x0,y0,x1,y1) trong ảnh 2752x1536 đã kéo giãn kín panel.</summary>
    private static void AnchorBox(GameObject go, Vector4 px)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(px.x / ImgW, 1f - px.w / ImgH);
        rt.anchorMax = new Vector2(px.z / ImgW, 1f - px.y / ImgH);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    /// <summary>Điểm (RectTransform, neo giữa) ứng với toạ độ px của ảnh 2752x1536 trên panel 1920x1080.</summary>
    private static RectTransform PxPoint(Transform parent, string name, Vector2 px)
    {
        var go = NewUI(name, parent);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2((px.x / ImgW - 0.5f) * 1920f, (0.5f - px.y / ImgH) * 1080f);
        rt.sizeDelta = new Vector2(10f, 10f);
        return rt;
    }

    internal static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    internal static void Stretch(GameObject go)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static Sprite Spr(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(PT + name + ".png");
        if (s == null) Debug.LogError("[BuildLeftRoom] Thiếu sprite: " + PT + name + ".png (chạy tools/gen_phase2_assets.py)");
        return s;
    }

    private static Sprite SprM1(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(M1 + name + ".png");
        if (s == null) Debug.LogError("[BuildLeftRoom] Thiếu sprite: " + M1 + name + ".png (chạy tools/gen_bang_dieu_tra_assets.py)");
        return s;
    }

    private static void ImportSprites()
    {
        foreach (string n in SpriteNames)
        {
            string path = PT + n + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { AssetDatabase.ImportAsset(path); ti = AssetImporter.GetAtPath(path) as TextureImporter; }
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }

    internal static Canvas FindCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas && c.gameObject.scene.IsValid()) return c;
        return null;
    }

    internal static GameObject FindInScene(string name)
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene == scene && go.name == name && !EditorUtility.IsPersistent(go)) return go;
        return null;
    }

    internal static void DestroyAll(string name)
    {
        var found = new System.Collections.Generic.List<GameObject>();
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene == scene && go.name == name && !EditorUtility.IsPersistent(go)) found.Add(go);
        foreach (var go in found) if (go != null) Object.DestroyImmediate(go);
    }
}
#endif
