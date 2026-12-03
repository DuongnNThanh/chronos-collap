#if UNITY_EDITOR
using UnityEngine;

/// <summary>Dựng Phase 3: máy thời gian + bản đồ cuộn (phòng B); van, ống, nắp (phòng C); panel máy thời gian, rada, đồng hồ áp suất, bom.</summary>
public static partial class BuildMan2
{
    static partial void BuildPhase3()
    {
        // ---- phòng B: máy phủ bạt (vùng bấm) và bản đồ cuộn trên kệ
        Hotspot(roomB, Man2Manager.Spot.Machine, "bam_may_thoi_gian", new Vector2(1820f, 860f), new Vector2(620f, 560f));
        Pickup(roomB, "nhat_ban_do", "ban_do", Spr("vat_pham", "ban_do_cuon"), new Vector2(420f, 696f), 0.45f, "");

        // ---- phòng C: van, ống, nắp
        Hotspot(roomC, Man2Manager.Spot.ValveA, "bam_van_a", new Vector2(750f, 430f), new Vector2(130f, 130f), true);
        Hotspot(roomC, Man2Manager.Spot.ValveB, "bam_van_b", new Vector2(1334f, 690f), new Vector2(130f, 130f), true);
        Hotspot(roomC, Man2Manager.Spot.ValveC, "bam_van_c", new Vector2(2260f, 770f), new Vector2(130f, 130f), true);
        Hotspot(roomC, Man2Manager.Spot.PipeA, "bam_ong_a", new Vector2(1130f, 520f), new Vector2(500f, 110f));
        Hotspot(roomC, Man2Manager.Spot.PipeB, "bam_ong_b", new Vector2(2430f, 1000f), new Vector2(180f, 560f));
        Hotspot(roomC, Man2Manager.Spot.PipeC, "bam_ong_c_trai", new Vector2(1480f, 925f), new Vector2(400f, 300f));
        Hotspot(roomC, Man2Manager.Spot.PipeC, "bam_ong_c_phai", new Vector2(2095f, 925f), new Vector2(170f, 300f));
        Hotspot(roomC, Man2Manager.Spot.Plate, "bam_nap_ong", new Vector2(1848f, 925f), new Vector2(310f, 200f));

        // ---- panel
        var machine = NewPanel<TimeMachinePanel>("TimeMachine_Panel", SprM1("ban_dieu_kien"), Color.white);
        machine.manager = mgr;
        machine.mapSprite = Spr("panel", "ban_do_chau_au");
        machine.idxSprite = Spr("panel", "ban_do_idx");
        var regions = new Sprite[Man2MapData.All.Length];
        for (int i = 0; i < regions.Length; i++) regions[i] = Spr("panel", "nuoc_" + Man2MapData.All[i].key);
        machine.regionSprites = regions;
        mgr.machinePanel = machine;

        var radar = NewPanel<RadarPanel>("Radar_Panel", null, new Color(0.02f, 0.06f, 0.04f, 1f));
        radar.manager = mgr;
        mgr.radarPanel = radar;

        var gauge = NewPanel<GaugePopup>("Gauge_Popup", null, new Color(0.04f, 0.04f, 0.05f, 0.92f));
        gauge.dialSprite = Spr("panel", "mat_ap_suat");
        mgr.gaugePopup = gauge;

        var bomb = NewPanel<BombPanel>("Bomb_Panel", Spr("panel", "bom_c4"), Color.white);
        bomb.manager = mgr;
        bomb.ashSprite = Spr("panel", "tro_phu");
        bomb.print1Sprite = Spr("panel", "van_tay_1");
        bomb.print2Sprite = Spr("panel", "van_tay_2");
        bomb.screenPx = new Vector4(Man2Layout.BombScreenX0, Man2Layout.BombScreenY0, Man2Layout.BombScreenX1, Man2Layout.BombScreenY1);
        bomb.keysPx = new Vector4(Man2Layout.BombKeysX0, Man2Layout.BombKeysY0, Man2Layout.BombKeysX1, Man2Layout.BombKeysY1);
        mgr.bombPanel = bomb;
    }
}
#endif
