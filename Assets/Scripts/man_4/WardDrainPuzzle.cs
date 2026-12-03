using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn Focus Cống thoát nước dưới giường bệnh nhân (Phòng bệnh nhân - room_right):
/// - Hiển thị vỉ sắt cống có thanh sắt thứ 2 bên trái bị ăn mòn rỉ sét, phía dưới là Chìa khóa mật thất (key_lab).
/// - Người chơi dùng Kẹp gắp phim (kep_gap_phim) gõ mạnh làm gãy thanh sắt mòn -> lộ Chìa khóa mật thất để nhặt.
/// </summary>
public class WardDrainPuzzle : MonoBehaviour, IWorldItemDropTarget
{
    [Header("--- Visuals ---")]
    public RectTransform grateFrameRect;
    public Image grateBarsImage;
    public Sprite intactGrateSprite;
    public Sprite brokenGrateSprite;

    public GameObject keyPickupObject;
    public Image keyVisualImage;

    public RectTransform tongsStrikeRect;
    public RectTransform brokenBarFragmentRect;
    public Image hitSparkImage;

    [Header("--- Audio ---")]
    public AudioSource audioSource;
    public AudioClip metalStrikeSfx;

    private bool isBarBroken = false;
    private bool isAnimating = false;

    private void Start()
    {
        RefreshVisualState();
    }

