using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

/// <summary>
/// Quản lý màn hình Focus Giường bệnh & Thi thể bác sĩ (room_right):
/// 1. Giai đoạn 1: Dùng Mảnh kính vỡ cắt sợi chỉ đỏ trên thi thể nằm giường -> Mở 2 mé áo khoác bảo hộ.
///    - Lúc mới mở áo khoác: Lớp áo lót xám bên trong vẫn KÍN (xac_chet_ao_lot_kin.png), chưa lộ Hoa Rễ Đỏ!
///    - Trong 2 túi áo lộ ra: Cuộn phim (cuon_phim), Lam kính trắng (lam_kinh_trang) và Hồ sơ nghiên cứu.
/// 2. Hút máu ở vùng CỔ: Kéo thả (hoặc chọn rồi bấm) Ống tiêm rỗng (ong_tiem) vào vùng cổ lộ ra ở phía trên ->
///    Ống tiêm từ trên lao xuống chọc vào cổ, máu chảy loang lổ ra cổ, cột máu từ từ dâng gần đầy dung tích ống tiêm -> Nhận Ống tiêm chứa máu (ong_tiem_mau).
/// 3. Cắt áo lót lộ Hoa Rễ Đỏ: Sau khi đã tráng rõ Giấy ảnh ở Buồng tối (biết vị trí hoa mọc giữa ngực),
///    dùng Cái kéo (cai_keo) cắt rách lớp áo lót ngực -> Lộ hốc ngực (xac_chet_coi_ao_bao_ho.png) và cây Hoa Rễ Đỏ mọc lên để hái (3 lần giật).
/// </summary>
public class CorpseZipperPuzzle : MonoBehaviour, IWorldItemDropTarget
{
    [Header("--- 1. Mã vật phẩm ---")]
    public string glassShardID = "manh_kinh";
    public string syringeID = "ong_tiem";
    public string scissorsID = "cai_keo";
    public bool consumeGlassShard = true;

    [Header("--- 2. Các lớp hiển thị Focus ---")]
    public GameObject closedPocketVisual;      // Lớp 1: Giường bệnh + Thi thể mắc chỉ đỏ
    public RectTransform corpseOnBedRect;
    public GameObject slashEffectVisual;
    public GameObject openedPocketVisual;      // Lớp 2: Cận cảnh áo khoác bảo hộ đã mở
    public Image openedCoatBackgroundImage;    // Đổi từ xac_chet_ao_lot_kin -> xac_chet_coi_ao_bao_ho khi dùng Kéo cắt
    public Sprite intactUndershirtSprite;      // Áo lót kín che ngực
    public Sprite cutOpenChestSprite;          // Áo lót đã cắt lộ hốc rễ ngực
    public RectTransform leftCoatFlapRect;
    public RectTransform rightCoatFlapRect;
    public GameObject redFlowerSproutVisual;   // Hoa Rễ Đỏ mọc giữa lồng ngực (chỉ hiện sau khi dùng Kéo cắt áo!)
    public TextMeshProUGUI flowerHintText;

    [Header("--- 3. Hiệu ứng Kéo cắt áo ngực ---")]
    public RectTransform scissorsAnimRect;     // Hình chiếc kéo nhấp cắt dọc giữa ngực

    [Header("--- 4. Hiệu ứng Rút máu ở vùng CỔ ---")]
    public Image neckBloodStainImage;          // Vết máu chảy loang lổ trên cổ (vet_mau_loang_co.png)
    public RectTransform neckSyringeRoot;      // Gốc ống tiêm từ trên lao xuống cổ
    public RectTransform neckSyringePlunger;   // Pít-tông rút ngược lên khi hút máu
    public Image neckSyringeBloodFill;         // Cột máu đỏ dâng dần lên 85% dung tích ống tiêm

    [Header("--- 5. Vật phẩm thu được ---")]
    public GameObject filmReelItem;            // Cuộn phim (cuon_phim)
    public GameObject blankSlideItem;          // Lam kính trắng chưa có mẫu (lam_kinh_trang)
    public GameObject viralResearchNote;       // Hồ sơ nghiên cứu
    public Sprite filledBloodSyringeSprite;    // Icon Ống tiêm chứa máu (ong_tiem_mau)
    public Sprite bloodSlideSprite;            // Giữ tương thích
    public Sprite redFlowerSprite;             // Icon Hoa rễ đỏ (hoa_re_do)

