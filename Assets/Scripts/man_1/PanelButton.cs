using UnityEngine;
using UnityEngine.UI;

/// <summary>Gắn vào Button: bấm để bật/tắt một panel. Dùng cho nút Đóng, mở giấy công thức...
/// Khi target là CHÍNH panel chứa nó (panel đọc giấy/sách: nền tối phủ kín màn hình, tờ giấy ở giữa) thì:
///  - tờ giấy (con tên "Note") chặn chuột: bấm lên giấy KHÔNG đóng, chỉ bấm ra ngoài tờ giấy mới đóng;
///  - bỏ qua click trong ignoreClicksAfterEnable giây đầu sau khi panel vừa mở (tránh chính cú bấm mở panel làm nó đóng ngay).</summary>
[RequireComponent(typeof(Button))]
public class PanelButton : MonoBehaviour
{
    public GameObject target;
    public bool open = false;                 // true = bật target, false = tắt target
    public GameObject alsoHide;               // (tuỳ chọn) panel cần tắt cùng lúc

    [Header("Panel tự đóng (target = chính nó)")]
    [Tooltip("Bỏ qua click trong khoảng này (giây) sau khi panel vừa mở")]
    public float ignoreClicksAfterEnable = 0.3f;

    [Header("Âm thanh (bỏ trống)")]
    public AudioSource audioSource;
    public AudioClip clickSound;

    private float enabledAt;
    private bool IsSelfClosing { get { return target == gameObject && !open; } }

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnClick);
        if (IsSelfClosing)
        {
            foreach (var img in GetComponentsInChildren<Image>(true))
                if (img.gameObject != gameObject && img.gameObject.name == "Note") img.raycastTarget = true;   // tờ giấy chặn chuột
        }
    }

    private void OnEnable() { enabledAt = Time.unscaledTime; }

    private void OnClick()
    {
        if (IsSelfClosing && Time.unscaledTime - enabledAt < ignoreClicksAfterEnable) return;
        AudioManager.Play(clickSound);
        if (alsoHide != null) alsoHide.SetActive(false);
        if (target == null) return;
        // mở panel (vd. tờ công thức từ trong panel bàn hóa học): đưa lên trên panel đang mở, nhưng vẫn dưới túi đồ
        if (open) OpenZoomView.BringToFrontBelowInventory(target.transform);
        target.SetActive(open);
    }
}
