#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 1 > Doi nut thoat panel thanh dau X
/// Đổi các nút thoát panel ND tự làm tay (Button mặc định của Unity: nền trắng, chữ "Button") thành cùng kiểu nút X do tool dựng
/// (BuildLeftRoom.MakeCloseButton): ô vuông tối 90x90 ở góc trên-trái panel, chữ "X", sáng nhẹ khi rê chuột.
/// Nhận ra "nút thoát" = Button có sự kiện OnClick gọi GameObject.SetActive lên CHÍNH panel chứa nó (một cha/ông của nút).
/// Giữ nguyên tên và sự kiện OnClick của nút (chỉ đổi hình). Sửa cả trong prefab core_system (DrawerZoom_Panel, NurseCoatZoom_Panel)
/// và trong scene đang mở. Sao lưu scene vào SceneBackups/ trước khi sửa. Chạy lại nhiều lần không sao (nút đã là X thì giữ nguyên).
/// </summary>
public static class CloseButtonStyler
{
    private const string CorePrefab = "Assets/Prefabs/Core/core_system.prefab";

    [MenuItem("Chronos/Man 1/Doi nut thoat panel thanh dau X")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.path)) SceneLayoutKeeper.Backup(scene.path, "truoc_doi_nut_x");

        var log = new List<string>();

        // 1) prefab core_system (các panel nằm sẵn trong prefab)
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefab) != null)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CorePrefab);
            int n = StyleAll(root.GetComponentsInChildren<Button>(true), false, log, "prefab");
            if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, CorePrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // 2) scene đang mở (panel ND thêm vào scene; bỏ qua phần lấy từ prefab vì đã sửa ở bước 1)
        var buttons = new List<Button>();
        foreach (var b in Resources.FindObjectsOfTypeAll<Button>())
            if (b.gameObject.scene == scene && !EditorUtility.IsPersistent(b)) buttons.Add(b);
        int m = StyleAll(buttons, true, log, "scene");
        if (m > 0) EditorSceneManager.MarkSceneDirty(scene);

        string msg = log.Count == 0
            ? "Không thấy nút thoát nào cần đổi (đã là dấu X hết)."
            : "Đã đổi " + log.Count + " nút thành dấu X:\n- " + string.Join("\n- ", log) + "\n\nNhớ Ctrl+S để lưu scene.";
        Debug.Log("[CloseButtonStyler] " + msg.Replace("\n", " "));
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("Nút thoát panel", msg, "OK");
    }

    private static int StyleAll(IEnumerable<Button> buttons, bool skipPrefabParts, List<string> log, string where)
    {
        int count = 0;
        foreach (var b in buttons)
        {
            if (b == null) continue;
            if (skipPrefabParts && PrefabUtility.GetCorrespondingObjectFromSource(b.gameObject) != null) continue;
            GameObject panel = ClosedPanel(b);
            if (panel == null || AlreadyStyled(b)) continue;
            Style(b);
            log.Add(panel.name + "/" + b.name + " (" + where + ")");
            count++;
        }
        return count;
    }

    /// <summary>Panel mà nút này tắt đi (SetActive lên một cha/ông của nút), hoặc null nếu không phải nút thoát.</summary>
    private static GameObject ClosedPanel(Button b)
    {
        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
        {
            if (b.onClick.GetPersistentMethodName(i) != "SetActive") continue;
            var target = b.onClick.GetPersistentTarget(i) as GameObject;
            if (target != null && target != b.gameObject && b.transform.IsChildOf(target.transform)) return target;
        }
        return null;
    }

    private static bool AlreadyStyled(Button b)
    {
        var t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        var img = b.GetComponent<Image>();
        return t != null && t.text == "X" && img != null && img.sprite == null;
    }

    private static void Style(Button b)
    {
        // giống BuildLeftRoom.MakeCloseButton
        var rt = (RectTransform)b.transform;
        Undo.RecordObject(rt, "Doi nut X");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(30f, -30f);
        rt.sizeDelta = new Vector2(90f, 90f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;

        var img = b.GetComponent<Image>();
        if (img == null) img = Undo.AddComponent<Image>(b.gameObject);
        Undo.RecordObject(img, "Doi nut X");
        img.sprite = null;
        img.type = Image.Type.Simple;
        img.color = new Color(0.1f, 0.09f, 0.1f, 0.85f);
        img.raycastTarget = true;
        b.targetGraphic = img;

        // chữ: dùng TMP sẵn có (chữ "Button"), hoặc tạo mới; xóa chữ thừa kiểu cũ (UI.Text)
        foreach (var legacy in b.GetComponentsInChildren<Text>(true)) Undo.DestroyObjectImmediate(legacy.gameObject);
        var t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t == null)
        {
            var go = new GameObject("Text (TMP)", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Doi nut X");
            go.transform.SetParent(b.transform, false);
            t = go.AddComponent<TextMeshProUGUI>();
        }
        Undo.RecordObject(t, "Doi nut X");
        var trt = t.rectTransform;
        Undo.RecordObject(trt, "Doi nut X");
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        t.gameObject.SetActive(true);
        t.text = "X";
        t.enableAutoSizing = false;
        t.fontSize = 48;
        t.fontStyle = FontStyles.Normal;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.95f, 0.92f, 0.85f);
        t.raycastTarget = false;

        if (b.GetComponent<ItemHoverGlow>() == null) Undo.AddComponent<ItemHoverGlow>(b.gameObject);
        b.transform.SetAsLastSibling();                       // nút X nằm trên cùng trong panel, không bị hình khác đè
        EditorUtility.SetDirty(b.gameObject);
    }
}
#endif
