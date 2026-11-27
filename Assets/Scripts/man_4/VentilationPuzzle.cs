using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase 3 - Câu đố 6 & Kết Thúc Màn 4: Hệ thống thông gió (room_right).
/// Quy trình theo nhomgame5.docx:
/// 1. Vặn 4 bu-lông theo đúng thứ tự trên Giấy ảnh đã rửa: ↓ (0) -> → (1) -> ↑ (2) -> ← (3).
/// 2. Mở nắp -> Cắm Ống tiêm Vaccine (ong_tiem_vaccine) bơm vào ống dẫn -> Gạt cần quạt phát tán.
/// 3. Cutscene kết thúc Màn 4: Sương mù tan biến, con gái mặc váy trắng hiện ra, chạm tay -> glitch vỡ thành pixel -> "Con chưa bao giờ tồn tại."
/// </summary>
public class VentilationPuzzle : MonoBehaviour
{
    public string vaccineID = "ong_tiem_vaccine";

    [Header("--- Layers ---")]
    public GameObject boltsLayer;
    public GameObject fanLayer;
    public GameObject cutsceneLayer;

    [Header("--- Step 1: 4 Bu-lông (0:↓, 1:→, 2:↑, 3:←) ---")]
    public Button[] boltButtons = new Button[4];
    public Image[] boltImages = new Image[4];
    public TextMeshProUGUI boltStatusText;
    public GameObject photoHintPopup;
    public Image photoHintImage;

    [Header("--- Step 2: Bơm Vaccine & Gạt Quạt ---")]
    public Button injectButton;
    public Button fanLeverButton;
    public TextMeshProUGUI fanStatusText;

    [Header("--- Step 3: Cutscene Kết Thúc ---")]
    public Image daughterImage;
    public Button touchHandButton;
    public TextMeshProUGUI endingTitleText;
    public TextMeshProUGUI endingQuoteText;
    public GameObject finishBadge;

    [Header("--- Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip fanSpinSfx;

    private int boltProgress = 0; // Thứ tự đúng: 0 -> 1 -> 2 -> 3
    private bool isBoltsOpened = false;
    private bool isVaccineInjected = false;
    private bool isCutsceneStarted = false;
    private bool isGlitchedAway = false;

    private void Start()
    {
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            if (boltButtons != null && i < boltButtons.Length && boltButtons[i] != null)
            {
                boltButtons[i].onClick.RemoveAllListeners();
                boltButtons[i].onClick.AddListener(() => OnBoltClicked(idx));
            }
        }
        if (photoHintPopup != null) photoHintPopup.SetActive(false);
        if (finishBadge != null) finishBadge.SetActive(false);
        RefreshUI();
    }

    private void OnEnable()
    {
        RefreshUI();
        if (!isBoltsOpened)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Hệ thống thông gió bị khóa bằng 4 bu-lông khắc ký hiệu mũi tên! Hãy mở theo đúng thứ tự trên Giấy ảnh đã rửa.", 0f);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (!isCutsceneStarted && UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            gameObject.SetActive(false);
        }
#endif
    }

