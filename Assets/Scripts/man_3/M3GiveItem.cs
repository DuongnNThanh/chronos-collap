using UnityEngine;

// Cho vật phẩm vào túi đồ từ một sự kiện (VD: rạch túi áo -> rơi ra chìa khóa).
public class M3GiveItem : MonoBehaviour
{
    public string itemID;
    public Sprite icon;
    [TextArea] public string line;
    public string sound = "m3_chia_khoa_roi|nhat_do|ui_click";

    private bool given;

    public void Give()
    {
        if (given || InventoryManager.Instance == null) return;
        if (InventoryManager.Instance.AddItem(icon, itemID))
        {
            given = true;
            M3Sound.Play(sound);
            M3Dialogue.Say(line);
        }
    }
}
