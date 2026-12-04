using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class HanoiCloseZoom : MonoBehaviour
{
    public GameObject zoomViewPanel;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (zoomViewPanel != null)
            zoomViewPanel.SetActive(false);
    }
}