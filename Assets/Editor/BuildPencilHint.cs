#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 1 > Build Giay Phac Hoa (goi y bang dieu tra)
/// Đặt một tờ giấy vẽ bút chì nằm trên bàn ở phòng chính, bên trái cuốn sách (cuon_sach_0). Bấm vào: phóng to đọc (panel tối, bấm ra
/// ngoài tờ giấy để đóng). Nội dung (không chữ): 3 kỷ vật treo trên 3 ghim đỏ + nét chì đỏ nối sang chiếc ghim giữa tờ báo = gợi ý
/// câu đố bảng điều tra. Ảnh vẽ bằng tools/gen_pencil_hint.py. Chạy lại được nhiều lần; nếu đã kéo tờ giấy tới chỗ khác thì giữ vị trí đó.
/// </summary>
public static class BuildPencilHint
{
    private const string SpriteDir = "Assets/Sprites/man_1/";
    private const string WorldName = "giay_phac_hoa";
    private const string PanelName = "PencilHintZoom_Panel";
    private static readonly Vector3 DefaultLocalPos = new Vector3(-3.8f, -1.55f, 0.01f);   // trên mặt bàn, bên trái cuốn sách

    [MenuItem("Chronos/Man 1/Build Giay Phac Hoa (goi y bang dieu tra)")]
    public static void Build()
    {
        ImportSprites();

        GameObject book = FindInScene("cuon_sach_0");
        GameObject bar = FindInScene("inventory bar");
        Canvas canvas = bar != null ? bar.GetComponentInParent<Canvas>() : null;
        if (book == null || canvas == null)
        {
            string msg = "Không thấy 'cuon_sach_0' (cuốn sách ở phòng chính) hoặc Canvas có 'inventory bar' trong scene đang mở. Hãy mở Man_1_Chem (hoặc Man_1) rồi chạy lại.";
            if (Application.isBatchMode) Debug.LogError("[BuildPencilHint] " + msg);
            else EditorUtility.DisplayDialog("Thiếu đối tượng", msg, "OK");
            return;
        }
        Transform room = book.transform.parent;                       // can_phong_chinh_0

        // giữ vị trí / tỉ lệ / góc xoay nếu đã kéo tay
        Vector3 pos = DefaultLocalPos, scale = Vector3.one;
        Quaternion rot = Quaternion.identity;
        GameObject old = FindInScene(WorldName);
        if (old != null && old.transform.parent == room)
        {
            pos = old.transform.localPosition; scale = old.transform.localScale; rot = old.transform.localRotation;
        }
        DestroyAll(WorldName);
        DestroyAll(PanelName);

        // ---------- panel phóng to: nền tối, chỉ bấm RA NGOÀI tờ giấy mới đóng ----------
        Transform cv = canvas.rootCanvas.transform;
        GameObject zoom = NewUI(PanelName, cv);
        Stretch(zoom);
        var dim = zoom.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.8f);
        zoom.AddComponent<Button>().transition = Selectable.Transition.None;
        zoom.AddComponent<PanelButton>().target = zoom;

        Sprite big = Spr("giay_phac_hoa");
        GameObject note = NewUI("Note", zoom.transform);
        var nrt = (RectTransform)note.transform;
        nrt.anchorMin = nrt.anchorMax = nrt.pivot = new Vector2(0.5f, 0.5f);
        nrt.anchoredPosition = Vector2.zero;
        nrt.sizeDelta = Fit(big, 1400f, 930f);
        var nimg = note.AddComponent<Image>();
        nimg.sprite = big;
        nimg.raycastTarget = true;                                    // tờ giấy chặn chuột
        zoom.transform.SetSiblingIndex(bar.transform.GetSiblingIndex()); // dưới thanh túi đồ
        zoom.SetActive(false);

        // ---------- tờ giấy trên bàn ----------
        var go = new GameObject(WorldName);
        go.transform.SetParent(room, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = rot;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("giay_phac_hoa_ban");
        var bookSr = book.GetComponent<SpriteRenderer>();
        if (bookSr != null) { sr.sortingLayerID = bookSr.sortingLayerID; sr.sortingOrder = bookSr.sortingOrder; }
        else sr.sortingOrder = 1;
        go.AddComponent<PolygonCollider2D>();
        go.AddComponent<OpenZoomView>().zoomPanel = zoom;
        go.AddComponent<ItemHoverGlow>();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = go;
        Debug.Log("[BuildPencilHint] Xong. Lưu scene (Ctrl+S). Tờ giấy nằm bên trái cuốn sách (kéo trong Scene view nếu muốn đổi chỗ), bấm vào để phóng to.");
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

    private static Vector2 Fit(Sprite s, float maxW, float maxH)
    {
        if (s == null) return new Vector2(maxW, maxH);
        float aspect = s.rect.width / s.rect.height;
        float w = maxW, h = maxW / aspect;
        if (h > maxH) { h = maxH; w = maxH * aspect; }
        return new Vector2(w, h);
    }

    private static Sprite Spr(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
        if (s == null) Debug.LogError("[BuildPencilHint] Thiếu sprite: " + SpriteDir + name + ".png (chạy python tools/gen_pencil_hint.py)");
        return s;
    }

    private static void ImportSprites()
    {
        foreach (string n in new[] { "giay_phac_hoa", "giay_phac_hoa_ban" })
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
