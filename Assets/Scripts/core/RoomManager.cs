using UnityEngine;

public class RoomManager : MonoBehaviour
{
    [Header("Danh sách 4 Container Phòng")]
    public GameObject roomCenter;
    public GameObject roomRight;
    public GameObject roomLeft;
    public GameObject roomDeskZoom;

    [Header("Phòng thứ 4 xoay vòng (tùy chọn - chỉ Màn 4 bật)")]
    [Tooltip("Khi bật: vòng xoay gồm 4 phòng Left(0) - Center(1) - Right(2) - Lab(3). Mặc định TẮT để Màn 1/2/3 giữ nguyên hành vi cũ.")]
    public bool enableLabRoom = false;
    public GameObject roomLab;

    // Index góc nhìn: 0 = Left, 1 = Center, 2 = Right, 3 = DeskZoom (hoặc Lab nếu enableLabRoom)
    private int currentRoomIndex = 1;

    public int CurrentRoomIndex => currentRoomIndex;

    private int MaxCycleIndex => enableLabRoom ? 3 : 2;

    void Start()
    {
        UpdateRoomVisibility();
    }

    public void MoveLeft()
    {
        if (!enableLabRoom && currentRoomIndex == 3) return; // Đang zoom bàn làm việc thì không xoay phòng
        for (int k = 0; k < 4; k++)
        {
            currentRoomIndex--;
            if (currentRoomIndex < 0) currentRoomIndex = MaxCycleIndex; // Xoay vòng về phòng cuối
            if (RoomAt(currentRoomIndex) != null) break;    // bỏ qua phòng không dùng (Màn 2 chỉ có 2 phòng)
        }
        UpdateRoomVisibility();
    }

    public void MoveRight()
    {
        if (!enableLabRoom && currentRoomIndex == 3) return;
        for (int k = 0; k < 4; k++)
        {
            currentRoomIndex++;
            if (currentRoomIndex > MaxCycleIndex) currentRoomIndex = 0; // Xoay vòng về màn Left
            if (RoomAt(currentRoomIndex) != null) break;
        }
        UpdateRoomVisibility();
    }

    private GameObject RoomAt(int index)
    {
        switch (index)
        {
            case 0: return roomLeft;
            case 1: return roomCenter;
            case 2: return roomRight;
            default: return enableLabRoom ? roomLab : roomDeskZoom;
        }
    }

    public void ZoomToDesk()
    {
        currentRoomIndex = 3;
        UpdateRoomVisibility();
    }

    public void ExitDeskZoom()
    {
        currentRoomIndex = 1; // Quay về màn Center
        UpdateRoomVisibility();
    }

    public void GoToRoom(int roomIndex)
    {
        int maxIdx = (enableLabRoom || roomLab != null) ? 3 : 2;
        currentRoomIndex = Mathf.Clamp(roomIndex, 0, maxIdx);
        UpdateRoomVisibility();
    }

    private void UpdateRoomVisibility()
    {
        if (roomLeft != null) roomLeft.SetActive(currentRoomIndex == 0);
        if (roomCenter != null) roomCenter.SetActive(currentRoomIndex == 1);
        if (roomRight != null) roomRight.SetActive(currentRoomIndex == 2);

        if (enableLabRoom || (roomLab != null && currentRoomIndex == 3))
        {
            if (roomLab != null) roomLab.SetActive(currentRoomIndex == 3);
            if (roomDeskZoom != null) roomDeskZoom.SetActive(false);
        }
        else
        {
            if (roomLab != null) roomLab.SetActive(false);
            if (roomDeskZoom != null) roomDeskZoom.SetActive(currentRoomIndex == 3);
        }
    }
}
