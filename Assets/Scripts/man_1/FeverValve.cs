using UnityEngine;

/// <summary>
/// Van của đèn cồn, chỉ để HIỂN THỊ độ nóng hiện tại (xoay theo mức nhiệt). Không điều khiển được trực tiếp:
/// người chơi dùng 2 nút bấm tăng/giảm (FeverStepButton).
/// </summary>
public class FeverValve : MonoBehaviour
{
    [Tooltip("Ảnh tay van, xoay theo Level")]
    public RectTransform wheel;
    [Range(0f, 1f)] public float level = 0f;
    public float maxAngle = 270f;

    public float Level => level;
    /// <summary>Giữ lại cho tương thích; van không còn nhận thao tác chuột.</summary>
    public bool Locked { get; set; }

    private void Awake() { Apply(); }

    public void SetLevel(float value)
    {
        level = Mathf.Clamp01(value);
        Apply();
    }

    private void Apply()
    {
        if (wheel != null) wheel.localRotation = Quaternion.Euler(0f, 0f, -level * maxAngle);
    }
}
