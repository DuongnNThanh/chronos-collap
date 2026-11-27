#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 1 > Build Giay Trong Hom Khoa (to ve nguoi vo)
/// Tờ giấy nằm trong hòm khóa (mật khẩu 1916) là hình VẼ SẴN trong ảnh nền bentronghop.png, nên không bấm được.
/// Tool này phủ lên đúng hình tờ giấy một vùng bấm (ảnh cắt từ chính ảnh nền: giay_hom_khoa_cat.png)
/// và dựng panel zoom đọc nội dung (giay_hom_khoa.png). Chỉ để ĐỌC, không nhặt vào túi.
/// Cuốn sách (chem_book_note), mảnh giấy trong đạn (item_to_giay) và tờ giấy trong lọ (item_don_thuoc) chỉ đổi ảnh,
/// không cần dựng lại. Xem docs/Man1_BangDieuTra_ThietKe.md mục 4.
/// </summary>
public static class BuildStoryNotes
{
    private const string SpriteDir = "Assets/Sprites/man_1/";

    // vùng tờ giấy trong ảnh bentronghop.png (2752x1536 px); ảnh nền được kéo giãn kín panel nên dùng neo theo tỉ lệ
    private const float ImgW = 2752f, ImgH = 1536f;
    private const float PaperX0 = 1622f, PaperY0 = 427f, PaperX1 = 2327f, PaperY1 = 1327f;

    [MenuItem("Chronos/Man 1/Build Giay Trong Hom Khoa (to ve nguoi vo)")]
    public static void Build()
    {
        ImportSprites();

        GameObject inside = FindInScene("LockBoxInside_Panel");
        Canvas canvas = inside != null ? inside.GetComponentInParent<Canvas>() : null;
        if (inside == null || canvas == null)
        {
            string msg = "Không thấy 'LockBoxInside_Panel' (bên trong hòm khóa) trong scene đang mở. Hãy mở scene có hòm khóa (Man_1_Chem hoặc Man_1) rồi chạy lại.";
            if (Application.isBatchMode) Debug.LogError("[BuildStoryNotes] " + msg);
            else EditorUtility.DisplayDialog("Thiếu đối tượng", msg, "OK");
            return;
        }

        DestroyAll("ChestPaperZoom_Panel");
        DestroyAll("Item_giay_vo");

        // ---------- panel zoom: nền tối, chỉ bấm RA NGOÀI tờ giấy mới đóng ----------
        Transform cv = canvas.rootCanvas.transform;
        GameObject zoom = NewUI("ChestPaperZoom_Panel", cv);
        Stretch(zoom);
        var dim = zoom.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.8f);
        zoom.AddComponent<Button>().transition = Selectable.Transition.None;
        zoom.AddComponent<PanelButton>().target = zoom;

        Sprite zoomSprite = Spr("giay_hom_khoa");
        GameObject note = NewUI("Note", zoom.transform);
        var nrt = (RectTransform)note.transform;
        nrt.anchorMin = nrt.anchorMax = nrt.pivot = new Vector2(0.5f, 0.5f);
        nrt.anchoredPosition = Vector2.zero;
        nrt.sizeDelta = Fit(zoomSprite, 760f, 1000f);
        var nimg = note.AddComponent<Image>();
        nimg.sprite = zoomSprite;
        nimg.raycastTarget = true;      // tờ giấy chặn chuột: chỉ bấm ra ngoài tờ giấy mới đóng

        // nằm ngay trên panel bên trong hòm (trên các panel khác nếu có)
        zoom.transform.SetSiblingIndex(inside.transform.GetSiblingIndex() + 1);
        zoom.SetActive(false);

        // ---------- vùng bấm đúng hình tờ giấy, nằm DƯới vỏ đạn/ruy băng để không chặn bấm chúng ----------
        GameObject item = NewUI("Item_giay_vo", inside.transform);
        var irt = (RectTransform)item.transform;
        irt.anchorMin = new Vector2(PaperX0 / ImgW, 1f - PaperY1 / ImgH);
        irt.anchorMax = new Vector2(PaperX1 / ImgW, 1f - PaperY0 / ImgH);
        irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
        var img = item.AddComponent<Image>();
        img.sprite = Spr("giay_hom_khoa_cat");
        item.AddComponent<Button>().transition = Selectable.Transition.None;
        var pb = item.AddComponent<PanelButton>();
        pb.target = zoom;
        pb.open = true;
        item.AddComponent<ItemHoverGlow>();
        item.transform.SetAsFirstSibling();

        EditorUtility.SetDirty(inside);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[BuildStoryNotes] Xong. Lưu scene (Ctrl+S). Mở hòm khóa (mật khẩu 1916) và bấm vào tờ giấy để đọc.");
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
        if (s == null) Debug.LogError("[BuildStoryNotes] Thiếu sprite: " + SpriteDir + name + ".png (chạy tools/gen_story_notes.py)");
        return s;
    }

    private static void ImportSprites()
    {
        foreach (string n in new[] { "giay_hom_khoa", "giay_hom_khoa_cat" })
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
