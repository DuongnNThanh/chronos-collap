using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Kỷ vật đã treo trên bảng: nhấn giữ khi đang cầm cuộn chỉ đỏ để kéo một sợi chỉ sang tờ báo.</summary>
public class BoardHungItem : MonoBehaviour
{
    public EvidenceBoardPuzzle puzzle;
    public int index;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (puzzle != null) puzzle.OnHungItemPressed(index);
    }
}
