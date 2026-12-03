using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

[RequireComponent(typeof(Image), typeof(Button))]
public class ChestLidController : MonoBehaviour
{
    [Header("Hiệu ứng phát sáng vàng khi nhập đúng 1916")]
    public Color glowColor = new Color(1f, 0.9f, 0f, 0.7f); // Vàng tươi (#FFE600)
    public float glowScale = 1.03f;

    [Header("Chuyển đổi Panel khi bấm mở nắp")]
    public GameObject currentZoomPanel;   // Kéo LockBoxZoom_Panel vào đây
    public GameObject insideChestPanel;   // Kéo LockBoxInside_Panel vào đây

    [Header("Sự kiện mở rộng (Tùy chọn)")]
    public UnityEvent onLidOpened;

    [Header("Âm thanh (trống = AudioManager tự lấy file mo_ruong)")]
    public AudioClip sfxOpen;

    private Image lidImage;
    private Button lidButton;
    private GameObject glowOverlay;
    private bool isUnlocked = false;

    void Awake()
    {
        lidImage = GetComponent<Image>();
        lidButton = GetComponent<Button>();

        if (lidImage.sprite != null && lidImage.sprite.texture.isReadable)
        {
            lidImage.alphaHitTestMinimumThreshold = 0.1f;
        }

        lidButton.interactable = false;
        if (insideChestPanel != null) insideChestPanel.SetActive(false);

        CreateGlowOverlay();
    }

    private void CreateGlowOverlay()
    {
        glowOverlay = new GameObject(gameObject.name + "_Glow");
        RectTransform glowRect = glowOverlay.AddComponent<RectTransform>();
        glowRect.SetParent(transform, false);
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = Vector2.zero;
        glowRect.offsetMax = Vector2.zero;
        glowRect.localScale = new Vector3(glowScale, glowScale, 1f);

        Image glowImg = glowOverlay.AddComponent<Image>();
        glowImg.sprite = lidImage.sprite;
        glowImg.preserveAspect = lidImage.preserveAspect;
        glowImg.color = glowColor;
        glowImg.raycastTarget = false;

        Shader additiveShader = Shader.Find("Legacy Shaders/Particles/Additive");
        if (additiveShader != null)
        {
            glowImg.material = new Material(additiveShader);
        }

        // Ẩn lớp phát sáng lúc chưa giải xong mật mã
        glowOverlay.SetActive(false);
    }

    // Hàm này được LockBoxManager gọi ngay khi nhập đúng 1916
    public void UnlockLid()
    {
        isUnlocked = true;
        lidButton.interactable = true;

       
        if (glowOverlay != null)
        {
            glowOverlay.SetActive(true);
        }
    }

    // Hàm này được Button trên Chestlid gọi khi người chơi bấm vào nắp
    public void OnLidClicked()
    {
        if (!isUnlocked) return;
        AudioManager.Play(sfxOpen);

        if (currentZoomPanel != null) currentZoomPanel.SetActive(false);
        if (insideChestPanel != null)
        {
            OpenZoomView.BringToFrontBelowInventory(insideChestPanel.transform);   // trên các panel khác, dưới túi đồ
            insideChestPanel.SetActive(true);
        }

        onLidOpened?.Invoke();
    }
}