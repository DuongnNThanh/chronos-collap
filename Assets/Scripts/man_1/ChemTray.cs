using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Khay kim loại trên bàn thí nghiệm: bấm (khi đang cầm vỏ đạn) để đặt vỏ đạn lên khay.
/// Sau khi vỏ đạn tan, bấm lại để mở panel phần thưởng.</summary>
public class ChemTray : MonoBehaviour, IPointerClickHandler
{
    public ChemistryPuzzleManager manager;

    private void Awake()
    {
        if (manager == null) manager = GetComponentInParent<ChemistryPuzzleManager>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager != null) manager.OnTrayClicked();
    }
}
