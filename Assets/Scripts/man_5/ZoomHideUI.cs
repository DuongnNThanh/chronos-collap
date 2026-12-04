using UnityEngine;

public class ZoomHideUI : MonoBehaviour
{
    [Header("Kéo các UI túi đồ và nút/mũi tên chuyển phòng vào đây")]
    public GameObject[] objectsToHide;

    private bool[] previousActiveStates;

    private void OnEnable()
    {
        if (objectsToHide == null || objectsToHide.Length == 0) return;

        previousActiveStates = new bool[objectsToHide.Length];
        for (int i = 0; i < objectsToHide.Length; i++)
        {
            if (objectsToHide[i] != null)
            {
                previousActiveStates[i] = objectsToHide[i].activeSelf;
                objectsToHide[i].SetActive(false);
            }
        }
    }

    private void OnDisable()
    {
        // Tránh báo lỗi khi dừng chế độ Play hoặc chuyển Scene
        if (!gameObject.scene.isLoaded) return;
        if (objectsToHide == null || previousActiveStates == null) return;

        for (int i = 0; i < objectsToHide.Length; i++)
        {
            if (objectsToHide[i] != null)
            {
                objectsToHide[i].SetActive(previousActiveStates[i]);
            }
        }
    }
}