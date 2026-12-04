using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Vùng bấm trong thế giới 2D của cảnh Sarajevo 1914: tên sát thủ, đồng hồ rơi trên đường.</summary>
public class Man1914Hotspot : MonoBehaviour
{
    public enum Kind { Assassin, Watch, Gear }

    public Man1914Manager manager;
    public Kind kind;

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (manager != null) manager.OnHotspot(kind);
    }
}
