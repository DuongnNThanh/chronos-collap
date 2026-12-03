using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Khóa số 4 chữ số dùng chung (hòm 1-1-1-1 và tủ ngăn kéo 1-1-1-1). Bấm mũi tên lên/xuống đổi từng chữ số;
/// đúng mã thì tự mở. Không có chữ hướng dẫn. Hình hòm/tủ phía trên do builder gán (iconSprite).</summary>
public class CodeLockPanel : MonoBehaviour
{
    public string code = "1111";
    public Sprite iconSprite;
    public Vector2 iconSize = new Vector2(520f, 380f);

    private readonly int[] vals = new int[4];
    private TextMeshProUGUI[] digits;
    private Action onUnlocked;
    private bool built, unlocked;

    public bool Unlocked { get { return unlocked; } }

    public void Open(Action whenUnlocked)
    {
        onUnlocked = whenUnlocked;
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
    }

    private void Build()
    {
        if (built) return;
        built = true;
        if (iconSprite != null)
        {
            var icon = Man2Ui.Img(transform, "Icon", iconSprite, Color.white, false);
            var irt = icon.rectTransform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = iconSize;
            irt.anchoredPosition = new Vector2(0f, 250f);
        }
        // tấm đồng có 4 bánh chữ số
        var plate = Man2Ui.Img(transform, "Plate", null, new Color(0.62f, 0.48f, 0.2f, 1f), false);
        var prt = plate.rectTransform;
        prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(620f, 340f);
        prt.anchoredPosition = new Vector2(0f, -120f);
        var outline = plate.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.1f, 0.08f, 0.08f, 1f); outline.effectDistance = new Vector2(5f, -5f);

        digits = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            float x = (i - 1.5f) * 135f;
            var slot = Man2Ui.Img(plate.transform, "Slot" + i, null, new Color(0.1f, 0.09f, 0.1f, 1f), false);
            var srt = slot.rectTransform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(100f, 140f);
            srt.anchoredPosition = new Vector2(x, 0f);
            var t = Man2Ui.Text(slot.transform, "Digit", "0", 96f, new Color(0.95f, 0.9f, 0.75f));
            Man2Ui.Stretch(t.rectTransform);
            digits[i] = t;

            MakeArrow(plate.transform, new Vector2(x, 112f), true, delegate { Change(idx, +1); });
            MakeArrow(plate.transform, new Vector2(x, -112f), false, delegate { Change(idx, -1); });
        }
        Man2Ui.KeepCloseOnTop(transform);
    }

    private void MakeArrow(Transform parent, Vector2 pos, bool up, Action onClick)
    {
        var go = Man2Ui.New(up ? "Up" : "Down", parent);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(96f, 54f);
        rt.anchoredPosition = pos;
        var poly = go.AddComponent<Man2Poly>();
        float s = up ? 1f : -1f;
        poly.Set(new List<Vector2> { new Vector2(-40f, -20f * s), new Vector2(40f, -20f * s), new Vector2(0f, 22f * s) }, new Color(0.14f, 0.11f, 0.1f, 1f));
        Man2Ui.MakeClickable(go, delegate { onClick(); });
        var g = go.AddComponent<ItemHoverGlow>();                  // ItemHoverGlow bỏ qua đối tượng không phải Image: chỉ để đủ quy ước
        g.glowColor = new Color(1f, 1f, 1f, 0.2f);
    }

    private void Change(int i, int delta)
    {
        if (unlocked) return;
        vals[i] = (vals[i] + delta + 10) % 10;
        Man2Ui.Sfx("banh_xe_so|ui_click");
        digits[i].text = vals[i].ToString();
        string now = "" + vals[0] + vals[1] + vals[2] + vals[3];
        if (now == code) StartCoroutine(Unlock());
    }

    private IEnumerator Unlock()
    {
        unlocked = true;
        Man2Ui.Sfx("m2_mo_khoa|mo_khoa|ui_click");
        foreach (var d in digits) d.color = new Color(0.5f, 0.95f, 0.5f);
        yield return new WaitForSeconds(0.8f);
        gameObject.SetActive(false);
        if (onUnlocked != null) onUnlocked();
    }

    private void OnDisable()
    {
        // đóng giữa lúc đang mở khóa: vẫn tính là đã mở
        if (unlocked && onUnlocked != null) { var cb = onUnlocked; onUnlocked = null; cb(); }
    }
}
