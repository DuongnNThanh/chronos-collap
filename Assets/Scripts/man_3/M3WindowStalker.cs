using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Bóng đen lướt qua cửa sổ – báo trước "bóng đen bí ẩn" sẽ nổ súng trong cảnh kết.
// Nếu người chơi đang ở phòng khác, bóng đen sẽ chờ tới khi họ quay về phòng giữa mới xuất hiện.
public class M3WindowStalker : MonoBehaviour
{
    public SpriteRenderer shadow;          // bóng đen (con của cửa sổ)
    public GameObject roomToWaitFor;       // phòng giữa
    public float fromX = -0.95f;
    public float toX = 0.95f;
    public float crossSeconds = 2.2f;
    public float delayAfterEnterRoom = 1.2f;

    public string stepSound = "m3_buoc_chan";
    [TextArea] public string seenLine = "Ai... vừa đi ngang qua cửa sổ? Đây là tầng cao, bên ngoài làm gì có chỗ đứng...";
    public UnityEvent onSeen = new UnityEvent();

    private bool played;

    public void Play()
    {
        if (played) return;
        played = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        if (shadow == null) yield break;
        if (roomToWaitFor != null)
            while (!roomToWaitFor.activeInHierarchy) yield return null;
        yield return new WaitForSeconds(delayAfterEnterRoom);
        if (roomToWaitFor != null && !roomToWaitFor.activeInHierarchy)
            while (!roomToWaitFor.activeInHierarchy) yield return null;

        Transform t = shadow.transform;
        Vector3 p = t.localPosition;
        shadow.gameObject.SetActive(true);
        M3Sound.Play(stepSound, 0.7f);
        Color c = shadow.color;

        for (float e = 0f; e < crossSeconds; e += Time.deltaTime)
        {
            float k = e / crossSeconds;
            t.localPosition = new Vector3(Mathf.Lerp(fromX, toX, k), p.y + Mathf.Sin(e * 9f) * 0.03f, p.z); // bước đi nhấp nhô
            c.a = Mathf.Clamp01(Mathf.Min(k, 1f - k) * 5f);                                              // hiện/mờ ở 2 mép
            shadow.color = c;
            yield return null;
        }
        shadow.gameObject.SetActive(false);

        M3Dialogue.Say(seenLine);
        onSeen?.Invoke();
    }
}
