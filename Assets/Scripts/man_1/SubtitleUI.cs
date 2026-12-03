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

    private string pinned;     // câu ghim: hiện liên tục cho đến khi gọi Unpin; câu thường chen vào rồi ghim hiện lại

    public void Show(string message, float seconds = 6f)
    {
        if (text != null) text.text = message;
        StopAllCoroutines();
        StartCoroutine(Routine(seconds));
    }

    /// <summary>Hiện một câu liên tục (không tự tắt) cho đến khi gọi Unpin().</summary>
    public void Pin(string message)
    {
        pinned = message;
        if (text != null) text.text = message;
        StopAllCoroutines();
        StartCoroutine(PinRoutine());
    }

    public void Unpin()
    {
        if (pinned == null) return;
        pinned = null;
        StopAllCoroutines();
        StartCoroutine(FadeOut());
    }

    private IEnumerator PinRoutine()
    {
        float from = group.alpha;
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = Mathf.Lerp(from, 1f, t / fadeTime); yield return null; }
        group.alpha = 1f;
    }

    private IEnumerator FadeOut()
    {
        float from = group.alpha;
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = Mathf.Lerp(from, 0f, t / fadeTime); yield return null; }
        group.alpha = 0f;
    }

    private IEnumerator Routine(float seconds)
    {
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = t / fadeTime; yield return null; }
        group.alpha = 1f;
        yield return new WaitForSeconds(seconds);
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { group.alpha = 1f - t / fadeTime; yield return null; }
        group.alpha = 0f;
        if (pinned != null)                       // hết câu thường thì hiện lại câu ghim
        {
            if (text != null) text.text = pinned;
            yield return PinRoutine();
        }
    }
}
