using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Vùng bấm (trong suốt) đặt lên các bộ phận của cỗ máy trong phòng trái: kén, phễu, van bình, ống làm mát, ổ cắm Lõi, bảng điều khiển.</summary>
public class LeftRoomHotspot : MonoBehaviour
{
    public LeftRoomManager manager;
    public LeftRoomManager.Spot spot;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (manager != null) manager.OnSpot(spot);
    }
}
