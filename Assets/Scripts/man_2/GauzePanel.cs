using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Panel băng vết thương ở cổ tay vợ (Phase 2, câu đố 2), kiểu GHÉP HÌNH. Nền là ảnh cánh tay đã rách (canh_tay_rach); vết thương hình quả cà
/// được chia sẵn thành 7 mảnh cong khác nhau (vẽ mờ đường ranh). Ở khay có 7 miếng băng gạc đúng hình cùng 2 miếng nhiễu (không vừa chỗ nào), tất cả
/// bị xoay lộn xộn. Kéo từng miếng vào vết thương (chuột trái), XOAY bằng chuột phải (+30 độ) hoặc con lăn; đặt đúng chỗ và đúng góc thì miếng
/// hút khít vào. Dán đủ 7 miếng -> Man2Manager.OnWoundBandaged. Không có chữ.
/// Dữ liệu mảnh/ảnh: Man2GauzeData (sinh tự động bởi tools/gen_man2_assets.py).</summary>
public class GauzePanel : MonoBehaviour
{
    public Man2Manager manager;
    public Sprite slotsSprite;                 // gaze_khe: đường ranh các mảnh
    public Sprite[] pieceSprites;              // theo thứ tự Man2GauzeData.Pieces (id 1..7)
    public Sprite[] decoySprites;              // theo thứ tự Man2GauzeData.Decoys

    private class Piece
    {
        public int id;                         // 1..7 = mảnh đúng; 0 = miếng nhiễu
        public RectTransform rt;
        public Image img;
        public Vector2 slotCenter, home;
        public float angle;
        public bool placed;
    }

