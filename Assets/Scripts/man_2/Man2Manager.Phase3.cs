using System.Collections;
using UnityEngine;

/// <summary>Phase 3: du hành bằng máy thời gian, dò mìn rada + đường ống (máy đo áp suất, van, nắp), gỡ bom C4, sang Màn 3.</summary>
public partial class Man2Manager
{
    [Header("Phase 3")]
    public TimeMachinePanel machinePanel;
    public RadarPanel radarPanel;
    public GaugePopup gaugePopup;
    public BombPanel bombPanel;
    [Tooltip("Ống có bom: 0,1,2 = ống trên lò, ống đứng bên phải, ống trụ có nắp. Chỉ số này là ống đúng")]
    public int bombPipe = 2;
    [Tooltip("Van tương ứng với ống có bom")]
    public int bombValve = 2;

    public bool Traveled { get; private set; }
    public bool RadarSolved { get; private set; }
    public bool PipeChecked { get; private set; }
    public bool ValveClosed { get; private set; }
    public bool PlateOpened { get; private set; }
    public bool BombDefused { get; private set; }
    public bool BombExploded { get; private set; }

    partial void InitPhase3() { }

    partial void UpdatePhase3()
    {
        // chọn rada trong túi (đã tới Versailles) -> mở màn hình rada (bỏ chọn để lần sau bấm lại mới mở lại)
        var inv = InventoryManager.Instance;
        if (!Traveled || RadarSolved || busy || inv == null || radarPanel == null) return;
        if (inv.IsHoldingItem(radarID))
        {
            inv.DeselectAll();
            if (!radarPanel.gameObject.activeSelf) radarPanel.Open();
        }
    }

    // ---- máy thời gian (phòng B)
    partial void ClickMachine()
    {
        if (Traveled) return;
        if (machinePanel != null) machinePanel.Open();            // mở panel được bất cứ lúc nào; du hành vẫn cần đủ rada, máy đo áp suất, lọ tro cốt (TryTravel)
    }

    /// <summary>TimeMachinePanel gọi khi người chơi chọn nước Pháp. Trả true nếu du hành được.</summary>
    public bool TryTravel()
    {
        if (Traveled || busy) return false;
        if (!Man2Ui.Has(radarID) || !Man2Ui.Has(gaugeID) || !Man2Ui.Has(urnID))
        {
            return false;
        }
        StartCoroutine(TravelRoutine());
        return true;
    }

    private IEnumerator TravelRoutine()
    {
        busy = true;
        Man2Ui.Sfx("m2_xuyen_thoi_gian");
        AudioManager.DuckMusic(0.25f, 3f);
        yield return FadeWhite(1f, 1.6f);
        Traveled = true;
        if (roomManager != null) roomManager.enabled = false;
        if (roomA != null) roomA.SetActive(false);
        if (roomB != null) roomB.SetActive(false);
        if (roomC != null) roomC.SetActive(true);
        foreach (string n in new[] { "btn_left_arrow", "btn_right_arrow" })
        {
            var g = GameObject.Find(n);
            if (g != null) g.SetActive(false);
        }
        yield return new WaitForSeconds(0.6f);
        yield return FadeWhite(0f, 1.8f);
        busy = false;
    }

    // ---- rada, ống, van, nắp (phòng C)
    public void OnRadarSolved()
    {
        if (RadarSolved) return;
        RadarSolved = true;
        if (radarPanel != null) radarPanel.gameObject.SetActive(false);
        Man2Ui.Pin("Cần tìm nơi có áp suất cao và tắt van rồi mới chui vào được đường ống.");   // hiện liên tục đến khi mở nắp ống, vào màn gỡ bom
    }

    partial void ClickPipe(int index)
    {
        if (!Traveled) return;
        if (!RadarSolved) { return; }
        if (!Man2Ui.Holding(gaugeID)) { return; }
        bool bad = index == bombPipe;
        if (gaugePopup != null) gaugePopup.Show(bad);
        if (bad && !PipeChecked)
        {
            PipeChecked = true;
        }
    }

    partial void ClickValve(int index)
    {
        if (!Traveled) return;
        if (!PipeChecked) { return; }
        if (index != bombValve) { return; }
        if (ValveClosed) { return; }
        ValveClosed = true;
        Man2Ui.Sfx("m2_van_xoay|nac_van|ui_click");
    }

    partial void ClickPlate()
    {
        if (!Traveled) return;
        if (!PipeChecked) { return; }
        if (PlateOpened) { if (bombPanel != null && !BombDefused) bombPanel.Open(); return; }
        if (!ValveClosed) { return; }
        if (!Man2Ui.Holding(knifeID)) { return; }
        PlateOpened = true;
        Man2Ui.Unpin();
        StartCoroutine(OpenPlateRoutine());
    }

    private IEnumerator OpenPlateRoutine()
    {
        busy = true;
        Man2Ui.Sfx("m2_nap_bat_ra|kim_loai_vo");
        StartCoroutine(ShakeCamera(0.5f, 0.1f));
        yield return new WaitForSeconds(1.2f);
        busy = false;
        if (bombPanel != null) bombPanel.Open();
    }

    /// <summary>BombPanel gọi khi nhập đúng mã.</summary>
    public void OnBombDefused()
    {
        if (BombDefused) return;
        BombDefused = true;
        StartCoroutine(EndRoutine());
    }

    /// <summary>BombPanel gọi khi hết giờ: bom nổ, trắng xóa rồi sang màn sau (không bắt chơi lại).</summary>
    public void OnBombExploded()
    {
        if (BombDefused || BombExploded) return;
        BombExploded = true;
        StartCoroutine(ExplodeRoutine());
    }

    private IEnumerator ExplodeRoutine()
    {
        busy = true;
        Man2Ui.Sfx("m2_no_bom");
        StartCoroutine(ShakeCamera(1.4f, 0.35f));
        yield return FadeWhite(1f, 0.35f);
        yield return new WaitForSeconds(2.2f);
        LoadNext();
    }

    private IEnumerator EndRoutine()
    {
        busy = true;
        Man2Ui.Sfx("m2_bom_vo_hieu|m2_thanh_cong|ui_click");
        yield return new WaitForSeconds(2.5f);
        Man2Ui.Sfx("m2_xuyen_thoi_gian");
        yield return FadeWhite(1f, 2.2f);
        yield return new WaitForSeconds(1.2f);
        LoadNext();
    }
}
