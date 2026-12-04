#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 1 > Build Man 1914 (Phase 3)
/// Tạo (hoặc mở) scene Assets/Scenes/Man_1_1914.unity rồi dựng cảnh Sarajevo 1914: nền phố, 5 người trong đám đông, tên sát thủ,
/// đồng hồ + bánh răng rơi, đoàn xe thái tử, panel sửa đồng hồ (câu đố trượt bánh răng), hiệu ứng phát súng.
/// Scene dùng lại prefab core_system (Canvas, túi đồ, EventSystem, GameManager). Chạy lại được nhiều lần (xóa bản cũ rồi dựng lại).
/// Cần chạy trước: python tools/gen_man1914_assets.py rồi python tools/gen_man1914_arrest.py (đã chạy sẵn). Toạ độ đặt vật tính theo ảnh nền nen_1914.png 2752x1536 (tâm = 1376,768; 100 px = 1 đơn vị).
/// </summary>
public static class BuildMan1914
{
    private const string Dir = "Assets/Sprites/man_1/man_1914/";
    private const string HotDir = "Assets/Sprites/man_1/phong_trai/";
    private const string ScenePath = "Assets/Scenes/Man_1_1914.unity";
    private const string CorePrefab = "Assets/Prefabs/Core/core_system.prefab";

    // ---- bố trí trên nền (px của nen_1914_sach.png: nền đã lật, vỉa hè + tiệm bên TRÁI, đường chéo lên phía trên-trái, sông bên phải) ----
    // 5 người đứng ở KHOẢNG TRỐNG VỈA HÈ BÊN TRÁI (phía trước đám đông vẽ sẵn, dọc theo lề đường; lề đi qua ~(830,1000) -> (1520,1500)),
    // số 1 xa nhất (trên) -> số 5 gần màn hình nhất (dưới, sát lề đường). Quay mặt sang phải về phía đường (ảnh gốc, không lật)
    private static readonly Vector2[] RowSlotsPx = { new Vector2(640f, 1170f), new Vector2(805f, 1245f), new Vector2(970f, 1320f), new Vector2(1135f, 1395f), new Vector2(1300f, 1475f) };
    private const bool FaceLeft = false;
    private const float HorizonY = 730f;                                             // điểm tụ của đường: dùng tính tỉ lệ theo phối cảnh
    private const float PeopleScaleFactor = 1.15f;                                   // nhân vật ở gần camera hơn đám đông nền nên to hơn
    private static readonly Vector2 AssassinFeet = new Vector2(560f, 1500f);          // SAU hàng người (phía vỉa hè, xa đường hơn), ở khoảng trống dưới-trái; quay mặt sang phải về phía đường
    private const float AssassinScaleFactor = 0.85f;                                 // nhỏ hơn bản cũ (1.25)
    private static readonly Vector2 WatchLandPx = new Vector2(640f, 1495f);
    private static readonly Vector2 GearLandPx = new Vector2(600f, 1522f);
    private static readonly Vector2 CarStartPx = new Vector2(1050f, 860f);           // xe chạy TIẾN theo đường, đầu xe hướng 5 giờ
    private static readonly Vector2 CarNearPx = new Vector2(1600f, 1080f);
    private static readonly Vector2 CarExitPx = new Vector2(2350f, 1380f);
    // cảnh bắt giữ: 2 cảnh sát chạy vào từ mép TRÁI (A chạy phía sau hàng người, B chạy phía trước); chỗ dừng tự tính để tay chạm đúng người hắn
    private static readonly Vector2 CopAStartPx = new Vector2(-260f, 1250f);         // chạy vào từ mép TRÁI; A chạy phía sau, đứng bên phải hắn
    private static readonly Vector2 CopBStartPx = new Vector2(-260f, 1500f);         // B chạy phía trước, đứng bên trái hắn
    private static readonly Vector2 GripAPx = new Vector2(333f, 433f);                // trên ảnh sat_thu_bi_bat: bắp tay gần (A túm)
    private static readonly Vector2 GripBPx = new Vector2(44f, 516f);                 // khuỷu tay xa (B túm)

    private static float Persp(float y) { return Mathf.Clamp((y - HorizonY) / (1240f - HorizonY), 0.3f, 1.6f); }
    private static Vector2 RowPx(int m) { return RowSlotsPx[m]; }

    private static readonly int[] StartOccupant = { 1, 5, 3, 4, 2 };                     // 15342: cảnh sát, cao, hoa, bé, ô
    private static readonly int[] StartGearAt = { 2, 1, 4, 5, 0, 6, 7, 8, 3, 9 };         // trục -> bánh (khớp WatchRepairPanel)

    private static Vector3 P(float x, float y, float z = 0f) { return new Vector3((x - 1376f) / 100f, (768f - y) / 100f, z); }
    private static Vector3 P(Vector2 v, float z = 0f) { return P(v.x, v.y, z); }

    // vị trí/tỉ lệ đã kéo tay trong scene (theo tên đối tượng), để dựng lại không ghi đè bố cục của ND
    private struct Kept { public Vector3 pos; public Vector3 scale; }
    private static readonly Dictionary<string, Kept> kept = new Dictionary<string, Kept>();
    private static readonly string[] KeepNames =
        { "canh_sat", "co_gai_o", "phu_nu_hoa", "be_trai", "nguoi_cao", "sat_thu", "dong_ho_roi", "banh_rang_roi", "xe_diem_bat_dau", "xe_diem_gan", "xe_diem_ra", "canh_sat_a_vao", "canh_sat_b_vao" };

