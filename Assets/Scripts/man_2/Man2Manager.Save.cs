using UnityEngine;

/// <summary>Lưu tiến độ Màn 2 (mức đơn giản): mốc phase 1 = đầu màn, 2 = vợ đã được cứu (cắm kim xong), 3 = vợ vừa chết.
/// "Tiếp tục" vào lại đúng đầu phase đã lưu: dựng lại cờ, hình ảnh và cấp dao + lọ tro cốt. Xem SaveManager.</summary>
public partial class Man2Manager
{
    private const string SaveScene = "Man_2";

    private void Start()
    {
        ApplyResume(SaveManager.ConsumeResumePhase(SaveScene));
    }

    private void ApplyResume(int phase)
    {
        if (phase < 2) return;

        // --- giai đoạn 1 đã xong: khe nứt đã bịt, kim đã cắm, vợ tỉnh
        WifeTalked = true; TeddyOpened = true; TeddyTorn = true; GasStarted = true; gasTriggered = true;
        NeedleDropped = true; WindowPlugged = true; WifeHealed = true;
        if (wifeHealthy != null) wifeHealthy.gameObject.SetActive(true);

        // vật nhặt giai đoạn 1 đã lấy xong; dao và lọ tro cốt nằm sẵn trong túi
        var inv = InventoryManager.Instance;
        foreach (var p in FindObjectsByType<Man2Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (p.itemID != knifeID && p.itemID != urnID && p.itemID != needleID) continue;
            if (inv != null && (p.itemID == knifeID || p.itemID == urnID) && !inv.HasItem(p.itemID)) inv.AddItem(p.itemIcon, p.itemID);
            p.gameObject.SetActive(false);
        }

        if (phase < 3) return;

        // --- giai đoạn 2 đã xong: hòm đã mở, mật thư đã giải, vợ đã mất
        ChestUnlocked = true; CipherSolved = true; WoundBandaged = true;
        WifeBleeding = false; WifeDead = true;
        if (bgA != null && bgNeedleOut != null) bgA.sprite = bgNeedleOut;
        if (wifeHealthy != null) wifeHealthy.gameObject.SetActive(false);
        if (wifeDead != null) wifeDead.gameObject.SetActive(true);
        if (bloodWrist != null) bloodWrist.gameObject.SetActive(false);
        if (bloodPuddle != null) bloodPuddle.gameObject.SetActive(true);
        if (bloodDrip != null) bloodDrip.gameObject.SetActive(true);
    }

    private static void MarkProgress(int phase) { SaveManager.Mark(SaveScene, phase); }

    /// <summary>Qua màn: mở khóa Màn 3 trên menu chọn màn.</summary>
    private static void UnlockNextLevel()
    {
        if (PlayerPrefs.GetInt("UnlockedLevel", 1) < 3) { PlayerPrefs.SetInt("UnlockedLevel", 3); PlayerPrefs.Save(); }
    }
}
