#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 1 > Build Bang Dieu Tra (Bao + Loi nang luong)
/// Dựng câu đố bảng điều tra ở phòng chính trong scene đang mở (xem docs/Man1_BangDieuTra_ThietKe.md):
/// gắn script vào 3 ghim đỏ, thêm ghim giữa tờ báo, 3 ảnh kỷ vật để treo, Lõi Năng Lượng sau tờ báo,
/// lớp làm tối (DimOverlay) và phụ đề (Subtitle) trong Canvas. Chạy lại được nhiều lần (xóa bản cũ rồi dựng lại).
/// Cần scene có sẵn: to_bao_0, gim_0, gim_0 (1), gim_0 (2) (phòng chính) và một Canvas.
/// </summary>
public static class BuildBangDieuTra
{
    private const string SpriteDir = "Assets/Sprites/man_1/";

    private static readonly string[] SpriteNames =
    {
        "bdt_ghim_giua", "bdt_treo_manh_dan", "bdt_treo_ruy_bang", "bdt_treo_cai_toc", "loi_nang_luong", "bdt_loi_glow",
    };

    [MenuItem("Chronos/Man 1/Build Bang Dieu Tra (Bao + Loi nang luong)")]
    public static void Build()
    {
        ImportSprites();

        GameObject newspaperGO = FindInScene("to_bao_0");
        GameObject[] pinGOs = { FindInScene("gim_0"), FindInScene("gim_0 (1)"), FindInScene("gim_0 (2)") };
        Canvas canvas = FindCanvas();
        bool missing = newspaperGO == null || canvas == null;
        foreach (var p in pinGOs) if (p == null) missing = true;
        if (missing)
        {
            string msg = "Không thấy 'to_bao_0', 'gim_0', 'gim_0 (1)', 'gim_0 (2)' hoặc Canvas trong scene đang mở. Hãy mở scene có phòng chính (ví dụ Man_1_Chem hoặc Man_1) rồi chạy lại.";
            if (Application.isBatchMode) Debug.LogError("[BuildBangDieuTra] " + msg);
            else EditorUtility.DisplayDialog("Thiếu đối tượng", msg, "OK");
            return;
        }

        // ---------- dọn bản cũ ----------
        foreach (string n in new[] { "bang_dieu_tra", "bdt_ghim_giua", "DimOverlay", "Subtitle" }) DestroyAll(n);

        Transform bg = newspaperGO.transform.parent;               // nền phòng chính (can_phong_chinh_0)
        var nsr = newspaperGO.GetComponent<SpriteRenderer>();

        GameObject root = new GameObject("bang_dieu_tra");
        root.transform.SetParent(bg, false);
        var puzzle = root.AddComponent<EvidenceBoardPuzzle>();
        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        puzzle.sfxSource = audio;
        puzzle.floorSpace = bg;
        puzzle.newspaper = nsr;
        puzzle.hungSprites = new[] { Spr("bdt_treo_manh_dan"), Spr("bdt_treo_ruy_bang"), Spr("bdt_treo_cai_toc") };   // cùng thứ tự keepsakeIDs

        // ---------- ghim cắm giữa tờ báo (con của tờ báo, rơi cùng tờ báo). Ghim đặt ở giữa ô ảnh xám của tờ báo ----------
        GameObject centerPin = new GameObject("bdt_ghim_giua");
        centerPin.transform.SetParent(newspaperGO.transform, false);
        centerPin.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        var cpr = centerPin.AddComponent<SpriteRenderer>();
        cpr.sprite = Spr("bdt_ghim_giua");
        cpr.sortingLayerID = nsr.sortingLayerID;
        cpr.sortingOrder = nsr.sortingOrder + 1;
        puzzle.centerPin = centerPin.transform;

        // ---------- 3 ghim đỏ trên bảng: ô để treo kỷ vật ----------
        puzzle.pins = new Transform[3];
        puzzle.hungVisuals = new SpriteRenderer[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject pin = pinGOs[i];
            puzzle.pins[i] = pin.transform;
            foreach (var c in pin.GetComponents<Collider2D>()) Object.DestroyImmediate(c);     // ghim rất nhỏ (0.3 đơn vị): làm vùng bấm to hơn
            var box = pin.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.7f, 0.7f);
            var slot = pin.GetComponent<BoardPinSlot>();
            if (slot == null) slot = pin.AddComponent<BoardPinSlot>();
            slot.puzzle = puzzle;
            slot.index = i;
            if (pin.GetComponent<ItemHoverGlow>() == null) pin.AddComponent<ItemHoverGlow>();
            EditorUtility.SetDirty(pin);

            // ảnh kỷ vật treo (ẩn cho tới khi treo); bấm giữ khi cầm cuộn chỉ để kéo sợi chỉ
            GameObject vis = new GameObject("treo_" + i);
            vis.transform.SetParent(root.transform, false);
            vis.transform.position = pin.transform.position;
            var vsr = vis.AddComponent<SpriteRenderer>();
            vsr.sprite = puzzle.hungSprites[0];
            vsr.sortingLayerID = nsr.sortingLayerID;
            vsr.sortingOrder = puzzle.hungSortingOrder;
            vis.AddComponent<BoxCollider2D>();
            var hung = vis.AddComponent<BoardHungItem>();
            hung.puzzle = puzzle;
            hung.index = i;
            vis.AddComponent<ItemHoverGlow>();
            vis.SetActive(false);
            puzzle.hungVisuals[i] = vsr;
        }

