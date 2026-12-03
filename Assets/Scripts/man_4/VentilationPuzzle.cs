using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase 3 - Câu đố 6 & Kết Thúc Màn 4: Hệ thống thông gió (room_right).
/// 1. Chi tiết thông gió đóng (chi_tiet_thong_gio.png) với 4 bu-lông ở 4 góc.
///    Click từng bu-lông để xoay hướng (Lên -> Phải -> Xuống -> Trái).
///    Đúng dãy hướng theo Giấy ảnh (↓ -> ↑ ←): Góc 0: Xuống, Góc 1: Phải, Góc 2: Lên, Góc 3: Trái
///    -> Nắp thông gió (nap_thong_gio.png) rơi từ trên xuống, lộ nền thong_gio_thao_nap.png + Quạt + Nút bật quạt.
/// 2. Bấm nút bật quạt khi chưa bơm Vaccine -> "Chưa có thuốc giải, đừng bật quạt vội!"
///    Cho Ống tiêm Vaccine (ong_tiem_vaccine) vào ống dẫn -> Bấm nút bật quạt ->
///    Quạt (quat_thong_gio.png) xoay tròn + hiệu ứng gió bay lẫn khói/hạt màu hồng phát tán Vaccine -> Cutscene kết thúc Màn 4.
/// </summary>
public class VentilationPuzzle : MonoBehaviour, IWorldItemDropTarget
{
    public string vaccineID = "ong_tiem_vaccine";

    public enum BoltDir
    {
        Up = 0,
        Right = 1,
        Down = 2,
        Left = 3
    }

    [Header("--- Nền & Layers ---")]
    public RectTransform ventShakeRoot;    // Cả cụm tường + hốc thông gió rung bần bật khi quạt chạy
    public Image backgroundImage;
    public Sprite closedVentBgSprite;      // chi_tiet_thong_gio.png
    public Sprite openedVentBgSprite;      // thong_gio_thao_nap.png
    public GameObject boltsLayer;
    public GameObject fanLayer;
    public GameObject cutsceneLayer;

    [Header("--- Step 1: 4 Bu-lông xoay ở 4 góc ---")]
    public Button[] boltButtons = new Button[4];
    public Image[] boltImages = new Image[4];
    public Sprite boltUpSprite;
    public Sprite boltRightSprite;
    public Sprite boltDownSprite;
    public Sprite boltLeftSprite;
    public RectTransform fallingLidRect;   // nap_thong_gio.png rơi xuống khi mở
    public TextMeshProUGUI boltStatusText;
    public GameObject photoHintPopup;
    public Image photoHintImage;

    [Header("--- Step 2: Quạt, Nút bật quạt, Bơm Vaccine & Hiệu ứng gió hồng ---")]
    public RectTransform fanBladeRect;     // quat_thong_gio.png
    public Button fanPowerButton;          // nut_bat_quat_thong_gio.png
    public Button ductInjectAreaButton;    // Click vào hốc ống dẫn khi đang cầm ong_tiem_vaccine
    public GameObject vaccineMistInDuct;   // Vệt thuốc giải hồng nhạt trong ống dẫn sau khi bơm
    public RectTransform windEffectContainer; // Chứa các dải gió + hạt/khói hồng bay
    public TextMeshProUGUI fanStatusText;

    // Giữ tương thích cũ nếu có tham chiếu
    [HideInInspector] public Button injectButton;
    [HideInInspector] public Button fanLeverButton;

    [Header("--- Step 3: Cutscene Kết Thúc (Khung cảnh trong sáng & Con gái hóa bóng ma tan dần) ---")]
    public RectTransform cutsceneBgRect;     // khung_canh_tuoi_sang.png phủ toàn khung Focus
    public Image cutsceneTransitionVeil;     // Màn sương trắng mờ chuyển cảnh êm ái
    public Image daughterImage;              // Lớp chính: con_gai_vay_trang.png
    public Image daughterGhostOverlayImage;  // Lớp phụ cross-fade mượt qua state_a -> state_b -> state_c
    public Sprite daughterNormalSprite;      // con_gai_vay_trang.png
    public Sprite daughterStateASprite;      // con_gai_vay_trang_state_a.png
    public Sprite daughterStateBSprite;      // con_gai_vay_trang_state_b.png
    public Sprite daughterStateCSprite;      // con_gai_vay_trang_state_c.png
    public RectTransform ghostSparkleContainer;
    public Button touchHandButton;
    public TextMeshProUGUI endingTitleText;
    public TextMeshProUGUI endingQuoteText;
    public GameObject finishBadge;

    [Header("--- Âm thanh ---")]
    public AudioSource audioSource;
    public AudioClip fanSpinSfx;
    public AudioClip boltTurnSfx;
    public AudioClip lidFallSfx;           // nap_thong_gio_roi.wav khi tháo xong 4 bu-lông
    public AudioClip ghostThemeSfx;        // kinh_di_bong_ma.wav phát khi con gái xuất hiện -> tắt khi biến mất
    [Range(0f, 1f)] public float ghostThemeVolume = 0.72f;
    private AudioSource ghostAudioSource;

    // Hướng hiện tại của 4 bu-lông (mặc định đều hướng Lên)
    private readonly BoltDir[] currentDirs = { BoltDir.Up, BoltDir.Up, BoltDir.Up, BoltDir.Up };
    // Đáp án chuẩn theo thứ tự Giấy ảnh (↓ -> ↑ ←): Trên-Trái=Xuống, Trên-Phải=Phải, Dưới-Trái=Lên, Dưới-Phải=Trái
    private readonly BoltDir[] targetDirs = { BoltDir.Down, BoltDir.Right, BoltDir.Up, BoltDir.Left };

