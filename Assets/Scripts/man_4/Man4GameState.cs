using UnityEngine;

/// <summary>
/// Lưu trạng thái tiến trình giữa các Phase của Màn 4 để các câu đố phối hợp logic.
/// </summary>
public static class Man4GameState
{
    public static bool HasDevelopedPhoto = false;
    public static bool HasCollectedLabKey = false;
    public static bool HasCollectedResearchReport = false;
    public static bool HasGenReport = false;
    public static bool IsLabUnlocked = false;
    public static bool HasCompletedMan4 = false;
    public static Sprite DevelopedPhotoSprite;

    public static void Reset()
    {
        HasDevelopedPhoto = false;
        HasCollectedLabKey = false;
        HasCollectedResearchReport = false;
        HasGenReport = false;
        IsLabUnlocked = false;
        HasCompletedMan4 = false;
        DevelopedPhotoSprite = null;
    }
}
