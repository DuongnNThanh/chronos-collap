using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Nút bấm tăng (direction = +1) hoặc giảm (direction = -1) nhiệt độ của đèn cồn trong câu đố nhiệt độ.
/// Mỗi lần bấm là một bước rời rạc; mức tăng/giảm cụ thể do FeverPuzzleManager quy định
/// (stepUp, stepDown) và cố ý KHÔNG ghi lên nút để người chơi tự tìm ra quy luật.
/// </summary>
public class FeverStepButton : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public FeverPuzzleManager manager;
    [Tooltip("+1 = nút tăng, -1 = nút giảm")]
    public float direction = 1f;
    public float pressedScale = 0.92f;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager != null) manager.PressStep(direction);
    }

    public void OnPointerDown(PointerEventData eventData) { transform.localScale = Vector3.one * pressedScale; }
    public void OnPointerUp(PointerEventData eventData) { transform.localScale = Vector3.one; }
    public void OnPointerExit(PointerEventData eventData) { transform.localScale = Vector3.one; }
    private void OnDisable() { transform.localScale = Vector3.one; }
}
