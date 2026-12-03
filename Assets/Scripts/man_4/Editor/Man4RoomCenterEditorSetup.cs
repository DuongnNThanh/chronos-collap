#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Đồng bộ cấu hình 4 phòng hoàn chỉnh từ Play Mode (Man4Phase1Builder) sang Edit Mode chỉ với 1 click.
/// Chỉ dựng 4 phòng World (room_center, room_left, room_right, room_lab) và RoomManager,
/// KHÔNG tạo Canvas Zoom_Panel / Dialogue_Manager ở Edit Mode để tránh mất listener hoặc chặn click khi bấm Play.
/// </summary>
[InitializeOnLoad]
public static class Man4RoomCenterEditorSetup
{
    private static readonly string[] RuntimeOnlyPanelNames =
    {
        "PhotoZoom_Panel",
        "CabinetZoom_Panel",
        "BedZoom_Panel",
        "DrainZoom_Panel",
        "CorpseZoom_Panel",
        "VentilationZoom_Panel",
        "MicroscopeZoom_Panel",
        "VaccineCraftZoom_Panel",
        "PaperNotePopup_Panel"
    };

    static Man4RoomCenterEditorSetup()
    {
        EditorApplication.delayCall += CleanupStaleRuntimeUIInEditMode;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += CleanupStaleRuntimeUIInEditMode;
            }
        };
    }

    [MenuItem("Chronos/Man 4/Dong bo TU cau hinh Play hoan chinh SANG Edit Mode", false, 1)]
    public static void SyncFromPlayToEditFull()
    {
        SyncInternal(resetExistingRooms: true, showDialog: true);
    }

    [MenuItem("Chronos/Man 4/Cap nhat vat the con thieu (Giu vi tri da chinh)", false, 2)]
    public static void SyncMissingOnlyKeepTransforms()
    {
        SyncInternal(resetExistingRooms: false, showDialog: true);
    }

    private static void SyncInternal(bool resetExistingRooms, bool showDialog)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Man4 Sync] Hãy thoát Play Mode trước khi đồng bộ sang Edit Mode.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || activeScene.name != "Man_4")
        {
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Chưa mở Scene Man_4",
                    "Vui lòng mở Scene Man_4 trước khi chạy đồng bộ.",
                    "OK");
            }
            return;
        }

        AssetDatabase.Refresh();
        CleanupStaleRuntimeUIInEditMode();

        Man4Phase1Builder.SyncAllFourRoomsWorldOnly(resetExistingRooms);

        EditorSceneManager.MarkSceneDirty(activeScene);
        Debug.Log($"[Man4 Sync] Đã đồng bộ xong 4 phòng (room_center, room_left, room_right, room_lab) sang Edit Mode (reset={resetExistingRooms}). Nhấn Ctrl+S để lưu Scene!");

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Đồng bộ Màn 4 thành công",
                "Đã đồng bộ đầy đủ 4 phòng (room_center, room_left, room_right, room_lab) và toàn bộ vật phẩm sang Edit Mode.\n\nNhấn Ctrl + S để lưu Scene Man_4!",
                "OK");
        }
    }

    private static void CleanupStaleRuntimeUIInEditMode()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || activeScene.name != "Man_4") return;

        bool removedAny = false;

        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            if (root.name == "Dialogue_Manager")
            {
                Object.DestroyImmediate(root);
                removedAny = true;
            }
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            Transform dlg = canvas.transform.Find("Dialogue_Manager");
            if (dlg != null)
            {
                Object.DestroyImmediate(dlg.gameObject);
                removedAny = true;
            }

            foreach (string panelName in RuntimeOnlyPanelNames)
            {
                Transform p = canvas.transform.Find(panelName);
                if (p != null)
                {
                    Object.DestroyImmediate(p.gameObject);
                    removedAny = true;
                }
            }
        }

        if (removedAny)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
        }
    }
}
#endif
