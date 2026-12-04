using UnityEngine;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    [Header("Giao diện 6 ô icon (kéo Slot_1_Icon -> Slot_6_Icon vào đây)")]
    public Image[] slotIconImages;

    [Header("Giao diện 6 ô Button cha (kéo Slot_1 -> Slot_6 vào đây)")]
    public Transform[] slots;

    [Header("Hiệu ứng Chọn đồ (Grow)")]
    public float selectScale = 1.15f; // Phóng to 15% khi được chọn
    public Color selectColor = new Color(1f, 1.0f, 1.0f, 1f); // Giữ nguyên màu gốc (hoặc xám/vàng nếu muốn)

    [HideInInspector]
    public string[] slotItemIDs;
    [HideInInspector]
    public string selectedItemID = ""; // ID món đồ đang được chọn cầm trên tay
    private int currentSelectedIndex = -1; // Index ô đang được chọn

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        slotItemIDs = new string[slotIconImages.Length];

        // Reset trạng thái ban đầu của các ô chứa
        for (int i = 0; i < slotIconImages.Length; i++)
        {
            if (slotIconImages[i] != null)
            {
                slotIconImages[i].sprite = null;
                slotIconImages[i].color = Color.white; // Đảm bảo vật phẩm giữ nguyên màu gốc
                slotIconImages[i].gameObject.SetActive(false);
            }
            slotItemIDs[i] = "";

            if (slots != null && i < slots.Length && slots[i] != null)
            {
                slots[i].localScale = Vector3.one; // Trở về kích thước 1 bình thường
            }
        }
    }

    // Hàm tự động nhét đồ vào ô trống đầu tiên
    public bool AddItem(Sprite itemSprite, string itemID)
    {
        return AddItem(itemSprite, itemID, null);
    }

    // pickupSound: tiếng nhặt riêng của vật (VD: PickableItem.pickupSfx). null = tiếng nhặt mặc định của AudioManager.
    public bool AddItem(Sprite itemSprite, string itemID, AudioClip pickupSound)
    {
        for (int i = 0; i < slotIconImages.Length; i++)
        {
            if (string.IsNullOrEmpty(slotItemIDs[i]))
            {
                PlaceItemInSlot(i, itemSprite, itemID, pickupSound);
                return true; // Nhặt đồ thành công
            }
        }

        // Nếu vượt quá số ô hiện tại (VD: quá 6 ô), tự động mở rộng thêm ô túi đồ thành lưới 2 cột để không mất vật phẩm!
        int oldLen = slotIconImages.Length;
        int nextCap = oldLen < 12 ? 12 : oldLen + 2;
        ExpandCapacity(nextCap);

        if (slotIconImages.Length > oldLen && string.IsNullOrEmpty(slotItemIDs[oldLen]))
        {
            PlaceItemInSlot(oldLen, itemSprite, itemID, pickupSound);
            return true;
        }

        Debug.Log("Túi đồ đã đầy!");
        return false;
    }

    private void PlaceItemInSlot(int index, Sprite itemSprite, string itemID, AudioClip pickupSound)
    {
        slotItemIDs[index] = itemID;
        slotIconImages[index].sprite = itemSprite;
        slotIconImages[index].color = Color.white; // Ép giữ nguyên màu gốc của ảnh khi nhặt
        slotIconImages[index].preserveAspect = true;
        slotIconImages[index].gameObject.SetActive(true);
        if (pickupSound != null) AudioManager.Play(pickupSound);
        else AudioManager.Play(AudioManager.SfxPickup);

        if (itemID == "key_lab") Man4GameState.HasCollectedLabKey = true;
        if (itemID == "giay_anh") Man4GameState.HasDevelopedPhoto = true;

        // Kẹp gắp phim chỉ dùng cho 2 việc: vớt giấy ảnh hoàn thiện & gõ thanh sắt lấy key_lab -> xong cả 2 thì xóa khỏi túi đồ
        if (Man4GameState.HasCollectedLabKey && Man4GameState.HasDevelopedPhoto && HasItem("kep_gap_phim"))
        {
            RemoveItem("kep_gap_phim");
        }
    }

    /// <summary>
    /// Mở rộng sức chứa túi đồ (VD: từ 6 ô lên 12 ô chia 2 cột gọn gàng trong thanh inventory bar 200px)
    /// mà không cần chỉnh sửa trực tiếp file core_system.prefab dùng chung.
    /// </summary>
    public void ExpandCapacity(int targetSlotCount)
    {
        if (slots == null || slots.Length == 0 || slotIconImages == null || slotIconImages.Length == 0) return;
        if (targetSlotCount <= slots.Length)
        {
            ArrangeTwoColumnGrid(slots.Length);
            return;
        }

        int oldCount = slots.Length;
        Transform barTransform = slots[0].parent;
        if (barTransform == null) return;

        Transform gridContainer = EnsureTwoColumnGridContainer(barTransform, targetSlotCount);

        // Đưa các ô cũ vào lưới 2 cột và căn lại khung icon bên trong
        for (int i = 0; i < oldCount; i++)
        {
            if (slots[i] == null) continue;
            slots[i].SetParent(gridContainer, false);
            slots[i].localScale = (currentSelectedIndex == i) ? new Vector3(selectScale, selectScale, 1f) : Vector3.one;
            NormalizeSlotIconRect(slotIconImages[i]);
        }

        Transform templateSlot = slots[0];
        System.Array.Resize(ref slots, targetSlotCount);
        System.Array.Resize(ref slotIconImages, targetSlotCount);
        System.Array.Resize(ref slotItemIDs, targetSlotCount);

        for (int i = oldCount; i < targetSlotCount; i++)
        {
            GameObject cloneObj = Instantiate(templateSlot.gameObject, gridContainer, false);
            cloneObj.name = $"Slot_Extra_{i + 1}";
            cloneObj.transform.localScale = Vector3.one;

            // Tìm Image con hiển thị icon vật phẩm
            Image iconImg = null;
            Image rootImg = cloneObj.GetComponent<Image>();
            Image[] childImgs = cloneObj.GetComponentsInChildren<Image>(true);
            foreach (Image im in childImgs)
            {
                if (im != rootImg)
                {
                    iconImg = im;
                    break;
                }
            }

            if (iconImg != null)
            {
                iconImg.name = $"slot_{i + 1}";
                iconImg.sprite = null;
                iconImg.color = Color.white;
                iconImg.preserveAspect = true;
                iconImg.gameObject.SetActive(false);
                NormalizeSlotIconRect(iconImg);
            }

            // Xóa Persistent OnClick kế thừa từ ô mẫu (SelectSlot(0)) và gán đúng index mới
            Button btn = cloneObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick = new Button.ButtonClickedEvent();
                int capturedIdx = i;
                btn.onClick.AddListener(() => SelectSlot(capturedIdx));
            }

            slots[i] = cloneObj.transform;
            slotIconImages[i] = iconImg;
            slotItemIDs[i] = "";
        }

        ArrangeTwoColumnGrid(targetSlotCount);

        // Nếu màn chơi đang dùng InventorySlotEnhancer (hover tên + chuột phải xem chi tiết + kéo thả), gắn luôn cho các ô mới
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            InventorySlotEnhancer.AttachToAllInventorySlots(canvas);
        }
    }

    private Transform EnsureTwoColumnGridContainer(Transform barTransform, int totalSlots)
    {
        // Tắt VerticalLayoutGroup mặc định trên thanh inventory bar để bố trí Tiêu đề + Lưới 2 cột chuẩn xác
        VerticalLayoutGroup vlg = barTransform.GetComponent<VerticalLayoutGroup>();
        if (vlg != null) vlg.enabled = false;

        RectTransform barRt = barTransform as RectTransform;
        if (barRt != null)
        {
            barRt.anchorMin = new Vector2(1f, 0f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(1f, 0.5f);
            barRt.anchoredPosition = Vector2.zero;
            barRt.sizeDelta = new Vector2(200f, 0f);
        }

        Transform titleTr = barTransform.Find("Txt_title");
        if (titleTr != null)
        {
            RectTransform rtTitle = titleTr as RectTransform;
            if (rtTitle != null)
            {
                rtTitle.anchorMin = new Vector2(0f, 1f);
                rtTitle.anchorMax = new Vector2(1f, 1f);
                rtTitle.pivot = new Vector2(0.5f, 1f);
                rtTitle.anchoredPosition = new Vector2(0f, -8f);
                rtTitle.sizeDelta = new Vector2(0f, 64f);
            }
        }

        Transform gridTr = barTransform.Find("Slots_Grid");
        if (gridTr == null)
        {
            GameObject gridGo = new GameObject("Slots_Grid");
            gridGo.transform.SetParent(barTransform, false);
            RectTransform rtGrid = gridGo.AddComponent<RectTransform>();
            rtGrid.anchorMin = new Vector2(0f, 0f);
            rtGrid.anchorMax = new Vector2(1f, 1f);
            rtGrid.offsetMin = new Vector2(10f, 14f);
            rtGrid.offsetMax = new Vector2(-10f, -78f);

            GridLayoutGroup glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            glg.childAlignment = TextAnchor.UpperCenter;
            gridTr = gridGo.transform;
        }

        UpdateGridCellSize(gridTr.GetComponent<GridLayoutGroup>(), totalSlots);
        return gridTr;
    }

    private void ArrangeTwoColumnGrid(int totalSlots)
    {
        if (slots == null || slots.Length == 0 || slots[0] == null) return;
        GridLayoutGroup glg = slots[0].parent != null ? slots[0].parent.GetComponent<GridLayoutGroup>() : null;
        if (glg != null) UpdateGridCellSize(glg, totalSlots);
    }

    private void UpdateGridCellSize(GridLayoutGroup glg, int totalSlots)
    {
        if (glg == null) return;
        int rows = Mathf.CeilToInt(totalSlots / 2f);
        float spacingY = rows <= 6 ? 14f : 10f;
        float availableHeight = 960f - Mathf.Max(0, rows - 1) * spacingY;
        float cellHeight = Mathf.Clamp(Mathf.Floor(availableHeight / Mathf.Max(1, rows)), 74f, 114f);
        glg.spacing = new Vector2(12f, spacingY);
        glg.cellSize = new Vector2(84f, cellHeight);
    }

    private void NormalizeSlotIconRect(Image iconImg)
    {
        if (iconImg == null) return;
        RectTransform rt = iconImg.rectTransform;
        if (rt == null) return;
        rt.anchorMin = new Vector2(0.12f, 0.12f);
        rt.anchorMax = new Vector2(0.88f, 0.88f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        iconImg.preserveAspect = true;
    }

    // Hàm gọi khi Click vào ô đồ (Được Button của Slot gọi)
    public void SelectSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slotItemIDs.Length) return;
        if (string.IsNullOrEmpty(slotItemIDs[slotIndex])) return; // Ô trống thì không làm gì
        AudioManager.Play(AudioManager.SfxSelect);

        // Nếu bấm lại vào ô đang chọn -> Bỏ chọn (nhỏ lại)
        if (currentSelectedIndex == slotIndex)
        {
            DeselectAll();
        }
        else
        {
            // Bỏ chọn ô cũ trước
            DeselectAll();

            // Chọn ô mới: Phóng to (Grow)
            currentSelectedIndex = slotIndex;
            selectedItemID = slotItemIDs[slotIndex];

            if (slots[slotIndex] != null)
            {
                slots[slotIndex].localScale = new Vector3(selectScale, selectScale, 1f); // Hiệu ứng Grow
            }
        }
    }

    // Hàm bỏ chọn toàn bộ các ô (Trở lại kích thước bình thường)
    public void DeselectAll()
    {
        selectedItemID = "";
        currentSelectedIndex = -1;

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null)
            {
                slots[i].localScale = Vector3.one; // Reset về tỷ lệ 1x1 thông thường
            }
        }
    }
    // 1. Kiểm tra người chơi có đang chọn đúng vật phẩm này không
    public bool IsHoldingItem(string itemID)
    {
        return !string.IsNullOrEmpty(selectedItemID) && selectedItemID == itemID;
    }

