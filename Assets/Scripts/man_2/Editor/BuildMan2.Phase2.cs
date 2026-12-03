#if UNITY_EDITOR
using UnityEngine;

/// <summary>Dựng Phase 2: hòm + khóa số + giải mã, băng vết thương, tủ ngăn kéo (rada + máy đo áp suất).</summary>
public static partial class BuildMan2
{
    static partial void BuildPhase2()
    {
        // ---- phòng B: hòm trên bàn lớn
        var chest = WorldSprite(roomB, "ruong", Spr("phong_b", "ruong"), new Vector2(1300f, 872f), 0.45f, 3);
        var ch = chest.AddComponent<Man2Hotspot>(); ch.manager = mgr; ch.spot = Man2Manager.Spot.Chest;
        chest.AddComponent<ItemHoverGlow>();

        // ---- tủ ngăn kéo (trước máy, trên sàn); mở ra thì đổi hình
        var drawer = WorldSprite(roomB, "tu_ngan_keo", Spr("phong_b", "tu_ngan_keo"), new Vector2(2030f, 1262f), 0.55f, 4);
        var dh = drawer.AddComponent<Man2Hotspot>(); dh.manager = mgr; dh.spot = Man2Manager.Spot.Drawer;
        drawer.AddComponent<ItemHoverGlow>();
        mgr.drawerSprite = drawer.GetComponent<SpriteRenderer>();
        mgr.drawerOpenSprite = Spr("phong_b", "tu_ngan_keo_mo");
        var puddle = NewPanel<PuddlePanel>("Puddle_Panel", null, new Color(0.10f, 0.09f, 0.11f, 0.98f));
        puddle.puddleSprite = Spr("panel", "vung_mau_so");
        mgr.puddlePanel = puddle;

        // rada và máy đo áp suất: ẩn cho tới khi mở tủ (rơi ra trước tủ)
        var radar = Pickup(roomB, "nhat_rada", "rada", Spr("vat_pham", "rada"), new Vector2(1780f, 1380f), 0.45f, "");
        var gauge = Pickup(roomB, "nhat_may_ap_suat", "may_ap_suat", Spr("vat_pham", "may_ap_suat"), new Vector2(2290f, 1385f), 0.45f, "");
        radar.gameObject.SetActive(false); gauge.gameObject.SetActive(false);
        mgr.radarPickup = radar; mgr.gaugePickup = gauge;

        // ---- panel
        var chestLock = NewPanel<CodeLockPanel>("ChestLock_Panel", null, new Color(0.12f, 0.1f, 0.12f, 0.97f));
        chestLock.code = "1111"; chestLock.iconSprite = Spr("phong_b", "ruong"); chestLock.iconSize = new Vector2(520f, 384f);
        mgr.chestLock = chestLock;

        var drawerLock = NewPanel<CodeLockPanel>("DrawerLock_Panel", null, new Color(0.12f, 0.1f, 0.12f, 0.97f));
        drawerLock.code = "1918"; drawerLock.iconSprite = Spr("phong_b", "tu_ngan_keo"); drawerLock.iconSize = new Vector2(360f, 432f);
        mgr.drawerLock = drawerLock;

        var cipher = NewPanel<CipherPanel>("Cipher_Panel", null, new Color(0.1f, 0.09f, 0.1f, 0.98f));
        cipher.manager = mgr;
        cipher.letterSprite = Spr("panel", "giay_thu");
        cipher.newsSprite = Spr("panel", "to_bao");
        mgr.cipherPanel = cipher;

        var gauze = NewPanel<GauzePanel>("Gauze_Panel", Spr("panel", "canh_tay_rach"), Color.white);     // nền: cánh tay rách, vết thương chia thành 7 mảnh
        gauze.manager = mgr;
        gauze.slotsSprite = Spr("panel", Man2GauzeData.SlotsSprite);
        var ps = new Sprite[Man2GauzeData.Pieces.Length];
        for (int i = 0; i < ps.Length; i++) ps[i] = Spr("panel", Man2GauzeData.Pieces[i].sprite);
        gauze.pieceSprites = ps;
        var ds = new Sprite[Man2GauzeData.Decoys.Length];
        for (int i = 0; i < ds.Length; i++) ds[i] = Spr("panel", Man2GauzeData.Decoys[i].sprite);
        gauze.decoySprites = ds;
        mgr.gauzePanel = gauze;
    }
}
#endif
