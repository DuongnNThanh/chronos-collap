using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

/// <summary>
/// Quản lý Tủ thuốc (Medicine Cabinet) - Màn 4 Phase 1 với 2 lớp khóa:
/// - Lớp 1: Dùng Chìa khóa nhỏ (chia_khoa_nho) chọn từ túi đồ để mở ổ khóa đồng.
/// - Lớp 2: Nhập mật mã 4 số 1-9-1-2 (soi từ đèn UV trên bức ảnh) để mở cánh tủ.
/// </summary>
public class CabinetCodeLock : MonoBehaviour, IWorldItemDropTarget
{
    [Header("--- 1. Cấu hình 2 lớp khóa ---")]
    public string requiredKeyID = "chia_khoa_nho";
    public string correctCode = "1912";
    public bool requireKeyFirst = true;

    [Header("--- 2. Giao diện Lớp 1 (Ổ khóa đồng) ---")]
    public GameObject keyholeLockVisual;    // Lớp ổ khóa che phía trước bảng số
    public Button keyholeButton;

    [Header("--- 3. Hiển thị 4 chữ số (TextMeshPro) ---")]
    public TextMeshProUGUI[] digitTexts = new TextMeshProUGUI[4];
    public Button[] upButtons = new Button[4];
    public Button[] downButtons = new Button[4];
    public Button[] digitBoxButtons = new Button[4];
    private int[] currentDigits = new int[4] { 0, 0, 0, 0 };

    [Header("--- 4. Trạng thái Tủ thuốc (Đóng / Mở) ---")]
    public GameObject closedCabinetVisual;  // Bảng mật mã
    public GameObject openedCabinetVisual;  // Tủ đã mở
    public GameObject lockInterfacePanel;
    public SpriteRenderer roomCabinetRenderer;
    public Sprite roomOpenedCabinetSprite;

    [Header("--- 5. Vật phẩm bên trong tủ thuốc ---")]
    public GameObject medicalAlcoholItem;   // Lọ cồn y tế (con_y_te)
    public GameObject emptySyringeItem;     // Ống tiêm rỗng (ong_tiem)
    public GameObject scissorsItem;         // Cái kéo y tế (cai_keo)
    public GameObject doctorNoteItem;       // Mảnh giấy ghi chú của bác sĩ

    [Header("--- 6. Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip dialTurnSfx;
    public AudioClip unlockSuccessSfx;
    public AudioClip errorSfx;

    [Header("--- 7. Sự kiện hoàn thành ---")]
    public UnityEvent onCabinetUnlocked;

    private bool isKeyUnlocked = false;
    private bool isUnlocked = false;

    private void Start()
    {
        EnsureCloseButtonWorking();
        UpdateAllDigitDisplays();

        if (keyholeButton != null)
        {
            keyholeButton.onClick.RemoveAllListeners();
            keyholeButton.onClick.AddListener(OnKeyholeClicked);
        }

        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            if (upButtons != null && i < upButtons.Length && upButtons[i] != null)
            {
                upButtons[i].onClick.RemoveAllListeners();
                upButtons[i].onClick.AddListener(() => IncrementDigit(idx));
            }
            if (downButtons != null && i < downButtons.Length && downButtons[i] != null)
            {
                downButtons[i].onClick.RemoveAllListeners();
                downButtons[i].onClick.AddListener(() => DecrementDigit(idx));
            }
            if (digitBoxButtons != null && i < digitBoxButtons.Length && digitBoxButtons[i] != null)
            {
                digitBoxButtons[i].onClick.RemoveAllListeners();
                digitBoxButtons[i].onClick.AddListener(() => IncrementDigit(idx));
            }
        }

        RefreshVisualState();
    }

    private void OnEnable()
    {
        if (!isKeyUnlocked && requireKeyFirst && keyholeLockVisual != null)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Tủ thuốc bị khóa bởi ổ khóa đồng và bảng mã 4 số. Cần tìm chìa khóa nhỏ trước.", 0f);
        }
        else if (isKeyUnlocked && !isUnlocked)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Elias: \"Mật khẩu là mật mã 4 chữ số, hình như mang máng là năm sinh con gái mình...\"", 0f);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Transform p = transform.parent;
            if (p != null) p.gameObject.SetActive(false);
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Transform p = transform.parent;
            if (p != null) p.gameObject.SetActive(false);
        }