    private void OnEnable()
    {
        RefreshVisualState();
        if (!isBarBroken)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Dưới khe vỉ sắt cống thoát nước có một chiếc chìa khóa lấp lánh... Thanh sắt thứ hai bên trái trông đã bị ăn mòn rỉ sét gần đứt rồi.", 0f);
        }
    }

    private void RefreshVisualState()
    {
        if (grateBarsImage != null)
        {
            grateBarsImage.sprite = isBarBroken ? brokenGrateSprite : intactGrateSprite;
        }

        if (keyPickupObject != null)
        {
            // Trước khi gãy thanh sắt: vẫn nhìn thấy chìa khóa nằm dưới vỉ sắt nhưng chưa click nhặt xuyên qua song sắt được!
            if (keyVisualImage != null)
            {
                keyVisualImage.raycastTarget = isBarBroken;
            }
            PickableItem pick = keyPickupObject.GetComponent<PickableItem>();
            if (pick != null) pick.enabled = isBarBroken;
        }

        if (tongsStrikeRect != null && !isAnimating)
            tongsStrikeRect.gameObject.SetActive(false);
        if (brokenBarFragmentRect != null && !isAnimating)
            brokenBarFragmentRect.gameObject.SetActive(false);
        if (hitSparkImage != null && !isAnimating)
            hitSparkImage.gameObject.SetActive(false);
    }

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (isBarBroken || isAnimating) return false;

        if (itemID == "kep_gap_phim")
        {
            StartCoroutine(BreakCorrodedBarRoutine());
            return true;
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Vật này không đủ cứng và nặng tay để gõ gãy thanh sắt cống bị mòn.", 4f);
        return false;
    }

    public void OnGrateClicked()
    {
        if (isAnimating) return;

        if (isBarBroken)
        {
            if (keyPickupObject != null && keyPickupObject.activeInHierarchy)
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Thanh sắt đã gãy rồi, hãy click nhặt chiếc chìa khóa bên dưới!", 3.5f);
            }
            else
            {
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Dưới cống thoát nước không còn gì nữa.", 3f);
            }
            return;
        }

        if (InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem("kep_gap_phim"))
        {
            StartCoroutine(BreakCorrodedBarRoutine());
            return;
        }

        string held = InventoryManager.Instance != null ? InventoryManager.Instance.selectedItemID : "";
        if (!string.IsNullOrEmpty(held))
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Vật này không gõ gãy được song sắt. Cần một dụng cụ kim loại cứng cáp như chiếc kẹp sắt!", 4.5f);
            return;
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Tay không không bẻ nổi song sắt đâu. Nhưng thanh sắt thứ hai bên trái đã bị ăn mòn rất mỏng, có thể dùng vật kim loại cứng gõ mạnh cho nó gãy!", 0f);
    }

    private IEnumerator BreakCorrodedBarRoutine()
    {
        isAnimating = true;
        Vector2 baseGratePos = grateFrameRect != null ? grateFrameRect.anchoredPosition : Vector2.zero;

        if (tongsStrikeRect != null)
        {
            tongsStrikeRect.gameObject.SetActive(true);
        }

        // Gõ 2 nhịp bằng Kẹp gắp phim (KHÔNG tiêu hao kẹp gắp phim để người chơi vẫn dùng rửa phim trong Buồng tối bình thường)
        for (int hit = 0; hit < 2; hit++)
        {
            float t = 0f;
            Vector2 startPos = new Vector2(-95f, 150f);
            Vector2 strikePos = new Vector2(-245f, -35f);
            while (t < 0.18f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.18f);
                float ease = u * u;
                if (tongsStrikeRect != null)
                {
                    tongsStrikeRect.anchoredPosition = Vector2.Lerp(startPos, strikePos, ease);
                    tongsStrikeRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, 38f, ease));
                }
                yield return null;
            }

            // Va chạm tóe tia lửa & rung vỉ cống
            if (metalStrikeSfx != null) AudioManager.Play(metalStrikeSfx);
            else AudioManager.Play(AudioManager.SfxButton);

            if (hitSparkImage != null)
            {
                hitSparkImage.gameObject.SetActive(true);
                hitSparkImage.color = new Color(1f, 0.88f, 0.45f, 0.95f);
            }

            // Nhịp thứ 2: Thanh sắt mòn gãy văng ra!
            if (hit == 1)
            {
                isBarBroken = true;
                if (grateBarsImage != null && brokenGrateSprite != null)
                {
                    grateBarsImage.sprite = brokenGrateSprite;
                }
                if (brokenBarFragmentRect != null)
                {
                    brokenBarFragmentRect.gameObject.SetActive(true);
                }
            }

            float shakeT = 0f;
            while (shakeT < 0.22f)
            {
                shakeT += Time.deltaTime;
                if (grateFrameRect != null)
                {
                    float amp = (hit == 1 ? 10f : 6f) * (1f - shakeT / 0.22f);
                    grateFrameRect.anchoredPosition = baseGratePos + new Vector2(Mathf.Sin(shakeT * 75f) * amp, Mathf.Cos(shakeT * 60f) * amp * 0.5f);
                }
                if (hitSparkImage != null)
                {
                    Color c = hitSparkImage.color;
                    c.a = Mathf.Lerp(0.95f, 0f, shakeT / 0.22f);
                    hitSparkImage.color = c;
                }
                if (hit == 1 && brokenBarFragmentRect != null)
                {
                    float fu = shakeT / 0.22f;
                    brokenBarFragmentRect.anchoredPosition = Vector2.Lerp(new Vector2(-263f, 8f), new Vector2(-210f, -195f), fu);
                    brokenBarFragmentRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -68f, fu));
                }
                yield return null;
            }

            if (grateFrameRect != null) grateFrameRect.anchoredPosition = baseGratePos;
            if (hitSparkImage != null) hitSparkImage.gameObject.SetActive(false);

            // Rút kẹp lên nhẹ giữa 2 nhịp
            if (hit == 0)
            {
                float backT = 0f;
                while (backT < 0.16f)
                {
                    backT += Time.deltaTime;
                    if (tongsStrikeRect != null)
                    {
                        tongsStrikeRect.anchoredPosition = Vector2.Lerp(strikePos, startPos, backT / 0.16f);
                        tongsStrikeRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(38f, -25f, backT / 0.16f));
                    }
                    yield return null;
                }
            }
        }

        if (tongsStrikeRect != null) tongsStrikeRect.gameObject.SetActive(false);
        if (brokenBarFragmentRect != null) brokenBarFragmentRect.gameObject.SetActive(false);

        RefreshVisualState();
        isAnimating = false;

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Rắc! Thanh sắt bị ăn mòn đã gãy rời! Giờ mình có thể thò tay nhặt chiếc Chìa khóa bên dưới rồi.", 0f);
    }
}

/// <summary>
/// Hỗ trợ kéo thả trực tiếp Kẹp gắp phim lên vùng vỉ sắt cống trên UI Focus.
/// </summary>
public class DrainGrateDropZone : MonoBehaviour, IWorldItemDropTarget
{
    public WardDrainPuzzle puzzle;

    public bool OnItemDroppedFromInventory(string itemID)
    {
        return puzzle != null && puzzle.OnItemDroppedFromInventory(itemID);
    }
}
