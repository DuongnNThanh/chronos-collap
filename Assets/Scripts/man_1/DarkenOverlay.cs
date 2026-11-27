using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lớp làm tối toàn màn hình (Image đen phủ lên mọi thứ, không chặn chuột). Khi mất điện: chập chờn vài nhịp rồi tối đi một chút
/// (người chơi vẫn thấy rõ mọi thứ). Trạng thái tối được giữ cho các phần sau.
/// </summary>
public class DarkenOverlay : MonoBehaviour
{
    public static DarkenOverlay Instance { get; private set; }

    public Image image;
    public Color tint = new Color(0.03f, 0.02f, 0.06f, 1f);
    [Tooltip("Độ tối cuối cùng sau khi mất điện (0 = không tối, 1 = đen kịt). Mặc định ~28%")]
    [Range(0f, 0.9f)] public float dimAlpha = 0.28f;
    public bool IsDimmed { get; private set; }

    private void Awake()
    {
        Instance = this;
        if (image == null) image = GetComponent<Image>();
        Apply(IsDimmed ? dimAlpha : 0f);
    }

    private void OnEnable() { Apply(IsDimmed ? dimAlpha : 0f); }

    /// <summary>Mất điện: chập chờn rồi tối dần tới dimAlpha.</summary>
    public void PowerOut()
    {
        IsDimmed = true;
        StopAllCoroutines();
        StartCoroutine(FlickerThenDim());
    }

    private IEnumerator FlickerThenDim()
    {
        float[] levels = { 0.55f, 0.10f, 0.50f, 0.16f };
        float[] times = { 0.10f, 0.14f, 0.10f, 0.14f };
        float cur = image.color.a;
        for (int i = 0; i < levels.Length; i++)
        {
            for (float t = 0f; t < times[i]; t += Time.deltaTime) { Apply(Mathf.Lerp(cur, levels[i], t / times[i])); yield return null; }
            cur = levels[i];
        }
        for (float t = 0f; t < 1.2f; t += Time.deltaTime) { Apply(Mathf.Lerp(cur, dimAlpha, Mathf.SmoothStep(0f, 1f, t / 1.2f))); yield return null; }
        Apply(dimAlpha);
    }

    private void Apply(float a)
    {
        if (image == null) return;
        Color c = tint; c.a = a;
        image.color = c;
    }
}
