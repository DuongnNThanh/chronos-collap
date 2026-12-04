using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UI;

// Khi KHÔNG chơi (chưa bấm Play hoặc đã Stop), tab Game hiện sẵn màn hình Menu chính
// (ảnh nền, tên game, gợi ý bấm Play) – khớp với việc bấm Play luôn bắt đầu từ Menu chính (PlayFromMainMenu).
// Lớp xem trước này: không lưu vào scene (HideAndDontSave), không hiện trong Hierarchy, ẩn khỏi Scene view
// (đặt ở layer 31 và tắt layer đó trong Scene view), tự gỡ khi bấm Play.
//   Chronos > Game view hiện Menu khi không chơi : bật/tắt (lưu theo từng máy, mặc định BẬT)
[InitializeOnLoad]
public static class MenuGameViewPreview
{
    private const string PrefKey = "Chronos.MenuGameViewPreview";
    private const string MenuPath = "Chronos/Game view hiện Menu khi không chơi";
    private const string PreviewName = "__ChronosMenuPreview";
    private const int PreviewLayer = 31;

    static MenuGameViewPreview()
    {
        EditorApplication.delayCall += Refresh;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Remove();
            else if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Refresh;
        };
        EditorSceneManager.sceneOpened += (s, m) => EditorApplication.delayCall += Refresh;
        AssemblyReloadEvents.beforeAssemblyReload += Remove;
    }

    private static bool Enabled
    {
        get { return EditorPrefs.GetBool(PrefKey, true); }
        set { EditorPrefs.SetBool(PrefKey, value); }
    }

    [MenuItem(MenuPath, false, 3)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Refresh();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return !EditorApplication.isPlaying;
    }

    private static void Refresh()
    {
        Remove();
        if (!Enabled || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        Build();
        Tools.visibleLayers &= ~(1 << PreviewLayer);   // không hiện trong Scene view
        InternalEditorUtility.RepaintAllViews();
    }

    private static void Remove()
    {
        foreach (Canvas c in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (c != null && c.gameObject.name == PreviewName && !EditorUtility.IsPersistent(c.gameObject))
                Object.DestroyImmediate(c.gameObject);
        }
    }

    private static void Build()
    {
        Canvas canvas = MenuUi.MakeCanvas(PreviewName, 32000);
        Object.DestroyImmediate(canvas.GetComponent<GraphicRaycaster>()); // chỉ để xem, không nhận chuột
        Transform root = canvas.transform;

        // Ảnh nền (giống MainMenuController.BuildBackground)
        var tex = Resources.Load<Texture2D>("Menu/menu_nen");
        var bg = MenuUi.New("Background", root);
        MenuUi.Stretch((RectTransform)bg.transform);
        if (tex != null)
        {
            var raw = bg.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            var fit = bg.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)tex.width / tex.height;
        }
        else
        {
            bg.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.07f, 1f);
        }
        MenuUi.Stretch(MenuUi.Box(root, "Shade", new Color(0f, 0f, 0f, 0.28f)).rectTransform);

        // Tên game (giống MainMenuController.BuildTitle)
        TextMeshProUGUI title = MenuUi.Text(root, "GameTitle", "CHRONOS COLLAPSE", 118f, MenuUi.Paper);
        title.fontStyle = FontStyles.Bold; title.characterSpacing = 10f;
        MenuUi.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(1500f, 160f), new Vector2(0f, -150f));
        var line = MenuUi.Box(root, "TitleLine", new Color(MenuUi.Gold.r, MenuUi.Gold.g, MenuUi.Gold.b, 0.8f));
        MenuUi.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(700f, 3f), new Vector2(0f, -240f));

        TextMeshProUGUI hint = MenuUi.Text(root, "PlayHint", "Bấm nút Play để bắt đầu", 44f, MenuUi.Gold);
        MenuUi.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000f, 70f), new Vector2(0f, -120f));
        TextMeshProUGUI sub = MenuUi.Text(root, "PlaySub", "(menu Chronos: bật/tắt màn hình này, hoặc Play thử scene đang mở)", 26f,
            new Color(MenuUi.Paper.r, MenuUi.Paper.g, MenuUi.Paper.b, 0.7f));
        MenuUi.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1400f, 50f), new Vector2(0f, -185f));

        foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = PreviewLayer;
            t.gameObject.hideFlags = HideFlags.HideAndDontSave;
        }
    }
}
