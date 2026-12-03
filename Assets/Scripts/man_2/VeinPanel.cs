using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel cánh tay người vợ (Phase 1, câu đố 2 - kiểu nhặt que Mikado). Không có chữ trên panel.
///   1. Bấm cánh tay (ngoài phòng) là mở panel; trong panel chọn DAO trong túi rồi bấm vào cánh tay -> rạch lớp da: da rách ra lộ thịt đỏ
///      (ảnh canh_tay_rach), hiện 6 mạch máu CHẾT xanh lá nhạt xếp chồng lên nhau và 1 mạch máu SỐNG xanh lá neon (đập nhịp) nằm dưới cùng.
///      Mỗi mạch là một ảnh dài suốt vết rách (ven_*.png, dữ liệu trong Man2VeinData).
///   2. Cầm dao BẤM THẲNG vào một mạch chết (đen, như đã thối) để cắt, không có chấm tròn, không hiệu ứng rê chuột. Chỉ cắt được mạch không bị mạch
///      nào khác (nằm trên) đè lên; bấm sai mạch thì không có gì xảy ra (chỉ một tiếng khẽ). Cắt xong cả mạch mờ dần và rơi đi.
///   3. Hết mạch chết: cầm KIM TRUYỀN NƯỚC bấm vào mạch sống -> truyền nước, vợ tỉnh lại (Man2Manager.OnWifeHealed), panel đóng.</summary>
public class VeinPanel : MonoBehaviour
{
    public Man2Manager manager;
    public string knifeID = "dao";
    public string needleID = "kim_truyen";
    [Tooltip("Ảnh cánh tay đã rách da, lộ thịt đỏ. Hiện ra dần khi rạch da")]
    public Sprite tornSprite;
    [Tooltip("Ảnh các mạch theo thứ tự Man2VeinData.All (mạch sống z=0 trước, rồi mạch chết z=1..6)")]
    public Sprite[] veinSprites;
    [Tooltip("Quầng sáng của mạch sống (ven_song_quang)")]
    public Sprite liveGlowSprite;

    private class Vein
    {
        public bool live;
        public int z;                                // lớn = nằm trên
        public List<Vector2> central;                // phần giữa mạch (toạ độ cục bộ) dùng xét mạch nào đè mạch nào
        public Image img, glow;
        public RectTransform holder;
        public Man2Line hit;                         // vùng bấm bám theo đường của mạch
        public bool removed;
        public float alpha;
    }

