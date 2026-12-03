using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Vùng bấm (trong suốt) đặt lên các bộ phận trong phòng Màn 2: vợ, cánh tay, cửa sổ, gấu bông, hòm, tủ, máy, van, ống, nắp...</summary>
public class Man2Hotspot : MonoBehaviour
{
    public Man2Manager manager;
    public Man2Manager.Spot spot;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (manager != null) manager.OnSpot(spot);
    }
}
