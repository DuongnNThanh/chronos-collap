using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn Focus Cái giường của Elias ở Phòng giữa (room_center):
/// 1. Mới mở Focus: Hiện giường bừa bộn + câu thoại "Phòng bừa bộn quá, có lẽ tí nữa ta cần dọn dẹp."
/// 2. Click vào ga giường bừa bộn: Hiệu ứng lật kéo ga giường sang góc trên trái -> lộ khung gỗ chạm khắc & ổ khóa sắt (cai_giuong_sau_khi _lat_ga.png).
/// 3. Dùng Chìa khóa mật thất (key_lab) mở ổ khóa: Chìa khóa xoay tròn ngược chiều kim đồng hồ -> chuyển cảnh từ từ mở sang hầm cầu thang (chuyen_canh_toi_lab_room.png).
/// 4. Click vào Cửa hang / Cầu thang đi xuống -> Mở khóa và chuyển sang Phòng thí nghiệm (room_lab).
/// </summary>
public class EliasBedSecretPuzzle : MonoBehaviour, IWorldItemDropTarget
{
    [Header("--- Layers ---")]
    public GameObject messyBedLayer;
    public CanvasGroup messyBedCanvasGroup;
    public RectTransform messyBedRect;

    public GameObject strippedBedLayer;
    public RectTransform strippedBedRect;

    public GameObject passageStairLayer;
    public CanvasGroup passageCanvasGroup;
    public RectTransform passageRect;

    [Header("--- Key Animation ---")]
    public RectTransform insertedKeyRect;
    public Image transitionDarkVeil;

    [Header("--- Room Sync ---")]
    public SpriteRenderer roomSheetRenderer;

    [Header("--- Audio ---")]
    public AudioClip clothRustleSfx;
    public AudioClip unlockDoorSfx;
    public AudioClip caveAmbientLoopSfx;
    [Range(0f, 1f)] public float caveAmbientVolume = 0.65f;

    private bool isSheetPulledBack = false;
    private bool isPassageOpened = false;
    private bool isAnimating = false;
    private AudioSource caveAudioSource;

    private void Awake()
    {
        caveAudioSource = gameObject.AddComponent<AudioSource>();
        caveAudioSource.playOnAwake = false;
        caveAudioSource.loop = true;
        caveAudioSource.volume = caveAmbientVolume;
    }

