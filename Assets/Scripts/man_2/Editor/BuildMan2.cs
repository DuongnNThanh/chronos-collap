#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 2 > Build Man 2
/// Dựng toàn bộ Màn 2 vào scene Man_2 đang mở: prefab core_system (nếu chưa có), 3 phòng (A bunker, B góc làm việc, C hầm lò hơi),
/// các panel, vật nhặt, vùng bấm và Man2Manager. Chạy lại được nhiều lần (xóa bản cũ rồi dựng lại; scene được sao lưu vào SceneBackups/ trước).
/// Cần chạy trước: python tools/gen_man2_assets.py (tạo ảnh + Man2Layout.cs).
/// Toạ độ đặt vật trong phòng tính theo px của ảnh nền 2752x1536 (tâm ảnh = 1376,768; 100 px = 1 đơn vị).
/// File này: lõi + Phase 1. Phase 2 ở BuildMan2.Phase2.cs, Phase 3 ở BuildMan2.Phase3.cs.
/// </summary>
public static partial class BuildMan2
{
    private const string SP = "Assets/Sprites/man_2/";
    private const string M1 = "Assets/Sprites/man_1/phong_trai/";
    private const string CorePrefab = "Assets/Prefabs/Core/core_system.prefab";

    // trạng thái dùng chung khi dựng
    private static Man2Manager mgr;
    private static Transform roomA, roomB, roomC;
    private static Transform cv;
    private static readonly System.Collections.Generic.List<GameObject> panels = new System.Collections.Generic.List<GameObject>();

    private static Vector3 P(float x, float y, float z = 0f) { return new Vector3((x - 1376f) / 100f, (768f - y) / 100f, z); }
    private static Vector3 P(Vector2 v, float z = 0f) { return P(v.x, v.y, z); }

    [MenuItem("Chronos/Man 2/Build Man 2")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Man_2")
        {
            EditorUtility.DisplayDialog("Sai scene", "Hãy mở scene Man_2 (Assets/Scenes/Man_2.unity) rồi chạy lại menu này.", "OK");
            return;
        }
        ImportSprites();
        if (!string.IsNullOrEmpty(scene.path)) SceneLayoutKeeper.Backup(scene.path, "truoc_build_man2");

        RoomManager rm = EnsureCore();
        Canvas canvas = BuildLeftRoom.FindCanvas();
        if (rm == null || canvas == null)
        {
            EditorUtility.DisplayDialog("Thiếu core_system", "Không dựng được prefab core_system (Assets/Prefabs/Core/core_system.prefab).", "OK");
            return;
        }
        cv = canvas.rootCanvas.transform;

        foreach (string n in new[] { "room_a", "room_b", "room_c", "man2_manager", "Man2_White" }) BuildLeftRoom.DestroyAll(n);
        foreach (string n in new[] { "TeddyPanel", "WindowPanel", "VeinPanel", "ChestLock_Panel", "Cipher_Panel", "Gauze_Panel", "DrawerLock_Panel",
                                     "TimeMachine_Panel", "Radar_Panel", "Gauge_Popup", "Bomb_Panel", "Puddle_Panel" }) BuildLeftRoom.DestroyAll(n);
        panels.Clear();

        var mgrGo = new GameObject("man2_manager");
        mgr = mgrGo.AddComponent<Man2Manager>();
        mgr.roomManager = rm;
        mgr.cottonIcon = Spr("vat_pham", "bong");
        mgr.nextSceneName = "Man_3";

        roomA = NewRoom("room_a"); roomB = NewRoom("room_b"); roomC = NewRoom("room_c");
        mgr.roomA = roomA.gameObject; mgr.roomB = roomB.gameObject; mgr.roomC = roomC.gameObject;

        BuildRoomA();
        BuildRoomB();
        BuildRoomC();
        BuildPanelsPhase1();
        BuildPhase2();
        BuildPhase3();

        // lớp trắng chuyển cảnh + phụ đề
        GameObject white = BuildLeftRoom.NewUI("Man2_White", cv);
        BuildLeftRoom.Stretch(white);
        var wimg = white.AddComponent<Image>();
        wimg.color = new Color(1f, 1f, 1f, 0f);
        wimg.raycastTarget = false;
        mgr.whiteOverlay = wimg;
        BuildLeftRoom.EnsureSubtitle(cv);

        // panel nằm dưới túi đồ; lớp trắng nằm trên cùng; phụ đề ngay dưới lớp trắng
        GameObject bar = BuildLeftRoom.FindInScene("inventory bar");
        int idx = bar != null ? bar.transform.GetSiblingIndex() : cv.childCount;
        foreach (GameObject g in panels) g.transform.SetSiblingIndex(idx++);
        GameObject sub = BuildLeftRoom.FindInScene("Subtitle");
        if (sub != null) sub.transform.SetAsLastSibling();
        white.transform.SetAsLastSibling();
        foreach (GameObject g in panels) g.SetActive(false);

        // RoomManager: A là phòng giữa, B là phòng phải; không có phòng trái (phòng C chỉ vào bằng du hành)
        var so = new SerializedObject(rm);
        so.FindProperty("roomCenter").objectReferenceValue = roomA.gameObject;
        so.FindProperty("roomRight").objectReferenceValue = roomB.gameObject;
        so.FindProperty("roomLeft").objectReferenceValue = null;
        so.FindProperty("roomDeskZoom").objectReferenceValue = null;
        so.ApplyModifiedProperties();
        PrefabUtility.RecordPrefabInstancePropertyModifications(rm);

        roomA.gameObject.SetActive(true);
        roomB.gameObject.SetActive(false);
        roomC.gameObject.SetActive(false);

        EditorUtility.SetDirty(mgr);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[BuildMan2] Xong. Lưu scene (Ctrl+S) rồi Play thử. Phòng A -> B bằng mũi tên phải.");
    }