    private readonly List<Vein> veins = new List<Vein>();
    private bool built, skinCut, busy, succeeding;
    private RectTransform root;
    private Image skinZone;
    private Man2Line slit;
    private Image torn;
    private float scale;
    private const float LensCy = 662f;

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
    }

    // ===================================================================== DỰNG
    private void Build()
    {
        if (built) return;
        built = true;
        Canvas.ForceUpdateCanvases();
        var panelRt = (RectTransform)transform;
        scale = Man2Ui.PxScale(panelRt);
        root = Man2Ui.New("VeinLayer", transform).GetComponent<RectTransform>();
        Man2Ui.Stretch(root);

#if UNITY_EDITOR
        // ảnh thiếu trong scene (dựng trước khi có ảnh): tự nạp trong Editor để khỏi phải dựng lại
        if (tornSprite == null) tornSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/man_2/panel/canh_tay_rach.png");
#endif
        if (tornSprite != null)
        {
            torn = Man2Ui.Img(root, "TornArm", tornSprite, new Color(1f, 1f, 1f, 0f), false);   // ảnh da rách, dưới mạch máu
            Man2Ui.Stretch(torn.rectTransform);
            torn.preserveAspect = false;
        }

        skinZone = Man2Ui.Img(root, "SkinZone", null, new Color(1f, 1f, 1f, 0.004f), true);
        Man2Ui.PlaceBox(skinZone.rectTransform, new Vector4(900f, 430f, 2420f, 900f));
        Man2Ui.MakeClickable(skinZone.gameObject, delegate { OnSkin(); });
        var glow = skinZone.gameObject.AddComponent<ItemHoverGlow>();
        glow.glowColor = new Color(1f, 1f, 1f, 0.1f);

        // vết rạch da (hiện khi rạch)
        slit = NewLine(root, "Slit");
        slit.Set(new List<Vector2>(), 10f * scale, new Color(0.55f, 0.07f, 0.1f, 0f));

        // các mạch: dữ liệu đã sắp theo z tăng dần (mạch sống z=0 trước => nằm dưới cùng). Vùng bấm của mạch z lớn nằm trên => nhận cú bấm trước
        for (int i = 0; i < Man2VeinData.All.Length; i++)
            veins.Add(MakeVein(Man2VeinData.All[i], i < veinSprites.Length ? veinSprites[i] : null));
        Man2Ui.KeepCloseOnTop(transform);
    }

    private Man2Line NewLine(Transform parent, string name)
    {
        var go = Man2Ui.New(name, parent);
        Man2Ui.Stretch(go.GetComponent<RectTransform>());
        var l = go.AddComponent<Man2Line>();
        l.raycastTarget = false;
        return l;
    }

    private Vein MakeVein(Man2VeinData.Vein d, Sprite sprite)
    {
        var panelRt = (RectTransform)transform;
        var v = new Vein { live = d.live, z = d.z, central = new List<Vector2>() };
        var all = new List<Vector2>();
        int n = d.path.Length;
        for (int i = 0; i < n; i++)
        {
            var lp = Man2Ui.PxToLocal(panelRt, d.path[i]);
            all.Add(lp);
            if (i >= n * 0.10f && i <= n * 0.90f) v.central.Add(lp);
        }
        if (d.live && liveGlowSprite != null)
        {
            v.glow = Man2Ui.Img(root, "LiveGlow", liveGlowSprite, new Color(1f, 1f, 1f, 0f), false);
            Man2Ui.PlaceBox(v.glow.rectTransform, new Vector4(d.x0, d.y0, d.x0 + d.w, d.y0 + d.h));
            v.glow.preserveAspect = false;
        }
        v.img = Man2Ui.Img(root, d.live ? "LiveVein" : "DeadVein" + d.z, sprite, new Color(1f, 1f, 1f, 0f), false);
        v.holder = v.img.rectTransform;
        Man2Ui.PlaceBox(v.holder, new Vector4(d.x0, d.y0, d.x0 + d.w, d.y0 + d.h));
        v.img.preserveAspect = false;

        // vùng bấm bám theo đường mạch (dày hơn nét vẽ một chút cho dễ bấm); mạch z cao nằm trên mạch z thấp
        v.hit = NewLine(root, "Hit" + d.z);
        v.hit.hittable = true; v.hit.hitPad = 6f;
        v.hit.Set(all, (d.live ? 50f : 40f) * scale, new Color(1f, 1f, 1f, 0.004f));
        var vv = v;
        Man2Ui.MakeClickable(v.hit.gameObject, delegate { OnVein(vv); });
        return v;
    }

    private void SetAlpha(Vein v, float a)
    {
        v.alpha = a;
        v.img.color = new Color(1f, 1f, 1f, a);
    }

    private void Update()
    {
        if (!built || !skinCut || veins.Count == 0) return;
        var live = veins[0];
        if (live.removed || live.glow == null) return;
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.5f);                           // mạch sống đập nhịp (quầng sáng)
        live.glow.color = new Color(1f, 1f, 1f, live.alpha * (0.35f + 0.65f * k) * (succeeding ? 1f : 0.85f));
    }

    // ===================================================================== RẠCH DA
    private void OnSkin()
    {
        if (skinCut || busy) return;
        if (!Man2Ui.Holding(knifeID)) { Man2Ui.Say("Da cô ấy mỏng như giấy. Cần thứ gì đó sắc để rạch.", 4f); return; }
        StartCoroutine(SkinRoutine());
    }

    private IEnumerator SkinRoutine()
    {
        busy = true; skinCut = true;
        Man2Ui.Sfx("dao_rach");
        var panelRt = (RectTransform)transform;
        var a = Man2Ui.PxToLocal(panelRt, new Vector2(980f, LensCy));
        var b = Man2Ui.PxToLocal(panelRt, new Vector2(2330f, LensCy));
        for (float t = 0f; t < 0.9f; t += Time.deltaTime)
        {
            Vector2 p = Vector2.Lerp(a, b, t / 0.9f);
            slit.Set(new List<Vector2> { a, p }, 10f * scale, new Color(0.55f, 0.07f, 0.1f, 1f));
            yield return null;
        }
        slit.Set(new List<Vector2> { a, b }, 10f * scale, new Color(0.55f, 0.07f, 0.1f, 1f));
        // da rách ra, lộ thịt đỏ và mạch máu
        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 1.2f);
            foreach (var v in veins) SetAlpha(v, k);
            var s = slit.color; s.a = 1f - k; slit.color = s;
            if (torn != null) { var tc = torn.color; tc.a = k; torn.color = tc; }
            yield return null;
        }
        foreach (var v in veins) SetAlpha(v, 1f);
        var s0 = slit.color; s0.a = 0f; slit.color = s0;
        if (torn != null) { var tc = torn.color; tc.a = 1f; torn.color = tc; }
        skinZone.raycastTarget = false;
        foreach (var v in veins) v.hit.raycastTarget = true;                     // từ giờ bấm được vào các mạch
        busy = false;
    }

    // ===================================================================== CẮT MẠCH CHẾT
    private bool Blocked(Vein v, List<Vein> blockers)
    {
        bool any = false;
        foreach (var w in veins)
            if (!w.live && !w.removed && w != v && w.z > v.z && Man2Geo.PolylinesIntersect(v.central, w.central))
            {
                any = true;
                if (blockers != null) blockers.Add(w);
            }
        return any;
    }

    private void OnVein(Vein v)
    {
        if (busy || v.removed || !skinCut) return;
        if (v.live) { OnLive(); return; }
        if (!Man2Ui.Holding(knifeID)) { Man2Ui.Say("Cần dao để cắt.", 3f); return; }
        if (Blocked(v, null)) { Man2Ui.Sfx("m2_sai|ui_click", 0.4f); return; }      // còn mạch khác đè lên: không cắt được, không phản ứng gì thêm
        Man2Ui.Sfx("dao_rach");
        StartCoroutine(Remove(v));
    }

    private IEnumerator Remove(Vein v)
    {
        v.removed = true;
        v.hit.raycastTarget = false;
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            float k = t / 0.7f;
            SetAlpha(v, 1f - k);                                                   // cả mạch mờ dần và rơi đi
            v.holder.anchoredPosition = new Vector2(0f, -80f * k);
            yield return null;
        }
        v.holder.gameObject.SetActive(false);
        bool anyDead = false;
        foreach (var w in veins) if (!w.live && !w.removed) anyDead = true;
        if (!anyDead) Man2Ui.Say("Chỉ còn một mạch máu sống ở dưới cùng.", 4f);
    }

    // ===================================================================== CẮM KIM VÀO MẠCH SỐNG
    private void OnLive()
    {
        if (busy || succeeding) return;
        foreach (var w in veins)
            if (!w.live && !w.removed) { Man2Ui.Say("Còn mạch chết phủ lên mạch sống.", 3.5f); return; }
        if (!Man2Ui.Holding(needleID)) { Man2Ui.Say("Mạch máu này còn sống. Cần mũi kim truyền nước.", 4f); return; }
        Man2Ui.ConsumeHeld();
        StartCoroutine(Success());
    }

    private IEnumerator Success()
    {
        busy = true; succeeding = true;
        Man2Ui.Sfx("m2_thanh_cong|ui_click");
        Vein live = veins[0];
        for (float t = 0f; t < 1.4f; t += Time.deltaTime)
        {
            float k = Mathf.PingPong(t * 3f, 1f);
            live.holder.localScale = Vector3.one * (1f + 0.03f * k);
            yield return null;
        }
        live.holder.localScale = Vector3.one;
        Finish();
    }

    private void Finish()
    {
        if (!succeeding) return;
        succeeding = false;
        busy = false;
        if (manager != null) manager.OnWifeHealed();
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (succeeding) Finish();             // đóng panel giữa lúc đang truyền nước: vẫn tính là xong (kim đã dùng rồi)
    }

    private void OnEnable()
    {
        if (!built) return;
        // bị tắt giữa chừng (các coroutine đã dừng): đưa các mạch về trạng thái đúng
        busy = false;
        foreach (var v in veins)
        {
            if (v.removed) { v.holder.gameObject.SetActive(false); continue; }
            v.holder.anchoredPosition = Vector2.zero;
            v.holder.localScale = Vector3.one;
            SetAlpha(v, skinCut ? 1f : 0f);
            v.hit.raycastTarget = skinCut;
        }
        if (skinCut)
        {
            skinZone.raycastTarget = false;
            var s = slit.color; s.a = 0f; slit.color = s;
            if (torn != null) { var tc = torn.color; tc.a = 1f; torn.color = tc; }
        }
    }
}
