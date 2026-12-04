using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Gắn vào đèn cồn trong panel pha chế. Bấm vào đèn:
///  - đang cầm lọ niêm phong (lo_sap)  -> đặt lọ lên kiềng, mở panel đố nhiệt độ
///  - đã đặt lọ, chưa tan sáp          -> mở lại panel đố nhiệt độ
///  - sáp đã tan                       -> mở lại panel (lọ đã mở nắp, đồ đổ ra trên bàn nếu chưa nhặt)
/// </summary>
public class FeverLampTrigger : MonoBehaviour, IPointerClickHandler
{
    public FeverPuzzleManager fever;
    public string jarItemID = "lo_sap";

    public void OnPointerClick(PointerEventData eventData)
    {
        if (fever == null) return;

        if (fever.Done) { fever.Open(); return; }
        if (fever.JarPlaced) { fever.Open(); return; }

        var inv = InventoryManager.Instance;
        if (inv != null && inv.IsHoldingItem(jarItemID))
        {
            inv.ConsumeSelectedItem();
            fever.PlaceJar();
        }
    }
}
