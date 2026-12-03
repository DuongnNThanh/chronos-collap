using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class OpenZoomView : MonoBehaviour
{
    [Header("Kéo Panel cận cảnh cần mở vào đây")]
    public GameObject zoomPanel;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (zoomPanel != null && !zoomPanel.activeSelf)
        {
            BringToFrontBelowInventory(zoomPanel.transform);
            zoomPanel.SetActive(true);
        }
    }

    /// <summary>Đưa panel lên trên các panel/phòng khác nhưng vẫn nằm DƯỚI túi đồ (để người chơi luôn thấy và dùng được đồ khi đang ở panel),
    /// cũng dưới phụ đề / lớp chuyển cảnh (các thứ nằm sau túi đồ). Không cùng cha với túi đồ thì đưa lên cuối như cũ.</summary>
    public static void BringToFrontBelowInventory(Transform panel)
    {
        Transform bar = InventoryManager.Instance != null ? InventoryManager.Instance.transform : null;
        while (bar != null && bar.parent != panel.parent) bar = bar.parent;     // túi đồ có thể nằm sâu hơn: lấy tổ tiên cùng cha với panel
        if (bar == null || bar == panel) { panel.SetAsLastSibling(); return; }

        int barIndex = bar.GetSiblingIndex();
        panel.SetSiblingIndex(panel.GetSiblingIndex() < barIndex ? barIndex - 1 : barIndex);   // ngay trước túi đồ
    }
}