    // =====================================================================  CÁC PHÒNG
    private static Transform NewRoom(string name)
    {
        var go = new GameObject(name);
        go.transform.position = Vector3.zero;
        return go.transform;
    }

    private static SpriteRenderer Background(Transform room, string sub, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(room, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr(sub, name);
        sr.sortingOrder = 0;
        return sr;
    }

    private static void BuildRoomA()
    {
        mgr.bgA = Background(roomA, "phong_a", "nen_phong_a");
        mgr.bgCough = SprOpt("phong_a", "nen_phong_a_ho");              // tuỳ chọn: ảnh Gemini vợ ho / kim rời tay
        mgr.bgNeedleOut = SprOpt("phong_a", "nen_phong_a_kim_roi");

        // ảnh phủ đổi trạng thái vợ (khỏe / đã chết) + máu cổ tay + vũng máu + khí vàng
        mgr.wifeHealthy = Overlay(roomA, "vo_khoe", Spr("phong_a", "vo_khoe"),
            new Vector2(Man2Layout.WifeOvX + Man2Layout.WifeOvW * 0.5f, Man2Layout.WifeOvY + Man2Layout.WifeOvH * 0.5f), 1);
        mgr.wifeJitter = Overlay(roomA, "vo_quan", Spr("phong_a", "vo_quan"),            // chỉ vùng vợ ở tư thế quằn quại (mép mềm)
            new Vector2(Man2Layout.WritheOvX + Man2Layout.WritheOvW * 0.5f, Man2Layout.WritheOvY + Man2Layout.WritheOvH * 0.5f), 2);
        mgr.wifeDead = Overlay(roomA, "vo_chet", Spr("phong_a", "vo_chet"),                  // vợ chết: tư thế tay thõng khỏi giường (cùng khung với vo_quan)
            new Vector2(Man2Layout.WritheOvX + Man2Layout.WritheOvW * 0.5f, Man2Layout.WritheOvY + Man2Layout.WritheOvH * 0.5f), 2);
        mgr.bloodWrist = Overlay(roomA, "mau_co_tay", Spr("phong_a", "mau_co_tay"),
            new Vector2(Man2Layout.BloodWristX + Man2Layout.BloodWristW * 0.5f, Man2Layout.BloodWristY + Man2Layout.BloodWristH * 0.5f), 2);
        mgr.bloodPuddle = Overlay(roomA, "vung_mau", Spr("phong_a", "vung_mau"), new Vector2(1598f, 1205f), 1);      // dưới bàn tay thõng
        mgr.bloodPuddle.transform.localScale = Vector3.one * 0.55f;
        mgr.bloodDrip = Overlay(roomA, "mau_tay_tho", Spr("phong_a", "mau_tay_tho"), new Vector2(1555f + 45f, 1085f + 95f), 3);
        var gas = Overlay(roomA, "khi_vang_phong", Spr("phong_a", "khi_vang_phong"), new Vector2(1376f, 768f), 8);
        gas.color = new Color(1f, 1f, 1f, 0f);
        mgr.gasRoom = gas;

        // vùng bấm
        Hotspot(roomA, Man2Manager.Spot.Wife, "bam_vo", new Vector2(1780f, 790f), new Vector2(360f, 300f));
        Hotspot(roomA, Man2Manager.Spot.WifeArm, "bam_canh_tay", new Vector2(1905f, 978f), new Vector2(230f, 120f));
        Hotspot(roomA, Man2Manager.Spot.Window, "bam_cua_so", new Vector2(325f, 410f), new Vector2(360f, 420f));
        Hotspot(roomA, Man2Manager.Spot.Puddle, "bam_vung_mau", new Vector2(1595f, 1140f), new Vector2(340f, 280f));         // bàn tay thõng + vũng máu

        // gấu bông (bấm mở panel gấu), dao, lọ tro cốt trên bàn nhỏ; kim truyền nước (ẩn cho tới khi bung ra)
        var bear = WorldSprite(roomA, "gau_bong", Spr("vat_pham", "gau_bong_rach"), new Vector2(1180f, 1209f), 0.30f, 3);
        var bh = bear.AddComponent<Man2Hotspot>(); bh.manager = mgr; bh.spot = Man2Manager.Spot.Teddy;
        bear.AddComponent<ItemHoverGlow>();

        Pickup(roomA, "nhat_dao", "dao", Spr("vat_pham", "dao"), new Vector2(430f, 940f), 0.5f, "Một con dao cũ. Có thể dùng để rạch.");
        Pickup(roomA, "nhat_lo_tro", "lo_tro_cot", Spr("vat_pham", "lo_tro_cot"), new Vector2(612f, 868f), 0.45f, "Lọ tro cốt của con gái.");
        var needle = Pickup(roomA, "nhat_kim", "kim_truyen", Spr("vat_pham", "kim_truyen"), new Vector2(1535f, 1195f), 0.5f, "Mũi kim truyền nước.");
        mgr.needlePickup = needle;
        mgr.needleStart = NewPoint(roomA, "kim_bat_dau", new Vector2(1830f, 940f));
        mgr.needleLand = NewPoint(roomA, "kim_roi_xuong", new Vector2(1535f, 1195f));
    }

    private static void BuildRoomB()
    {
        Background(roomB, "phong_b", "nen_phong_b");
    }

    private static void BuildRoomC()
    {
        Background(roomC, "phong_c", "nen_phong_c");
    }

    // =====================================================================  PANEL PHASE 1
    private static void BuildPanelsPhase1()
    {
        // gấu bông
        var teddy = NewPanel<TeddyPanel>("TeddyPanel", null, new Color(0.13f, 0.11f, 0.14f, 0.97f));
        teddy.manager = mgr;
        teddy.bearSprite = Spr("vat_pham", "gau_bong_rach");
        teddy.cottonSprite = Spr("vat_pham", "bong");
        teddy.bearPx = new Vector2(Man2Layout.BearW, Man2Layout.BearH);
        teddy.slitPx = new Vector2(Man2Layout.BearSlitX, Man2Layout.BearSlitY);
        teddy.tagPx = new Vector2(Man2Layout.BearTagX, Man2Layout.BearTagY);
        mgr.teddyPanel = teddy;

        // cửa sổ nứt
        var window = NewPanel<WindowPanel>("WindowPanel", Spr("panel", "cua_so_nut"), Color.white);
        window.manager = mgr;
        window.gasSprite = Spr("panel", "khi_vang");
        window.cottonSprite = Spr("vat_pham", "bong");
        window.crackPx = new Vector2(Man2Layout.CrackX, Man2Layout.CrackY);
        window.crackBoxPx = new Vector2(Man2Layout.CrackBoxW, Man2Layout.CrackBoxH);
        mgr.windowPanel = window;

        // cánh tay (Mikado)
        var vein = NewPanel<VeinPanel>("VeinPanel", Spr("panel", "canh_tay_nen"), Color.white);
        vein.manager = mgr;
        vein.tornSprite = Spr("panel", "canh_tay_rach");                 // ảnh Gemini: cánh tay rách da lộ thịt đỏ
        vein.liveGlowSprite = Spr("panel", "ven_song_quang");
        var vs = new Sprite[Man2VeinData.All.Length];                   // ảnh các mạch, cùng thứ tự Man2VeinData.All (z tăng dần)
        for (int i = 0; i < vs.Length; i++) vs[i] = Spr("panel", Man2VeinData.All[i].sprite);
        vein.veinSprites = vs;
        mgr.veinPanel = vein;
    }

    // =====================================================================  HELPERS DỰNG
    internal static T NewPanel<T>(string name, Sprite bg, Color tint) where T : MonoBehaviour
    {
        GameObject go = BuildLeftRoom.NewUI(name, cv);
        BuildLeftRoom.Stretch(go);
        var img = go.AddComponent<Image>();
        img.sprite = bg;
        img.color = tint;
        img.raycastTarget = true;
        var comp = go.AddComponent<T>();
        BuildLeftRoom.MakeCloseButton(go.transform, go);
        panels.Add(go);
        return comp;
    }

    internal static SpriteRenderer Overlay(Transform room, string name, Sprite sprite, Vector2 centerPx, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(room, false);
        go.transform.localPosition = P(centerPx);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    internal static GameObject WorldSprite(Transform room, string name, Sprite sprite, Vector2 centerPx, float scale, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(room, false);
        go.transform.localPosition = P(centerPx);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        go.AddComponent<BoxCollider2D>();
        return go;
    }

    internal static Man2Pickup Pickup(Transform room, string name, string id, Sprite icon, Vector2 centerPx, float scale, string line)
    {
        GameObject go = WorldSprite(room, name, icon, centerPx, scale, 3);
        var p = go.AddComponent<Man2Pickup>();
        p.manager = mgr; p.itemID = id; p.itemIcon = icon; p.pickLine = line;
        go.AddComponent<ItemHoverGlow>();
        return p;
    }

    internal static GameObject Hotspot(Transform room, Man2Manager.Spot spot, string name, Vector2 centerPx, Vector2 sizePx, bool circle = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(room, false);
        go.transform.localPosition = P(centerPx);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SprM1(circle ? "hotspot_circle" : "hotspot_rect");
        sr.color = new Color(1f, 1f, 1f, 0f);                    // tàng hình; ItemHoverGlow tự vẽ lớp sáng khi rê chuột
        sr.sortingOrder = 5;
        go.transform.localScale = circle ? new Vector3(sizePx.x / 128f, sizePx.x / 128f, 1f) : new Vector3(sizePx.x / 128f, sizePx.y / 128f, 1f);
        if (circle) go.AddComponent<CircleCollider2D>(); else go.AddComponent<BoxCollider2D>();
        var h = go.AddComponent<Man2Hotspot>(); h.manager = mgr; h.spot = spot;
        var glow = go.AddComponent<ItemHoverGlow>();
        glow.glowColor = new Color(1f, 1f, 1f, 0.2f);
        return go;
    }

    internal static Transform NewPoint(Transform room, string name, Vector2 px)
    {
        var g = new GameObject(name);
        g.transform.SetParent(room, false);
        g.transform.localPosition = P(px);
        return g.transform;
    }

    internal static Sprite Spr(string sub, string name)
    {
        string path = SP + sub + "/" + name + ".png";
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogError("[BuildMan2] Thiếu sprite: " + path + " (chạy python tools/gen_man2_assets.py)");
        return s;
    }

    /// <summary>Như Spr nhưng ảnh tuỳ chọn: không có thì trả null, không báo lỗi.</summary>
    internal static Sprite SprOpt(string sub, string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SP + sub + "/" + name + ".png");
    }

    internal static Sprite SprM1(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(M1 + name + ".png");
        if (s == null) Debug.LogError("[BuildMan2] Thiếu sprite Màn 1: " + M1 + name + ".png");
        return s;
    }

    private static RoomManager EnsureCore()
    {
        var rm = Object.FindAnyObjectByType<RoomManager>();
        if (rm != null) return rm;
        // scene trống: bỏ camera mặc định rồi thêm prefab core_system chuẩn (camera, canvas, túi đồ, EventSystem...)
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefab);
        if (prefab == null) return null;
        foreach (var cam in Object.FindObjectsByType<Camera>()) Object.DestroyImmediate(cam.gameObject);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        return inst.GetComponentInChildren<RoomManager>(true);
    }

