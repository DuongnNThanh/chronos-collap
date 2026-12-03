using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Cánh cửa chuyển phòng khi click trực tiếp trong Scene.
/// Hỗ trợ nhảy thẳng tới chỉ số phòng cố định (directTargetRoomIndex >= 0) hoặc xoay trái/phải.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DoorTransition : MonoBehaviour
{
    public enum Direction { Right, Left }
    public Direction targetDirection = Direction.Right;
    public int directTargetRoomIndex = -1;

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
            AudioManager.Play(doorOpenSfx);
        }

        if (directTargetRoomIndex >= 0)
        {
            rm.GoToRoom(directTargetRoomIndex);
            return;
        }

        if (targetDirection == Direction.Right)
            rm.MoveRight();
        else
            rm.MoveLeft();
    }
}
