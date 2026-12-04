using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Bấm Play trong Editor luôn bắt đầu từ Menu chính (scene đầu tiên trong Build Settings),
// dù đang mở scene nào – giống khi chơi bản build thật. Cảnh đang mở vẫn được giữ, thoát Play là quay lại.
//   Chronos > Play bắt đầu từ Menu chính   : bật/tắt (lưu theo từng máy, mặc định BẬT)
//   Chronos > Play thử scene đang mở        : chạy thẳng scene đang mở một lần (để test nhanh một màn)
[InitializeOnLoad]
public static class PlayFromMainMenu
{
    private const string PrefKey = "Chronos.PlayFromMainMenu";
    private const string ToggleMenu = "Chronos/Play bắt đầu từ Menu chính";
    private const string OnceMenu = "Chronos/Play thử scene đang mở";
    private static bool skipOnce;

    static PlayFromMainMenu()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode && skipOnce)
            {
                skipOnce = false;
                Apply();
            }
        };
    }

    private static bool Enabled
    {
        get { return EditorPrefs.GetBool(PrefKey, true); }
        set { EditorPrefs.SetBool(PrefKey, value); }
    }

    private static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled ? FirstBuildScene() : null;
    }

    private static SceneAsset FirstBuildScene()
    {
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (!s.enabled) continue;
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(s.path);
            if (asset != null) return asset;
        }
        return null;
    }

    [MenuItem(ToggleMenu, false, 1)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
        Debug.Log("[Chronos] Play bắt đầu từ Menu chính: " + (Enabled ? "BẬT" : "TẮT (chạy scene đang mở)"));
    }

    [MenuItem(ToggleMenu, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(ToggleMenu, Enabled);
        return !EditorApplication.isPlaying;
    }

    [MenuItem(OnceMenu, false, 2)]
    private static void PlayCurrentOnce()
    {
        skipOnce = true;
        EditorSceneManager.playModeStartScene = null;
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(OnceMenu, true)]
    private static bool PlayCurrentOnceValidate()
    {
        return !EditorApplication.isPlaying;
    }
}
