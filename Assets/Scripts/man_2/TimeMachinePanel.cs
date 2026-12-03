using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Máy thời gian (Phase 3, câu đố 1), nền là bảng điều khiển của Màn 1. Không có chữ hướng dẫn. Bốn bước:
///   1. Nhập ngày giờ 11/11/1918 10:00 (gõ phím số hoặc bấm bàn phím trên màn hình).
///   2. Máy đòi bản đồ: cầm BẢN ĐỒ bấm vào khe trên màn hình.
///   3. Bản đồ châu Âu tách nước: kéo tên nước thả vào đúng lãnh thổ (đúng thì tên hiện trên nước đó, sai thì quay về).
///   4. Chọn điểm đến: chỉ bấm được nước PHÁP -> du hành (Man2Manager.TryTravel).</summary>
public class TimeMachinePanel : MonoBehaviour
{
    public Man2Manager manager;
    public Sprite mapSprite, idxSprite;
    public Sprite[] regionSprites;            // cùng thứ tự Man2MapData.All
    public string mapID = "ban_do";
    public string answerDigits = "111119181000";

    private enum Stage { Date, Slot, Map, Destination }
    private Stage stage = Stage.Date;
    private bool built, flashing;
    private Image bg;
    private Sprite machineSprite;
    private Color machineColor;
    private GameObject machineLayer, mapLayer, slotObj, keypadObj;
    private TextMeshProUGUI dateText;
    private readonly StringBuilder digits = new StringBuilder();

    // bản đồ
    private RectTransform mapRt, chipLayer;
    private Color32[] idxPixels; private int idxW, idxH;
    private readonly List<Chip> chips = new List<Chip>();
    private int placedCount;
    private const float MapW = 1500f, MapH = 844f;
    private static readonly Vector2 MapPos = new Vector2(190f, 0f);                // bản đồ ở bên phải; danh sách tên nước ở bên TRÁI

