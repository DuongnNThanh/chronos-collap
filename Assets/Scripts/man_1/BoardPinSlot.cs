using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Gắn vào mỗi ghim đỏ trên bảng điều tra: bấm khi đang cầm một kỷ vật thì treo kỷ vật đó lên ghim.</summary>
public class BoardPinSlot : MonoBehaviour
{
    public EvidenceBoardPuzzle puzzle;
    public int index;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (puzzle != null) puzzle.OnPinClicked(index);
    }
}