    [Header("--- 6. Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip cutThreadSfx;
    public AudioClip zipperOpenSfx;
    public AudioClip eerieRevealSfx;

    [Header("--- 7. Sự kiện ---")]
    public UnityEvent onPhase1Completed;

    private bool isCutAndOpened = false;
    private bool isBusyAnimation = false;
    private bool isBloodTaken = false;
    private bool isInnerShirtCut = false;
    private bool isFlowerPicked = false;
    private bool shownIntroLine = false;
    private int flowerPullCount = 0;

    public bool IsCoatOpened => isCutAndOpened;
    public bool IsBusy => isBusyAnimation;
    public bool IsBloodAlreadyTaken => isBloodTaken;

    private void Start()
    {
        if (closedPocketVisual != null) closedPocketVisual.SetActive(true);
        if (slashEffectVisual != null) slashEffectVisual.SetActive(false);
        if (openedPocketVisual != null) openedPocketVisual.SetActive(false);
        if (redFlowerSproutVisual != null) redFlowerSproutVisual.SetActive(false);
        if (filmReelItem != null) filmReelItem.SetActive(false);
        if (blankSlideItem != null) blankSlideItem.SetActive(false);
        if (viralResearchNote != null) viralResearchNote.SetActive(false);
        if (leftCoatFlapRect != null) leftCoatFlapRect.gameObject.SetActive(false);
        if (rightCoatFlapRect != null) rightCoatFlapRect.gameObject.SetActive(false);
        if (scissorsAnimRect != null) scissorsAnimRect.gameObject.SetActive(false);
        if (neckBloodStainImage != null) neckBloodStainImage.gameObject.SetActive(false);
        if (neckSyringeRoot != null) neckSyringeRoot.gameObject.SetActive(false);

        if (openedCoatBackgroundImage != null && intactUndershirtSprite != null)
        {
            openedCoatBackgroundImage.sprite = intactUndershirtSprite;
        }
    }

    private void OnEnable()
    {
        if (!isCutAndOpened && !shownIntroLine)
        {
            shownIntroLine = true;
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Khóa kéo trước ngực bộ đồ bảo hộ bị những sợi chỉ đỏ quấn chặt cứng... Cần một mảnh sắc nhọn để cắt đứt chúng.", 0f);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!isBusyAnimation) gameObject.SetActive(false);
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!isBusyAnimation) gameObject.SetActive(false);
        }
#endif
    }

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (isBusyAnimation) return false;

        // 1. Dùng Mảnh kính cắt sợi chỉ đỏ ở Lớp 1
        if (!isCutAndOpened && itemID == glassShardID)
        {
            EnsureSelectedItemForConsume(glassShardID);
            CutThreadAndOpen();
            return true;
        }

        // 2. Kéo Cái kéo vào ngực áo lót để cắt áo lộ Hoa Rễ Đỏ
        if (isCutAndOpened && !isInnerShirtCut && itemID == scissorsID)
        {
            TryCutInnerShirtWithScissors();
            return true;
        }

        // 3. Dùng Ống tiêm rỗng rút mẫu máu: chỉ tiêm được ở giữa ngực SAU KHI đã cắt áo lót!
        if (isCutAndOpened && !isBloodTaken && itemID == syringeID)
        {
            if (!isInnerShirtCut)
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Không thể lấy mẫu máu từ thi thể được do vướng lớp áo.", 0f);
                return false;
            }
            OnNeckAreaInteracted(true);
            return true;
        }

