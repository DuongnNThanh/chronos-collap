using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Gắn tự động lên các ô Slot của Túi đồ (InventoryManager) để bổ sung chuẩn trải nghiệm Rusty Lake:
/// 1. Di chuột vào ô (Hover) -> Hiện nhãn Tên vật phẩm ngay cạnh ô.
/// 2. Click Chuột Phải (Right-click) -> Mở khung phóng to Chi tiết vật phẩm (ảnh lớn + tên + mô tả).
/// 3. Kéo thả (Drag & Drop) -> Kéo vật phẩm từ túi đồ thả trực tiếp vào vật thể ngoài phòng (khay hóa chất, máy phim,...).
/// </summary>
public class InventorySlotEnhancer : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int slotIndex;

    // UI dùng chung cho cả 6 ô
    private static GameObject sharedTooltipObj;
    private static RectTransform sharedTooltipRect;
    private static TextMeshProUGUI sharedTooltipText;

    private static GameObject sharedInspectModal;
    private static Image sharedInspectImage;
    private static TextMeshProUGUI sharedInspectTitle;
    private static TextMeshProUGUI sharedInspectDesc;

    private static GameObject sharedDragGhost;
    private static RectTransform sharedDragGhostRect;
    private static Image sharedDragGhostImage;
    private static Canvas rootCanvas;

    private bool isDraggingThisSlot = false;

    public static void AttachToAllInventorySlots(Canvas canvas)
    {
        if (InventoryManager.Instance == null || InventoryManager.Instance.slots == null) return;
        rootCanvas = canvas;

        EnsureSharedUI(canvas.transform);

        Transform[] slots = InventoryManager.Instance.slots;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            InventorySlotEnhancer enh = slots[i].GetComponent<InventorySlotEnhancer>();
            if (enh == null) enh = slots[i].gameObject.AddComponent<InventorySlotEnhancer>();
            enh.slotIndex = i;
        }
    }

    private static void EnsureSharedUI(Transform canvasTransform)
    {
        if (sharedTooltipObj == null)
        {
            sharedTooltipObj = new GameObject("Inventory_Hover_Tooltip");
            sharedTooltipObj.transform.SetParent(canvasTransform, false);
            sharedTooltipRect = sharedTooltipObj.AddComponent<RectTransform>();
            sharedTooltipRect.sizeDelta = new Vector2(290f, 68f);
            sharedTooltipRect.pivot = new Vector2(1f, 0.5f);

            Image bg = sharedTooltipObj.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.08f, 0.08f, 0.96f);
            bg.raycastTarget = false;

            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(sharedTooltipObj.transform, false);
            RectTransform rtIn = inner.AddComponent<RectTransform>();
            rtIn.anchorMin = Vector2.zero; rtIn.anchorMax = Vector2.one;
            rtIn.offsetMin = new Vector2(2, 2); rtIn.offsetMax = new Vector2(-2, -2);
            Image imgIn = inner.AddComponent<Image>();
            imgIn.color = new Color(0.18f, 0.17f, 0.16f, 0.96f);
            imgIn.raycastTarget = false;

            GameObject txtGo = new GameObject("Label");
            txtGo.transform.SetParent(sharedTooltipObj.transform, false);
            RectTransform rtTxt = txtGo.AddComponent<RectTransform>();
            rtTxt.anchorMin = Vector2.zero; rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = new Vector2(10, 4); rtTxt.offsetMax = new Vector2(-10, -4);
            sharedTooltipText = txtGo.AddComponent<TextMeshProUGUI>();
            sharedTooltipText.fontSize = 18;
            sharedTooltipText.fontStyle = FontStyles.Bold;
            sharedTooltipText.alignment = TextAlignmentOptions.Center;
            sharedTooltipText.color = new Color(0.96f, 0.92f, 0.8f, 1f);
            sharedTooltipText.raycastTarget = false;

            sharedTooltipObj.SetActive(false);
        }

        if (sharedDragGhost == null)
        {
            sharedDragGhost = new GameObject("Inventory_Drag_Ghost");
            sharedDragGhost.transform.SetParent(canvasTransform, false);
            sharedDragGhostRect = sharedDragGhost.AddComponent<RectTransform>();
            sharedDragGhostRect.sizeDelta = new Vector2(90, 90);
            sharedDragGhostImage = sharedDragGhost.AddComponent<Image>();
            sharedDragGhostImage.preserveAspect = true;
            sharedDragGhostImage.color = new Color(1f, 1f, 1f, 0.85f);
            sharedDragGhostImage.raycastTarget = false;
            sharedDragGhost.SetActive(false);
        }

        if (sharedInspectModal == null)
        {
            sharedInspectModal = new GameObject("Inventory_Inspect_Modal");
            sharedInspectModal.transform.SetParent(canvasTransform, false);
            RectTransform rtM = sharedInspectModal.AddComponent<RectTransform>();
            rtM.anchorMin = Vector2.zero; rtM.anchorMax = Vector2.one;
            rtM.offsetMin = Vector2.zero; rtM.offsetMax = new Vector2(-210f, 0f);

            Image dimBg = sharedInspectModal.AddComponent<Image>();
            dimBg.color = new Color(0.02f, 0.02f, 0.03f, 0.88f);
            Button closeBgBtn = sharedInspectModal.AddComponent<Button>();
            closeBgBtn.transition = Selectable.Transition.None;
            closeBgBtn.onClick.AddListener(() => sharedInspectModal.SetActive(false));

            GameObject card = new GameObject("Inspect_Card");
            card.transform.SetParent(sharedInspectModal.transform, false);
            RectTransform rtCard = card.AddComponent<RectTransform>();
            rtCard.anchoredPosition = Vector2.zero;
            rtCard.sizeDelta = new Vector2(1060f, 780f);
            Image cardBorder = card.AddComponent<Image>();
            cardBorder.color = new Color(0.06f, 0.06f, 0.06f, 1f);

            GameObject cardInner = new GameObject("Inner");
            cardInner.transform.SetParent(card.transform, false);
            RectTransform rtCI = cardInner.AddComponent<RectTransform>();
            rtCI.anchorMin = Vector2.zero; rtCI.anchorMax = Vector2.one;
            rtCI.offsetMin = new Vector2(4, 4); rtCI.offsetMax = new Vector2(-4, -4);
            cardInner.AddComponent<Image>().color = new Color(0.15f, 0.14f, 0.14f, 0.98f);

            // Ảnh vật phẩm phóng to
            GameObject iconGo = new GameObject("Item_Large_Image");
            iconGo.transform.SetParent(card.transform, false);
            RectTransform rtIcon = iconGo.AddComponent<RectTransform>();
            rtIcon.anchoredPosition = new Vector2(0f, 115f);
            rtIcon.sizeDelta = new Vector2(880f, 460f);
            sharedInspectImage = iconGo.AddComponent<Image>();
            sharedInspectImage.preserveAspect = true;
            sharedInspectImage.raycastTarget = false;

            // Tiêu đề vật phẩm
            GameObject titleGo = new GameObject("Item_Title");
            titleGo.transform.SetParent(card.transform, false);
            RectTransform rtTitle = titleGo.AddComponent<RectTransform>();
            rtTitle.anchoredPosition = new Vector2(0f, -155f);
            rtTitle.sizeDelta = new Vector2(960f, 52f);
            sharedInspectTitle = titleGo.AddComponent<TextMeshProUGUI>();
            sharedInspectTitle.fontSize = 32f;
            sharedInspectTitle.fontStyle = FontStyles.Bold;
            sharedInspectTitle.alignment = TextAlignmentOptions.Center;
            sharedInspectTitle.color = new Color(0.96f, 0.86f, 0.58f, 1f);
            sharedInspectTitle.raycastTarget = false;

            // Mô tả chi tiết
            GameObject descGo = new GameObject("Item_Description");
            descGo.transform.SetParent(card.transform, false);
            RectTransform rtDesc = descGo.AddComponent<RectTransform>();
            rtDesc.anchoredPosition = new Vector2(0f, -245f);
            rtDesc.sizeDelta = new Vector2(940f, 115f);
            sharedInspectDesc = descGo.AddComponent<TextMeshProUGUI>();
            sharedInspectDesc.fontSize = 23f;
            sharedInspectDesc.alignment = TextAlignmentOptions.Top;
            sharedInspectDesc.color = new Color(0.92f, 0.92f, 0.9f, 1f);
            sharedInspectDesc.raycastTarget = false;

            // Gợi ý đóng
            GameObject closeHint = new GameObject("Close_Hint");
            closeHint.transform.SetParent(card.transform, false);
            RectTransform rtCH = closeHint.AddComponent<RectTransform>();
            rtCH.anchoredPosition = new Vector2(0f, -348f);
            rtCH.sizeDelta = new Vector2(560f, 36f);
            TextMeshProUGUI tmpCH = closeHint.AddComponent<TextMeshProUGUI>();
            tmpCH.text = "(Click chuột bất kỳ đâu để đóng)";
            tmpCH.fontSize = 18f;
            tmpCH.fontStyle = FontStyles.Italic;
            tmpCH.alignment = TextAlignmentOptions.Center;
            tmpCH.color = new Color(0.7f, 0.7f, 0.7f, 0.85f);
            tmpCH.raycastTarget = false;

            sharedInspectModal.SetActive(false);
        }
    }

    private string GetCurrentItemID()
    {
        if (InventoryManager.Instance == null || InventoryManager.Instance.slotItemIDs == null) return "";
        if (slotIndex < 0 || slotIndex >= InventoryManager.Instance.slotItemIDs.Length) return "";
        return InventoryManager.Instance.slotItemIDs[slotIndex];
    }

    private Sprite GetCurrentItemSprite()
    {
        if (InventoryManager.Instance == null || InventoryManager.Instance.slotIconImages == null) return null;
        if (slotIndex < 0 || slotIndex >= InventoryManager.Instance.slotIconImages.Length) return null;
        Image img = InventoryManager.Instance.slotIconImages[slotIndex];
        return img != null ? img.sprite : null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        string id = GetCurrentItemID();
        if (string.IsNullOrEmpty(id) || sharedTooltipObj == null) return;

        var meta = InventoryItemDatabase.GetMeta(id);
        sharedTooltipText.text = $"{meta.displayName}\n<size=14><color=#C9BEA2>Chuột phải để xem chi tiết</color></size>";
        sharedTooltipObj.transform.SetAsLastSibling();
        sharedTooltipObj.SetActive(true);

        // Đặt tooltip nằm gọn ngay bên trái thanh túi đồ (không đè lên cột trái khi đang trỏ cột phải)
        Vector3 slotWorldPos = transform.position;
        sharedTooltipRect.position = slotWorldPos;

        RectTransform barRt = InventoryManager.Instance != null ? InventoryManager.Instance.transform as RectTransform : null;
        if (barRt != null && rootCanvas != null)
        {
            Vector3[] corners = new Vector3[4];
            barRt.GetWorldCorners(corners); // corners[0] = bottom-left của thanh túi đồ
            Vector3 tipPos = sharedTooltipRect.position;
            tipPos.x = corners[0].x;
            sharedTooltipRect.position = tipPos;
            sharedTooltipRect.anchoredPosition += new Vector2(-10f, 0f);
        }
        else
        {
            sharedTooltipRect.anchoredPosition += new Vector2(-68f, 0f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (sharedTooltipObj != null) sharedTooltipObj.SetActive(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Chuột phải -> Mở khung Chi tiết vật phẩm!
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            string id = GetCurrentItemID();
            if (string.IsNullOrEmpty(id) || sharedInspectModal == null) return;

            if (sharedTooltipObj != null) sharedTooltipObj.SetActive(false);

            var meta = InventoryItemDatabase.GetMeta(id);
            if (sharedInspectImage != null) sharedInspectImage.sprite = GetCurrentItemSprite();
            if (sharedInspectTitle != null) sharedInspectTitle.text = meta.displayName;
            if (sharedInspectDesc != null) sharedInspectDesc.text = meta.description;

            sharedInspectModal.transform.SetAsLastSibling();
            sharedInspectModal.SetActive(true);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        string id = GetCurrentItemID();
        Sprite sp = GetCurrentItemSprite();
        if (string.IsNullOrEmpty(id) || sp == null || sharedDragGhost == null) return;

        isDraggingThisSlot = true;
        if (sharedTooltipObj != null) sharedTooltipObj.SetActive(false);

        // Tự động chọn luôn ô này trong InventoryManager để tương thích các logic IsHoldingItem
        if (InventoryManager.Instance != null && InventoryManager.Instance.selectedItemID != id)
        {
            InventoryManager.Instance.SelectSlot(slotIndex);
        }

        sharedDragGhostImage.sprite = sp;
        sharedDragGhost.transform.SetAsLastSibling();
        sharedDragGhost.SetActive(true);
        UpdateDragGhostPosition(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDraggingThisSlot || sharedDragGhost == null) return;
        UpdateDragGhostPosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDraggingThisSlot) return;
        isDraggingThisSlot = false;
        if (sharedDragGhost != null) sharedDragGhost.SetActive(false);

        string id = GetCurrentItemID();
        if (string.IsNullOrEmpty(id)) return;

        // 1. Ưu tiên kiểm tra điểm thả trên giao diện UI (VD: kéo Kính lúp thả vào Bức ảnh trong màn Focus, hoặc kéo Chìa khóa vào Ổ khóa)
        if (EventSystem.current != null)
        {
            var uiHits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, uiHits);
            foreach (RaycastResult uiHit in uiHits)
            {
                if (uiHit.gameObject == null) continue;
                IWorldItemDropTarget uiDrop = uiHit.gameObject.GetComponentInParent<IWorldItemDropTarget>();
                if (uiDrop != null && uiDrop.OnItemDroppedFromInventory(id))
                {
                    return;
                }
            }
        }

        // 2. Bắn tia kiểm tra tại điểm thả chuột ngoài phòng 2D
        if (Camera.main == null) return;
        Vector3 worldPt = Camera.main.ScreenToWorldPoint(eventData.position);
        Collider2D[] hits = Physics2D.OverlapPointAll(new Vector2(worldPt.x, worldPt.y));
        foreach (Collider2D hit in hits)
        {
            IWorldItemDropTarget dropTarget = hit.GetComponent<IWorldItemDropTarget>();
            if (dropTarget != null && dropTarget.OnItemDroppedFromInventory(id))
            {
                break;
            }
        }
    }

    private void UpdateDragGhostPosition(PointerEventData eventData)
    {
        if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay && rootCanvas.worldCamera != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rootCanvas.transform as RectTransform, eventData.position, rootCanvas.worldCamera, out Vector2 localPt);
            sharedDragGhostRect.localPosition = localPt;
        }
        else
        {
            sharedDragGhostRect.position = eventData.position;
        }
    }
}