    /// <summary>Mọi ảnh trong Assets/Sprites/man_2: kiểu Sprite, 100 px/đơn vị, không nén (nền phòng 2752x1536 cần maxSize 4096).</summary>
    internal static void ImportSprites()
    {
        string root = Application.dataPath + "/Sprites/man_2";
        if (!Directory.Exists(root)) return;
        bool changed = false;
        foreach (string file in Directory.GetFiles(root, "*.png", SearchOption.AllDirectories))
        {
            string asset = "Assets" + file.Replace('\\', '/').Substring(Application.dataPath.Length);
            var ti = AssetImporter.GetAtPath(asset) as TextureImporter;
            if (ti == null) { AssetDatabase.ImportAsset(asset); ti = AssetImporter.GetAtPath(asset) as TextureImporter; }
            if (ti == null) continue;
            bool readable = Path.GetFileNameWithoutExtension(file).EndsWith("_idx");      // ảnh chỉ mục nước trên bản đồ: cần đọc pixel
            if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single && ti.spritePixelsPerUnit == 100
                && !ti.mipmapEnabled && ti.maxTextureSize == 4096 && ti.textureCompression == TextureImporterCompression.Uncompressed
                && ti.isReadable == readable && ti.sRGBTexture == !readable) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.isReadable = readable;
            ti.sRGBTexture = !readable;                         // ảnh chỉ mục: giá trị byte phải giữ nguyên
            ti.SaveAndReimport();
            changed = true;
        }
        if (changed) AssetDatabase.Refresh();
    }

    static partial void BuildPhase2();
    static partial void BuildPhase3();
}
#endif
