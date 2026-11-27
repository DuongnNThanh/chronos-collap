using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Gắn vào ảnh lọ trên kiềng đèn cồn. Sau khi sáp tan, bấm vào lọ để đổ cài tóc và tờ đơn thuốc ra mặt bàn.</summary>
public class FeverJarClick : MonoBehaviour, IPointerClickHandler
{
    public FeverPuzzleManager manager;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager != null) manager.OnJarClicked();
    }
}
