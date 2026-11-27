using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Cánh cửa chuyển phòng khi click trực tiếp trong Scene (ví dụ: Cửa bên phải ở room_center sang room_right).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DoorTransition : MonoBehaviour
{
    public enum Direction { Right, Left }
    public Direction targetDirection = Direction.Right;

    public AudioSource audioSource;
    public AudioClip doorOpenSfx;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        if (rm == null) return;

        if (doorOpenSfx != null)
        {
            Vector3 camPos = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(doorOpenSfx, camPos, 0.85f);
        }

        if (targetDirection == Direction.Right)
            rm.MoveRight();
        else
            rm.MoveLeft();
    }
}
