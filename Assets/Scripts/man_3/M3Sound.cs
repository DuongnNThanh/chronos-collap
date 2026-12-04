using UnityEngine;

// Phát âm thanh Màn 3 qua AudioManager chung của nhóm (Resources/SFX, chỉnh âm lượng trong menu Cài đặt).
// "a|b" = dùng file a, thiếu thì dùng b. Chuỗi rỗng = im lặng.
// File tạo bằng tools/gen_man3_sfx.py; thay bằng file thật cùng tên là xong.
public static class M3Sound
{
    public static void Play(string names, float volume = 1f)
    {
        if (string.IsNullOrEmpty(names)) return;
        AudioManager.Play(names, volume);
    }

    // Hạ nhỏ nhạc nền trong cảnh quan trọng (tiếng súng, cảnh kết...)
    public static void Duck(float level, float seconds)
    {
        AudioManager.DuckMusic(level, seconds);
    }
}
