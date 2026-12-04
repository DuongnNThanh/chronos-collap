using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Chronos > Menu > Build Main Menu: tạo scene Assets/Scenes/MainMenu.unity (camera + EventSystem + MainMenuController) và đặt nó
/// làm scene ĐẦU TIÊN trong Build Settings để game mở ra là vào menu. Toàn bộ giao diện do MainMenuController dựng lúc chạy,
/// nên scene này không có bố cục nào để chỉnh tay (an toàn khi dựng lại).
/// </summary>
public static class BuildMainMenu
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Chronos/Menu/Build Main Menu")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        camGo.AddComponent<AudioListener>();

        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        var menu = new GameObject("MainMenu");
        menu.AddComponent<MainMenuController>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        PutFirstInBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[Menu] Đã dựng " + ScenePath + " và đặt làm scene đầu tiên trong Build Settings. Mở scene này rồi bấm Play để xem menu.");
    }

    private static void PutFirstInBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>();
        list.Add(new EditorBuildSettingsScene(ScenePath, true));
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != ScenePath) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
    }
}
