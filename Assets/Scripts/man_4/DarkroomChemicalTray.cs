using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Khay hóa chất / nước đặt trực tiếp trên bàn Buồng tối (room_left) - KHÔNG mở Zoom Panel!
/// - Hỗ trợ cả KÉO THẢ lẫn CLICK để bỏ giấy ảnh vào khay:
///   + Khay A (trayIndex = 0, ~3s): nhận "giay_anh_trang" -> vớt đúng lúc ra "giay_anh_buoc1" (quá giây -> cháy đen "giay_anh_chay_den").
///   + Khay B (trayIndex = 1, ~1s): nhận "giay_anh_buoc1" -> vớt đúng lúc ra "giay_anh_buoc2".
///   + Khay C (trayIndex = 2, ~2s): nhận "giay_anh_buoc2" -> vớt đúng lúc ra "giay_anh" hoàn thiện!
/// - Dùng Kẹp gắp phim ("kep_gap_phim") kéo thả hoặc click vào khay để vớt tờ ảnh -> Hiệu ứng tờ ảnh bay từ từ lên!
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DarkroomChemicalTray : MonoBehaviour, IWorldItemDropTarget
{
    public int trayIndex = 0; // 0 = A (Hiện hình 3s), 1 = B (Nước 1s), 2 = C (Cố định 2s)
    public string tongsItemID = "kep_gap_phim";

    [Header("--- Visuals trên bàn ---")]
    public SpriteRenderer submergedPaperRenderer; // Tờ giấy nằm chìm mờ trong lòng khay
    public SpriteRenderer tongsDipVisual;         // Hình kẹp gắp lao xuống khay khi vớt
    public TextMeshPro worldTimerText;            // Đồng hồ giây lơ lửng ngay trên khay

    [Header("--- 5 Sprite Giấy ảnh kịch bản ---")]
    public Sprite spriteBlank;     // giay_anh_trang
    public Sprite spriteMoBuoc1;   // giay_anh_mo_buoc1
    public Sprite spriteChayDen;   // giay_anh_chay_den
    public Sprite spriteHienNhe2;  // giay_anh_hien_nhe_buoc2
    public Sprite spriteHoanThien; // giay_anh_hoan_thien

    [Header("--- Audio ---")]
    public AudioSource audioSource;
    public AudioClip waterSplashSfx; // tieng_nuoc.wav

    private static int activeBusyCount = 0;
    public static bool IsAnyTrayBusy() => activeBusyCount > 0;

    private readonly float[] minTimes = { 2.1f, 0.5f, 1.2f };
    private readonly float[] maxTimes = { 3.9f, 1.9f, 2.8f };
    private readonly float[] targetTimes = { 3.0f, 1.0f, 2.0f };
    private readonly string[] expectedInputIDs = { "giay_anh_trang", "giay_anh_buoc1", "giay_anh_buoc2" };
    private readonly string[] outputItemIDs = { "giay_anh_buoc1", "giay_anh_buoc2", "giay_anh" };

    private bool isSoaking = false;
    private bool isRevealing = false;
    private string currentSoakingItemID = "";
    private float soakTimer = 0f;
    private Vector3 trayOrigPos;

    private void Awake()
    {
        activeBusyCount = 0;
        trayOrigPos = transform.localPosition;
        if (submergedPaperRenderer != null) submergedPaperRenderer.gameObject.SetActive(false);
        if (tongsDipVisual != null) tongsDipVisual.gameObject.SetActive(false);
        if (worldTimerText != null) worldTimerText.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        activeBusyCount = 0;
    }

    private void Update()
    {
        if (!isSoaking) return;

        soakTimer += Time.deltaTime;
        // Hiệu ứng khay sóng sánh nhẹ khi đang ngâm giấy ảnh
        transform.localPosition = trayOrigPos + new Vector3(0f, Mathf.Sin(Time.time * 5f) * 0.025f, 0f);

        if (worldTimerText != null)
        {
            bool inGoodZone = soakTimer >= minTimes[trayIndex] && soakTimer <= maxTimes[trayIndex];
            bool overTime = soakTimer > maxTimes[trayIndex];

            if (overTime)
            {
                worldTimerText.text = $"{soakTimer:F1}s (QUÁ GIÂY!)";
                worldTimerText.color = new Color(1f, 0.25f, 0.25f, 1f);
            }
            else if (inGoodZone)
            {
                worldTimerText.text = $"{soakTimer:F1}s [DÙNG KẸP VỚT!]";
                worldTimerText.color = new Color(0.3f, 1f, 0.45f, 1f);
            }
            else
            {
                worldTimerText.text = $"{soakTimer:F1}s / {targetTimes[trayIndex]:F0}s";
                worldTimerText.color = new Color(1f, 0.88f, 0.4f, 1f);
            }
        }
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (isRevealing) return;

        string heldID = InventoryManager.Instance != null ? InventoryManager.Instance.selectedItemID : "";

        // 1. Đang có giấy ngâm trong khay -> cần dùng Kẹp gắp phim để vớt lên!
        if (isSoaking)
        {
            if (heldID == tongsItemID)
            {
                PickOutPaperWithTongs();
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Không thể thò tay trần vào hóa chất! Hãy nhặt Kẹp gắp phim treo trên tường rồi chọn/kéo Kẹp gắp vào khay để vớt giấy ảnh lên.", 0f);
            }
            return;
        }

        // 2. Khay đang trống -> kiểm tra xem người chơi có đang cầm tờ giấy ảnh nào để bỏ vào không
        if (IsPhotoPaperID(heldID))
        {
            PutPaperIntoTray(heldID);
        }
        else
        {
            string[] names = { "Khay dung dịch A -Dùng để tráng ảnh", "Khay B (Nước sạch)", "Khay dung dịch C -Dùng để cố định ảnh" };
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                $"{names[trayIndex]}", 0f);
        }
    }

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (isRevealing) return false;

        if (isSoaking && itemID == tongsItemID)
        {
            PickOutPaperWithTongs();
            return true;
        }

        if (!isSoaking && IsPhotoPaperID(itemID))
        {
            PutPaperIntoTray(itemID);
            return true;
        }

        return false;
    }

    private bool IsPhotoPaperID(string id)
    {
        return id == "giay_anh_trang" || id == "giay_anh_buoc1" || id == "giay_anh_buoc2";
    }

    private void PutPaperIntoTray(string itemID)
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.RemoveItem(itemID);
        }

        currentSoakingItemID = itemID;
        soakTimer = 0f;
        isSoaking = true;
        activeBusyCount++;

        if (audioSource != null && waterSplashSfx != null)
        {
            audioSource.PlayOneShot(waterSplashSfx, 0.9f);
        }

        if (submergedPaperRenderer != null)
        {
            submergedPaperRenderer.sprite = spriteBlank;
            submergedPaperRenderer.gameObject.SetActive(true);
        }

        if (worldTimerText != null)
        {
            worldTimerText.text = "0.0s";
            worldTimerText.gameObject.SetActive(true);
        }
    }

    private void PickOutPaperWithTongs()
    {
        isSoaking = false;
        transform.localPosition = trayOrigPos;
        float finalTime = soakTimer;

        if (submergedPaperRenderer != null) submergedPaperRenderer.gameObject.SetActive(false);
        if (worldTimerText != null) worldTimerText.gameObject.SetActive(false);

        if (audioSource != null && waterSplashSfx != null)
        {
            audioSource.PlayOneShot(waterSplashSfx, 0.75f);
        }

        // Xác định kết quả theo đúng thứ tự A -> B -> C và thời gian ngâm!
        bool rightOrder = (currentSoakingItemID == expectedInputIDs[trayIndex]);
        bool tooEarly = finalTime < minTimes[trayIndex];
        bool tooLate = finalTime > maxTimes[trayIndex];

        Sprite resultSprite;
        bool isSuccess = false;
        string feedbackMessage = "";

        if (!rightOrder)
        {
            resultSprite = spriteBlank;
            feedbackMessage = "Sai thứ tự khay! Tờ ảnh bị trắng xóa hư hỏng (Phải theo đúng thứ tự: Khay A -> Khay B -> Khay C). Hãy bấm vào Máy phim ảnh để in tờ mới!";
        }
        else if (tooLate)
        {
            resultSprite = (trayIndex == 0) ? spriteChayDen : spriteBlank;
            feedbackMessage = (trayIndex == 0)
                ? $"Ngâm quá lâu ! Giấy ảnh đã CHÁY ĐEN. Hãy bấm lại vào Máy phim ảnh để in tờ mới!"
                : $"Ngâm quá lâu ! Hóa chất làm phai hỏng tờ ảnh. Hãy bấm vào Máy phim ảnh để in tờ mới!";
        }
        else if (tooEarly)
        {
            resultSprite = spriteBlank;
            feedbackMessage = $"Vớt quá sớm ({finalTime:F1}s, cần khoảng {targetTimes[trayIndex]:F0}s)! Hình chưa kịp lên, hãy bấm vào Máy phim ảnh để in tờ mới!";
        }
        else
        {
            isSuccess = true;
            if (trayIndex == 0) resultSprite = spriteMoBuoc1;
            else if (trayIndex == 1) resultSprite = spriteHienNhe2;
            else resultSprite = spriteHoanThien;
        }

        StartCoroutine(FloatingPhotoRevealRoutine(resultSprite, isSuccess, feedbackMessage));
    }

    private IEnumerator FloatingPhotoRevealRoutine(Sprite revealSprite, bool isSuccess, string failMsg)
    {
        isRevealing = true;

        // 1. Hiện chiếc kẹp gắp nhúng xuống khay vớt lên trong 0.25s
        if (tongsDipVisual != null)
        {
            tongsDipVisual.gameObject.SetActive(true);
            Vector3 dipStart = new Vector3(0.4f, 1.3f, 0f);
            Vector3 dipLow = new Vector3(0.1f, 0.45f, 0f);
            float dt = 0f;
            while (dt < 0.25f)
            {
                dt += Time.deltaTime;
                tongsDipVisual.transform.localPosition = Vector3.Lerp(dipStart, dipLow, Mathf.PingPong(dt * 8f, 1f));
                yield return null;
            }
            tongsDipVisual.gameObject.SetActive(false);
        }

        // 2. Tạo vật thể tờ Giấy ảnh bay từ từ từ mặt khay lên không trung!
        GameObject floatingPaper = new GameObject("Floating_Developed_Paper");
        floatingPaper.transform.SetParent(transform.parent, false);
        Vector3 startPos = transform.localPosition + new Vector3(0f, 0.35f, 0f);
        // Nếu là bước cuối (Khay C hoàn thiện), bay về giữa phòng cho thật hoành tráng!
        Vector3 targetPos = (isSuccess && trayIndex == 2)
            ? new Vector3(-0.8f, 0.65f, 0f)
            : transform.localPosition + new Vector3(0f, 2.55f, 0f);

        floatingPaper.transform.localPosition = startPos;
        floatingPaper.transform.localScale = new Vector3(0.28f, 0.28f, 1f);

        SpriteRenderer sr = floatingPaper.AddComponent<SpriteRenderer>();
        sr.sprite = revealSprite;
        sr.sortingOrder = 15;

        float targetScale = (isSuccess && trayIndex == 2) ? 0.95f : 1.05f;
        float riseDuration = 0.95f;
        float elapsed = 0f;
        while (elapsed < riseDuration)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / riseDuration);
            float smooth = u * u * (3f - 2f * u);

            floatingPaper.transform.localPosition = Vector3.Lerp(startPos, targetPos, smooth);
            float sc = Mathf.Lerp(0.28f, targetScale, smooth);
            floatingPaper.transform.localScale = new Vector3(sc, sc, 1f);
            floatingPaper.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 2f) * 5f);
            yield return null;
        }
        floatingPaper.transform.localPosition = targetPos;
        floatingPaper.transform.localRotation = Quaternion.identity;

        isRevealing = false;

        if (isSuccess)
        {
            // Cho phép người chơi click trực tiếp vào tờ giấy ảnh đang bay lơ lửng để thu vào túi đồ!
            BoxCollider2D col = floatingPaper.AddComponent<BoxCollider2D>();
            if (sr.sprite != null) col.size = sr.sprite.bounds.size;

            floatingPaper.AddComponent<ItemHoverGlow>();
            PickableItem pick = floatingPaper.AddComponent<PickableItem>();
            pick.itemID = outputItemIDs[trayIndex];
            pick.itemIcon = revealSprite;

            // Đánh dấu hoàn thành rửa phim nếu xong Khay C
            if (trayIndex == 2)
            {
                Man4GameState.HasDevelopedPhoto = true;
                Man4GameState.DevelopedPhotoSprite = revealSprite;
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Elias: \"Ảnh đã hiện rõ! Một bông Hoa Rễ Đỏ mọc ngay dưới lớp áo giữa ngực người bệnh, nguồn virus ở trong máu, và góc trên có 4 mũi tên! Hãy click nhặt bức ảnh này!\"", 0f);
            }
            else if (trayIndex == 0)
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Ảnh đã hiện các mảng mờ! Có lẽ cần tráng tiếp để rõ hơn.", 0f);
            }
            else if (trayIndex == 1)
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Chuỗi ADN và bông hoa đỏ ngày càng hiện rõ hơn!", 0f);
            }

            // Chờ người chơi nhặt xong thì giảm activeBusyCount
            StartCoroutine(WaitUntilPickedUp(floatingPaper));
        }
        else
        {
            // Thất bại (Cháy đen hoặc Trắng xóa): lơ lửng 1.3s cho người chơi nhìn rõ rồi mờ dần biến mất!
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(failMsg, 0f);
            yield return new WaitForSeconds(1.25f);

            float fade = 0f;
            while (fade < 0.45f)
            {
                fade += Time.deltaTime;
                float a = Mathf.Lerp(1f, 0f, fade / 0.45f);
                sr.color = new Color(1f, 1f, 1f, a);
                floatingPaper.transform.localPosition += new Vector3(0f, -0.8f * Time.deltaTime, 0f);
                yield return null;
            }

            Destroy(floatingPaper);
            activeBusyCount = Mathf.Max(0, activeBusyCount - 1);
        }
    }

    private IEnumerator WaitUntilPickedUp(GameObject floatingPaper)
    {
        while (floatingPaper != null && floatingPaper.activeSelf)
        {
            yield return null;
        }
        if (floatingPaper != null) Destroy(floatingPaper);
        activeBusyCount = Mathf.Max(0, activeBusyCount - 1);
    }
}