// 2. Xóa vật phẩm đang cầm sau khi đã sử dụng xong (VD: dùng chìa khóa mở cửa)
    public void ConsumeSelectedItem()
    {
        if (string.IsNullOrEmpty(selectedItemID)) return;

        int idx = currentSelectedIndex;
        DeselectAll();
        if (idx >= 0) ClearSlot(idx);
    }

    private void ClearSlot(int index)
    {
        if (slotItemIDs == null || index < 0 || index >= slotItemIDs.Length) return;
        slotItemIDs[index] = "";
        if (slotIconImages[index] != null)
        {
            slotIconImages[index].sprite = null;
            slotIconImages[index].gameObject.SetActive(false);
        }
    }

// 2b. Lấy một vật phẩm ra khỏi túi theo ID (VD: đưa đồng hồ cho tên sát thủ)
    public bool RemoveItem(string itemID)
    {
        if (string.IsNullOrEmpty(itemID) || slotItemIDs == null) return false;
        for (int i = 0; i < slotItemIDs.Length; i++)
        {
            if (slotItemIDs[i] != itemID) continue;
            if (currentSelectedIndex == i) DeselectAll();
            ClearSlot(i);
            return true;
        }
        return false;
    }

    public void ClearAllItems()
    {
        DeselectAll();
        if (slotItemIDs == null) return;
        for (int i = 0; i < slotItemIDs.Length; i++) ClearSlot(i);
    }

    // 4. Kiểm tra trong túi có vật phẩm này không (không cần đang cầm) - từ Màn 3
    public bool HasItem(string itemID)
    {
        if (string.IsNullOrEmpty(itemID) || slotItemIDs == null) return false;
        return System.Array.IndexOf(slotItemIDs, itemID) >= 0;
    }
}