    private void OnEnable()
    {
        RefreshVisualState();
        UpdateCaveAmbientSound();

        if (!isSheetPulledBack && !isPassageOpened)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Phòng bừa bộn quá, có lẽ tí nữa ta cần dọn dẹp.", 0f);
        }
        else if (isPassageOpened)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Lối hầm cầu thang dưới gầm giường vẫn đang mở. Cửa hang dưới dẫn vào Phòng thí nghiệm, cửa phía trên quay về nhà Elias.", 0f);
        }
    }

    private void OnDisable()
    {
        if (caveAudioSource != null && caveAudioSource.isPlaying)
        {
            caveAudioSource.Stop();
        }
    }

    private void UpdateCaveAmbientSound()
    {
        if (caveAudioSource == null) return;

        bool inCave = gameObject.activeInHierarchy &&
                      (isPassageOpened || (passageStairLayer != null && passageStairLayer.activeSelf));
        if (inCave && caveAmbientLoopSfx != null)
        {
            if (caveAudioSource.clip != caveAmbientLoopSfx) caveAudioSource.clip = caveAmbientLoopSfx;
            caveAudioSource.volume = caveAmbientVolume;
            if (!caveAudioSource.isPlaying) caveAudioSource.Play();
        }
        else
        {
            if (caveAudioSource.isPlaying) caveAudioSource.Stop();
        }
    }

    private void RefreshVisualState()
    {
        if (isPassageOpened)
        {
            if (messyBedLayer != null) messyBedLayer.SetActive(false);
            if (strippedBedLayer != null) strippedBedLayer.SetActive(false);
            if (passageStairLayer != null) passageStairLayer.SetActive(true);
            if (passageCanvasGroup != null) passageCanvasGroup.alpha = 1f;
            if (passageRect != null) passageRect.localScale = Vector3.one;
        }
        else if (isSheetPulledBack)
        {
            if (messyBedLayer != null) messyBedLayer.SetActive(false);
            if (strippedBedLayer != null) strippedBedLayer.SetActive(true);
            if (passageStairLayer != null) passageStairLayer.SetActive(false);
        }
        else
        {
            if (messyBedLayer != null) messyBedLayer.SetActive(true);
            if (messyBedCanvasGroup != null) messyBedCanvasGroup.alpha = 1f;
            if (messyBedRect != null)
            {
                messyBedRect.anchoredPosition = Vector2.zero;
                messyBedRect.localScale = Vector3.one;
            }
            if (strippedBedLayer != null) strippedBedLayer.SetActive(true); // Nằm sẵn bên dưới để lật ga mượt
            if (passageStairLayer != null) passageStairLayer.SetActive(false);
        }

        if (insertedKeyRect != null && !isAnimating)
            insertedKeyRect.gameObject.SetActive(false);
        if (transitionDarkVeil != null && !isAnimating)
            transitionDarkVeil.gameObject.SetActive(false);
    }

    public void OnMessySheetClicked()
    {
        if (isAnimating || isSheetPulledBack) return;
        StartCoroutine(PullBackSheetRoutine());
    }

    private IEnumerator PullBackSheetRoutine()
    {
        isAnimating = true;
        AudioManager.Play(AudioManager.SfxButton);

        if (strippedBedLayer != null) strippedBedLayer.SetActive(true);

        float duration = 0.65f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / duration);
            float smooth = u * u * (3f - 2f * u);

            if (messyBedRect != null)
            {
                // Hiệu ứng kéo dồn tấm ga giường bừa bộn về góc trên bên trái khớp với ảnh cai_giuong_sau_khi _lat_ga!
                messyBedRect.anchoredPosition = Vector2.Lerp(Vector2.zero, new Vector2(-420f, 260f), smooth);
                messyBedRect.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.82f, 0.82f, 1f), smooth);
            }
            if (messyBedCanvasGroup != null)
            {
                messyBedCanvasGroup.alpha = Mathf.Lerp(1f, 0f, smooth);
            }
            yield return null;
        }

        isSheetPulledBack = true;
        if (messyBedLayer != null) messyBedLayer.SetActive(false);

        // Cập nhật ga giường ngoài phòng đã được vén gọn
        if (roomSheetRenderer != null)
        {
            roomSheetRenderer.transform.localScale *= 0.82f;
            roomSheetRenderer.color = new Color(0.85f, 0.85f, 0.85f, 0.55f);
        }

        isAnimating = false;
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Dưới lớp ga giường bừa bộn là tấm ván gỗ chạm khắc chim muông... Khoan đã, có một ổ khóa sắt ẩn ngay mép dưới ván giường?!", 0f);
    }

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (isAnimating || !isSheetPulledBack || isPassageOpened) return false;

        if (itemID == "key_lab")
        {
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.RemoveItem("key_lab");
            StartCoroutine(UnlockBedPassageRoutine());
            return true;
        }

        if (itemID == "chia_khoa_nho")
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Chìa khóa đồng nhỏ này là của chiếc tủ thuốc y tế trên tường, không vừa ổ khóa lớn dưới ván giường.", 4.5f);
            return false;
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Ổ khóa này cần đúng chiếc chìa khóa mật thất của nó.", 3.5f);
        return false;
    }

    public void OnKeyholeClicked()
    {
        if (isAnimating || !isSheetPulledBack || isPassageOpened) return;

        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem("key_lab"))
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            StartCoroutine(UnlockBedPassageRoutine());
            return;
        }

        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem("chia_khoa_nho"))
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Chìa khóa tủ thuốc quá nhỏ so với ổ khóa sắt dưới ván giường này.", 4f);
            return;
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Một ổ khóa cổ gắn chặt vào tấm ván giường. Mình cần tìm chiếc chìa khóa tương ứng để mở xem bên dưới giấu thứ gì!", 0f);
    }

    public void OnStrippedBoardClicked()
    {
        if (isAnimating || isPassageOpened) return;
        OnKeyholeClicked();
    }

    private IEnumerator UnlockBedPassageRoutine()
    {
        isAnimating = true;
        AudioManager.Play(AudioManager.SfxButton);

        // 1. Cắm chìa khóa vào ổ & xoay tròn kiểu vặn ngược chiều kim đồng hồ (+360 độ Z)
        if (insertedKeyRect != null)
        {
            insertedKeyRect.gameObject.SetActive(true);
            insertedKeyRect.localRotation = Quaternion.identity;
            insertedKeyRect.localScale = new Vector3(1.25f, 1.25f, 1f);

            // Nhấn chìa khóa lún vào ổ (0.22s)
            float tIn = 0f;
            while (tIn < 0.22f)
            {
                tIn += Time.deltaTime;
                float s = Mathf.Lerp(1.25f, 1.0f, tIn / 0.22f);
                insertedKeyRect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            // Xoay tròn vặn ngược chiều kim đồng hồ (+360 độ)
            float tTurn = 0f;
            float turnDur = 1.05f;
            while (tTurn < turnDur)
            {
                tTurn += Time.deltaTime;
                float u = Mathf.Clamp01(tTurn / turnDur);
                float smooth = u * u * (3f - 2f * u);
                float angleCCW = Mathf.Lerp(0f, 360f, smooth);
                insertedKeyRect.localRotation = Quaternion.Euler(0f, 0f, angleCCW);
                yield return null;
            }
        }

        if (unlockDoorSfx != null) AudioManager.Play(unlockDoorSfx);

        // 2. Rung nhẹ tấm ván giường khi chốt khóa bật mở
        Vector2 baseBoardPos = strippedBedRect != null ? strippedBedRect.anchoredPosition : Vector2.zero;
        float shakeT = 0f;
        while (shakeT < 0.35f)
        {
            shakeT += Time.deltaTime;
            if (strippedBedRect != null)
            {
                strippedBedRect.anchoredPosition = baseBoardPos + new Vector2(Mathf.Sin(shakeT * 55f) * 6f, Mathf.Cos(shakeT * 45f) * 4f);
            }
            yield return null;
        }
        if (strippedBedRect != null) strippedBedRect.anchoredPosition = baseBoardPos;

        // 3. Hiệu ứng chuyển cảnh từ từ mở mở (màn sương tối khép nhẹ rồi mở dần lộ cầu thang ngầm)
        if (transitionDarkVeil != null)
        {
            transitionDarkVeil.gameObject.SetActive(true);
            transitionDarkVeil.color = new Color(0.03f, 0.03f, 0.04f, 0f);
        }

        float fadeDarkDur = 0.65f;
        float f1 = 0f;
        while (f1 < fadeDarkDur)
        {
            f1 += Time.deltaTime;
            if (transitionDarkVeil != null)
            {
                transitionDarkVeil.color = new Color(0.03f, 0.03f, 0.04f, Mathf.Clamp01(f1 / fadeDarkDur));
            }
            yield return null;
        }

        if (insertedKeyRect != null) insertedKeyRect.gameObject.SetActive(false);
        if (strippedBedLayer != null) strippedBedLayer.SetActive(false);
        if (passageStairLayer != null) passageStairLayer.SetActive(true);
        if (passageCanvasGroup != null) passageCanvasGroup.alpha = 1f;
        UpdateCaveAmbientSound();

        // Từ từ mở màn tối + zoom nhẹ mở rộng khung cảnh hầm cầu thang (1.45s)
        float openDur = 1.45f;
        float f2 = 0f;
        while (f2 < openDur)
        {
            f2 += Time.deltaTime;
            float u = Mathf.Clamp01(f2 / openDur);
            float smooth = 1f - Mathf.Pow(1f - u, 3f);
            if (transitionDarkVeil != null)
            {
                transitionDarkVeil.color = new Color(0.03f, 0.03f, 0.04f, 1f - smooth);
            }
            if (passageRect != null)
            {
                float sc = Mathf.Lerp(1.09f, 1.0f, smooth);
                passageRect.localScale = new Vector3(sc, sc, 1f);
            }
            yield return null;
        }

        if (transitionDarkVeil != null) transitionDarkVeil.gameObject.SetActive(false);
        isPassageOpened = true;
        isAnimating = false;
        UpdateCaveAmbientSound();

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Tấm ván giường bật mở ra cả một tầng hầm cầu thang đá bí mật bên dưới! Hãy bấm vào cửa hang bên dưới để đi xuống Phòng thí nghiệm.", 0f);
    }

    /// <summary>Cửa hang phía trên đầu cầu thang -> quay về lại phòng room_center (nhà Elias).</summary>
    public void OnTopCaveDoorReturnClicked()
    {
        if (isAnimating || !isPassageOpened) return;

        if (unlockDoorSfx != null) AudioManager.Play(unlockDoorSfx);
        else AudioManager.Play(AudioManager.SfxButton);

        if (caveAudioSource != null && caveAudioSource.isPlaying)
        {
            caveAudioSource.Stop();
        }

        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        if (rm != null)
        {
            rm.GoToRoom(1); // Về lại room_center khung cảnh nhà Elias
        }

        gameObject.SetActive(false);
    }

    /// <summary>Cửa hang phía dưới góc phải -> đi vào Phòng thí nghiệm (room_lab).</summary>
    public void OnCaveStairDoorClicked()
    {
        if (isAnimating || !isPassageOpened) return;
        StartCoroutine(EnterLabRoomRoutine());
    }

    private IEnumerator EnterLabRoomRoutine()
    {
        isAnimating = true;
        if (caveAudioSource != null && caveAudioSource.isPlaying)
        {
            caveAudioSource.Stop();
        }
        if (unlockDoorSfx != null) AudioManager.Play(unlockDoorSfx);
        else AudioManager.Play(AudioManager.SfxButton);

        if (transitionDarkVeil != null)
        {
            transitionDarkVeil.gameObject.SetActive(true);
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                transitionDarkVeil.color = new Color(0.02f, 0.03f, 0.02f, Mathf.Clamp01(t / 0.45f));
                yield return null;
            }
            transitionDarkVeil.gameObject.SetActive(false);
        }

        bool firstVisit = !Man4GameState.IsLabUnlocked;
        Man4GameState.IsLabUnlocked = true;

        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        if (rm != null)
        {
            rm.enableLabRoom = true;
            rm.GoToRoom(3); // Sang thẳng Phòng thí nghiệm (room_lab)
        }

        isAnimating = false;
        gameObject.SetActive(false); // Đóng BedZoom_Panel để hiện Phòng thí nghiệm

        if (firstVisit)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Đây rồi... Phòng thí nghiệm ngầm X-1912 nằm ngay dưới nền nhà! Mình có thể soi mẫu máu và điều chế Vaccine tại đây.", 0f);
        }
    }
}

/// <summary>
/// Hỗ trợ kéo thả trực tiếp Chìa khóa mật thất (key_lab) vào ổ khóa ván giường trên UI Focus.
/// </summary>
public class BedKeyholeDropZone : MonoBehaviour, IWorldItemDropTarget
{
    public EliasBedSecretPuzzle puzzle;

    public bool OnItemDroppedFromInventory(string itemID)
    {
        return puzzle != null && puzzle.OnItemDroppedFromInventory(itemID);
    }
}
