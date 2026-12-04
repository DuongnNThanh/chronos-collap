using UnityEngine;
using UnityEngine.EventSystems;

// Phải nằm trong file riêng tên Man2Pickup.cs: Unity chỉ nhận MonoBehaviour có tên khớp tên file khi lưu vào scene (nếu để chung file khác thì scene mất component).
/// <summary>Vật nhặt trong phòng Màn 2 (dao, lọ tro cốt, kim, bản đồ, rada, máy đo áp suất): bấm là cho vào túi đồ.</summary>
public class Man2Pickup : MonoBehaviour
{
    public Man2Manager manager;
    public string itemID;
    public Sprite itemIcon;
    [TextArea] public string pickLine;           // phụ đề khi nhặt (tuỳ chọn)

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (manager != null) manager.OnPickup(this);
    }
}