    private bool isBoltsOpened = false;
    private bool isLidAnimating = false;
    private bool isVaccineInjected = false;
    private bool isFanRunning = false;
    private float fanSpinSpeed = 0f;
    private bool isCutsceneStarted = false;
    private bool isGlitchedAway = false;
    private readonly List<MistParticle> mistParticles = new List<MistParticle>();

    private static Sprite cachedSoftSmokeSprite;
    private static Sprite cachedWindStreakSprite;

    private struct MistParticle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 homePos;
        public Vector2 velocity;
        public float phase;
        public float freq;
        public float driftAmpX;
        public float driftAmpY;
        public float rotSpeed;
        public float baseScale;
        public float baseAlpha;
        public bool isPinkSmoke;
    }

    private void Start()
    {
        ghostAudioSource = gameObject.AddComponent<AudioSource>();
        ghostAudioSource.playOnAwake = false;
        ghostAudioSource.loop = true;
        ghostAudioSource.volume = ghostThemeVolume;

        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            if (boltButtons != null && i < boltButtons.Length && boltButtons[i] != null)
            {
                boltButtons[i].onClick.RemoveAllListeners();
                boltButtons[i].onClick.AddListener(() => OnBoltClicked(idx));
            }
        }

        if (fanPowerButton != null)
        {
            fanPowerButton.onClick.RemoveAllListeners();
            fanPowerButton.onClick.AddListener(OnFanPowerClicked);
        }

        if (ductInjectAreaButton != null)
        {
            ductInjectAreaButton.onClick.RemoveAllListeners();
            ductInjectAreaButton.onClick.AddListener(OnInjectVaccineClicked);
        }

        if (fallingLidRect != null) fallingLidRect.gameObject.SetActive(false);
        if (vaccineMistInDuct != null) vaccineMistInDuct.SetActive(false);
        if (photoHintPopup != null) photoHintPopup.SetActive(false);
        if (finishBadge != null) finishBadge.SetActive(false);
        if (cutsceneTransitionVeil != null) cutsceneTransitionVeil.gameObject.SetActive(false);
        if (daughterGhostOverlayImage != null) daughterGhostOverlayImage.gameObject.SetActive(false);

        UpdateAllBoltSprites();
        RefreshUI();
    }

    private void OnEnable()
    {
        UpdateAllBoltSprites();
        RefreshUI();
        if (isBoltsOpened && isVaccineInjected && !isFanRunning && !isCutsceneStarted && mistParticles.Count == 0)
        {
            SpawnFloatingIdleMist();
        }
        if (!isBoltsOpened && !isLidAnimating)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Hệ thống thông gió đang đóng chặt bởi 4 bu-lông ở 4 góc. Hãy xoay đúng hướng của từng bu-lông!", 0f);
        }
        else if (isBoltsOpened && !isVaccineInjected)
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Nắp thông gió đã tháo! Hãy cho ống tiêm Vaccine vào ống dẫn khí rồi bật quạt.", 0f);
        }
    }

    private void OnDisable()
    {
        StopGhostThemeImmediate();
    }

    private void StartGhostTheme()
    {
        if (ghostAudioSource != null && ghostThemeSfx != null && gameObject.activeInHierarchy)
        {
            ghostAudioSource.clip = ghostThemeSfx;
            ghostAudioSource.loop = true;
            ghostAudioSource.volume = ghostThemeVolume;
            if (!ghostAudioSource.isPlaying) ghostAudioSource.Play();
        }
    }

    private void StopGhostThemeImmediate()
    {
        if (ghostAudioSource != null && ghostAudioSource.isPlaying)
        {
            ghostAudioSource.Stop();
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (!isCutsceneStarted && !isLidAnimating && !isFanRunning &&
            UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            gameObject.SetActive(false);
            return;
        }
#endif

        // 1. Khi đã bơm thuốc giải nhưng CHƯA bật quạt -> Khói hồng bay lơ lửng bồng bềnh trong hốc quạt
        if (isVaccineInjected && !isFanRunning && !isCutsceneStarted)
        {
            UpdateIdleFloatingMist();
        }

        // 2. Khi BẬT QUẠT -> Quạt quay tít, khí bay loạn xạ xoáy cuộn, và cả hốc thông gió rung bần bật liên tục!
        if (isFanRunning)
        {
            if (fanBladeRect != null)
            {
                fanSpinSpeed = Mathf.MoveTowards(fanSpinSpeed, 1180f, 680f * Time.deltaTime);
                fanBladeRect.Rotate(0f, 0f, -fanSpinSpeed * Time.deltaTime);
            }

            UpdateChaoticWindParticles();
            UpdateVentContinuousVibration();
        }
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
        if (isBoltsOpened || isLidAnimating || boltIdx < 0 || boltIdx >= 4) return;

        currentDirs[boltIdx] = (BoltDir)(((int)currentDirs[boltIdx] + 1) % 4);
        if (boltTurnSfx != null && audioSource != null)
            audioSource.PlayOneShot(boltTurnSfx);
        else if (boltTurnSfx != null)
            AudioManager.Play(boltTurnSfx);
        else
            PlayClick();
        UpdateAllBoltSprites();

        if (boltImages != null && boltImages[boltIdx] != null)
        {
            StartCoroutine(PulseBoltRect(boltImages[boltIdx].rectTransform));
        }

        if (CheckAllBoltsMatch())
        {
            StartCoroutine(RemoveLidSequence());
        }
        else
        {
            RefreshUI();
        }
    }

    private bool CheckAllBoltsMatch()
    {
        for (int i = 0; i < 4; i++)
        {
            if (currentDirs[i] != targetDirs[i]) return false;
        }
        return true;
    }

    private int CountMatchedBolts()
    {
        int count = 0;
        for (int i = 0; i < 4; i++)
        {
            if (currentDirs[i] == targetDirs[i]) count++;
        }
        return count;
    }

    private void UpdateAllBoltSprites()
    {
        if (boltImages == null) return;
        for (int i = 0; i < 4 && i < boltImages.Length; i++)
        {
            if (boltImages[i] == null) continue;
            boltImages[i].sprite = GetSpriteForDir(currentDirs[i]);
            boltImages[i].color = Color.white;
        }
    }

    private Sprite GetSpriteForDir(BoltDir dir)
    {
        switch (dir)
        {
            case BoltDir.Right: return boltRightSprite ?? boltUpSprite;
            case BoltDir.Down:  return boltDownSprite ?? boltUpSprite;
            case BoltDir.Left:  return boltLeftSprite ?? boltUpSprite;
            default:            return boltUpSprite;
        }
    }

    private IEnumerator PulseBoltRect(RectTransform rt)
    {
        if (rt == null) yield break;
        rt.localScale = new Vector3(1.14f, 1.14f, 1f);
        yield return new WaitForSeconds(0.08f);
        rt.localScale = Vector3.one;
    }

    private IEnumerator RemoveLidSequence()
    {
        isLidAnimating = true;
        if (photoHintPopup != null) photoHintPopup.SetActive(false);

        // Chuyển nền sang thong_gio_thao_nap.png và bật lớp quạt + nút bật quạt bên dưới nắp đang rơi
        isBoltsOpened = true;
        RefreshUI();

        if (lidFallSfx != null && audioSource != null)
            audioSource.PlayOneShot(lidFallSfx);
        else if (lidFallSfx != null)
            AudioManager.Play(lidFallSfx);

        if (fallingLidRect != null)
        {
            fallingLidRect.gameObject.SetActive(true);
            fallingLidRect.SetAsLastSibling();
            fallingLidRect.anchoredPosition = Vector2.zero;
            fallingLidRect.localRotation = Quaternion.identity;

            Image lidImg = fallingLidRect.GetComponent<Image>();
            if (lidImg != null) lidImg.color = Color.white;

            Vector2 startPos = Vector2.zero;
            Vector2 endPos = new Vector2(36f, -720f);
            float dur = 0.78f;
            float elapsed = 0f;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float fallEase = u * u; // Gia tốc rơi tự do
                fallingLidRect.anchoredPosition = Vector2.Lerp(startPos, endPos, fallEase);
                fallingLidRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -14f, u));
                if (lidImg != null && u > 0.6f)
                {
                    float a = Mathf.InverseLerp(1f, 0.6f, u);
                    lidImg.color = new Color(1f, 1f, 1f, a);
                }
                yield return null;
            }
            fallingLidRect.gameObject.SetActive(false);
        }

        isLidAnimating = false;
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Cả 4 bu-lông đã khớp hướng! Nắp thông gió bật rơi xuống, để lộ cánh quạt bên trong.", 0f);
    }

    public bool OnItemDroppedFromInventory(string itemID)
    {
        if (isBoltsOpened && !isVaccineInjected && itemID == vaccineID)
        {
            InjectVaccineSuccess();
            return true;
        }
        return false;
    }

    public void OnInjectVaccineClicked()
    {
        if (!isBoltsOpened || isLidAnimating || isVaccineInjected || isFanRunning) return;

        bool holdingVaccine = InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(vaccineID);
        if (holdingVaccine)
        {
            InventoryManager.Instance.ConsumeSelectedItem();
            InjectVaccineSuccess();
        }
        else
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Cần ống tiêm chứa Vaccine đã điều chế từ Phòng thí nghiệm rồi cho vào hốc thông gió!", 0f);
        }
    }

    private void InjectVaccineSuccess()
    {
        if (InventoryManager.Instance != null)
        {
            if (InventoryManager.Instance.IsHoldingItem(vaccineID))
                InventoryManager.Instance.ConsumeSelectedItem();
            else
                InventoryManager.Instance.RemoveItem(vaccineID);
        }

        isVaccineInjected = true;
        PlayClick();
        if (vaccineMistInDuct != null) vaccineMistInDuct.SetActive(false); // Thay bằng hệ sương khói mềm lơ lửng thật
        SpawnFloatingIdleMist();
        RefreshUI();

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Đã bơm 4ml thuốc giải vào ống thông gió! Làn hơi thuốc đang bay lơ lửng — hãy bấm nút bật quạt thông gió.", 0f);
    }

    public void OnFanPowerClicked()
    {
        if (!isBoltsOpened || isLidAnimating || isFanRunning || isCutsceneStarted) return;

        if (!isVaccineInjected)
        {
            PlayClick();
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Chưa có thuốc giải, đừng bật quạt vội!", 0f);
            return;
        }

        isFanRunning = true;
        fanSpinSpeed = 220f;
        if (audioSource != null && fanSpinSfx != null)
        {
            audioSource.clip = fanSpinSfx;
            audioSource.loop = true;
            audioSource.Play();
        }
        else PlayClick();

        SpawnChaoticWindAndPinkGas();
        RefreshUI();
        StartCoroutine(FanDisperseAndCutsceneRoutine());
    }

    // Giữ cầu nối cũ
    public void OnPullFanLever() => OnFanPowerClicked();

    private static Sprite GetSoftSmokeSprite()
    {
        if (cachedSoftSmokeSprite != null) return cachedSoftSmokeSprite;

        const int size = 96;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] cols = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r >= 1f)
                {
                    cols[y * size + x] = Color.clear;
                    continue;
                }

                // Tầng Perlin noise mềm tạo vân sương mù tự nhiên không bị tròn cứng
                float n1 = Mathf.PerlinNoise(x * 0.065f + 3.1f, y * 0.065f + 7.4f);
                float n2 = Mathf.PerlinNoise(x * 0.14f + 11.2f, y * 0.14f + 2.8f);
                float cloudShape = Mathf.Clamp01(0.62f * n1 + 0.38f * n2);
                float radialFalloff = Mathf.Pow(1f - r, 2.15f);
                float alpha = Mathf.Clamp01(radialFalloff * (0.55f + 0.75f * cloudShape));
                cols[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(cols);
        tex.Apply();
        cachedSoftSmokeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return cachedSoftSmokeSprite;
    }

    private static Sprite GetWindStreakSprite()
    {
        if (cachedWindStreakSprite != null) return cachedWindStreakSprite;

        const int w = 128;
        const int h = 28;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] cols = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            float ny = Mathf.Abs((y / (float)(h - 1)) * 2f - 1f);
            float ay = Mathf.Pow(Mathf.Clamp01(1f - ny), 2.2f);
            for (int x = 0; x < w; x++)
            {
                float nx = Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                float ax = Mathf.Pow(Mathf.Clamp01(1f - nx), 1.6f);
                cols[y * w + x] = new Color(1f, 1f, 1f, ax * ay);
            }
        }

        tex.SetPixels(cols);
        tex.Apply();
        cachedWindStreakSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return cachedWindStreakSprite;
    }

    private void ClearMistContainer()
    {
        mistParticles.Clear();
        if (windEffectContainer == null) return;
        for (int i = windEffectContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(windEffectContainer.GetChild(i).gameObject);
        }
    }

    /// <summary>
    /// Khi mới bơm thuốc giải (chưa bật quạt): các đám sương thuốc màu hồng mềm mại trôi lơ lửng quanh cánh quạt.
    /// </summary>
    private void SpawnFloatingIdleMist()
    {
        if (windEffectContainer == null) return;
        windEffectContainer.gameObject.SetActive(true);
        ClearMistContainer();

        Sprite smokeSp = GetSoftSmokeSprite();

        for (int i = 0; i < 20; i++)
        {
            GameObject pObj = new GameObject($"IdleMist_{i}");
            pObj.transform.SetParent(windEffectContainer, false);
            RectTransform rt = pObj.AddComponent<RectTransform>();

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(12f, 155f);
            Vector2 home = new Vector2(Mathf.Cos(angle) * radius * 1.15f, Mathf.Sin(angle) * radius * 0.85f - 10f);
            rt.anchoredPosition = home;

            float sz = Random.Range(95f, 210f);
            rt.sizeDelta = new Vector2(sz * Random.Range(0.9f, 1.3f), sz);
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            Image img = pObj.AddComponent<Image>();
            img.sprite = smokeSp;
            float baseAlpha = Random.Range(0.24f, 0.52f);
            img.color = new Color(
                1f,
                Random.Range(0.45f, 0.72f),
                Random.Range(0.68f, 0.88f),
                baseAlpha);
            img.raycastTarget = false;

            mistParticles.Add(new MistParticle
            {
                rect = rt,
                image = img,
                homePos = home,
                velocity = Vector2.zero,
                phase = Random.Range(0f, Mathf.PI * 2f),
                freq = Random.Range(0.9f, 1.85f),
                driftAmpX = Random.Range(14f, 36f),
                driftAmpY = Random.Range(12f, 28f),
                rotSpeed = Random.Range(-18f, 18f),
                baseScale = Random.Range(0.88f, 1.16f),
                baseAlpha = baseAlpha,
                isPinkSmoke = true
            });
        }
    }

    private void UpdateIdleFloatingMist()
    {
        float t = Time.time;
        for (int i = 0; i < mistParticles.Count; i++)
        {
            MistParticle p = mistParticles[i];
            if (p.rect == null) continue;

            float dx = Mathf.Sin(t * p.freq + p.phase) * p.driftAmpX
                     + Mathf.Cos(t * (p.freq * 0.6f) + p.phase * 1.7f) * (p.driftAmpX * 0.35f);
            float dy = Mathf.Cos(t * (p.freq * 0.85f) + p.phase) * p.driftAmpY
                     + Mathf.Sin(t * 0.7f + i) * 6f;
            p.rect.anchoredPosition = p.homePos + new Vector2(dx, dy);
            p.rect.Rotate(0f, 0f, p.rotSpeed * Time.deltaTime);

            float pulse = p.baseScale * (1f + 0.12f * Mathf.Sin(t * (p.freq * 1.1f) + p.phase));
            p.rect.localScale = new Vector3(pulse, pulse, 1f);

            if (p.image != null)
            {
                Color c = p.image.color;
                c.a = p.baseAlpha * (0.76f + 0.24f * Mathf.Sin(t * (p.freq * 1.3f) + p.phase));
                p.image.color = c;
            }
        }
    }

    /// <summary>
    /// Khi bật quạt: khí hồng & luồng gió bị cánh quạt hút xoáy rồi thổi tung loạn xạ khắp màn hình!
    /// </summary>
    private void SpawnChaoticWindAndPinkGas()
    {
        if (windEffectContainer == null) return;
        windEffectContainer.gameObject.SetActive(true);
        ClearMistContainer();

        Sprite smokeSp = GetSoftSmokeSprite();
        Sprite streakSp = GetWindStreakSprite();

        for (int i = 0; i < 52; i++)
        {
            bool isPinkSmoke = (i % 4 != 3); // 75% đám khói thuốc hồng cuộn xoáy, 25% vệt gió rít
            GameObject pObj = new GameObject($"ChaoticGas_{i}");
            pObj.transform.SetParent(windEffectContainer, false);
            RectTransform rt = pObj.AddComponent<RectTransform>();

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(8f, 170f);
            Vector2 startPos = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist * 0.8f);
            rt.anchoredPosition = startPos;

            Image img = pObj.AddComponent<Image>();
            img.raycastTarget = false;

            float alpha;
            if (isPinkSmoke)
            {
                img.sprite = smokeSp;
                float sz = Random.Range(85f, 235f);
                rt.sizeDelta = new Vector2(sz * Random.Range(0.85f, 1.35f), sz);
                rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                alpha = Random.Range(0.32f, 0.68f);
                img.color = new Color(
                    1f,
                    Random.Range(0.38f, 0.68f),
                    Random.Range(0.62f, 0.88f),
                    alpha);
            }
            else
            {
                img.sprite = streakSp;
                rt.sizeDelta = new Vector2(Random.Range(110f, 240f), Random.Range(16f, 34f));
                rt.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
                alpha = Random.Range(0.28f, 0.52f);
                img.color = new Color(0.92f, 0.96f, 1f, alpha);
            }

            float speed = isPinkSmoke ? Random.Range(320f, 760f) : Random.Range(540f, 980f);
            Vector2 radialDir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 swirlTangent = new Vector2(-radialDir.y, radialDir.x);
            Vector2 vel = (radialDir * 0.78f + swirlTangent * 0.62f).normalized * speed;

            mistParticles.Add(new MistParticle
            {
                rect = rt,
                image = img,
                homePos = startPos,
                velocity = vel,
                phase = Random.Range(0f, Mathf.PI * 2f),
                freq = Random.Range(6f, 14f),
                driftAmpX = Random.Range(90f, 220f),
                driftAmpY = Random.Range(90f, 220f),
                rotSpeed = isPinkSmoke ? Random.Range(-240f, 240f) : 0f,
                baseScale = Random.Range(0.85f, 1.45f),
                baseAlpha = alpha,
                isPinkSmoke = isPinkSmoke
            });
        }
    }

    private void UpdateChaoticWindParticles()
    {
        float dt = Time.deltaTime;
        float t = Time.time;

        for (int i = 0; i < mistParticles.Count; i++)
        {
            MistParticle p = mistParticles[i];
            if (p.rect == null) continue;

            // Nhiễu loạn xoáy lốc làm luồng khí bay loạn xạ tự nhiên
            Vector2 turb = new Vector2(
                Mathf.Sin(t * p.freq + p.phase) * p.driftAmpX,
                Mathf.Cos(t * (p.freq * 1.13f) + p.phase) * p.driftAmpY);

            Vector2 stepVel = p.velocity + turb;
            p.rect.anchoredPosition += stepVel * dt;

            if (p.isPinkSmoke)
            {
                p.rect.Rotate(0f, 0f, p.rotSpeed * dt);
                float distRatio = Mathf.Clamp01(p.rect.anchoredPosition.magnitude / 780f);
                float sc = p.baseScale * (0.85f + 0.95f * distRatio);
                p.rect.localScale = new Vector3(sc, sc, 1f);
                if (p.image != null)
                {
                    Color c = p.image.color;
                    c.a = p.baseAlpha * (1f - 0.55f * distRatio);
                    p.image.color = c;
                }
            }
            else if (stepVel.sqrMagnitude > 1f)
            {
                float ang = Mathf.Atan2(stepVel.y, stepVel.x) * Mathf.Rad2Deg;
                p.rect.localRotation = Quaternion.Euler(0f, 0f, ang);
            }

            Vector2 pos = p.rect.anchoredPosition;
            if (Mathf.Abs(pos.x) > 920f || Mathf.Abs(pos.y) > 580f)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float startR = Random.Range(6f, 55f);
                p.rect.anchoredPosition = new Vector2(Mathf.Cos(angle) * startR, Mathf.Sin(angle) * startR);

                float speed = p.isPinkSmoke ? Random.Range(340f, 790f) : Random.Range(560f, 1020f);
                Vector2 radialDir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 swirlTangent = new Vector2(-radialDir.y, radialDir.x) * (Random.value > 0.3f ? 1f : -1f);
                p.velocity = (radialDir * 0.72f + swirlTangent * 0.68f).normalized * speed;
                mistParticles[i] = p;
            }
        }
    }

    private void UpdateVentContinuousVibration()
    {
        RectTransform target = ventShakeRoot != null
            ? ventShakeRoot
            : (fanLayer != null ? fanLayer.GetComponent<RectTransform>() : null);
        if (target == null) return;

        if (ventShakeRoot != null)
        {
            // Phóng nhẹ 3% để khi rung mạnh không bao giờ lộ viền mép
            ventShakeRoot.localScale = new Vector3(1.03f, 1.03f, 1f);
        }

        float intensity = Mathf.InverseLerp(180f, 900f, fanSpinSpeed);
        float amp = Mathf.Lerp(2.2f, 7.5f, intensity);
        float sx = Mathf.Sin(Time.time * 67f) * amp * 0.65f + Random.Range(-amp, amp) * 0.45f;
        float sy = Mathf.Cos(Time.time * 59f) * amp * 0.65f + Random.Range(-amp, amp) * 0.45f;
        float rz = Mathf.Sin(Time.time * 43f) * (0.45f * intensity);

        target.anchoredPosition = new Vector2(sx, sy);
        target.localRotation = Quaternion.Euler(0f, 0f, rz);
    }

    private void ResetVentVibration()
    {
        if (ventShakeRoot != null)
        {
            ventShakeRoot.anchoredPosition = Vector2.zero;
            ventShakeRoot.localRotation = Quaternion.identity;
            ventShakeRoot.localScale = Vector3.one;
        }
        else if (fanLayer != null)
        {
            RectTransform rt = fanLayer.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = Vector2.zero;
                rt.localRotation = Quaternion.identity;
            }
        }
    }

    private IEnumerator FanDisperseAndCutsceneRoutine()
    {
        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Quạt thông gió rung bần bật, cuốn tung làn khí thuốc giải màu hồng lan tỏa dữ dội khắp phòng bệnh...", 0f);

        yield return new WaitForSeconds(2.8f);

        // 1. Màn sương trắng hồng mờ dần phủ lên cảnh thông gió đang rung để chuyển màn êm ái
        if (cutsceneTransitionVeil != null)
        {
            cutsceneTransitionVeil.gameObject.SetActive(true);
            cutsceneTransitionVeil.transform.SetAsLastSibling();
            float fIn = 0f;
            const float fadeInDur = 1.15f;
            while (fIn < fadeInDur)
            {
                fIn += Time.deltaTime;
                float u = Mathf.Clamp01(fIn / fadeInDur);
                float smooth = u * u * (3f - 2f * u);
                cutsceneTransitionVeil.color = new Color(0.98f, 0.96f, 0.97f, smooth);
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(0.6f);
        }

        // Dừng quạt & chuyển sang Khung cảnh tươi sáng (khung_canh_tuoi_sang.png)
        isFanRunning = false;
        if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
        ResetVentVibration();
        isCutsceneStarted = true;
        if (windEffectContainer != null) windEffectContainer.gameObject.SetActive(false);
        RefreshUI();

        if (endingTitleText != null) endingTitleText.text = "";
        if (endingQuoteText != null) endingQuoteText.text = "";

        // Chuẩn bị hình ảnh con gái váy trắng (ẩn trước, hiện dần như bóng hình trong nắng)
        if (daughterImage != null)
        {
            Sprite initSp = daughterNormalSprite != null ? daughterNormalSprite : daughterImage.sprite;
            ApplyGhostSpritePreserveScale(daughterImage, initSp);
            daughterImage.color = new Color(1f, 1f, 1f, 0f);
            daughterImage.gameObject.SetActive(true);
        }
        if (daughterGhostOverlayImage != null)
        {
            daughterGhostOverlayImage.gameObject.SetActive(false);
        }
        if (touchHandButton != null)
        {
            touchHandButton.gameObject.SetActive(false);
            touchHandButton.interactable = true;
        }

        // 2. Từ từ tan mờ màn sương trắng, hiện rõ dần khung cảnh trong sáng yên bình
        if (cutsceneTransitionVeil != null)
        {
            float fOut = 0f;
            const float fadeOutDur = 1.85f;
            while (fOut < fadeOutDur)
            {
                fOut += Time.deltaTime;
                float u = Mathf.Clamp01(fOut / fadeOutDur);
                float smooth = 1f - Mathf.Pow(1f - u, 3f);
                cutsceneTransitionVeil.color = new Color(0.98f, 0.98f, 0.96f, 1f - smooth);
                if (cutsceneBgRect != null)
                {
                    float sc = Mathf.Lerp(1.07f, 1.0f, smooth);
                    cutsceneBgRect.localScale = new Vector3(sc, sc, 1f);
                }
                yield return null;
            }
            cutsceneTransitionVeil.gameObject.SetActive(false);
        }

        // 3. Con gái mặc váy trắng (con_gai_vay_trang.png) hiện mờ dần lên giữa khung cảnh trong sáng + bật nhạc bóng ma
        StartGhostTheme();
        if (daughterImage != null)
        {
            RectTransform dRt = daughterImage.rectTransform;
            Vector2 baseHeadPos = dRt.anchoredPosition;
            float appearT = 0f;
            const float appearDur = 1.45f;
            while (appearT < appearDur)
            {
                appearT += Time.deltaTime;
                float u = Mathf.Clamp01(appearT / appearDur);
                float smooth = u * u * (3f - 2f * u);
                daughterImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0f, 0.96f, smooth));
                dRt.anchoredPosition = baseHeadPos + new Vector2(0f, Mathf.Lerp(-18f, 0f, smooth));
                yield return null;
            }
            dRt.anchoredPosition = baseHeadPos;
        }

        if (touchHandButton != null) touchHandButton.gameObject.SetActive(true);
        if (endingTitleText != null) endingTitleText.text = "Giữa khung cảnh trong sáng sau cơn dịch bệnh, bóng hình con gái hiện ra...";
        if (endingQuoteText != null) endingQuoteText.text = "(Click chạm vào con gái)";

        Man4DialogueUI.EnsureInstance()?.ShowImmediate("Elias: \"Con... con đây rồi.\"", 0f);
    }

    /// <summary>
    /// Căn kích thước từng sprite con_gai_vay_trang theo cùng tỷ lệ pixel và neo ở ĐỈNH ĐẦU (pivot 0.5, 1)
    /// để khi tan dần từ chân lên qua state_a -> state_b -> state_c đầu cô bé đứng êm không bị giật!
    /// </summary>
    private static void ApplyGhostSpritePreserveScale(Image img, Sprite sp, float pixelScale = 0.285f)
    {
        if (img == null || sp == null) return;
        img.sprite = sp;
        RectTransform rt = img.rectTransform;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(sp.rect.width * pixelScale, sp.rect.height * pixelScale);
    }

    public void OnTouchDaughterHand()
    {
        if (!isCutsceneStarted || isGlitchedAway) return;
        isGlitchedAway = true;
        if (touchHandButton != null) touchHandButton.interactable = false;
        StartCoroutine(GhostlyFadeAwayRoutine());
    }

    private IEnumerator GhostlyFadeAwayRoutine()
    {
        Man4DialogueUI.EnsureInstance()?.ShowImmediate("Bàn tay con bé... nhẹ bẫng và mờ ảo như sương khói.", 0f);
        if (endingQuoteText != null) endingQuoteText.text = "";

        Sprite[] stages =
        {
            daughterNormalSprite != null ? daughterNormalSprite : (daughterImage != null ? daughterImage.sprite : null),
            daughterStateASprite,
            daughterStateBSprite,
            daughterStateCSprite
        };

        // Sinh các hạt sương sáng bay lơ lửng lên cao quanh bóng ma cô bé
        StartCoroutine(SpawnAscendingSpiritWispsRoutine(4.8f));

        if (daughterImage != null)
        {
            RectTransform mainRt = daughterImage.rectTransform;
            Vector2 startHeadPos = mainRt.anchoredPosition;
            Color ghostTint = new Color(0.94f, 0.98f, 1f, 1f);
            float[] stageTargetAlphas = { 0.95f, 0.82f, 0.64f, 0.44f };

            // Chuyển mượt liên tiếp qua từng trạng thái: normal -> state_a -> state_b -> state_c
            for (int s = 0; s < stages.Length - 1; s++)
            {
                Sprite fromSp = stages[s];
                Sprite toSp = stages[s + 1];
                if (toSp == null) continue;

                ApplyGhostSpritePreserveScale(daughterImage, fromSp);
                float startAlpha = stageTargetAlphas[s];
                float nextAlpha = stageTargetAlphas[s + 1];

                if (daughterGhostOverlayImage != null)
                {
                    ApplyGhostSpritePreserveScale(daughterGhostOverlayImage, toSp);
                    daughterGhostOverlayImage.gameObject.SetActive(true);
                    daughterGhostOverlayImage.color = new Color(ghostTint.r, ghostTint.g, ghostTint.b, 0f);
                }

                float dur = 1.15f;
                float elapsed = 0f;
                Vector2 segStartPos = startHeadPos + new Vector2(0f, s * 8f);
                Vector2 segEndPos = startHeadPos + new Vector2(0f, (s + 1) * 8f);

                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(elapsed / dur);
                    float smooth = u * u * (3f - 2f * u);

                    float swayX = Mathf.Sin(Time.time * 2.6f) * 4.5f;
                    Vector2 curPos = Vector2.Lerp(segStartPos, segEndPos, smooth) + new Vector2(swayX, 0f);
                    mainRt.anchoredPosition = curPos;

                    if (daughterGhostOverlayImage != null)
                    {
                        daughterGhostOverlayImage.rectTransform.anchoredPosition = curPos;
                        daughterImage.color = new Color(ghostTint.r, ghostTint.g, ghostTint.b, startAlpha * (1f - smooth));
                        daughterGhostOverlayImage.color = new Color(ghostTint.r, ghostTint.g, ghostTint.b, nextAlpha * smooth);
                    }
                    else
                    {
                        if (u > 0.5f && daughterImage.sprite != toSp)
                            ApplyGhostSpritePreserveScale(daughterImage, toSp);
                        daughterImage.color = new Color(ghostTint.r, ghostTint.g, ghostTint.b, Mathf.Lerp(startAlpha, nextAlpha, smooth));
                    }

                    yield return null;
                }

                ApplyGhostSpritePreserveScale(daughterImage, toSp);
                daughterImage.color = new Color(ghostTint.r, ghostTint.g, ghostTint.b, nextAlpha);
                if (daughterGhostOverlayImage != null) daughterGhostOverlayImage.gameObject.SetActive(false);
            }

            // Pha cuối: state_c trôi nhẹ lên trên và tan biến hoàn toàn thành hư không (nhạc bóng ma nhỏ dần rồi tắt hẳn)
            Vector2 finalStartPos = mainRt.anchoredPosition;
            float vanishDur = 1.45f;
            float vElapsed = 0f;
            float initA = daughterImage.color.a;
            float startMusicVol = ghostAudioSource != null ? ghostAudioSource.volume : ghostThemeVolume;
            while (vElapsed < vanishDur)
            {
                vElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(vElapsed / vanishDur);
                float smooth = u * u * (3f - 2f * u);
                float swayX = Mathf.Sin(Time.time * 2.8f) * (5f * (1f - u));
                mainRt.anchoredPosition = finalStartPos + new Vector2(swayX, Mathf.Lerp(0f, 26f, smooth));
                float sc = Mathf.Lerp(1f, 1.06f, smooth);
                mainRt.localScale = new Vector3(sc, sc, 1f);
                daughterImage.color = new Color(0.95f, 0.99f, 1f, Mathf.Lerp(initA, 0f, smooth));
                if (ghostAudioSource != null && ghostAudioSource.isPlaying)
                {
                    ghostAudioSource.volume = Mathf.Lerp(startMusicVol, 0f, smooth);
                }
                yield return null;
            }

            daughterImage.gameObject.SetActive(false);
        }

        StopGhostThemeImmediate();
        if (touchHandButton != null) touchHandButton.gameObject.SetActive(false);

        Man4GameState.HasCompletedMan4 = true;
        if (endingTitleText != null) endingTitleText.text = "\"Con chưa bao giờ tồn tại.\"";
        if (endingQuoteText != null) endingQuoteText.text = "Hình bóng cô bé tan dần vào ánh nắng trong veo như một làn sương mỏng...\nỞ dòng thời gian mới này, Elias và vợ chưa từng gặp nhau.";
        if (finishBadge != null) finishBadge.SetActive(true);

        Man4DialogueUI.EnsureInstance()?.ShowImmediate(
            "Dịch bệnh đã chấm dứt, nhưng cái giá phải trả là sự tồn tại của chính con gái tôi... Đã đến lúc bước vào Màn 5 đối diện với Cỗ máy thời gian.", 0f);
    }

    private IEnumerator SpawnAscendingSpiritWispsRoutine(float totalDuration)
    {
        if (ghostSparkleContainer == null) yield break;
        ghostSparkleContainer.gameObject.SetActive(true);
        Sprite wispSp = GetSoftSmokeSprite();
        List<RectTransform> wisps = new List<RectTransform>();
        List<Image> wispImgs = new List<Image>();
        List<Vector2> wispVels = new List<Vector2>();

        for (int i = 0; i < 18; i++)
        {
            GameObject wGo = new GameObject($"SpiritWisp_{i}");
            wGo.transform.SetParent(ghostSparkleContainer, false);
            RectTransform rt = wGo.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(Random.Range(-110f, 110f), Random.Range(-260f, 140f));
            float sz = Random.Range(26f, 78f);
            rt.sizeDelta = new Vector2(sz, sz);

            Image img = wGo.AddComponent<Image>();
            img.sprite = wispSp;
            img.color = new Color(1f, 0.99f, 0.95f, Random.Range(0.22f, 0.55f));
            img.raycastTarget = false;

            wisps.Add(rt);
            wispImgs.Add(img);
            wispVels.Add(new Vector2(Random.Range(-22f, 22f), Random.Range(48f, 105f)));
        }

        float elapsed = 0f;
        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;
            float globalFade = elapsed > totalDuration - 1.1f
                ? Mathf.Clamp01((totalDuration - elapsed) / 1.1f)
                : 1f;

            for (int i = 0; i < wisps.Count; i++)
            {
                if (wisps[i] == null) continue;
                Vector2 drift = wispVels[i] + new Vector2(Mathf.Sin(Time.time * 2.2f + i) * 18f, 0f);
                wisps[i].anchoredPosition += drift * Time.deltaTime;
                Color c = wispImgs[i].color;
                c.a = (0.28f + 0.22f * Mathf.Sin(Time.time * 3f + i)) * globalFade;
                wispImgs[i].color = c;
            }
            yield return null;
        }

        for (int i = wisps.Count - 1; i >= 0; i--)
        {
            if (wisps[i] != null) Destroy(wisps[i].gameObject);
        }
        ghostSparkleContainer.gameObject.SetActive(false);
    }

    private void RefreshUI()
    {
        if (backgroundImage != null)
        {
            Sprite targetBg = isBoltsOpened ? (openedVentBgSprite ?? closedVentBgSprite) : closedVentBgSprite;
            if (targetBg != null)
            {
                backgroundImage.sprite = targetBg;
                backgroundImage.color = Color.white;
            }
        }

        if (boltsLayer != null) boltsLayer.SetActive(!isBoltsOpened && !isCutsceneStarted);
        if (fanLayer != null) fanLayer.SetActive(isBoltsOpened && !isCutsceneStarted);
        if (cutsceneLayer != null) cutsceneLayer.SetActive(isCutsceneStarted);

        if (boltStatusText != null)
            boltStatusText.text = $"Xoay 4 bu-lông đúng hướng ({CountMatchedBolts()}/4)";
        if (fanStatusText != null)
        {
            if (isFanRunning)
                fanStatusText.text = "Đang phát tán thuốc giải...";
            else if (isVaccineInjected)
                fanStatusText.text = "Đã bơm Vaccine — Bấm nút để bật quạt!";
            else
                fanStatusText.text = "Bấm vào hốc quạt để bơm Ống tiêm Vaccine";
        }
    }

    private void PlayClick()
    {
        AudioClip clickClip = Resources.Load<AudioClip>("SFX/ui_click");
        if (clickClip != null) AudioManager.Play(clickClip);
    }
}
