using UnityEngine;

// Gắn lên gốc của panel cận cảnh: tự phát tiếng khi panel mở (bật) và đóng (tắt).
public class M3PanelSound : MonoBehaviour
{
    public string openSound = "m3_mo_panel|ui_mo_can_canh|ui_click";
    public string closeSound = "m3_dong_panel|ui_dong|ui_click";

    private static bool quitting;

    private void OnApplicationQuit()
    {
        quitting = true;
    }

    private void OnEnable()
    {
        if (Time.frameCount > 1) M3Sound.Play(openSound, 0.8f);
    }

    private void OnDisable()
    {
        // Không kêu khi cảnh đang bị gỡ (chuyển màn / thoát game)
        if (quitting || !gameObject.scene.isLoaded) return;
        M3Sound.Play(closeSound, 0.7f);
    }
}
