using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Phụ đề cốt truyện ở cuối màn hình (chỉ chữ, không có giọng). Mờ vào, giữ vài giây, mờ ra.</summary>
public class SubtitleUI : MonoBehaviour
{
    public static SubtitleUI Instance { get; private set; }

    public TMP_Text text;
    public CanvasGroup group;
    public float fadeTime = 0.5f;

    private void Awake()
    {
        Instance = this;
        if (group == null) group = GetComponent<CanvasGroup>();
        if (group != null) group.alpha = 0f;
    }

    public void Show(string message, float seconds = 6f)
    {
        if (text != null) text.text = message;
        StopAllCoroutines();
        StartCoroutine(Routine(seconds));
    }

    private IEnumerator Routine(float seconds)
    {
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = t / fadeTime; yield return null; }
        group.alpha = 1f;
        yield return new WaitForSeconds(seconds);
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = 1f - t / fadeTime; yield return null; }
        group.alpha = 0f;
    }
}