    private readonly List<Piece> pieces = new List<Piece>();
    private bool built, finished, notified, warned;
    private float scale;
    private RectTransform layer, slotsRt;
    private const float AngleStep = 30f, AngleTol = 16f;

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
    }

    private void Build()
    {
        if (built) return;
        built = true;
        Canvas.ForceUpdateCanvases();
        var panelRt = (RectTransform)transform;
        scale = Man2Ui.PxScale(panelRt);
        layer = Man2Ui.New("GauzeLayer", transform).GetComponent<RectTransform>();
        Man2Ui.Stretch(layer);

        // đường ranh các mảnh trên vết thương
        var slots = Man2Ui.Img(layer, "Slots", slotsSprite, Color.white, false);
        slotsRt = slots.rectTransform;
        Man2Ui.PlaceBox(slotsRt, new Vector4(Man2GauzeData.SlotsX0, Man2GauzeData.SlotsY0,
            Man2GauzeData.SlotsX0 + Man2GauzeData.SlotsW, Man2GauzeData.SlotsY0 + Man2GauzeData.SlotsH));
        slots.preserveAspect = false;

        // khay đặt băng gạc
        var tray = Man2Ui.Img(layer, "Tray", null, new Color(0.26f, 0.19f, 0.13f, 0.96f), false);
        Man2Ui.PlaceBox(tray.rectTransform, new Vector4(160f, 1020f, 2590f, 1500f));
        var ol = tray.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.07f, 0.05f, 0.04f, 1f); ol.effectDistance = new Vector2(6f, -6f);
        tray.transform.SetSiblingIndex(0);

        // 7 miếng đúng + 2 miếng nhiễu, thứ tự trong khay xáo trộn
        var items = new List<Piece>();
        for (int i = 0; i < Man2GauzeData.Pieces.Length; i++)
        {
            var d = Man2GauzeData.Pieces[i];
            var p = NewPiece(d.id, i < pieceSprites.Length ? pieceSprites[i] : null, d.w, d.h);
            p.slotCenter = Man2Ui.PxToLocal(panelRt, new Vector2(d.x0 + d.w * 0.5f, d.y0 + d.h * 0.5f));
            items.Add(p);
        }
        for (int i = 0; i < Man2GauzeData.Decoys.Length; i++)
        {
            var d = Man2GauzeData.Decoys[i];
            items.Add(NewPiece(0, i < decoySprites.Length ? decoySprites[i] : null, d.w, d.h));
        }
        for (int i = items.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = items[i]; items[i] = items[j]; items[j] = t; }
        Vector2[] spots =
        {
            new Vector2(330f, 1130f), new Vector2(800f, 1130f), new Vector2(1270f, 1130f), new Vector2(1740f, 1130f), new Vector2(2210f, 1130f),
            new Vector2(565f, 1380f), new Vector2(1035f, 1380f), new Vector2(1505f, 1380f), new Vector2(1975f, 1380f),
        };
        for (int i = 0; i < items.Count && i < spots.Length; i++)
        {
            var p = items[i];
            p.home = Man2Ui.PxToLocal(panelRt, spots[i]);
            p.rt.anchoredPosition = p.home;
            // góc xoay ban đầu: mảnh đúng luôn lệch (không bao giờ sẵn đúng góc), miếng nhiễu bất kỳ
            p.angle = p.id > 0 ? 60f + AngleStep * Random.Range(0, 9) : AngleStep * Random.Range(0, 12);
            p.rt.localRotation = Quaternion.Euler(0f, 0f, p.angle);
        }
        Man2Ui.KeepCloseOnTop(transform);
    }

    private Piece NewPiece(int id, Sprite sprite, int w, int h)
    {
        var img = Man2Ui.Img(layer, id > 0 ? "Gauze" + id : "Decoy", sprite, Color.white, true);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h) * scale;
        img.preserveAspect = false;
        var p = new Piece { id = id, rt = rt, img = img };
        var drag = img.gameObject.AddComponent<Man2Drag>();
        drag.onEnd = delegate { Drop(p); };
        var rot = img.gameObject.AddComponent<GauzeRotate>();
        rot.onRotate = delegate (int dir) { Rotate(p, dir); };
        pieces.Add(p);
        return p;
    }

    private void Rotate(Piece p, int dir)
    {
        if (p.placed || finished) return;
        p.angle = Mathf.Repeat(p.angle + dir * AngleStep, 360f);
        p.rt.localRotation = Quaternion.Euler(0f, 0f, p.angle);
        Man2Ui.Sfx("ui_click", 0.5f);
    }

    private void Drop(Piece p)
    {
        if (finished || p.placed) return;
        var panelRt = (RectTransform)transform;
        Rect r = panelRt.rect;
        var pos = p.rt.anchoredPosition;
        if (Mathf.Abs(pos.x) > r.width * 0.5f - 20f || Mathf.Abs(pos.y) > r.height * 0.5f - 20f)      // thả ra ngoài màn hình: về khay
        {
            p.rt.anchoredPosition = p.home;
            return;
        }
        if (p.id == 0) return;                                                                          // miếng nhiễu: không vừa chỗ nào, cứ nằm đó
        float dist = Vector2.Distance(pos, p.slotCenter);
        float angDiff = Mathf.Abs(Mathf.DeltaAngle(p.angle, 0f));
        float tol = 95f * scale;
        if (dist < tol && angDiff <= AngleTol)
        {
            Snap(p);
            return;
        }
        if (dist < tol * 1.8f) Man2Ui.Sfx("m2_sai|ui_click", 0.5f);                                     // đúng chỗ nhưng sai góc (hoặc lệch nhiều): báo khẽ
    }

    private void Snap(Piece p)
    {
        p.placed = true;
        p.rt.anchoredPosition = p.slotCenter;
        p.angle = 0f;
        p.rt.localRotation = Quaternion.identity;
        p.img.raycastTarget = false;
        var drag = p.rt.GetComponent<Man2Drag>(); if (drag != null) drag.enabled = false;
        p.rt.SetSiblingIndex(slotsRt.GetSiblingIndex() + 1);                                            // miếng đã dán nằm dưới các miếng đang kéo
        Man2Ui.Sfx("dan_bang|cham_giay");
        StartCoroutine(Seep(p));
        bool all = true;
        foreach (var q in pieces) if (q.id > 0 && !q.placed) all = false;
        if (all) StartCoroutine(Finish());
    }

    /// <summary>Máu thấm dần qua miếng gạc đã dán.</summary>
    private IEnumerator Seep(Piece p)
    {
        for (float t = 0f; t < 5f; t += Time.deltaTime)
        {
            p.img.color = Color.Lerp(Color.white, new Color(1f, 0.70f, 0.70f, 1f), Mathf.SmoothStep(0f, 1f, t / 5f));
            yield return null;
        }
        p.img.color = new Color(1f, 0.70f, 0.70f, 1f);
    }

    private IEnumerator Finish()
    {
        finished = true;
        yield return new WaitForSeconds(1.6f);
        Complete();
    }

    private void Complete()
    {
        if (notified) return;
        notified = true;
        if (manager != null) manager.OnWoundBandaged();      // báo TRƯỚC khi tắt panel (tắt panel làm dừng coroutine)
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        // đóng panel (nút X) giữa lúc đang chờ hoàn tất: vẫn tính là đã băng xong
        if (finished && !notified) { notified = true; if (manager != null) manager.OnWoundBandaged(); }
        foreach (var p in pieces)
            if (p.placed) p.img.color = new Color(1f, 0.70f, 0.70f, 1f);
    }
}

/// <summary>Xoay một miếng băng: bấm chuột phải hoặc lăn con lăn chuột khi con trỏ đang ở trên miếng.</summary>
public class GauzeRotate : MonoBehaviour, IPointerClickHandler, IScrollHandler
{
    public System.Action<int> onRotate;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Right && onRotate != null) onRotate(1);
    }

    public void OnScroll(PointerEventData e)
    {
        if (onRotate == null || Mathf.Abs(e.scrollDelta.y) < 0.01f) return;
        onRotate(e.scrollDelta.y > 0f ? 1 : -1);
    }
}
