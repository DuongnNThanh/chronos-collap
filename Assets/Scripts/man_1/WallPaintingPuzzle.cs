using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Bức tranh cô bé trên tường phòng phải (SpriteRenderer + Collider2D, thao tác bằng chuột).
///   1. Nhấn giữ chuột vào tranh -> gỡ tranh khỏi tường, kéo đi theo chuột (tường lộ ra một hốc nhỏ có lọ thủy tinh sáp đỏ)
///   2. Thả chuột: nếu thả ở nền nhà thì tranh nằm ngay chỗ đó; thả ở chỗ khác (trên tường, trên bàn...) thì tranh rơi xuống nền nhà
///   3. Tranh nằm trên nền nhà (thu nhỏ theo chiều dọc như đặt phẳng) và vẫn nhặt lên kéo lại được
///   4. Bấm vào lọ trong hốc (NicheJar) -> lọ vào túi đồ (ID "lo_sap") để dùng cho câu đố nhiệt độ
/// Trạng thái được giữ khi người chơi xoay sang phòng khác rồi quay lại.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class WallPaintingPuzzle : MonoBehaviour
{
    public enum PaintingState { Hanging, Dragging, Falling, OnFloor }

    [Header("Lọ trong hốc (ẩn cho tới khi tranh rời tường)")]
    public GameObject jar;

    [Header("Nền nhà (toạ độ local của object cha, 100 px ảnh = 1 đơn vị; đã tính cho nền phóng 1.2x, đáy ảnh bị cắt, thanh túi đồ che bên phải)")]
    public float floorMinX = -8.9f;
    public float floorMaxX = 8.4f;
    [Tooltip("Mép trên của vùng nền nhà (gần tường)")]
    public float floorTopY = -5.25f;
    [Tooltip("Mép dưới của vùng nền nhà (gần người chơi)")]
    public float floorBottomY = -5.62f;

    [Header("Tranh nằm trên nền nhà")]
    public Vector3 floorScale = new Vector3(0.55f, 0.22f, 1f);
    public float floorTilt = 5f;

    [Header("Chuyển động")]
    public float gravity = 22f;
    public float landTime = 0.25f;
    public float swingPerSpeed = 1.2f;
    public float maxSwing = 12f;

    [Header("Âm thanh (bỏ trống)")]
    public AudioSource audioSource;
    public AudioClip pickSound;
    public AudioClip landSound;

    public PaintingState State { get; private set; } = PaintingState.Hanging;
    public bool JarTaken { get; set; }

    private Collider2D col;
    private ItemHoverGlow glow;
    private Camera cam;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        glow = GetComponent<ItemHoverGlow>();
    }

    private void OnEnable()
    {
        // phòng bị tắt giữa lúc đang kéo/rơi: đặt tranh xuống nền nhà ngay
        if (State == PaintingState.Dragging || State == PaintingState.Falling) SnapToFloor();
        RefreshJar();
    }

    private void OnMouseDown()
    {
        if (State != PaintingState.Hanging && State != PaintingState.OnFloor) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        StopAllCoroutines();
        StartCoroutine(DragRoutine());
    }

    // =========================================================== KÉO
    private IEnumerator DragRoutine()
    {
        State = PaintingState.Dragging;
        if (glow != null) glow.HideGlow();
        AudioManager.Play(pickSound);
        RefreshJar();                                           // lộ hốc + lọ ngay khi tranh rời tường

        Vector3 grab = transform.localPosition - PointerLocal();
        Vector3 startScale = transform.localScale;
        float startAngle = NormalizeAngle(transform.localEulerAngles.z);
        float prevX = transform.localPosition.x;
        float t = 0f;
        while (PointerHeld())
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.15f);                 // mở lại kích thước đầy đủ khi nhấc từ nền nhà lên
            Vector3 target = PointerLocal() + grab;
            transform.localPosition = new Vector3(target.x, target.y, transform.localPosition.z);
            transform.localScale = Vector3.Lerp(startScale, Vector3.one, k);
            float speedX = (target.x - prevX) / Mathf.Max(Time.deltaTime, 0.0001f);
            prevX = target.x;
            float swing = Mathf.Clamp(-speedX * swingPerSpeed, -maxSwing, maxSwing);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(Mathf.LerpAngle(startAngle, 0f, k), swing, 0.5f));
            yield return null;
        }

        // thả chuột
        Vector3 p = transform.localPosition;
        bool onFloor = PointerLocal().y <= floorTopY;
        float tx = Mathf.Clamp(p.x, floorMinX, floorMaxX);
        float ty = onFloor ? Mathf.Clamp(PointerLocal().y, floorBottomY, floorTopY) : Mathf.Lerp(floorBottomY, floorTopY, 0.45f);
        yield return LandRoutine(tx, ty);
    }

    // =========================================================== RƠI / ĐẶT XUỐNG NỀN NHÀ
    private IEnumerator LandRoutine(float targetX, float targetY)
    {
        State = PaintingState.Falling;
        Vector3 start = transform.localPosition;
        Vector3 startScale = transform.localScale;
        float startAngle = NormalizeAngle(transform.localEulerAngles.z);
        float endAngle = Random.Range(-floorTilt, floorTilt);

        // rơi nhanh dần tới độ cao nền nhà (nếu đã ở dưới thì chỉ trượt nhẹ vào vị trí)
        float fallDist = Mathf.Max(0f, start.y - targetY);
        float fallTime = fallDist > 0.01f ? Mathf.Sqrt(2f * fallDist / gravity) : 0f;
        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float y = start.y - 0.5f * gravity * t * t;
            transform.localPosition = new Vector3(Mathf.Lerp(start.x, targetX, t / fallTime), Mathf.Max(y, targetY), start.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startAngle, endAngle, t / fallTime));
            yield return null;
        }
        // thu nhỏ theo chiều dọc như đang đặt phẳng trên sàn
        Vector3 from = new Vector3(targetX, targetY, start.z);
        transform.localPosition = from;
        for (float t = 0f; t < landTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / landTime);
            transform.localScale = Vector3.Lerp(startScale, floorScale, k);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(startAngle, endAngle, k));
            yield return null;
        }
        transform.localScale = floorScale;
        transform.localRotation = Quaternion.Euler(0f, 0f, endAngle);
        State = PaintingState.OnFloor;
        AudioManager.Play(landSound);
        RefreshJar();
    }

    private void SnapToFloor()
    {
        Vector3 p = transform.localPosition;
        float x = Mathf.Clamp(p.x, floorMinX, floorMaxX);
        float y = Mathf.Clamp(p.y, floorBottomY, floorTopY);
        transform.localPosition = new Vector3(x, y, p.z);
        transform.localScale = floorScale;
        transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-floorTilt, floorTilt));
        State = PaintingState.OnFloor;
    }

    private void RefreshJar()
    {
        if (jar != null) jar.SetActive(State != PaintingState.Hanging && !JarTaken);
    }

    // =========================================================== CHUỘT
    private Vector3 PointerLocal()
    {
        if (cam == null) cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        Vector3 screen = PointerScreen();
        screen.z = Mathf.Abs(cam.WorldToScreenPoint(transform.position).z);
        Vector3 world = cam.ScreenToWorldPoint(screen);
        return transform.parent != null ? transform.parent.InverseTransformPoint(world) : world;
    }

    private static Vector2 PointerScreen()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    private static bool PointerHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }

    private static float NormalizeAngle(float a) { return a > 180f ? a - 360f : a; }
}