        return false;
    }

    private void EnsureSelectedItemForConsume(string targetID)
    {
        if (InventoryManager.Instance == null || InventoryManager.Instance.IsHoldingItem(targetID)) return;
        for (int i = 0; i < InventoryManager.Instance.slotItemIDs.Length; i++)
        {
            if (InventoryManager.Instance.slotItemIDs[i] == targetID)
            {
                InventoryManager.Instance.SelectSlot(i);
                break;
            }
        }
    }

    public void OnCorpsePocketClicked()
    {
        if (isBusyAnimation) return;

        if (!isCutAndOpened)
        {
            bool holdingGlass = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(glassShardID);
            if (holdingGlass)
            {
                CutThreadAndOpen();
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Sợi chỉ đỏ rất dai và quấn chặt khóa kéo. Hãy dùng vật gì đó để cứa đứt nó.", 0f);
            }
            return;
        }

        // Đang cầm Cái kéo bấm vào ngực áo lót
        if (!isInnerShirtCut && InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(scissorsID))
        {
            TryCutInnerShirtWithScissors();
            return;
        }

        // Đang cầm Ống tiêm rỗng bấm vào thân áo / ngực
        if (!isBloodTaken && InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(syringeID))
        {
            if (!isInnerShirtCut)
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Không thể lấy mẫu máu từ thi thể được do vướng lớp áo.", 0f);
            }
            else
            {
                OnNeckAreaInteracted(false);
            }
            return;
        }

        if (!isInnerShirtCut && Man4GameState.HasDevelopedPhoto)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Bức ảnh rửa trong Buồng tối cho thấy Hoa Rễ Đỏ mọc ngay giữa lồng ngực. Hãy dùng Cái kéo cắt lớp áo lót này ra!", 0f);
        }
    }

    // =====================================================================
    //  HIỆU ỨNG CHỌC ỐNG TIÊM VÀO CỔ & RÚT MÁU TỪ TỪ GẦN ĐẦY ỐNG
    // =====================================================================
    public void OnNeckAreaInteracted(bool fromDrop)
    {
        if (!isCutAndOpened || isBusyAnimation) return;

        if (!isInnerShirtCut)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Không thể lấy mẫu máu từ thi thể được do vướng lớp áo.", 0f);
            return;
        }

        if (isBloodTaken)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Bạn đã lấy mẫu máu từ vùng ngực rồi.", 0f);
            return;
        }

        bool hasSyringe = fromDrop || (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(syringeID));
        if (!hasSyringe)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Vùng da ngực đã lộ ra... Có thể dùng Ống tiêm rỗng chích vào đây để rút mẫu máu.", 0f);
            return;
        }

        EnsureSelectedItemForConsume(syringeID);
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.ConsumeSelectedItem(); // Đổi Ống tiêm rỗng -> Ống tiêm chứa máu
        }

        StartCoroutine(NeckBloodDrawRoutine());
    }

    private IEnumerator NeckBloodDrawRoutine()
    {
        isBusyAnimation = true;

        if (neckSyringeRoot != null)
        {
            neckSyringeRoot.gameObject.SetActive(true);
            if (neckSyringeBloodFill != null) neckSyringeBloodFill.fillAmount = 0f;
            if (neckSyringePlunger != null) neckSyringePlunger.anchoredPosition = Vector2.zero;

            // 1. Ống tiêm từ phía trên hạ xuống chọc mũi kim đúng giữa vùng da ngực hở (mũi kim cách tâm -180px -> 165 - 180 = -15)
            Vector2 startPos = new Vector2(8f, 360f);
            Vector2 piercePos = new Vector2(8f, 165f);

            float dElapsed = 0f;
            float dDur = 0.42f;
            while (dElapsed < dDur)
            {
                dElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(dElapsed / dDur);
                float ease = 1f - Mathf.Pow(1f - u, 2.5f);
                neckSyringeRoot.anchoredPosition = Vector2.Lerp(startPos, piercePos, ease);
                yield return null;
            }
            neckSyringeRoot.anchoredPosition = piercePos;
        }

        PlaySound(cutThreadSfx);

        // 2. Máu hơi chảy loang lổ ra vùng cổ + Máu từ từ dâng gần đầy (85%) trong dung tích ống tiêm!
        if (neckBloodStainImage != null)
        {
            neckBloodStainImage.gameObject.SetActive(true);
            neckBloodStainImage.rectTransform.localScale = new Vector3(0.22f, 0.22f, 1f);
            neckBloodStainImage.color = new Color(1f, 1f, 1f, 0.2f);
        }

        float drawElapsed = 0f;
        float drawDur = 1.45f;
        while (drawElapsed < drawDur)
        {
            drawElapsed += Time.deltaTime;
            float u = Mathf.Clamp01(drawElapsed / drawDur);
            float smooth = u * u * (3f - 2f * u);

            // Vết máu loang rộng dần trên cổ
            if (neckBloodStainImage != null)
            {
                float stScale = Mathf.Lerp(0.22f, 1.0f, Mathf.Clamp01(u * 1.25f));
                neckBloodStainImage.rectTransform.localScale = new Vector3(stScale, stScale, 1f);
                neckBloodStainImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 0.92f, u));
            }

            // Cột máu trong ống tiêm dâng từ từ lên 0.85 (gần đầy ống!) + Pít-tông kéo ngược lên
            if (neckSyringeBloodFill != null)
            {
                neckSyringeBloodFill.fillAmount = Mathf.Lerp(0f, 0.85f, smooth);
            }
            if (neckSyringePlunger != null)
            {
                neckSyringePlunger.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 108f, smooth));
            }

            yield return null;
        }

        yield return new WaitForSeconds(0.28f);

        // 3. Nhấc ống tiêm đầy máu lên trên rồi đưa vào Túi đồ
        if (neckSyringeRoot != null)
        {
            Vector2 cur = neckSyringeRoot.anchoredPosition;
            Vector2 up = cur + new Vector2(0f, 160f);
            float uElapsed = 0f;
            while (uElapsed < 0.28f)
            {
                uElapsed += Time.deltaTime;
                neckSyringeRoot.anchoredPosition = Vector2.Lerp(cur, up, uElapsed / 0.28f);
                yield return null;
            }
            neckSyringeRoot.gameObject.SetActive(false);
        }

        isBloodTaken = true;
        isBusyAnimation = false;

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.AddItem(filledBloodSyringeSprite ?? bloodSlideSprite, "ong_tiem_mau");
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            Man4GameState.IsLabUnlocked
                ? "Máu đen đặc đã rút gần đầy ống tiêm! Hãy đặt Lam kính trắng lên Kính hiển vi ở Phòng thí nghiệm rồi nhỏ mẫu máu này vào để soi."
                : "Máu đen đặc đã rút gần đầy ống tiêm! Mình cần tìm lối bí mật dẫn xuống Phòng thí nghiệm để soi mẫu máu này dưới Kính hiển vi.",
            0f);
    }

    // =====================================================================
    //  DÙNG CÁI KÉO CẮT LỚP ÁO LÓT NGỰC SAU KHI ĐÃ TRÁNG RÕ GIẤY ẢNH
    // =====================================================================
    private void TryCutInnerShirtWithScissors()
    {
        if (!Man4GameState.HasDevelopedPhoto)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Chưa rõ dưới lớp áo lót này có gì... Hãy mang Cuộn phim sang Buồng tối (phòng trái) tráng rõ giấy ảnh trước đã!", 0f);
            return;
        }

        if (InventoryManager.Instance != null)
        {
            if (InventoryManager.Instance.IsHoldingItem(scissorsID))
                InventoryManager.Instance.ConsumeSelectedItem();
            else
                InventoryManager.Instance.RemoveItem(scissorsID);
        }
        StartCoroutine(CutInnerShirtRevealFlowerRoutine());
    }

    private IEnumerator CutInnerShirtRevealFlowerRoutine()
    {
        isBusyAnimation = true;

        // Hiệu ứng chiếc kéo cắt dọc 3 nhát từ bụng lên giữa ngực áo lót
        if (scissorsAnimRect != null)
        {
            scissorsAnimRect.gameObject.SetActive(true);
            for (int snip = 0; snip < 3; snip++)
            {
                PlaySound(cutThreadSfx);
                Vector2 snipStart = new Vector2(12f, -190f + snip * 85f);
                Vector2 snipEnd = snipStart + new Vector2(0f, 75f);
                float t = 0f;
                while (t < 0.22f)
                {
                    t += Time.deltaTime;
                    float u = t / 0.22f;
                    scissorsAnimRect.anchoredPosition = Vector2.Lerp(snipStart, snipEnd, u);
                    float angle = Mathf.Sin(u * Mathf.PI) * 18f - 10f;
                    scissorsAnimRect.localRotation = Quaternion.Euler(0f, 0f, angle);
                    yield return null;
                }
            }
            scissorsAnimRect.gameObject.SetActive(false);
        }
        else
        {
            PlaySound(cutThreadSfx);
            yield return new WaitForSeconds(0.35f);
        }

        // Đổi nền áo lót kín -> áo lót rách toạc lộ hốc rễ đen
        isInnerShirtCut = true;
        if (openedCoatBackgroundImage != null && cutOpenChestSprite != null)
        {
            openedCoatBackgroundImage.sprite = cutOpenChestSprite;
        }

        // Mọc cây Hoa Rễ Đỏ trồi lên từ giữa ngực!
        PlaySound(eerieRevealSfx);
        if (redFlowerSproutVisual != null)
        {
            redFlowerSproutVisual.SetActive(true);
            RectTransform flRt = redFlowerSproutVisual.GetComponent<RectTransform>();
            if (flRt != null)
            {
                float gElapsed = 0f;
                float gDur = 0.50f;
                while (gElapsed < gDur)
                {
                    gElapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(gElapsed / gDur);
                    float scale = u < 0.8f
                        ? Mathf.Lerp(0.15f, 1.06f, u / 0.8f)
                        : Mathf.Lerp(1.06f, 1.0f, (u - 0.8f) / 0.2f);
                    float sway = Mathf.Sin(u * Mathf.PI * 3f) * 4f * (1f - u);
                    flRt.localScale = new Vector3(scale, scale, 1f);
                    flRt.localRotation = Quaternion.Euler(0f, 0f, sway);
                    yield return null;
                }
                flRt.localScale = Vector3.one;
                flRt.localRotation = Quaternion.identity;
            }
        }

        isBusyAnimation = false;

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Đúng như trên bức ảnh đã tráng! Dưới lớp áo lót là cây Hoa Rễ Đỏ đang cắm chặt rễ vào giữa lồng ngực. Hãy click để nhổ nó!", 0f);
    }

    public void OnRedFlowerClicked()
    {
        if (!isCutAndOpened || !isInnerShirtCut || isBusyAnimation) return;

        // Nếu đang cầm Ống tiêm rỗng mà click vào vùng giữa ngực (dù cây hoa đang ở đó) -> ưu tiên rút mẫu máu!
        if (!isBloodTaken && InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(syringeID))
        {
            OnNeckAreaInteracted(false);
            return;
        }

        if (isFlowerPicked) return;

        flowerPullCount++;
        PlaySound(cutThreadSfx);
        if (redFlowerSproutVisual != null)
        {
            StartCoroutine(PullFlowerTugEffect(redFlowerSproutVisual.GetComponent<RectTransform>()));
        }

        if (flowerPullCount < 3)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                $"Chùm rễ đỏ bám rất chặt vào lồng ngực! Giật mạnh thêm ({flowerPullCount}/3)...", 0f);
        }
        else
        {
            isFlowerPicked = true;
            if (redFlowerSproutVisual != null) redFlowerSproutVisual.SetActive(false);
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(redFlowerSprite, "hoa_re_do");
            }
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đã nhổ được Hoa Rễ Đỏ! Mang sang Bàn điều chế ở Phòng thí nghiệm để giã chiết xuất cùng Cồn y tế.", 0f);
        }
    }

    private IEnumerator PullFlowerTugEffect(RectTransform rt)
    {
        if (rt == null) yield break;
        Vector2 basePos = rt.anchoredPosition + new Vector2(0f, 18f);
        float t = 0f;
        while (t < 0.22f)
        {
            t += Time.deltaTime;
            float shakeX = Mathf.Sin(t * 70f) * 9f * (1f - t / 0.22f);
            rt.anchoredPosition = basePos + new Vector2(shakeX, 0f);
            yield return null;
        }
        rt.anchoredPosition = basePos;
    }

    private void CutThreadAndOpen()
    {
        isCutAndOpened = true;
        isBusyAnimation = true;
        if (consumeGlassShard && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.ConsumeSelectedItem();
        }
        StartCoroutine(CutAndOpenCoatSequence());
    }

    private IEnumerator CutAndOpenCoatSequence()
    {
        PlaySound(cutThreadSfx);
        if (slashEffectVisual != null)
        {
            slashEffectVisual.SetActive(true);
            RectTransform slashRt = slashEffectVisual.GetComponent<RectTransform>();
            Image slashImg = slashEffectVisual.GetComponent<Image>();
            Vector2 origCorpsePos = corpseOnBedRect != null ? corpseOnBedRect.anchoredPosition : Vector2.zero;

            float elapsed = 0f;
            float slashDur = 0.34f;
            while (elapsed < slashDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / slashDur);
                if (slashRt != null)
                    slashRt.localScale = new Vector3(Mathf.Lerp(0.2f, 1.25f, u), Mathf.Lerp(1.5f, 0.35f, u), 1f);
                if (slashImg != null)
                    slashImg.color = new Color(1f, 0.25f, 0.25f, 1f - u * 0.7f);
                if (corpseOnBedRect != null)
                {
                    float sx = Random.Range(-8f, 8f) * (1f - u);
                    float sy = Random.Range(-5f, 5f) * (1f - u);
                    corpseOnBedRect.anchoredPosition = origCorpsePos + new Vector2(sx, sy);
                }
                yield return null;
            }
            if (corpseOnBedRect != null) corpseOnBedRect.anchoredPosition = origCorpsePos;
            slashEffectVisual.SetActive(false);
        }
        else
        {
            yield return new WaitForSeconds(0.28f);
        }

        if (closedPocketVisual != null)
        {
            RectTransform bedRt = closedPocketVisual.GetComponent<RectTransform>();
            float zElapsed = 0f;
            while (zElapsed < 0.30f)
            {
                zElapsed += Time.deltaTime;
                float s = Mathf.Lerp(1f, 1.22f, zElapsed / 0.30f);
                if (bedRt != null) bedRt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (bedRt != null) bedRt.localScale = Vector3.one;
            closedPocketVisual.SetActive(false);
        }

        // Bật lớp áo khoác đã mở (bên trong là áo lót xám KÍN, chưa thấy hoa!) + hiện Cuộn phim, Lam kính trắng & Hồ sơ
        PlaySound(zipperOpenSfx != null ? zipperOpenSfx : cutThreadSfx);
        if (openedCoatBackgroundImage != null && intactUndershirtSprite != null)
        {
            openedCoatBackgroundImage.sprite = intactUndershirtSprite;
        }
        if (openedPocketVisual != null) openedPocketVisual.SetActive(true);
        if (filmReelItem != null) filmReelItem.SetActive(true);
        if (blankSlideItem != null) blankSlideItem.SetActive(true);
        if (viralResearchNote != null) viralResearchNote.SetActive(true);

        if (leftCoatFlapRect != null && rightCoatFlapRect != null)
        {
            leftCoatFlapRect.gameObject.SetActive(true);
            rightCoatFlapRect.gameObject.SetActive(true);
            Image lImg = leftCoatFlapRect.GetComponent<Image>();
            Image rImg = rightCoatFlapRect.GetComponent<Image>();

            float fElapsed = 0f;
            float fDur = 0.52f;
            while (fElapsed < fDur)
            {
                fElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(fElapsed / fDur);
                float ease = 1f - Mathf.Pow(1f - u, 3f);

                leftCoatFlapRect.anchoredPosition = new Vector2(Mathf.Lerp(-250f, -640f, ease), 0f);
                rightCoatFlapRect.anchoredPosition = new Vector2(Mathf.Lerp(250f, 640f, ease), 0f);

                float alpha = Mathf.Clamp01(1.15f - ease * 1.25f);
                if (lImg != null) lImg.color = new Color(1f, 1f, 1f, alpha);
                if (rImg != null) rImg.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }

            leftCoatFlapRect.gameObject.SetActive(false);
            rightCoatFlapRect.gameObject.SetActive(false);
        }

        isBusyAnimation = false;


        onPhase1Completed?.Invoke();
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }
}

/// <summary>
/// Hotspot chuyên biệt gắn trên vùng CỔ của thi thể để nhận kéo-thả hoặc click Ống tiêm rỗng rút máu.
/// </summary>
public class CorpseNeckDropTarget : MonoBehaviour, IWorldItemDropTarget
{
    public CorpseZipperPuzzle parentPuzzle;

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (parentPuzzle == null || !parentPuzzle.IsCoatOpened || parentPuzzle.IsBusy) return false;
        if (itemID == parentPuzzle.syringeID)
        {
            parentPuzzle.OnNeckAreaInteracted(true);
            return true;
        }
        return false;
    }

    public void OnNeckClicked()
    {
        if (parentPuzzle != null)
        {
            parentPuzzle.OnNeckAreaInteracted(false);
        }
    }
}
