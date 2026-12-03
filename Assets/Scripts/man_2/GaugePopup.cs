using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Đồng hồ áp suất (Phase 3, câu đố 2): áp máy đo lên một đoạn ống thì kim quay: ống bình thường chỉ vạch thấp, ống có bom
/// bị chặn hơi nên kim vọt vào vùng đỏ. Mặt đồng hồ là ảnh mat_ap_suat (không có chữ số).</summary>
public class GaugePopup : MonoBehaviour
{
    public Sprite dialSprite;
    public float dialSize = 560f;

    private bool built;
    private RectTransform needle;
    private Coroutine swing;

    public void Show(bool abnormal)
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
        Man2Ui.Sfx("m2_kim_ap_suat|dong_ho_tach|ui_click");
        if (swing != null) StopCoroutine(swing);
        swing = StartCoroutine(Swing(abnormal ? 4f : 1.6f));
    }

    private void Build()
    {
        if (built) return;
        built = true;
        var bgImg = GetComponent<Image>();
        if (bgImg != null) { bgImg.sprite = null; bgImg.color = new Color(0.04f, 0.04f, 0.05f, 0.92f); }
        var dial = Man2Ui.Img(transform, "Dial", dialSprite, Color.white, false);
        var drt = dial.rectTransform;
        drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
        drt.sizeDelta = Vector2.one * dialSize; drt.anchoredPosition = new Vector2(0f, 20f);
        var n = Man2Ui.Img(drt, "Needle", null, new Color(0.08f, 0.06f, 0.06f, 1f), false);
        needle = n.rectTransform;
        needle.anchorMin = needle.anchorMax = new Vector2(0.5f, 0.5f);
        needle.pivot = new Vector2(0.5f, 0f);
        needle.sizeDelta = new Vector2(12f, dialSize * 0.4f);
        needle.anchoredPosition = Vector2.zero;
        needle.localRotation = Quaternion.Euler(0f, 0f, 125f);
        Man2Ui.KeepCloseOnTop(transform);
    }

    /// <summary>reading: vạch (0..10) mà kim chỉ tới. Vạch k nằm ở góc 215 - 25k độ (hướng toán học) -> xoay z = góc - 90.</summary>
    private IEnumerator Swing(float reading)
    {
        float start = 125f;                                   // vạch 0
        float target = (215f - 25f * reading) - 90f;
        for (float t = 0f; t < 1.4f; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / 1.4f);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            float wobble = Mathf.Sin(k * 18f) * (1f - k) * 6f;
            needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(start, target, ease) + wobble);
            yield return null;
        }
        needle.localRotation = Quaternion.Euler(0f, 0f, target);
    }
}
