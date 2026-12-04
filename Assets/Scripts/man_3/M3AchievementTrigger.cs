using UnityEngine;

// Gọi Unlock() từ một sự kiện (UnityEvent) để mở khóa thành tựu và hiện thông báo.
public class M3AchievementTrigger : MonoBehaviour
{
    public string achievementId;
    public string title;
    [TextArea] public string description;

    public void Unlock()
    {
        M3Toast.Achievement(achievementId, title, description);
    }
}
