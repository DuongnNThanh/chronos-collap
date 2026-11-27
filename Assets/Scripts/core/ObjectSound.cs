using UnityEngine;

/// <summary>
/// (Tùy chọn) Gắn vào một đồ vật để đổi tiếng khi bấm vào nó. Không gắn thì AudioManager tự đoán tiếng theo tên vật.
/// Ưu tiên: clip (kéo file vào) > soundName (tên file trong Assets/Audio/Resources/SFX, "a|b" = a thiếu thì b) > tự đoán.
/// </summary>
public class ObjectSound : MonoBehaviour
{
    [Tooltip("Kéo file âm thanh vào đây (ưu tiên nhất)")]
    public AudioClip clip;
    [Tooltip("Hoặc tên file trong Assets/Audio/Resources/SFX (không có đuôi). VD: cham_go")]
    public string soundName;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("Bật để vật này KHÔNG phát tiếng chạm khi bấm")]
    public bool mute;
}