    private class Chip { public int region; public RectTransform rt; public Vector2 home; public bool placed; }

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
        ApplyStage();
    }

    // ===================================================================== DỰNG
    private void Build()
    {
        if (built) return;
        built = true;
        Canvas.ForceUpdateCanvases();
        bg = GetComponent<Image>();
        machineSprite = bg.sprite; machineColor = bg.color;

        machineLayer = Man2Ui.New("MachineLayer", transform);
        Man2Ui.Stretch((RectTransform)machineLayer.transform);

        dateText = Man2Ui.Text(machineLayer.transform, "Date", "", 70f, new Color(1f, 0.74f, 0.2f));
        Man2Ui.PlaceBox(dateText.rectTransform, new Vector4(560f, 360f, 1560f, 700f));
        dateText.richText = true;

        // bàn phím số trên màn hình (bên phải màn hình)
        keypadObj = Man2Ui.New("Keypad", machineLayer.transform);
        Man2Ui.Stretch((RectTransform)keypadObj.transform);
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "C" };
        for (int i = 0; i < keys.Length; i++)
        {
            int col = i % 3, row = i / 3;
            float x0 = 1640f + col * 190f, y0 = 330f + row * 170f;
            var key = Man2Ui.Img(keypadObj.transform, "Key" + keys[i], null, new Color(0.14f, 0.16f, 0.2f, 0.95f), true);
            Man2Ui.PlaceBox(key.rectTransform, new Vector4(x0, y0, x0 + 170f, y0 + 150f));
            var t = Man2Ui.Text(key.transform, "T", keys[i], 54f, new Color(0.95f, 0.8f, 0.4f));
            Man2Ui.Stretch(t.rectTransform);
            string k = keys[i];
            Man2Ui.MakeClickable(key.gameObject, delegate { Press(k); });
            key.gameObject.AddComponent<ItemHoverGlow>();
        }

        // khe bản đồ (hiện ở bước 2)
        var slot = Man2Ui.Img(machineLayer.transform, "MapSlot", null, new Color(0.05f, 0.07f, 0.09f, 0.97f), true);
        Man2Ui.PlaceBox(slot.rectTransform, new Vector4(860f, 430f, 1900f, 890f));
        var ol = slot.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.9f, 0.65f, 0.15f, 1f); ol.effectDistance = new Vector2(5f, -5f);
        Man2Ui.MakeClickable(slot.gameObject, delegate { OnSlot(); });
        slot.gameObject.AddComponent<ItemHoverGlow>();
        slotObj = slot.gameObject;
        Man2Ui.KeepCloseOnTop(transform);
    }

    private void ApplyStage()
    {
        bool onMap = stage == Stage.Map || stage == Stage.Destination;
        if (bg != null) { bg.sprite = onMap ? null : machineSprite; bg.color = onMap ? new Color(0.04f, 0.06f, 0.05f, 1f) : machineColor; }
        if (machineLayer != null) machineLayer.SetActive(!onMap);
        if (mapLayer != null) mapLayer.SetActive(onMap);
        if (dateText != null) dateText.gameObject.SetActive(stage == Stage.Date);
        if (keypadObj != null) keypadObj.SetActive(stage == Stage.Date);
        if (slotObj != null) slotObj.SetActive(stage == Stage.Slot);
        if (stage == Stage.Date) RefreshDate(false);
    }

    // ===================================================================== BƯỚC 1: NGÀY GIỜ
    private void OnEnable()
    {
        if (Keyboard.current != null) Keyboard.current.onTextInput += OnChar;
        if (built) ApplyStage();
    }

    private void OnDisable()
    {
        if (Keyboard.current != null) Keyboard.current.onTextInput -= OnChar;
        flashing = false;
    }

    private void OnChar(char ch)
    {
        if (stage != Stage.Date) return;
        if (ch >= '0' && ch <= '9') Press(ch.ToString());
        else if (ch == '\b') Press("<");
    }

    private void Press(string k)
    {
        if (stage != Stage.Date || flashing) return;
        Man2Ui.Sfx("ui_click", 0.7f);
        if (k == "<") { if (digits.Length > 0) digits.Length--; }
        else if (k == "C") digits.Length = 0;
        else if (digits.Length < 12) digits.Append(k);
        RefreshDate(false);
        if (digits.Length == 12)
        {
            if (digits.ToString() == answerDigits) StartCoroutine(DateOk());
            else StartCoroutine(DateWrong());
        }
    }

    private void RefreshDate(bool wrong)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 12; i++)
        {
            sb.Append(i < digits.Length ? digits[i] : '_');
            if (i == 1 || i == 3) sb.Append('/');
            if (i == 7) sb.Append("   ");
            if (i == 9) sb.Append(':');
        }
        dateText.text = sb.ToString();
        dateText.color = wrong ? new Color(0.95f, 0.2f, 0.2f) : new Color(1f, 0.74f, 0.2f);
    }

    private IEnumerator DateWrong()
    {
        flashing = true;
        Man2Ui.Sfx("m2_sai|ui_click");
        RefreshDate(true);
        yield return new WaitForSeconds(0.7f);
        digits.Length = 0;
        flashing = false;
        RefreshDate(false);
    }

    private IEnumerator DateOk()
    {
        flashing = true;
        dateText.color = new Color(0.4f, 0.95f, 0.45f);
        Man2Ui.Sfx("m2_thanh_cong|ui_click");
        yield return new WaitForSeconds(1.0f);
        flashing = false;
        stage = Stage.Slot;
        ApplyStage();
    }

    // ===================================================================== BƯỚC 2: KHE BẢN ĐỒ
    private void OnSlot()
    {
        if (stage != Stage.Slot) return;
        if (!Man2Ui.Holding(mapID)) { return; }
        Man2Ui.ConsumeHeld();
        Man2Ui.Sfx("cham_giay");
        stage = Stage.Map;
        BuildMap();
        ApplyStage();
    }

    // ===================================================================== BƯỚC 3: KÉO TÊN VÀO NƯỚC
    private void BuildMap()
    {
        if (mapLayer != null) return;
        mapLayer = Man2Ui.New("MapLayer", transform);
        Man2Ui.Stretch((RectTransform)mapLayer.transform);

        var map = Man2Ui.Img(mapLayer.transform, "Map", mapSprite, Color.white, false);
        mapRt = map.rectTransform;
        mapRt.anchorMin = mapRt.anchorMax = mapRt.pivot = new Vector2(0.5f, 0.5f);
        mapRt.sizeDelta = new Vector2(MapW, MapH); mapRt.anchoredPosition = MapPos;
        map.preserveAspect = false;

        // chỉ mục nước (đọc pixel R)
        if (idxSprite != null && idxSprite.texture != null)
        {
            try { idxPixels = idxSprite.texture.GetPixels32(); idxW = idxSprite.texture.width; idxH = idxSprite.texture.height; }
            catch (System.Exception e) { Debug.LogError("[TimeMachine] ban_do_idx.png chưa bật Read/Write: chạy lại menu Build Man 2. " + e.Message); }
        }

        chipLayer = Man2Ui.New("Chips", mapLayer.transform).GetComponent<RectTransform>();
        Man2Ui.Stretch(chipLayer);
        var order = new List<int>();
        for (int i = 0; i < Man2MapData.All.Length; i++) order.Add(i);
        for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int tmp = order[i]; order[i] = order[j]; order[j] = tmp; }
        for (int k = 0; k < order.Count; k++)
        {
            var r = Man2MapData.All[order[k]];
            var chip = Man2Ui.Img(chipLayer, "Chip_" + r.key, null, new Color(0.16f, 0.17f, 0.22f, 0.97f), true);
            var rt = chip.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300f, 54f);
            var home = new Vector2(-760f, 350f - k * 62f);                   // cột tên nước bên trái (x -910..-610), bản đồ chiếm -560..940
            rt.anchoredPosition = home;
            var ol = chip.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.9f, 0.7f, 0.25f, 1f); ol.effectDistance = new Vector2(3f, -3f);
            var t = Man2Ui.Text(chip.transform, "T", r.name, 28f, new Color(0.96f, 0.92f, 0.8f));
            Man2Ui.Stretch(t.rectTransform);
            var c = new Chip { region = r.id, rt = rt, home = home };
            chips.Add(c);
            var drag = chip.gameObject.AddComponent<Man2Drag>();
            drag.onEnd = delegate (Man2Drag d) { DropChip(c); };
            chip.gameObject.AddComponent<ItemHoverGlow>();
        }

        // lớp bấm chọn điểm đến (bước 4), nằm trên bản đồ, dưới các tên
        var click = Man2Ui.Img(mapLayer.transform, "DestClick", null, new Color(1f, 1f, 1f, 0.004f), true);
        click.rectTransform.anchorMin = click.rectTransform.anchorMax = click.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        click.rectTransform.sizeDelta = new Vector2(MapW, MapH); click.rectTransform.anchoredPosition = MapPos;
        Man2Ui.MakeClickable(click.gameObject, OnDestClick);
        click.transform.SetSiblingIndex(1);
        Man2Ui.KeepCloseOnTop(transform);
    }

    private int RegionAt(Vector2 mapLocal)
    {
        if (idxPixels == null) return 0;
        float u = mapLocal.x / MapW + 0.5f, v = mapLocal.y / MapH + 0.5f;
        if (u < 0f || u > 1f || v < 0f || v > 1f) return 0;
        int x = Mathf.Clamp((int)(u * idxW), 0, idxW - 1), y = Mathf.Clamp((int)(v * idxH), 0, idxH - 1);
        Color32 c = idxPixels[y * idxW + x];
        return c.a > 0 ? c.r : 0;
    }

    private void DropChip(Chip c)
    {
        if (c.placed) return;
        Vector2 local = mapRt.InverseTransformPoint(c.rt.position);
        int id = RegionAt(local);
        if (id != 0 && id == c.region) { Man2Ui.Sfx("ui_click"); PlaceLabel(c); return; }
        if (id != 0) Man2Ui.Sfx("m2_sai|ui_click", 0.7f);
        StartCoroutine(GoHome(c));
    }

    private IEnumerator GoHome(Chip c)
    {
        Vector2 from = c.rt.anchoredPosition;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            c.rt.anchoredPosition = Vector2.Lerp(from, c.home, Mathf.SmoothStep(0f, 1f, t / 0.25f));
            yield return null;
        }
        c.rt.anchoredPosition = c.home;
    }

    private void PlaceLabel(Chip c)
    {
        c.placed = true;
        c.rt.gameObject.SetActive(false);
        int idx = c.region - 1;
        var r = Man2MapData.All[idx];
        float sx = MapW / Man2Ui.ImgW, sy = MapH / Man2Ui.ImgH;
        // lớp tô vàng nhạt theo hình nước
        if (regionSprites != null && idx < regionSprites.Length && regionSprites[idx] != null)
        {
            var ov = Man2Ui.Img(mapRt, "Region_" + r.key, regionSprites[idx], new Color(1f, 0.82f, 0.3f, 0.5f), false);
            var ort = ov.rectTransform;
            ort.anchorMin = ort.anchorMax = ort.pivot = new Vector2(0.5f, 0.5f);
            ort.sizeDelta = new Vector2((r.x1 - r.x0) * sx, (r.y1 - r.y0) * sy);
            ort.anchoredPosition = new Vector2(((r.x0 + r.x1) * 0.5f / Man2Ui.ImgW - 0.5f) * MapW, (0.5f - (r.y0 + r.y1) * 0.5f / Man2Ui.ImgH) * MapH);
            ov.preserveAspect = false;
        }
        var lab = Man2Ui.Text(mapRt, "Label_" + r.key, r.name, r.key == "ru" || r.key == "tr" ? 34f : 24f, new Color(0.08f, 0.06f, 0.05f));
        var lrt = lab.rectTransform;
        lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(260f, 50f);
        lrt.anchoredPosition = new Vector2((r.cx / Man2Ui.ImgW - 0.5f) * MapW, (0.5f - r.cy / Man2Ui.ImgH) * MapH);
        lab.fontStyle = FontStyles.Bold;
        placedCount++;
        if (placedCount >= chips.Count) StartCoroutine(AllPlaced());
    }

    private IEnumerator AllPlaced()
    {
        yield return new WaitForSeconds(0.8f);
        stage = Stage.Destination;
    }

    // ===================================================================== BƯỚC 4: CHỌN ĐIỂM ĐẾN
    private void OnDestClick(PointerEventData e)
    {
        if (stage != Stage.Destination) return;
        Vector2 lp;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(mapRt, e.position, e.pressEventCamera, out lp)) return;
        int id = RegionAt(lp);
        if (id == 0) return;
        if (Man2MapData.All[id - 1].key == "fr")
        {
            if (manager != null && manager.TryTravel()) gameObject.SetActive(false);
        }
        else { Man2Ui.Sfx("m2_sai|ui_click", 0.7f); }
    }
}
