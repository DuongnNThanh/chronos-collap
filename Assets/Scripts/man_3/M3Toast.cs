using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Thông báo bật lên ở giữa phía trên màn hình (VD: "Thành tựu mở khóa").
// Thành tựu được lưu vào PlayerPrefs để không báo lại lần sau.
public class M3Toast : MonoBehaviour
{
    public static M3Toast Instance { get; private set; }

    public CanvasGroup group;
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public float showSeconds = 4f;
    public string sound = "m3_thanh_tuu";

    private readonly Queue<(string title, string body)> queue = new Queue<(string, string)>();
    private bool running;

    private void Awake()
    {
        Instance = this;
        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Show(string title, string body)
    {
        if (Instance == null) { Debug.Log(title + " – " + body); return; }
        Instance.queue.Enqueue((title, body));
        if (!Instance.running) Instance.StartCoroutine(Instance.Run());
    }

    // Mở khóa thành tựu (chỉ báo 1 lần trên mỗi máy)
    public static void Achievement(string id, string title, string body)
    {
        string key = "ach_" + id;
        if (PlayerPrefs.GetInt(key, 0) == 1) return;
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        Show("Thành tựu: " + title, body);
    }

    private IEnumerator Run()
    {
        running = true;
        while (queue.Count > 0)
        {
            var (title, body) = queue.Dequeue();
            M3Sound.Play(sound);
            titleText.text = title;
            bodyText.text = body;
            yield return Fade(0f, 1f, 0.35f);
            yield return new WaitForSeconds(showSeconds);
            yield return Fade(1f, 0f, 0.5f);
        }
        running = false;
    }

    private IEnumerator Fade(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        group.alpha = to;
    }
}
