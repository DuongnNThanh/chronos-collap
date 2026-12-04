using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Hỗ trợ trải nghiệm kiểu Rusty Lake cho Màn 4:
/// 1. Vuốt/kéo chuột ngang (Swipe) sang trái hoặc phải để chuyển giữa các góc phòng.
/// 2. Lia camera nhẹ (panning) khi di chuột ở phòng rộng hơn mà không làm lệch UI.
/// </summary>
public class Man4RoomSwipeController : MonoBehaviour
{
    [Header("--- Vuốt chuyển phòng ---")]
    public float swipeThresholdPixels = 120f;

    [Header("--- Lia camera nhẹ theo chiều rộng phòng ---")]
    public float maxCameraPanX = 0.45f;
    public float panSmoothSpeed = 4f;

    private Vector2 dragStartPos;
    private bool isDragging = false;
    private RoomManager roomManager;
    private Camera mainCam;
    private float baseCamX = 0f;

    private void Start()
    {
        roomManager = Object.FindFirstObjectByType<RoomManager>();
        mainCam = Camera.main;
        if (mainCam != null) baseCamX = mainCam.transform.position.x;
    }

    private void Update()
    {
        if (roomManager == null) roomManager = Object.FindFirstObjectByType<RoomManager>();
        if (mainCam == null) mainCam = Camera.main;

        // Không vuốt/lia nếu đang mở bất kỳ Zoom Panel nào
        if (IsAnyZoomPanelOpen())
        {
            isDragging = false;
            ResetCameraPan();
            return;
        }

        HandleSwipeInput();
        HandleGentlePan();
    }

    private void HandleSwipeInput()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            dragStartPos = mouse.position.ReadValue();
            isDragging = true;
        }
        else if (mouse.leftButton.wasReleasedThisFrame && isDragging)
        {
            Vector2 endPos = mouse.position.ReadValue();
            float deltaX = endPos.x - dragStartPos.x;
            isDragging = false;

            if (Mathf.Abs(deltaX) >= swipeThresholdPixels && roomManager != null)
            {
                if (deltaX < 0)
                    roomManager.MoveRight(); // Vuốt sang trái -> nhìn sang phòng bên phải
                else
                    roomManager.MoveLeft();  // Vuốt sang phải -> nhìn sang phòng bên trái
            }
        }
#endif
    }

    private void HandleGentlePan()
    {
        if (mainCam == null) return;

#if ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) return;

        Vector2 mp = mouse.position.ReadValue();
        float normX = Mathf.Clamp((mp.x / Mathf.Max(1f, Screen.width)) * 2f - 1f, -1f, 1f);
        float targetX = baseCamX + normX * maxCameraPanX;
        Vector3 pos = mainCam.transform.position;
        pos.x = Mathf.Lerp(pos.x, targetX, Time.deltaTime * panSmoothSpeed);
        mainCam.transform.position = pos;
#endif
    }

    private void ResetCameraPan()
    {
        if (mainCam == null) return;
        Vector3 pos = mainCam.transform.position;
        pos.x = Mathf.Lerp(pos.x, baseCamX, Time.deltaTime * panSmoothSpeed);
        mainCam.transform.position = pos;
    }

    private bool IsAnyZoomPanelOpen()
    {
        string[] panelNames = {
            "PhotoZoom_Panel", "CabinetZoom_Panel", "CorpseZoom_Panel",
            "MicroscopeZoom_Panel", "VaccineCraftZoom_Panel", "VentilationZoom_Panel",
            "BedZoom_Panel", "DrainZoom_Panel",
            "Inventory_Inspect_Modal"
        };
        foreach (string n in panelNames)
        {
            GameObject p = GameObject.Find(n);
            if (p != null && p.activeInHierarchy) return true;
        }
        return false;
    }
}