    [MenuItem("Chronos/Man 1/Build Man 1914 (Phase 3)")]
    public static void Build() { Build(true); }

    [MenuItem("Chronos/Man 1/Build Man 1914 - dat lai bo cuc mac dinh (Phase 3)")]
    public static void BuildDefaultLayout()
    {
        if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Đặt lại bố cục mặc định?",
                "Lệnh này XÓA mọi vị trí / kích thước / thông số bạn đã chỉnh tay trong Man_1_1914 và dựng lại theo mặc định.\n\n" +
                "(Scene hiện tại vẫn được sao lưu vào thư mục SceneBackups/Man_1_1914 ở gốc project.)\n\n" +
                "Nếu chỉ muốn cập nhật scene mà GIỮ bố cục, hãy dùng \"Build Man 1914 (Phase 3)\".",
                "Đặt lại mặc định", "Hủy"))
            return;
        Build(false);
    }

    /// <summary>Chỉ XẾP LẠI 5 người (dàn ở khoảng trống vỉa hè bên trái dọc lề đường, số 1 xa nhất -> số 5 gần màn hình nhất), tên sát thủ (sau hàng người, ngay sau người
    /// thứ 5) và chỗ đồng hồ/bánh răng rơi, trong scene Man_1_1914 đang có. Không dựng lại gì khác, mọi chỉnh tay khác giữ nguyên. Có sao lưu.</summary>
    [MenuItem("Chronos/Man 1/Man 1914 - Xep hang nguoi sat le duong")]
    public static void ArrangeCrowdAlongCurb()
    {
        if (!OpenOrCreateScene()) return;
        var mgr = Object.FindFirstObjectByType<Man1914Manager>(FindObjectsInactive.Include);
        if (mgr == null)
        {
            EditorUtility.DisplayDialog("Chưa có cảnh 1914", "Không thấy Man1914Manager trong " + ScenePath + ". Hãy bấm \"Build Man 1914 (Phase 3)\" trước.", "OK");
            return;
        }
        SceneLayoutKeeper.Backup(ScenePath, "truoc_xep_hang");
        mgr.faceLeft = FaceLeft;
        for (int s = 0; s < 5 && s < mgr.occupant.Length; s++)
        {
            var p = mgr.people[mgr.occupant[s]];
            if (p == null) continue;
            Vector3 pos = P(RowSlotsPx[s]);
            p.transform.position = pos;
            float ps = p.baseScale * mgr.personFactor * DepthAt(mgr, pos.y);
            p.transform.localScale = new Vector3(mgr.faceLeft ? -ps : ps, ps, 1f);
            p.GetComponent<SpriteRenderer>().sortingOrder = mgr.crowdSortingOrder;
            if (mgr.slots != null && s < mgr.slots.Length && mgr.slots[s] != null) mgr.slots[s].position = pos;
            EditorUtility.SetDirty(p.transform);
        }
        if (mgr.assassin != null)
        {
            Transform a = mgr.assassin.transform;
            a.position = P(AssassinFeet, 0.1f);
            mgr.assassinBaseScale = Man1914Layout.Scale_ngang * AssassinScaleFactor;
            float s = mgr.assassinBaseScale * mgr.personFactor * DepthAt(mgr, a.position.y);
            a.localScale = new Vector3(mgr.faceLeft ? -s : s, s, 1f);
            mgr.assassin.sortingOrder = mgr.crowdSortingOrder;
            EditorUtility.SetDirty(a);
        }
        if (mgr.copAStart != null) mgr.copAStart.position = P(CopAStartPx, 0.5f);
        if (mgr.copBStart != null) mgr.copBStart.position = P(CopBStartPx, 0.5f);
        if (mgr.watchWorld != null) { mgr.watchWorld.position = P(WatchLandPx, -0.1f); mgr.watchLand = mgr.watchWorld.position; }
        if (mgr.gearWorld != null) { mgr.gearWorld.position = P(GearLandPx, -0.1f); mgr.gearLand = mgr.gearWorld.position; }
        EditorUtility.SetDirty(mgr);
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BuildMan1914] Đã xếp 5 người ở khoảng trống vỉa hè bên trái, dọc lề đường (số 1 xa nhất, số 5 gần nhất), tên sát thủ (nhỏ hơn) sau hàng người; đã lưu " + ScenePath + ".");
    }

    private static float DepthAt(Man1914Manager mgr, float y)
    {
        return Mathf.Max(mgr.minDepthScale, (mgr.horizonY - y) / (mgr.horizonY - mgr.referenceY));
    }

    /// <summary>Các gốc có chỉnh tay cần giữ khi dựng lại (thế giới + UI của Phase 3).</summary>
    private static readonly string[] KeptRoots = { "man_1914_root", "Watch_Panel", "BubbleLayer", "Man1914_White" };

    private static List<GameObject> FindRoots()
    {
        var list = new List<GameObject>();
        foreach (string n in KeptRoots) { var g = BuildLeftRoom.FindInScene(n); if (g != null) list.Add(g); }
        return list;
    }

    private static void CaptureLayout()
    {
        kept.Clear();
        GameObject root = BuildLeftRoom.FindInScene("man_1914_root");
        if (root == null) return;
        foreach (string n in KeepNames)
        {
            Transform t = FindDeep(root.transform, n);
            if (t != null) kept[n] = new Kept { pos = t.position, scale = t.localScale };
        }
    }

    private static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    /// <summary>Nếu ND đã kéo đối tượng này trong scene thì giữ vị trí đó (và tỉ lệ nếu keepScale).</summary>
    private static void Keep(Transform t, bool keepScale = false)
    {
        Kept k;
        if (t == null || !kept.TryGetValue(t.name, out k)) return;
        t.position = k.pos;
        if (keepScale) t.localScale = k.scale;
    }

    private static void Build(bool keepLayout)
    {
        ImportAll();
        if (!OpenOrCreateScene()) return;

        Canvas canvas = EnsureCore(out Camera cam);
        if (canvas == null || cam == null)
        {
            EditorUtility.DisplayDialog("Thiếu core_system", "Không dựng được Canvas/Camera từ " + CorePrefab, "OK");
            return;
        }
        SceneLayoutKeeper.Backup(ScenePath, keepLayout ? "truoc_build" : "truoc_dat_lai");
        if (keepLayout) CaptureLayout(); else kept.Clear();
        SceneLayoutKeeper.Snapshot snap = keepLayout ? SceneLayoutKeeper.Capture(FindRoots()) : null;
        foreach (string n in new[] { "man_1914_root", "Watch_Panel", "Man1914_White", "BubbleLayer" }) BuildLeftRoom.DestroyAll(n);

        // ---------- thế giới ----------
        GameObject root = new GameObject("man_1914_root");
        var bgGo = new GameObject("nen_1914");
        bgGo.transform.SetParent(root.transform, false);
        var bgr = bgGo.AddComponent<SpriteRenderer>();
        bgr.sprite = Spr("nen_1914_sach");
        bgr.sortingOrder = 0;

        GameObject brain = new GameObject("phase3");
        brain.transform.SetParent(root.transform, false);
        var mgr = brain.AddComponent<Man1914Manager>();
        var audio = brain.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        mgr.sfxSource = audio;
        mgr.nextSceneName = "Man_2";

        // 5 ô đứng
        // ô LOGIC s = 0..4 = người thứ s+1 tính từ XA tới GẦN camera (m = s). Người thứ 5 (s = 4) ở gần nhất, ngoài cùng bên PHẢI; tên sát thủ đứng ngay sau người thứ 5; người cao phải tới ô này
        mgr.faceLeft = FaceLeft;
        mgr.slots = new Transform[5];
        mgr.personFactor = PeopleScaleFactor;
        mgr.horizonY = (768f - HorizonY) / 100f;
        mgr.referenceY = (768f - 1240f) / 100f;
        for (int s = 0; s < 5; s++)
        {
            int m = s;
            Vector2 px = RowPx(m);
            var slot = new GameObject("slot_" + s);
            slot.transform.SetParent(root.transform, false);
            slot.transform.position = P(px);
            mgr.slots[s] = slot.transform;
        }
        mgr.occupant = (int[])StartOccupant.Clone();
        mgr.people = new CrowdPerson[6];
        mgr.people[Man1914Manager.Police] = MakePerson(root.transform, mgr, "canh_sat", Man1914Manager.Police, Man1914Layout.Scale_cs);
        mgr.people[Man1914Manager.Umbrella] = MakePerson(root.transform, mgr, "co_gai_o", Man1914Manager.Umbrella, Man1914Layout.Scale_o);
        mgr.people[Man1914Manager.Flower] = MakePerson(root.transform, mgr, "phu_nu_hoa", Man1914Manager.Flower, Man1914Layout.Scale_hoa);
        mgr.people[Man1914Manager.Kid] = MakePerson(root.transform, mgr, "be_trai", Man1914Manager.Kid, Man1914Layout.Scale_be);
        mgr.people[Man1914Manager.Tall] = MakePerson(root.transform, mgr, "nguoi_cao", Man1914Manager.Tall, Man1914Layout.Scale_cao);
        // đặt 5 người vào ô mặc định, trừ khi ND đã kéo họ tới chỗ khác (Keep). Khi chạy, ô đứng = vị trí 5 người trong scene; tỉ lệ + thứ tự vẽ tự tính theo y (Man1914Manager.ApplyDepth)
        for (int s = 0; s < 5; s++)
        {
            var p = mgr.people[StartOccupant[s]];
            p.transform.position = mgr.slots[s].position;
            Keep(p.transform);
            float d = Mathf.Max(0.3f, (mgr.horizonY - p.transform.position.y) / (mgr.horizonY - mgr.referenceY));
            p.transform.localScale = new Vector3(FaceLeft ? -1f : 1f, 1f, 1f) * p.baseScale * PeopleScaleFactor * d;
            p.GetComponent<SpriteRenderer>().sortingOrder = 5;          // khi chạy, Man1914Manager xếp ai vẽ trước theo độ xa gần (z)
        }

        BuildAssassin(root.transform, mgr);
        BuildArrest(root.transform, mgr);
        BuildDroppedItems(root.transform, mgr);
        BuildCar(root.transform, mgr);

        var flash = new GameObject("no_sung");
        flash.transform.SetParent(root.transform, false);
        flash.transform.localScale = Vector3.one * 0.5f;
        var fsr = flash.AddComponent<SpriteRenderer>();
        fsr.sprite = Spr("fx_no_sung");
        fsr.sortingOrder = 7;
        mgr.muzzleFlash = fsr;

        // ---------- UI ----------
        Transform cv = canvas.rootCanvas.transform;
        GameObject panel = BuildWatchPanel(cv, mgr);
        GameObject white = BuildLeftRoom.NewUI("Man1914_White", cv);
        BuildLeftRoom.Stretch(white);
        var wimg = white.AddComponent<Image>();
        wimg.color = new Color(1f, 1f, 1f, 0f);
        wimg.raycastTarget = false;
        mgr.whiteOverlay = wimg;
        BuildLeftRoom.EnsureSubtitle(cv);
        GameObject bubbleLayer = BuildBubbles(cv, mgr);

        GameObject bar = BuildLeftRoom.FindInScene("inventory bar");
        int idx = bar != null ? bar.transform.GetSiblingIndex() : cv.childCount;
        panel.transform.SetSiblingIndex(idx);                       // nằm dưới thanh túi đồ
        bubbleLayer.transform.SetSiblingIndex(idx + 1);             // bóng thoại trên panel, vẫn dưới thanh túi đồ
        white.transform.SetAsLastSibling();
        GameObject sub = BuildLeftRoom.FindInScene("Subtitle");
        if (sub != null) sub.transform.SetAsLastSibling();
        panel.SetActive(false);

        // trả lại MỌI chỉnh tay (vị trí, kích thước, thông số trên script, âm thanh đã kéo vào) cho đối tượng cùng tên/cùng chỗ
        if (snap != null)
        {
            int n = SceneLayoutKeeper.Apply(snap, FindRoots());
            if (mgr.watchWorld != null) mgr.watchLand = mgr.watchWorld.position;
            if (mgr.gearWorld != null) mgr.gearLand = mgr.gearWorld.position;
            Debug.Log("[BuildMan1914] Giữ lại bố cục cũ cho " + n + " đối tượng.");
        }

        AddScenesToBuildSettings();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BuildMan1914] Xong và đã lưu " + ScenePath + ". Mở scene này rồi bấm Play. Bấm tên sát thủ (đứng ngay sau người thứ 5, đầu PHẢI/gần của hàng) để bắt đầu.");
    }

    // =====================================================================  THẾ GIỚI
    private static CrowdPerson MakePerson(Transform parent, Man1914Manager mgr, string spriteName, int who, float scale)
    {
        var go = new GameObject(spriteName);
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr(spriteName);
        sr.sortingOrder = 3;
        go.AddComponent<PolygonCollider2D>();
        var cp = go.AddComponent<CrowdPerson>();
        cp.manager = mgr;
        cp.who = who;
        cp.baseScale = scale;
        go.AddComponent<ItemHoverGlow>();
        return cp;
    }

    private static void BuildAssassin(Transform parent, Man1914Manager mgr)
    {
        var a = new GameObject("sat_thu");
        a.transform.SetParent(parent, false);
        a.transform.position = P(AssassinFeet, 0.1f);
        mgr.assassinBaseScale = Man1914Layout.Scale_ngang * AssassinScaleFactor;
        Keep(a.transform);
        float da = Mathf.Max(0.3f, (mgr.horizonY - a.transform.position.y) / (mgr.horizonY - mgr.referenceY));
        float s = mgr.assassinBaseScale * PeopleScaleFactor * da;       // khi chạy, Man1914Manager tự tính lại theo y
        a.transform.localScale = new Vector3(FaceLeft ? -s : s, s, 1f);   // quay mặt về phía đường nơi đoàn xe chạy tới
        var sr = a.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("sat_thu_ngang");
        sr.sortingOrder = 5;                                          // cùng lớp với hàng người; khi chạy Man1914Manager xếp ai vẽ trước theo độ xa gần
        var box = a.AddComponent<BoxCollider2D>();
        box.size = new Vector2(Man1914Layout.W_ngang * 0.55f / 100f, Man1914Layout.H_ngang / 100f);
        box.offset = new Vector2(0f, Man1914Layout.H_ngang / 200f);
        var hs = a.AddComponent<Man1914Hotspot>();
        hs.manager = mgr;
        hs.kind = Man1914Hotspot.Kind.Assassin;
        a.AddComponent<ItemHoverGlow>();

        var hand = new GameObject("hand_point");
        hand.transform.SetParent(a.transform, false);
        hand.transform.localPosition = new Vector3((Man1914Layout.HandX - Man1914Layout.Pivot_xem * Man1914Layout.W_xem) / 100f,
                                                   (Man1914Layout.H_xem - Man1914Layout.HandY) / 100f, 0f);
        var muzzle = new GameObject("dau_nong_sung");
        muzzle.transform.SetParent(a.transform, false);
        muzzle.transform.localPosition = new Vector3((Man1914Layout.MuzzleX - Man1914Layout.Pivot_ngam * Man1914Layout.W_ngam) / 100f,
                                                     (Man1914Layout.H_ngam - Man1914Layout.MuzzleY) / 100f, 0f);

        mgr.assassin = sr;
        mgr.poseIdle = Spr("sat_thu_ngang");
        mgr.poseWatch = Spr("sat_thu_xem");
        mgr.poseDraw = Spr("sat_thu_rut");
        mgr.poseAim = Spr("sat_thu_ngam");
        mgr.poseArrested = Spr("sat_thu_bi_bat");
        mgr.assassinGripA = AssassinPoint(a.transform, "diem_bi_tum_a", GripAPx);
        mgr.assassinGripB = AssassinPoint(a.transform, "diem_bi_tum_b", GripBPx);
        mgr.handPoint = hand.transform;
        mgr.muzzlePoint = muzzle.transform;
    }

    /// <summary>Điểm con của tên sát thủ, theo px trên ảnh sat_thu_bi_bat (cùng khung với sat_thu_ngang).</summary>
    private static Transform AssassinPoint(Transform assassin, string name, Vector2 px)
    {
        var go = new GameObject(name);
        go.transform.SetParent(assassin, false);
        go.transform.localPosition = new Vector3((px.x - Man1914ArrestLayout.Pivot_bibat * Man1914ArrestLayout.W_bibat) / 100f,
                                                 (Man1914ArrestLayout.H_bibat - px.y) / 100f, 0f);
        return go.transform;
    }

    /// <summary>Cảnh bắt giữ sau phát súng: 2 cảnh sát (ẩn tới lúc chạy vào) + khẩu súng rơi.</summary>
    private static void BuildArrest(Transform parent, Man1914Manager mgr)
    {
        mgr.copRun = Spr("canh_sat");
        mgr.copGrab = Spr("canh_sat_bat");
        mgr.copBaseScale = Man1914Layout.Scale_cs;
        mgr.copAStart = MakePoint(parent, "canh_sat_a_vao", CopAStartPx);
        mgr.copBStart = MakePoint(parent, "canh_sat_b_vao", CopBStartPx);
        mgr.copA = MakeCop(parent, "canh_sat_a", mgr.copAStart.position, 0.3f, 2);     // sau tên sát thủ (cùng thứ tự 2, z xa hơn), sau cả hàng người
        mgr.copB = MakeCop(parent, "canh_sat_b", mgr.copBStart.position, -0.05f, 7);   // trước tên sát thủ và hàng người
        mgr.copAHand = mgr.copA.transform.Find("ban_tay");
        mgr.copBHand = mgr.copB.transform.Find("ban_tay");

        var gun = new GameObject("sung_roi");
        gun.transform.SetParent(parent, false);
        var gsr = gun.AddComponent<SpriteRenderer>();
        gsr.sprite = Spr("sung_roi");
        gsr.sortingOrder = 8;
        gun.SetActive(false);
        mgr.droppedGun = gun.transform;
    }

    private static SpriteRenderer MakeCop(Transform parent, string name, Vector3 pos, float z, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, z);
        go.transform.localScale = Vector3.one * Man1914Layout.Scale_cs * PeopleScaleFactor;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("canh_sat");
        sr.sortingOrder = order;
        var hand = new GameObject("ban_tay");                         // bàn tay vươn ra trên ảnh canh_sat_bat (khi chưa lật)
        hand.transform.SetParent(go.transform, false);
        hand.transform.localPosition = new Vector3((Man1914ArrestLayout.GripX - Man1914ArrestLayout.Pivot_csbat * Man1914ArrestLayout.W_csbat) / 100f,
                                                   (Man1914ArrestLayout.H_csbat - Man1914ArrestLayout.GripY) / 100f, 0f);
        go.SetActive(false);
        return sr;
    }

    private static void BuildDroppedItems(Transform parent, Man1914Manager mgr)
    {
        // đồng hồ rơi trên đường (bấm để sửa)
        var w = new GameObject("dong_ho_roi");
        w.transform.SetParent(parent, false);
        w.transform.position = P(WatchLandPx, -0.1f);
        w.transform.localScale = Vector3.one * 0.09f;
        Keep(w.transform, true);
        var wsr = w.AddComponent<SpriteRenderer>();
        wsr.sprite = Spr("dong_ho_icon");
        wsr.sortingOrder = 8;                                         // trên người (3..6), dưới Canvas (10) kể cả lớp sáng +1
        var wc = w.AddComponent<CircleCollider2D>();
        wc.radius = 4.5f;
        wc.offset = new Vector2(0f, (Man1914Layout.FrontH * 0.5f - Man1914Layout.FrontCY) / 100f);
        var hs = w.AddComponent<Man1914Hotspot>();
        hs.manager = mgr;
        hs.kind = Man1914Hotspot.Kind.Watch;
        w.AddComponent<ItemHoverGlow>();
        mgr.watchWorld = w.transform;
        mgr.watchLand = w.transform.position;
        mgr.watchIcon = Spr("dong_ho_icon");

        // bánh răng văng ra (nhặt vào túi đồ)
        var g = new GameObject("banh_rang_roi");
        g.transform.SetParent(parent, false);
        g.transform.position = P(GearLandPx, -0.1f);
        g.transform.localScale = Vector3.one * 0.25f;
        Keep(g.transform, true);
        var gsr = g.AddComponent<SpriteRenderer>();
        gsr.sprite = Spr("banh_rang_10");
        gsr.sortingOrder = 8;
        var gc = g.AddComponent<CircleCollider2D>();
        gc.radius = Man1914Layout.GearR10 / 100f;
        var ghs = g.AddComponent<Man1914Hotspot>();                   // cùng cách bấm với đồng hồ; nhặt vào túi do Man1914Manager.OnGear
        ghs.manager = mgr;
        ghs.kind = Man1914Hotspot.Kind.Gear;
        mgr.gearIcon = Spr("banh_rang_10");
        g.AddComponent<ItemHoverGlow>();
        mgr.gearWorld = g.transform;
        mgr.gearLand = g.transform.position;
    }

    private static void BuildCar(Transform parent, Man1914Manager mgr)
    {
        // 3 điểm trên đường (kéo trong Scene view để chỉnh đường đi của xe); xe tự to/nhỏ theo y
        Transform start = MakePoint(parent, "xe_diem_bat_dau", CarStartPx);
        Transform near = MakePoint(parent, "xe_diem_gan", CarNearPx);
        Transform exit = MakePoint(parent, "xe_diem_ra", CarExitPx);
        mgr.carStartPoint = start; mgr.carNearPoint = near; mgr.carExitPoint = exit;
        mgr.carBaseScale = Man1914Layout.Scale_xe;
        mgr.carReferenceY = (768f - 1010f) / 100f;                    // Scale_xe (0.42) ứng với chân xe ở y = 1010

        var c = new GameObject("xe_thai_tu");
        c.transform.SetParent(parent, false);
        c.transform.position = start.position;
        c.transform.localScale = Vector3.one * (mgr.carBaseScale * Mathf.Max(0.05f, (mgr.horizonY - start.position.y) / (mgr.horizonY - mgr.carReferenceY)));
        var sr = c.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("xe_cat");
        sr.sortingOrder = 1;
        mgr.car = c.transform;
    }

    private static Transform MakePoint(Transform parent, string name, Vector2 px)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = P(px, 0.5f);
        Keep(g.transform);
        return g.transform;
    }

    // =====================================================================  UI: BÓNG THOẠI TRÊN ĐẦU NHÂN VẬT
    private static GameObject BuildBubbles(Transform cv, Man1914Manager mgr)
    {
        GameObject layer = BuildLeftRoom.NewUI("BubbleLayer", cv);
        BuildLeftRoom.Stretch(layer);
        mgr.bubbles = new SpeechBubble[8];
        mgr.bubbles[0] = MakeBubble(layer.transform, "SatThu", mgr.assassin);
        for (int w = 1; w <= 5; w++) mgr.bubbles[w] = MakeBubble(layer.transform, "Nguoi_" + w, mgr.people[w].GetComponent<SpriteRenderer>());
        mgr.bubbles[6] = MakeBubble(layer.transform, "CanhSatA", mgr.copA);
        mgr.bubbles[7] = MakeBubble(layer.transform, "CanhSatB", mgr.copB);
        return layer;
    }

    private static SpeechBubble MakeBubble(Transform layer, string name, SpriteRenderer target)
    {
        GameObject go = BuildLeftRoom.NewUI("Bubble_" + name, layer);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0f);                           // gốc ở giữa-đáy khung; đuôi nhô xuống dưới
        rt.sizeDelta = new Vector2(300f, 90f);
        var img = go.AddComponent<Image>();
        img.sprite = Spr("bong_noi");
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        var cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;

        GameObject tailGo = BuildLeftRoom.NewUI("Duoi", go.transform);
        var trt = (RectTransform)tailGo.transform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(44f, 31f);
        trt.anchoredPosition = new Vector2(0f, 5f);
        var timg = tailGo.AddComponent<Image>();
        timg.sprite = Spr("bong_noi_duoi");
        timg.raycastTarget = false;

        GameObject textGo = BuildLeftRoom.NewUI("Text (TMP)", go.transform);
        BuildLeftRoom.Stretch(textGo);
        var tmp = textGo.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.fontSize = 34;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.color = new Color(0.11f, 0.1f, 0.15f);
        tmp.raycastTarget = false;
        tmp.text = "";

        var sb = go.AddComponent<SpeechBubble>();
        sb.target = target;
        sb.text = tmp;
        sb.box = rt;
        sb.group = cg;
        return sb;
    }

    // =====================================================================  UI: PANEL SỬA ĐỒNG HỒ
    private static GameObject BuildWatchPanel(Transform cv, Man1914Manager mgr)
    {
        const float kf = 0.62f;       // tỉ lệ hiển thị mặt trước
        const float kb = 0.92f;       // tỉ lệ hiển thị mặt sau

        GameObject panel = BuildLeftRoom.NewUI("Watch_Panel", cv);
        BuildLeftRoom.Stretch(panel);
        var dim = panel.AddComponent<Image>();
        dim.color = new Color(0.04f, 0.035f, 0.03f, 0.9f);
        var wp = panel.AddComponent<WatchRepairPanel>();
        wp.manager = mgr;
        wp.gearItemId = mgr.gearItemId;
        var audio = panel.AddComponent<AudioSource>(); audio.playOnAwake = false; wp.sfxSource = audio;
        mgr.watchPanel = wp;

        // ---------- mặt trước ----------
        GameObject front = BuildLeftRoom.NewUI("WatchFront", panel.transform);
        var frt = (RectTransform)front.transform;
        Center(frt, Man1914Layout.FrontW * kf, Man1914Layout.FrontH * kf, Vector2.zero);
        var fimg = front.AddComponent<Image>();
        fimg.sprite = Spr("dong_ho_dong");
        fimg.raycastTarget = false;
        wp.frontRoot = frt;

        Vector2 dial = new Vector2(0f, (Man1914Layout.FrontH * 0.5f - Man1914Layout.FrontCY) * kf);
        wp.handHour = MakeHand(front.transform, "KimGio", "kim_gio", Man1914Layout.Hand_kim_gio_W, Man1914Layout.Hand_kim_gio_H, Man1914Layout.Hand_kim_gio_Pivot, kf, dial);
        wp.handMinute = MakeHand(front.transform, "KimPhut", "kim_phut", Man1914Layout.Hand_kim_phut_W, Man1914Layout.Hand_kim_phut_H, Man1914Layout.Hand_kim_phut_Pivot, kf, dial);
        wp.handSecond = MakeHand(front.transform, "KimGiay", "kim_giay", Man1914Layout.Hand_kim_giay_W, Man1914Layout.Hand_kim_giay_H, Man1914Layout.Hand_kim_giay_Pivot, kf, dial);
        GameObject cap = BuildLeftRoom.NewUI("KimTam", front.transform);
        Center((RectTransform)cap.transform, 96f * kf, 96f * kf, dial);
        var cimg = cap.AddComponent<Image>(); cimg.sprite = Spr("kim_tam"); cimg.raycastTarget = false;

        GameObject crown = BuildLeftRoom.NewUI("NutVan", front.transform);
        Center((RectTransform)crown.transform, 150f, 110f, new Vector2(0f, (Man1914Layout.FrontH * 0.5f - Man1914Layout.FrontCrownY) * kf));
        var crimg = crown.AddComponent<Image>();
        crimg.sprite = HotSpr("hotspot_rect");
        crimg.color = new Color(1f, 1f, 1f, 0.004f);
        var crb = crown.AddComponent<Button>(); crb.transition = Selectable.Transition.None;
        var crg = crown.AddComponent<ItemHoverGlow>(); crg.glowColor = new Color(1f, 1f, 1f, 0.22f);
        wp.crownButton = crb;

        // ---------- mặt sau ----------
        GameObject back = BuildLeftRoom.NewUI("WatchBack", panel.transform);
        var brt = (RectTransform)back.transform;
        Center(brt, Man1914Layout.BackW * kb, Man1914Layout.BackH * kb, Vector2.zero);
        var bimg = back.AddComponent<Image>();
        bimg.sprite = Spr("dong_ho_lung");
        bimg.raycastTarget = false;
        wp.backRoot = brt;

        // 10 trục: tâm + vòng 9 trục (theo chiều kim đồng hồ từ phía trên)
        wp.slotPoints = new RectTransform[10];
        float ring = Man1914Layout.RingR * kb;
        for (int s = 0; s < 10; s++)
        {
            Vector2 pos = Vector2.zero;
            if (s > 0)
            {
                float ang = (90f - (s - 1) * 40f) * Mathf.Deg2Rad;
                pos = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * ring;
            }
            var sp = BuildLeftRoom.NewUI("Truc_" + s, back.transform);
            Center((RectTransform)sp.transform, 36f * kb, 36f * kb, pos);
            var cap2 = sp.AddComponent<Image>(); cap2.sprite = Spr("truc_banh"); cap2.raycastTarget = false;
            wp.slotPoints[s] = (RectTransform)sp.transform;
        }
        // vết dầu mỡ (ẩn cho tới khi trục bị bỏ trống)
        wp.imprints = new Image[11];
        for (int k = 1; k <= 10; k++)
        {
            int slot = k == 10 ? 0 : k;
            var ig = BuildLeftRoom.NewUI("VetDau_" + k, back.transform);
            Sprite sp = Spr("vet_dau_" + k);
            Center((RectTransform)ig.transform, sp.rect.width * kb, sp.rect.height * kb, wp.slotPoints[slot].anchoredPosition);
            var im = ig.AddComponent<Image>(); im.sprite = sp; im.raycastTarget = false;
            im.color = new Color(1f, 1f, 1f, 0f);
            wp.imprints[k] = im;
        }
        // 9 bánh răng
        int[] slotOf = new int[10];
        for (int s = 0; s < 10; s++) if (StartGearAt[s] > 0) slotOf[StartGearAt[s]] = s;
        wp.gears = new RectTransform[10];
        for (int g = 1; g <= 9; g++)
        {
            var go = BuildLeftRoom.NewUI("BanhRang_" + g, back.transform);
            Sprite sp = Spr("banh_rang_" + g);
            Center((RectTransform)go.transform, sp.rect.width * kb, sp.rect.height * kb, wp.slotPoints[slotOf[g]].anchoredPosition);
            var im = go.AddComponent<Image>(); im.sprite = sp;
            var b = go.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            go.AddComponent<ItemHoverGlow>();
            wp.gears[g] = (RectTransform)go.transform;
        }
        // bánh răng thứ 10 (rơi ra) + vùng bấm ở trục tâm
        var hub = BuildLeftRoom.NewUI("BanhRang_10", back.transform);
        Sprite hs = Spr("banh_rang_10");
        Center((RectTransform)hub.transform, hs.rect.width * kb, hs.rect.height * kb, Vector2.zero);
        var himg = hub.AddComponent<Image>(); himg.sprite = hs; himg.raycastTarget = false;
        hub.SetActive(false);
        wp.hubGear = (RectTransform)hub.transform;

        var hb = BuildLeftRoom.NewUI("VungBam_Tam", back.transform);
        float hubD = Man1914Layout.GearR10 * 2f * kb;
        Center((RectTransform)hb.transform, hubD, hubD, Vector2.zero);
        var hbi = hb.AddComponent<Image>(); hbi.sprite = HotSpr("hotspot_circle"); hbi.color = new Color(1f, 1f, 1f, 0.004f);
        var hbb = hb.AddComponent<Button>(); hbb.transition = Selectable.Transition.None;
        var hbg = hb.AddComponent<ItemHoverGlow>(); hbg.glowColor = new Color(1f, 1f, 1f, 0.2f);
        hb.SetActive(false);
        wp.hubButton = hbb;

        back.SetActive(false);                                         // WatchRepairPanel tự bật mặt đúng theo giai đoạn
        BuildLeftRoom.MakeCloseButton(panel.transform, panel);
        return panel;
    }

    private static RectTransform MakeHand(Transform parent, string name, string spriteName, float w, float h, float pivotY, float k, Vector2 at)
    {
        var go = BuildLeftRoom.NewUI(name, parent);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, pivotY);
        rt.sizeDelta = new Vector2(w * k, h * k);
        rt.anchoredPosition = at;
        var img = go.AddComponent<Image>();
        img.sprite = Spr(spriteName);
        img.raycastTarget = false;
        return rt;
    }

    private static void Center(RectTransform rt, float w, float h, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = pos;
    }

    // =====================================================================  SCENE + CORE
    private static bool OpenOrCreateScene()
    {
        if (EditorSceneManager.GetActiveScene().path == ScenePath) return true;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        else
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(s, ScenePath);
        }
        return true;
    }

    private static Canvas EnsureCore(out Camera cam)
    {
        var inv = Object.FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);
        if (inv == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefab);
            if (prefab == null) { cam = null; return null; }
            PrefabUtility.InstantiatePrefab(prefab);
        }
        Canvas canvas = BuildLeftRoom.FindCanvas();
        cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (canvas == null || cam == null) return canvas;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;                 // giống Man_1_Chem: Canvas order 10, sprite thế giới phải < 10
        canvas.worldCamera = cam;
        canvas.sortingOrder = 10;
        canvas.planeDistance = 5f;
        cam.orthographic = true;
        cam.orthographicSize = 8f;
        Vector3 p = cam.transform.position;
        cam.transform.position = new Vector3(0f, 0f, p.z > -1f ? -10f : p.z);

        // scene này không xoay phòng: ẩn các mũi tên chuyển phòng của core_system
        foreach (var b in canvas.rootCanvas.GetComponentsInChildren<Button>(true))
        {
            string n = b.name.ToLowerInvariant();
            if (n.Contains("arrow") || n.Contains("btn_down")) b.gameObject.SetActive(false);
        }
        return canvas;
    }

    private static void AddScenesToBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool changed = false;
        foreach (string path in new[] { ScenePath, "Assets/Scenes/Man_2.unity" })
        {
            if (!File.Exists(path)) continue;
            bool has = false;
            foreach (var s in list) if (s.path == path) { has = true; break; }
            if (has) continue;
            list.Add(new EditorBuildSettingsScene(path, true));
            changed = true;
        }
        if (changed) EditorBuildSettings.scenes = list.ToArray();
    }

    // =====================================================================  SPRITE
    private static Sprite Spr(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");
        if (s == null) Debug.LogError("[BuildMan1914] Thiếu sprite: " + Dir + name + ".png (chạy tools/gen_man1914_assets.py)");
        return s;
    }

    private static Sprite HotSpr(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(HotDir + name + ".png");
        if (s == null) Debug.LogError("[BuildMan1914] Thiếu sprite: " + HotDir + name + ".png");
        return s;
    }

    private static void ImportAll()
    {
        Import("nen_1914_sach", -1f);
        Import("nguoi_cao", Man1914Layout.Pivot_cao);
        Import("phu_nu_hoa", Man1914Layout.Pivot_hoa);
        Import("be_trai", Man1914Layout.Pivot_be);
        Import("canh_sat", Man1914Layout.Pivot_cs);
        Import("co_gai_o", Man1914Layout.Pivot_o);
        Import("sat_thu_xem", Man1914Layout.Pivot_xem);
        Import("sat_thu_ngang", Man1914Layout.Pivot_ngang);
        Import("sat_thu_rut", Man1914Layout.Pivot_rut);
        Import("sat_thu_ngam", Man1914Layout.Pivot_ngam);
        Import("sat_thu_bi_bat", Man1914ArrestLayout.Pivot_bibat);
        Import("canh_sat_bat", Man1914ArrestLayout.Pivot_csbat);
        Import("sung_roi", -1f);
        Import("bong_noi", -1f, new Vector4(34f, 34f, 34f, 34f));
        Import("bong_noi_duoi", -1f);
        Import("xe_cat", Man1914Layout.Pivot_xe);
        foreach (string n in new[] { "dong_ho_dong", "dong_ho_lung", "dong_ho_icon", "truc_banh", "kim_gio", "kim_phut", "kim_giay", "kim_tam", "fx_no_sung" })
            Import(n, -1f);
        for (int k = 1; k <= 10; k++) { Import("banh_rang_" + k, -1f); Import("vet_dau_" + k, -1f); }
        AssetDatabase.Refresh();
    }

    /// <summary>pivotX >= 0: pivot ở đáy ảnh (chân nhân vật) tại tỉ lệ pivotX theo chiều ngang; &lt; 0: pivot ở giữa.</summary>
    private static void Import(string name, float pivotX, Vector4? border = null)
    {
        string path = Dir + name + ".png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { AssetDatabase.ImportAsset(path); ti = AssetImporter.GetAtPath(path) as TextureImporter; }
        if (ti == null) { Debug.LogError("[BuildMan1914] Không import được " + path); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 4096;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        var st = new TextureImporterSettings();
        ti.ReadTextureSettings(st);
        st.spritePixelsPerUnit = 100;
        if (pivotX >= 0f) { st.spriteAlignment = (int)SpriteAlignment.Custom; st.spritePivot = new Vector2(pivotX, 0f); }
        else { st.spriteAlignment = (int)SpriteAlignment.Center; st.spritePivot = new Vector2(0.5f, 0.5f); }
        if (border.HasValue) st.spriteBorder = border.Value;
        ti.SetTextureSettings(st);
        ti.SaveAndReimport();
    }
}
#endif