#endif
    }

    private void RefreshVisualState()
    {
        if (isUnlocked)
        {
            if (keyholeLockVisual != null) keyholeLockVisual.SetActive(false);
            if (closedCabinetVisual != null) closedCabinetVisual.SetActive(false);
            if (openedCabinetVisual != null) openedCabinetVisual.SetActive(true);
            if (medicalAlcoholItem != null) medicalAlcoholItem.SetActive(true);
            if (emptySyringeItem != null) emptySyringeItem.SetActive(true);
            if (scissorsItem != null) scissorsItem.SetActive(true);
            if (doctorNoteItem != null) doctorNoteItem.SetActive(true);
        }
        else if (requireKeyFirst && !isKeyUnlocked && keyholeLockVisual != null)
        {
            keyholeLockVisual.SetActive(true);
            if (closedCabinetVisual != null) closedCabinetVisual.SetActive(false);
            if (openedCabinetVisual != null) openedCabinetVisual.SetActive(false);
        }
        else
        {
            if (keyholeLockVisual != null) keyholeLockVisual.SetActive(false);
            if (closedCabinetVisual != null) closedCabinetVisual.SetActive(true);
            if (openedCabinetVisual != null) openedCabinetVisual.SetActive(false);
        }
    }

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (!isKeyUnlocked && !isUnlocked && itemID == requiredKeyID)
        {
            if (InventoryManager.Instance != null && !InventoryManager.Instance.IsHoldingItem(requiredKeyID))
            {
                // Đảm bảo chọn đúng chìa khóa để ConsumeSelectedItem tiêu thụ chính xác
                for (int i = 0; i < InventoryManager.Instance.slotItemIDs.Length; i++)
                {
                    if (InventoryManager.Instance.slotItemIDs[i] == requiredKeyID)
                    {
                        InventoryManager.Instance.SelectSlot(i);
                        break;
                    }
                }
            }
            OnKeyholeClicked();
            return true;
        }
        return false;
    }

    public void OnKeyholeClicked()
    {
        if (isKeyUnlocked || isUnlocked) return;

        bool holdingKey = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(requiredKeyID);
        if (holdingKey)
        {
            isKeyUnlocked = true;
            InventoryManager.Instance.ConsumeSelectedItem();
            PlaySound(unlockSuccessSfx != null ? unlockSuccessSfx : dialTurnSfx);
            RefreshVisualState();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Elias: \"Cạch! Ổ khóa đồng mở rồi. Mật khẩu là mật mã 4 chữ số, hình như mang máng là năm sinh con gái mình...\"", 0f);
        }
        else
        {
            PlaySound(errorSfx);
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Ổ khóa cần Chìa khóa nhỏ! Hãy bấm chọn Chìa khóa nhỏ trong thanh túi đồ bên phải rồi click vào ổ khóa.", 0f);
        }
    }

    private void EnsureCloseButtonWorking()
    {
        Transform panel = transform.parent;
        if (panel == null) return;

        Transform closeTr = panel.Find("Btn_Close") ?? panel.Find("Btn_Close_X");
        if (closeTr != null)
        {
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            bool panelAlreadyClearsInventory = panelRt != null && panelRt.offsetMax.x <= -190f;
            RectTransform rt = closeTr.GetComponent<RectTransform>();
            if (rt != null && !panelAlreadyClearsInventory && rt.anchoredPosition.x > -180f)
            {
                rt.anchoredPosition = new Vector2(-230f, -35f);
            }
            TextMeshProUGUI tmp = closeTr.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "X";
                tmp.raycastTarget = false;
            }
            CloseZoomButton czb = closeTr.GetComponent<CloseZoomButton>();
            if (czb == null) czb = closeTr.gameObject.AddComponent<CloseZoomButton>();
            czb.targetPanel = panel.gameObject;
        }
    }

    public void IncrementDigit(int index)
    {
        if (isUnlocked || (requireKeyFirst && !isKeyUnlocked && keyholeLockVisual != null)) return;
        if (index < 0 || index >= currentDigits.Length) return;

        currentDigits[index] = (currentDigits[index] + 1) % 10;
        UpdateDigitDisplay(index);
        PlaySound(dialTurnSfx);
        CheckCode();
    }

    public void DecrementDigit(int index)
    {
        if (isUnlocked || (requireKeyFirst && !isKeyUnlocked && keyholeLockVisual != null)) return;
        if (index < 0 || index >= currentDigits.Length) return;

        currentDigits[index]--;
        if (currentDigits[index] < 0) currentDigits[index] = 9;
        UpdateDigitDisplay(index);
        PlaySound(dialTurnSfx);
        CheckCode();
    }

    private void UpdateDigitDisplay(int index)
    {
        if (index >= 0 && index < digitTexts.Length && digitTexts[index] != null)
        {
            digitTexts[index].text = currentDigits[index].ToString();
        }
    }

    private void UpdateAllDigitDisplays()
    {
        for (int i = 0; i < currentDigits.Length; i++)
        {
            UpdateDigitDisplay(i);
        }
    }

    private void CheckCode()
    {
        string enteredCode = $"{currentDigits[0]}{currentDigits[1]}{currentDigits[2]}{currentDigits[3]}";
        if (enteredCode == correctCode)
        {
            UnlockCabinet();
        }
    }

    private void UnlockCabinet()
    {
        isUnlocked = true;
        PlaySound(unlockSuccessSfx);
        RefreshVisualState();

        // Đổi hình chiếc tủ ngoài tường phòng giữa sang tủ đã mở (cai_tu_mo.png)
        if (roomCabinetRenderer != null && roomOpenedCabinetSprite != null)
        {
            roomCabinetRenderer.sprite = roomOpenedCabinetSprite;
            roomCabinetRenderer.transform.localScale = new Vector3(1.38f, 1.38f, 1f);
        }

        Man4DialogueUI.EnsureInstance()?.ShowImmediate("Mật mã chính xác! Bên trong tủ thuốc có Cồn y tế, Ống tiêm rỗng, một Cái kéo và mảnh giấy ghi chú.", 0f);
        onCabinetUnlocked?.Invoke();
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}
