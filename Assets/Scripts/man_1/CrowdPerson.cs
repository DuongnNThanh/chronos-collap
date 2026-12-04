using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Một người trong hàng đám đông. Bấm: chọn / bỏ chọn / đổi chỗ (xử lý trong Man1914Manager).</summary>
public class CrowdPerson : MonoBehaviour
{
    public Man1914Manager manager;
    [Tooltip("1 cảnh sát, 2 cô gái cầm ô, 3 phụ nữ cầm hoa, 4 đứa bé, 5 đàn ông cao (Gregor Vance)")]
    public int who;
    [Tooltip("Tỉ lệ gốc của sprite; tỉ lệ thật = baseScale x slotScale của ô đang đứng (xa thì nhỏ, gần thì to)")]
    public float baseScale = 0.3f;

    private SpriteRenderer sr;
    private bool lifted;

    private void Awake() { sr = GetComponent<SpriteRenderer>(); }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (manager != null) manager.OnPerson(this);
    }

    /// <summary>Đang được chọn: nhích lên một chút và sáng hơn.</summary>
    public void SetLifted(bool on)
    {
        if (lifted == on) return;
        lifted = on;
        transform.position += new Vector3(0f, on ? 0.18f : -0.18f, 0f);
        if (sr != null) sr.color = on ? new Color(1f, 0.97f, 0.78f, 1f) : Color.white;
    }
}
