using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Máy phim ảnh (Máy phóng ảnh Buồng tối) đặt trực tiếp trên bàn room_left.
/// - Người chơi click hoặc kéo thả Cuộn phim (cuon_phim) vào máy -> Bánh xe xoay tròn + tiếng cạch cạch -> Giấy ảnh trắng rơi ra bàn để nhặt!
/// - Nếu sau đó lỡ làm cháy/hỏng giấy ảnh ở khay hóa chất, chỉ cần click lại vào máy để in tờ Giấy ảnh trắng mới.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DarkroomEnlargerMachine : MonoBehaviour, IWorldItemDropTarget
{
    public string requiredFilmID = "cuon_phim";

    [Header("--- Visuals & Effects ---")]
    public Transform reelWheelTransform;        // Bánh xoay cuộn phim trên đầu máy
    public SpriteRenderer redLightBeamRenderer; // Luồng sáng đỏ nhấp nháy khi rọi phim
    public GameObject droppedPaperObject;       // Tờ Giấy ảnh trắng rơi ra trên mặt bàn (PickableItem: giay_anh_trang)
    public Vector3 paperStartLocalPos = new Vector3(4.9f, -1.85f, 0f);
    public Vector3 paperLandingLocalPos = new Vector3(3.65f, -2.55f, 0f);

    [Header("--- Audio ---")]
    public AudioSource audioSource;
    public AudioClip machineCrankSfx;           // tieng_may_phim.wav

    private bool hasFilmLoaded = false;
    private bool isPrinting = false;
    private Vector3 machineOrigPos;

    private void Awake()
    {
        machineOrigPos = transform.localPosition;
        if (redLightBeamRenderer != null) redLightBeamRenderer.gameObject.SetActive(false);
        if (droppedPaperObject != null) droppedPaperObject.SetActive(false);
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (isPrinting) return;

        if (!hasFilmLoaded)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(requiredFilmID))
            {
                LoadFilmAndPrint();
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Máy phóng phim ảnh đang trống. Chưa có cuộn phim nào để chạy!", 0f);
            }
            return;
        }

        // Đã lắp cuộn phim: cho phép in lại tờ giấy ảnh trắng mới nếu người chơi chưa cầm giấy ảnh hoặc vừa làm hỏng ảnh!
        if (DroppedPaperAlreadyWaiting() || PlayerAlreadyHasAnyPhotoPaper())
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Bạn đã có tờ giấy ảnh rồi! Hãy nhặt tờ giấy trên bàn và cho vào Khay A -> Khay B -> Khay C để rửa.", 0f);
            return;
        }

        StartCoroutine(PrintBlankPhotoRoutine());
    }

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (isPrinting) return false;
        if (!hasFilmLoaded && itemID == requiredFilmID)
        {
            LoadFilmAndPrint();
            return true;
        }
        return false;
    }

    private void LoadFilmAndPrint()
    {
        hasFilmLoaded = true;
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.RemoveItem(requiredFilmID);
        }
        if (reelWheelTransform != null) reelWheelTransform.gameObject.SetActive(true);
        StartCoroutine(PrintBlankPhotoRoutine());
    }

    private bool DroppedPaperAlreadyWaiting()
    {
        return droppedPaperObject != null && droppedPaperObject.activeSelf;
    }

    private bool PlayerAlreadyHasAnyPhotoPaper()
    {
        if (InventoryManager.Instance == null) return false;
        return InventoryManager.Instance.HasItem("giay_anh_trang")
            || InventoryManager.Instance.HasItem("giay_anh_buoc1")
            || InventoryManager.Instance.HasItem("giay_anh_buoc2")
            || InventoryManager.Instance.HasItem("giay_anh")
            || DarkroomChemicalTray.IsAnyTrayBusy();
    }

    private IEnumerator PrintBlankPhotoRoutine()
    {
        isPrinting = true;
        if (droppedPaperObject != null) droppedPaperObject.SetActive(false);

        if (audioSource != null && machineCrankSfx != null)
        {
            audioSource.PlayOneShot(machineCrankSfx, 0.95f);
        }

        if (redLightBeamRenderer != null) redLightBeamRenderer.gameObject.SetActive(true);

        // 1. Hiệu ứng bánh xoay quay tròn + thân máy rung nhẹ + đèn đỏ chớp rọi (1.1 giây)
        float duration = 1.1f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (reelWheelTransform != null)
            {
                reelWheelTransform.Rotate(0f, 0f, -520f * Time.deltaTime);
            }
            float jitterX = Mathf.Sin(elapsed * 55f) * 0.035f;
            float jitterY = Mathf.Cos(elapsed * 48f) * 0.025f;
            transform.localPosition = machineOrigPos + new Vector3(jitterX, jitterY, 0f);

            if (redLightBeamRenderer != null)
            {
                float alpha = 0.2f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 18f));
                redLightBeamRenderer.color = new Color(1f, 0.15f, 0.15f, alpha);
            }
            yield return null;
        }

        transform.localPosition = machineOrigPos;
        if (redLightBeamRenderer != null) redLightBeamRenderer.gameObject.SetActive(false);

        // 2. Hiệu ứng tờ Giấy ảnh trắng trượt & rơi từ khe máy xuống mặt bàn!
        if (droppedPaperObject != null)
        {
            droppedPaperObject.transform.localPosition = paperStartLocalPos;
            droppedPaperObject.transform.localRotation = Quaternion.Euler(0, 0, -4f);
            droppedPaperObject.SetActive(true);

            float dropDur = 0.45f;
            float t = 0f;
            while (t < dropDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dropDur);
                // Đường cong trượt ngang và rơi nảy nhẹ xuống mặt bàn
                float easeX = 1f - Mathf.Pow(1f - u, 2f);
                float bounceY = u < 0.75f
                    ? (u / 0.75f) * (u / 0.75f)
                    : 1f - Mathf.Sin(((u - 0.75f) / 0.25f) * Mathf.PI) * 0.14f;

                Vector3 pos = new Vector3(
                    Mathf.Lerp(paperStartLocalPos.x, paperLandingLocalPos.x, easeX),
                    Mathf.Lerp(paperStartLocalPos.y, paperLandingLocalPos.y, bounceY),
                    0f
                );
                droppedPaperObject.transform.localPosition = pos;
                droppedPaperObject.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-4f, 11f, easeX));
                yield return null;
            }
            droppedPaperObject.transform.localPosition = paperLandingLocalPos;
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Giấy ảnh còn chưa có hình. Có lẽ phải cần tráng ảnh.", 0f);
        }

        isPrinting = false;
    }
}
