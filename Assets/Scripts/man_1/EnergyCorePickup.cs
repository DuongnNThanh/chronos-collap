using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Lõi Năng Lượng (Thời Không Kế) lộ ra sau tờ báo. Bấm để nhặt vào túi đồ; nhặt xong thì mất điện, mọi thứ tối đi.</summary>
[RequireComponent(typeof(Collider2D))]
public class EnergyCorePickup : MonoBehaviour
{
    public EvidenceBoardPuzzle puzzle;
    public string itemID = "loi_nang_luong";
    public Sprite itemIcon;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (puzzle == null || !puzzle.CoreReady) return;
        if (InventoryManager.Instance == null) return;

        if (InventoryManager.Instance.AddItem(itemIcon, itemID))
            puzzle.OnCoreTaken();
    }
}
