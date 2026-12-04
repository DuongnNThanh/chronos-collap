using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Đọc chuột trong thế giới 2D (dự án chỉ dùng Input System mới, không dùng Input.mousePosition).</summary>
public static class WorldPointer
{
    private static Camera cam;

    public static Vector2 Screen()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    public static bool Held()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }

    /// <summary>Vị trí chuột trong world; z giữ nguyên bằng z của điểm tham chiếu.</summary>
    public static Vector3 World(Vector3 reference)
    {
        if (cam == null) cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam == null) return reference;
        Vector3 s = Screen();
        s.z = Mathf.Abs(cam.WorldToScreenPoint(reference).z);
        Vector3 w = cam.ScreenToWorldPoint(s);
        w.z = reference.z;
        return w;
    }
}
