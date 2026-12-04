using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lưu tiến độ mức đơn giản: chỉ nhớ "màn (scene) + giai đoạn (phase)" lần cuối đang chơi, bằng PlayerPrefs.
///  - Vào bất kỳ scene Man_* nào thì tự lưu (scene, phase 1).
///  - Màn nào có nhiều giai đoạn trong cùng một scene (hiện chỉ Màn 2) thì gọi SaveManager.MarkPhase để ghi mốc phase.
///  - Nút "Tiếp tục" gọi Resume(): vào lại scene đã lưu; manager của màn đó lấy phase bằng ConsumeResumePhase để dựng lại trạng thái đầu phase.
/// Không lưu túi đồ: mỗi manager tự cấp lại đồ cần thiết cho phase đó khi resume.
/// </summary>
public static class SaveManager
{
    private const string KScene = "save_scene", KPhase = "save_phase";
    public const string MenuScene = "MainMenu";

    private static string pendingScene;
    private static int pendingPhase = 1;

    public static bool HasSave { get { return !string.IsNullOrEmpty(PlayerPrefs.GetString(KScene, "")); } }
    public static string SavedScene { get { return PlayerPrefs.GetString(KScene, ""); } }
    public static int SavedPhase { get { return Mathf.Max(1, PlayerPrefs.GetInt(KPhase, 1)); } }

    public static bool IsGameScene(string sceneName) { return !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith("Man_"); }

    /// <summary>Số màn (1..5) của một scene: Man_1, Man_1_Chem, Man_1_1914 đều là Màn 1.</summary>
    public static int LevelOf(string sceneName)
    {
        if (!IsGameScene(sceneName) || sceneName.Length < 5) return 0;
        char c = sceneName[4];
        return (c >= '0' && c <= '9') ? c - '0' : 0;
    }

    public static void Mark(string scene, int phase)
    {
        if (!IsGameScene(scene)) return;
        PlayerPrefs.SetString(KScene, scene);
        PlayerPrefs.SetInt(KPhase, Mathf.Max(1, phase));
        PlayerPrefs.Save();
    }

    /// <summary>Ghi mốc phase cho scene đang chạy.</summary>
    public static void MarkPhase(int phase) { Mark(SceneManager.GetActiveScene().name, phase); }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(KScene);
        PlayerPrefs.DeleteKey(KPhase);
        PlayerPrefs.Save();
        pendingScene = null; pendingPhase = 1;
    }

    /// <summary>Bắt đầu một màn từ đầu (chọn màn): bỏ mốc chờ resume.</summary>
    public static void StartScene(string scene)
    {
        pendingScene = null; pendingPhase = 1;
        SceneManager.LoadScene(scene);
    }

    /// <summary>"Tiếp tục": vào lại scene đã lưu, giữ phase để manager của màn dựng lại.</summary>
    public static bool Resume()
    {
        if (!HasSave) return false;
        string s = SavedScene;
        if (!Application.CanStreamedLevelBeLoaded(s)) { Debug.LogWarning("[SaveManager] Scene '" + s + "' không có trong Build Settings."); return false; }
        pendingScene = s; pendingPhase = SavedPhase;
        SceneManager.LoadScene(s);
        return true;
    }

    /// <summary>Manager của màn gọi ở Start: nếu đang "Tiếp tục" vào scene này thì trả về phase cần dựng (1 = từ đầu).</summary>
    public static int ConsumeResumePhase(string scene)
    {
        if (pendingScene != scene) return 1;
        int p = pendingPhase;
        pendingScene = null; pendingPhase = 1;
        return p;
    }

    // ---------------------------------------------------------------- tự lưu khi vào màn
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Time.timeScale = 1f;
        HandleScene(SceneManager.GetActiveScene());       // scene đầu tiên (Enter Play Mode Options có thể làm mất sự kiện sceneLoaded)
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        Time.timeScale = 1f;
        HandleScene(scene);
    }

    private static void HandleScene(Scene scene)
    {
        if (!scene.IsValid() || !IsGameScene(scene.name)) return;
        if (pendingScene == scene.name && pendingPhase > 1) { Mark(scene.name, pendingPhase); return; }     // đang resume: giữ phase đã lưu
        Mark(scene.name, 1);
    }
}