    public void TogglePhotoHint()
    {
        if (photoHintPopup == null) return;
        if (!Man4GameState.HasDevelopedPhoto)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Bạn chưa rửa Cuộn phim ở Buồng tối (phòng trái) nên chưa có Giấy ảnh manh mối!", 0f);
            return;
        }
        if (photoHintImage != null && Man4GameState.DevelopedPhotoSprite != null)
        {
            photoHintImage.sprite = Man4GameState.DevelopedPhotoSprite;
        }
        photoHintPopup.SetActive(!photoHintPopup.activeSelf);
    }

    public void OnBoltClicked(int boltIdx)
    {
        if (isBoltsOpened) return;

        if (boltIdx == boltProgress)
        {
            if (boltImages != null && boltIdx < boltImages.Length && boltImages[boltIdx] != null)
            {
                boltImages[boltIdx].color = new Color(0.3f, 0.9f, 0.5f, 1f);
            }
            boltProgress++;

            if (boltProgress >= 4)
            {
                isBoltsOpened = true;
                if (photoHintPopup != null) photoHintPopup.SetActive(false);
                RefreshUI();
                Man4DialogueUI.EnsureInstance()?.ShowImmediate("Nắp thông gió đã mở! Giờ chọn Ống tiêm Vaccine (ong_tiem_vaccine) bơm vào ống dẫn rồi kéo cần quạt.", 0f);
            }
            else
            {
                RefreshUI();
            }
        }
        else
        {
            boltProgress = 0;
            if (boltImages != null)
            {
                foreach (var img in boltImages)
                    if (img != null) img.color = new Color(0.45f, 0.42f, 0.38f, 1f);
            }
            RefreshUI();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Sai thứ tự bu-lông! Cả 4 bu-lông kẹt cứng lại. Hãy kiểm tra đúng dãy mũi tên trên Giấy ảnh!", 0f);
        }
    }

    public void OnInjectVaccineClicked()
    {
        if (!isBoltsOpened || isVaccineInjected) return;

        bool holdingVaccine = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(vaccineID);
        if (holdingVaccine)
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            isVaccineInjected = true;
            RefreshUI();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Đã bơm 4ml Vaccine vào ống dẫn khí! Bây giờ hãy GẠT CẦN QUẠT để phát tán ra toàn khu vực!", 0f);
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Chọn Ống tiêm chứa Vaccine (ong_tiem_vaccine) trong túi đồ rồi bấm vào ống dẫn!", 0f);
        }
    }

    public void OnPullFanLever()
    {
        if (!isBoltsOpened || isCutsceneStarted) return;
        if (!isVaccineInjected)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate("Chưa bơm Vaccine vào ống dẫn! Hãy bơm Vaccine trước khi bật quạt.", 0f);
            return;
        }

        isCutsceneStarted = true;
        if (audioSource != null && fanSpinSfx != null) audioSource.PlayOneShot(fanSpinSfx);
        RefreshUI();
        StartCoroutine(PlayEndingCutscene());
    }

    private IEnumerator PlayEndingCutscene()
    {
        Man4DialogueUI.EnsureInstance()?.ShowImmediate("Quạt thông gió quay mạnh! Sương mù xanh lục ngoài cửa sổ đang tan dần...", 0f);
        yield return new WaitForSeconds(0.5f);

        if (daughterImage != null) daughterImage.gameObject.SetActive(true);
        if (touchHandButton != null) touchHandButton.gameObject.SetActive(true);
        if (endingTitleText != null) endingTitleText.text = "Từ trong làn bụi mờ, con gái Elias bước ra...";
        if (endingQuoteText != null) endingQuoteText.text = "(Click vào bàn tay cô bé)";

        Man4DialogueUI.EnsureInstance()?.ShowImmediate("Elias: \"Con... con đây rồi.\"", 0f);
    }

    public void OnTouchDaughterHand()
    {
        if (!isCutsceneStarted || isGlitchedAway) return;
        isGlitchedAway = true;
        if (touchHandButton != null) touchHandButton.interactable = false;
        StartCoroutine(GlitchDisappearRoutine());
    }

    private IEnumerator GlitchDisappearRoutine()
    {
        Man4DialogueUI.EnsureInstance()?.ShowImmediate("Bàn tay con bé... lạnh toát.", 0f);

        // Hiệu ứng giật glitch vỡ pixel
        if (daughterImage != null)
        {
            Vector3 origPos = daughterImage.transform.localPosition;
            for (int i = 0; i < 24; i++)
            {
                float t = i / 24f;
                daughterImage.transform.localPosition = origPos + new Vector3(Random.Range(-18f, 18f), Random.Range(-10f, 10f), 0f);
                daughterImage.color = (i % 2 == 0)
                    ? new Color(0.4f, 0.9f, 1f, 1f - t)
                    : new Color(1f, 0.3f, 0.5f, 1f - t);
                yield return new WaitForSeconds(0.06f);
            }
            daughterImage.gameObject.SetActive(false);
        }

        Man4GameState.HasCompletedMan4 = true;
        if (endingTitleText != null) endingTitleText.text = "\"Con chưa bao giờ tồn tại.\"";
        if (endingQuoteText != null) endingQuoteText.text = "Cơ thể cô bé vỡ vụn thành hàng ngàn mảng pixel và tan biến...\nỞ dòng thời gian này, Elias và vợ chưa từng gặp nhau.";
        if (finishBadge != null) finishBadge.SetActive(true);

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Dịch bệnh đã chấm dứt, nhưng cái giá phải trả là sự tồn tại của chính con gái tôi... Đã đến lúc bước vào Màn 5 đối diện với Cỗ máy thời gian.", 0f);
    }

    private void RefreshUI()
    {
        if (boltsLayer != null) boltsLayer.SetActive(!isBoltsOpened && !isCutsceneStarted);
        if (fanLayer != null) fanLayer.SetActive(isBoltsOpened && !isCutsceneStarted);
        if (cutsceneLayer != null) cutsceneLayer.SetActive(isCutsceneStarted);

        if (boltStatusText != null)
            boltStatusText.text = $"Tháo 4 bu-lông theo đúng thứ tự trên Giấy ảnh ({boltProgress}/4)";
        if (fanStatusText != null)
            fanStatusText.text = isVaccineInjected
                ? "Đã bơm 4ml Vaccine! Hãy gạt CẦN QUẠT để phát tán."
                : "Bơm Ống tiêm Vaccine (ong_tiem_vaccine) vào ống dẫn khí";
    }
}
