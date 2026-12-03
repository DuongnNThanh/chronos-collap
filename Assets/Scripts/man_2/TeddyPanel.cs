using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel phóng to con gấu bông (Phase 1, câu đố 1): miếng nhãn ở chân gấu có tên + năm sinh/mất của con gái;
/// bụng gấu bị rách. Khi khí độc đã tràn vào, bấm vết rách (nhân vật rạch gấu) để lấy BÔNG. Không có chữ hướng dẫn.</summary>
public class TeddyPanel : MonoBehaviour
{
    public Man2Manager manager;
    public Sprite bearSprite;                 // gau_bong_rach
    public Sprite cottonSprite;               // bong
    [Tooltip("Kích thước ảnh gấu (px) và vị trí vết rách / nhãn trong ảnh (px, gốc trên-trái) - builder gán từ Man2Layout")]
    public Vector2 bearPx = new Vector2(704f, 844f);
    public Vector2 slitPx = new Vector2(350f, 400f);
    public Vector2 tagPx = new Vector2(560f, 700f);
    public string tagName = "ELISE";
    public string tagYears = "1927 – 1936";
    public float displayHeight = 900f;

    private bool built, popping;
    private RectTransform bearRt;
    private Image cottonPop;

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
        if (manager != null) manager.OnTeddyOpened();
    }

    private Vector2 BearLocal(Vector2 px, float k)
    {
        return new Vector2((px.x - bearPx.x * 0.5f) * k, (bearPx.y * 0.5f - px.y) * k);
    }

    private void Build()
    {
        if (built) return;
        built = true;
        float k = displayHeight / bearPx.y;
        var bear = Man2Ui.Img(transform, "Bear", bearSprite, Color.white, false);
        bearRt = bear.rectTransform;
        bearRt.anchorMin = bearRt.anchorMax = bearRt.pivot = new Vector2(0.5f, 0.5f);
        bearRt.sizeDelta = bearPx * k;
        bearRt.anchoredPosition = new Vector2(0f, -10f);

        // nhãn ở chân gấu: tên + năm sinh/mất
        var tag = Man2Ui.Text(bearRt, "TagText", tagName + "\n" + tagYears, 17f, new Color(0.26f, 0.18f, 0.12f, 1f));
        var trt = tag.rectTransform;
        trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
        trt.sizeDelta = new Vector2(120f, 60f);
        trt.anchoredPosition = BearLocal(tagPx, k);
        trt.localRotation = Quaternion.Euler(0f, 0f, 24f);
        tag.lineSpacing = -10f;

        // vết rách ở bụng: vùng bấm
        var slit = Man2Ui.Img(bearRt, "TearZone", null, new Color(1f, 1f, 1f, 0.004f), true);
        var srt = slit.rectTransform;
        srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(120f, 260f);
        srt.anchoredPosition = BearLocal(slitPx, k);
        srt.localRotation = Quaternion.Euler(0f, 0f, 24f);
        Man2Ui.MakeClickable(slit.gameObject, delegate { OnTear(); });
        var glow = slit.gameObject.AddComponent<ItemHoverGlow>();
        glow.glowColor = new Color(1f, 1f, 1f, 0.18f);

        cottonPop = Man2Ui.Img(bearRt, "CottonPop", cottonSprite, Color.white, false);
        var crt = cottonPop.rectTransform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(240f, 190f);
        crt.anchoredPosition = BearLocal(slitPx, k) + new Vector2(0f, 20f);
        cottonPop.gameObject.SetActive(false);
        Man2Ui.KeepCloseOnTop(transform);
    }

    private void OnTear()
    {
        if (popping || manager == null) return;
        if (!manager.TryTearTeddy()) return;
        StartCoroutine(PopRoutine());
    }

    private IEnumerator PopRoutine()
    {
        popping = true;
        cottonPop.gameObject.SetActive(true);
        var rt = cottonPop.rectTransform;
        Vector2 from = rt.anchoredPosition;
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
            rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.1f, k);
            rt.anchoredPosition = from + new Vector2(0f, 120f * k);
            yield return null;
        }
        yield return new WaitForSeconds(0.5f);
        cottonPop.gameObject.SetActive(false);
        popping = false;
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (popping)
        {
            popping = false;
            if (cottonPop != null) cottonPop.gameObject.SetActive(false);
        }
    }
}
