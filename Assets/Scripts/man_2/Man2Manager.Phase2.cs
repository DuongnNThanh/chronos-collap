using System.Collections;
using UnityEngine;

/// <summary>Phase 2: hòm 1-1-1-1 và mật mã; vợ chảy máu, băng vết thương, vợ qua đời; tủ ngăn kéo (rada + máy đo áp suất).</summary>
public partial class Man2Manager
{
    [Header("Phase 2")]
    public CodeLockPanel chestLock;
    public CodeLockPanel drawerLock;
    public CipherPanel cipherPanel;
    public GauzePanel gauzePanel;
    public SpriteRenderer drawerSprite;
    public Sprite drawerOpenSprite;
    public SpriteRenderer bloodDrip;                              // máu chảy từ đầu ngón tay thõng xuống sàn (khi vợ chết)
    public PuddlePanel puddlePanel;                                // bấm vũng máu -> panel hiện mật khẩu tủ ngăn kéo (1918)
    public Man2Pickup radarPickup;
    public Man2Pickup gaugePickup;

    private const string CipherReadLine = "Richter là con trai của đại sứ Gregor. Khi cha bị bắn, Richter tin rằng chỉ nỗi sợ hãi một thế lực tuyệt đối mới tạo nên hòa bình giữa các quốc gia, " +
        "nên hắn đã lên kế hoạch cài bom lúc 10 giờ ngày 11/11/1918 tại Versailles, Pháp.";
    private const string BleedLine = "Cô ấy đang chảy máu từ cổ tay, nơi vết rạch ở Màn 1 vẫn chưa lành! Phải cầm máu ngay!";
    private const string StillBleedLine = "Máu vẫn không ngừng chảy...";
    private const string DeathLine = "Vợ nhắm mắt. Cô ấy đã mất quá nhiều máu.";
    private const string VowLine = "Tôi sẽ thay đổi mọi chuyện.";

    public bool ChestUnlocked { get; private set; }
    public bool CipherSolved { get; private set; }
    public bool WoundBandaged { get; private set; }
    public bool DrawerUnlocked { get; private set; }

    partial void InitPhase2()
    {
        if (radarPickup != null) radarPickup.gameObject.SetActive(false);
        if (gaugePickup != null) gaugePickup.gameObject.SetActive(false);
    }

    partial void UpdatePhase2()
    {
        // quay lại phòng A sau khi đã giải mã: thấy vợ đang chảy máu
        if (CipherSolved && !WifeBleeding && !WifeDead && !WoundBandaged && roomA != null && roomA.activeInHierarchy && !Traveled)
            StartBleeding();
    }

    // ---- hòm
    partial void ClickChest()
    {
        if (!ChestUnlocked)
        {
            if (chestLock != null) chestLock.Open(OnChestUnlocked);
            return;
        }
        if (cipherPanel != null) cipherPanel.Open();
    }

    private void OnChestUnlocked()
    {
        ChestUnlocked = true;
        Man2Ui.Sfx("m2_mo_ruong|mo_ruong|cham_go");
        Man2Ui.Say("Chiếc hòm mở ra: một tờ báo ngày 12/11 và một lá thư cùng ngày, đầy những ký tự lạ.", 6f);
        if (cipherPanel != null) cipherPanel.Open();
    }

    /// <summary>CipherPanel gọi khi gõ xong cả câu.</summary>
    public void OnCipherSolved()
    {
        if (CipherSolved) return;
        CipherSolved = true;
        Man2Ui.Sfx("m2_thanh_cong|ui_click");
        Man2Ui.Say(CipherReadLine, 12f);
    }

    // ---- vợ chảy máu, băng vết thương
    private void StartBleeding()
    {
        WifeBleeding = true;
        if (bloodWrist != null) bloodWrist.gameObject.SetActive(true);
        Man2Ui.Sfx("m2_giot_mau|ui_click");
        Man2Ui.Say(BleedLine, 7f);
    }

    partial void OpenGauze()
    {
        if (gauzePanel != null) gauzePanel.Open();
    }

    /// <summary>GauzePanel gọi khi đã dán đủ băng gạc.</summary>
    public void OnWoundBandaged()
    {
        if (WoundBandaged) return;
        WoundBandaged = true;
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(2.2f);
        Man2Ui.Say(StillBleedLine, 3.5f);
        yield return new WaitForSeconds(4.0f);
        Man2Ui.Sfx("m2_tim_ngung");
        Man2Ui.Say(DeathLine, 4f);
        StartCoroutine(CrossfadeBg(bgNeedleOut, 0.6f));                     // ống truyền tuột khỏi tay (nền ống buông thõng) - khớp với tư thế tay thõng của vợ chết
        if (wifeHealthy != null) wifeHealthy.gameObject.SetActive(false);
        if (wifeDead != null) wifeDead.gameObject.SetActive(true);              // tư thế tay THÕNG khỏi giường, chạm sàn
        if (bloodWrist != null) bloodWrist.gameObject.SetActive(false);
        WifeBleeding = false;
        WifeDead = true;
        MarkProgress(3);
        yield return new WaitForSeconds(4.5f);
        Man2Ui.Say(VowLine, 5f);
        if (bloodPuddle != null) bloodPuddle.gameObject.SetActive(true);                // máu từ ngón tay thõng nhỏ xuống sàn thành vũng
        if (bloodDrip != null) bloodDrip.gameObject.SetActive(true);
        yield return new WaitForSeconds(5.5f);
        Man2Ui.Say("Bàn tay cô ấy thõng xuống sàn, ngón tay dính máu... như vừa viết gì đó.", 6f);
    }

    partial void ClickPuddle()
    {
        if (!WifeDead || bloodPuddle == null || !bloodPuddle.gameObject.activeSelf) return;
        if (puddlePanel != null) puddlePanel.Open();
        
    }

    // ---- tủ ngăn kéo
    partial void ClickDrawer()
    {
        if (DrawerUnlocked) return;
        if (!WifeDead) return;
        if (drawerLock != null) drawerLock.Open(OnDrawerUnlocked);
    }

    private void OnDrawerUnlocked()
    {
        DrawerUnlocked = true;
        Man2Ui.Sfx("mo_ngan_keo|m2_mo_ruong|cham_go");
        if (drawerSprite != null && drawerOpenSprite != null) drawerSprite.sprite = drawerOpenSprite;
        if (radarPickup != null) radarPickup.gameObject.SetActive(true);
        if (gaugePickup != null) gaugePickup.gameObject.SetActive(true);
        
    }
}