        // ---------- Lõi Năng Lượng: nằm ngay sau tờ báo (cùng chỗ, thấp hơn tờ báo), ẩn cho tới khi báo rơi ----------
        GameObject core = new GameObject("loi_nang_luong");
        core.transform.SetParent(root.transform, false);
        core.transform.position = newspaperGO.transform.position;
        core.transform.localPosition = new Vector3(core.transform.localPosition.x, core.transform.localPosition.y, -0.02f);
        var csr = core.AddComponent<SpriteRenderer>();
        csr.sprite = Spr("loi_nang_luong");
        csr.sortingLayerID = nsr.sortingLayerID;
        csr.sortingOrder = 0;
        core.AddComponent<BoxCollider2D>();
        core.AddComponent<ItemHoverGlow>();
        var pickup = core.AddComponent<EnergyCorePickup>();
        pickup.puzzle = puzzle;
        pickup.itemIcon = Spr("loi_nang_luong");

        GameObject glow = new GameObject("loi_glow");
        glow.transform.SetParent(core.transform, false);
        glow.transform.localPosition = new Vector3(0f, 0f, 0.01f);     // xa camera hơn lõi một chút => vẽ phía dưới lõi
        var gsr = glow.AddComponent<SpriteRenderer>();
        gsr.sprite = Spr("bdt_loi_glow");
        gsr.sortingLayerID = nsr.sortingLayerID;
        gsr.sortingOrder = 0;
        gsr.color = new Color(1f, 1f, 1f, 0.6f);
        core.SetActive(false);
        puzzle.core = core;
        puzzle.coreGlow = gsr;

        // ---------- UI: lớp làm tối + phụ đề (đặt cuối Canvas để phủ lên mọi thứ) ----------
        GameObject dim = NewUI("DimOverlay", canvas.transform);
        Stretch(dim);
        var dimImg = dim.AddComponent<Image>();
        dimImg.color = new Color(0.03f, 0.02f, 0.06f, 0f);
        dimImg.raycastTarget = false;
        dim.AddComponent<DarkenOverlay>().image = dimImg;

        GameObject sub = NewUI("Subtitle", canvas.transform);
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
        var subtitle = sub.AddComponent<SubtitleUI>();
        subtitle.text = tmp;
        subtitle.group = group;

        dim.transform.SetAsLastSibling();
        sub.transform.SetAsLastSibling();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[BuildBangDieuTra] Xong. Lưu scene (Ctrl+S) rồi Play thử: chọn kỷ vật trong túi -> bấm ghim đỏ để treo; chọn cuộn chỉ kim_chi -> kéo từ kỷ vật sang tờ báo.");
    }

    // =====================================================================  HELPERS
    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(GameObject go)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static Sprite Spr(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
        if (s == null) Debug.LogError("[BuildBangDieuTra] Thiếu sprite: " + SpriteDir + name + ".png (chạy tools/gen_bang_dieu_tra_assets.py)");
        return s;
    }

    private static void ImportSprites()
    {
        foreach (string n in SpriteNames)
        {
            string path = SpriteDir + n + ".png";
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

    private static Canvas FindCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas && c.gameObject.scene.IsValid()) return c;
        return null;
    }

    private static GameObject FindInScene(string name)
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene == scene && go.name == name && !EditorUtility.IsPersistent(go)) return go;
        return null;
    }

    private static void DestroyAll(string name)
    {
        var found = new System.Collections.Generic.List<GameObject>();
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene == scene && go.name == name && !EditorUtility.IsPersistent(go)) found.Add(go);
        foreach (var go in found) if (go != null) Object.DestroyImmediate(go);
    }
}
#endif
