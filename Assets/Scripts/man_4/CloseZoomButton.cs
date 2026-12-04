using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Nút đóng Zoom Panel (nút X màu đỏ ở góc trên phải).
/// Tự động lắng nghe sự kiện click lúc runtime qua cả Button và IPointerClickHandler để luôn đóng 100%.
/// </summary>
[RequireComponent(typeof(Button))]
public class CloseZoomButton : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Panel cần đóng khi click nút này (nếu để trống sẽ tự đóng cha cấp cao nhất)")]
    public GameObject targetPanel;

    private void Awake()
    {
        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveListener(Close);
            btn.onClick.AddListener(Close);
        }
    }

    private void OnEnable()
    {
        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveListener(Close);
            btn.onClick.AddListener(Close);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
#endif
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Close();
    }

    public void Close()
    {
        if (targetPanel != null)
        {
            targetPanel.SetActive(false);
        }
        else
        {
            // Tìm đối tượng Panel cha
            Transform p = transform.parent;
            while (p != null)
            {
                if (p.name.Contains("Panel") || p.name.Contains("Zoom"))
                {
                    p.gameObject.SetActive(false);
                    return;
                }
                p = p.parent;
            }
            if (transform.parent != null)
            {
                transform.parent.gameObject.SetActive(false);
            }
        }
    }
}
