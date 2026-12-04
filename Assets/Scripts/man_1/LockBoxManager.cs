using UnityEngine;
using UnityEngine.Events;

public class LockBoxManager : MonoBehaviour
{
    [Header("Mật khẩu đúng (4 chữ số)")]
    public string correctCode = "1916";

    [Header("4 Bánh xe số theo thứ tự trái -> phải")]
    public LockWheel[] wheels;

    [Header("Sự kiện khi mở khóa thành công")]
    public UnityEvent onUnlocked;

    [Header("Âm thanh (trống = AudioManager tự lấy file mo_khoa)")]
    public AudioClip sfxUnlock;

    private bool isUnlocked = false;

    public void CheckCode()
    {
        if (isUnlocked || wheels == null || wheels.Length < 4) return;

        string currentCode = $"{wheels[0].CurrentDigit}{wheels[1].CurrentDigit}{wheels[2].CurrentDigit}{wheels[3].CurrentDigit}";

        if (currentCode == correctCode)
        {
            isUnlocked = true;
            AudioManager.Play(sfxUnlock);
            Debug.Log("Mở khóa hòm thành công: " + currentCode);
            onUnlocked?.Invoke();
        }
    }
}