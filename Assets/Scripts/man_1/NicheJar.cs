using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Lọ thủy tinh niêm phong sáp đỏ nằm trong hốc sau bức tranh. Bấm để nhặt vào túi đồ.</summary>
[RequireComponent(typeof(Collider2D))]
public class NicheJar : MonoBehaviour
{
    public WallPaintingPuzzle puzzle;
    public string itemID = "lo_sap";
    public Sprite itemIcon;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (InventoryManager.Instance == null) return;

        if (InventoryManager.Instance.AddItem(itemIcon, itemID))
        {
            if (puzzle != null) puzzle.JarTaken = true;
            gameObject.SetActive(false);
        }
    }
}
