using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Câu đố 3 - Kỷ vật của con gái (phòng bên phải). Không có chữ hướng dẫn, không ghi số lên nút.
///   1. Bấm bức tranh trên tường phòng phải -> kéo xuống nền nhà, lộ hốc; bấm lọ thủy tinh niêm phong sáp đỏ (lo_sap) trong hốc để lấy
///      (WallPaintingPuzzle / NicheJar)
///   2. Cầm lọ, bấm vào đèn cồn trong panel pha chế -> lọ nằm ÚP NGƯỢC trên kiềng (nắp sáp quay xuống ngọn lửa), mở panel này
///   3. Hai nút bấm điều khiển nhiệt độ theo bước rời rạc: nút ▲ làm nhiệt độ TĂNG stepUp (3) độ, nút ▼ làm GIẢM stepDown (2) độ.
///      Quy luật này người chơi phải tự tìm ra bằng cách bấm thử. Nhiệt độ KHÔNG bị chặn: có thể vượt ra ngoài thang đo
///      (cột thủy ngân dừng ở đầu ống), mặc định chỉ hiển thị trong [minTemp, maxTemp] = [30, 50].
///      Bắt đầu ở startTemp (36). Phải đưa cột thủy ngân đúng vạch đỏ 41°C rồi để yên holdSeconds (3) giây.
///      Ví dụ cách giải ngắn nhất (5 lần bấm): +3, +3, -2, -2, +3  (36 -> 39 -> 42 -> 40 -> 38 -> 41)
///      hoặc đi quá: +3, +3, +3, -2, -2  (36 -> 39 -> 42 -> 45 -> 43 -> 41)
///   4. Giải xong: nhiệt kế, van, nút, đèn tiến độ mờ dần rồi biến mất, ngọn lửa tắt, sáp tan, lọ mất nắp sáp.
///   5. Bấm vào lọ mở: lọ nghiêng, đổ cài tóc và tờ đơn thuốc trống ra mặt bàn. Cài tóc nhặt được (PickableItem);
///      tờ đơn thuốc CHỈ ĐỂ ĐỌC: bấm vào thì phóng to (PanelButton), không vào túi đồ
/// Phím W/S, ↑/↓ cũng bấm được như hai nút.
/// </summary>
public class FeverPuzzleManager : MonoBehaviour
{
    [Header("Nhiệt kế (cột thủy ngân cắt bằng RectMask2D, không dùng fillAmount nên khớp chính xác từng vạch)")]
    [Tooltip("Mặt nạ RectMask2D bám đáy nhiệt kế, chiều cao thay đổi theo nhiệt độ; ảnh thủy ngân là con, cao bằng cả nhiệt kế")]
    public RectTransform mercuryMask;
    public RectTransform thermometer;
    [Tooltip("Hai đầu thang đo trên ảnh nhiệt kế")]
    public float minTemp = 30f;
    public float maxTemp = 50f;
    public float targetTemp = 41f;
    [Tooltip("Tỉ lệ chiều cao (so với cả ảnh nhiệt kế, gồm viền trong suốt) tại minTemp")]
    public float fillAtMin = 0.23684f;
    public float fillPerDegree = 0.03230f;

    [Header("Luật chơi (câu đố toán)")]
    public float startTemp = 36f;
    [Tooltip("Mỗi lần bấm nút tăng, nhiệt độ tăng bao nhiêu độ")]
    public float stepUp = 3f;
    [Tooltip("Mỗi lần bấm nút giảm, nhiệt độ giảm bao nhiêu độ")]
    public float stepDown = 2f;
    public float holdSeconds = 3f;
    [Tooltip("Tốc độ cột thủy ngân chạy tới giá trị mới (độ/giây)")]
    public float mercurySpeed = 9f;
    [Tooltip("Bật = bấm vượt ngoài thang [minTemp, maxTemp] thì bị chặn (nhiệt kế rung). Tắt = cho phép vượt")]
    public bool clampToScale = false;

    [Header("Van & lửa")]
    public FeverValve valve;
    public Image flame;
    public Sprite[] flameFrames;
    public float flameFps = 10f;
    [Tooltip("Tỉ lệ kích thước ngọn lửa ở 0% và 100% độ nóng. Với mặc định, đầu ngọn lửa vừa chạm tới nắp sáp (vòng kiềng) khi đúng 41°C")]
    public Vector2 flameScaleRange = new Vector2(0.45f, 1.5f);

    [Header("Lọ trên kiềng")]
    [Tooltip("Gốc xoay/rung của lọ")]
    public RectTransform jarRoot;
    [Tooltip("Ảnh lọ (cứng/đã mở/rỗng); bấm vào khi đã mở để đổ đồ ra")]
    public Image jarSolid;
    [Tooltip("Ảnh lọ sáp mềm, nằm đè lên, alpha tăng theo tiến độ")]
    public Image jarSoft;
    public Sprite jarOpenSprite;
    public Sprite jarEmptySprite;
    [Tooltip("Lọ úp ngược (miệng ở dưới). Khi đổ, lọ xoay ngược chiều kim đồng hồ góc này để miệng hướng sang phải")]
    public float pourTiltDegrees = 70f;
    [Tooltip("Vị trí miệng lọ so với tâm lọ, theo tỉ lệ chiều cao lọ (âm = ở phía dưới, vì lọ úp ngược)")]
    public float mouthOffsetRatio = -0.30f;

    [Header("Đèn báo tiến độ (3 đèn)")]
    public Image[] progressLamps;
    public Sprite lampOn;
    public Sprite lampOff;

    [Header("Biến mất khi giải xong (nhiệt kế, van, nút, đèn báo)")]
    public GameObject[] hideWhenSolved;

    [Header("Đồ đổ ra từ lọ (ẩn cho tới khi bấm vào lọ đã mở)")]
    public Image hairpin;
    public Vector2 hairpinLanding = new Vector2(220f, -40f);
    public float hairpinLandingAngle = 12f;
    public Image prescription;
    public Vector2 prescriptionLanding = new Vector2(350f, 40f);
    public float prescriptionLandingAngle = -8f;

    [Header("Âm thanh (BỎ TRỐNG - kéo clip vào sau)")]
    public AudioSource sfxSource;
    public AudioClip sfxPlaceJar;
    public AudioClip sfxStep;
    public AudioClip sfxBlocked;
    public AudioClip sfxWaxMelt;
    public AudioClip sfxDone;
    public AudioClip sfxPour;

    [Header("Sự kiện")]
    public UnityEvent onJarPlaced;
    public UnityEvent onWaxMelted;
    public UnityEvent onPoured;

    public bool JarPlaced { get; private set; }
    public bool Done { get; private set; }
    public bool Poured { get; private set; }
    /// <summary>Giá trị nhiệt độ thật (sau lần bấm gần nhất).</summary>
    public float TargetValue { get; private set; }
    /// <summary>Giá trị đang hiển thị trên nhiệt kế (chạy mượt tới TargetValue).</summary>
    public float Temperature { get; private set; }
    public int Presses { get; private set; }
    public float HoldProgress => holdSeconds <= 0f ? 0f : Mathf.Clamp01(hold / holdSeconds);

    private float hold;
    private bool melting;
    private bool pouring;
    private float flameFactor = 1f;
    private Vector2 thermoHome;

    private void Awake()
    {
        Temperature = TargetValue = startTemp;
        if (thermometer != null) thermoHome = thermometer.anchoredPosition;
    }

    private void OnEnable()
    {
        if (jarRoot != null) jarRoot.gameObject.SetActive(JarPlaced);
        if (!Done) ResetRun();
        else ApplySolvedState();
        RefreshVisuals();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        melting = false;
        if (thermometer != null) thermometer.anchoredPosition = thermoHome;
        if (!Done) ResetRun();
        else if (pouring) FinishPourImmediately();
        if (jarRoot != null) jarRoot.localRotation = Quaternion.identity;
    }

    private void ResetRun()
    {
        hold = 0f;
        Presses = 0;
        flameFactor = 1f;
        Temperature = TargetValue = startTemp;
        if (valve != null) valve.Locked = false;
    }

    /// <summary>Trạng thái sau khi đã giải xong, dùng khi mở lại panel.</summary>
    private void ApplySolvedState()
    {
        flameFactor = 0f;
        if (valve != null) valve.Locked = true;
        SetHidden(true);
        if (jarSoft != null) { Color c = jarSoft.color; c.a = 0f; jarSoft.color = c; }
        SetJarSprite(Poured ? jarEmptySprite : jarOpenSprite);
        if (jarSolid != null) jarSolid.raycastTarget = !Poured && !pouring;
    }

    // =========================================================== GỌI TỪ FeverLampTrigger
    public void PlaceJar()
    {
        if (JarPlaced) return;
        JarPlaced = true;
        Play(sfxPlaceJar);
        onJarPlaced?.Invoke();
        Open();
    }

    public void Open()
    {
        OpenZoomView.BringToFrontBelowInventory(transform);       // trên các panel khác, dưới túi đồ
        gameObject.SetActive(true);
    }

    // =========================================================== ĐIỀU KHIỂN
    /// <summary>direction &gt; 0: nút tăng (+stepUp); direction &lt; 0: nút giảm (-stepDown).</summary>
    public void PressStep(float direction)
    {
        if (!JarPlaced || Done || melting) return;
        float delta = direction > 0f ? stepUp : -stepDown;
        float next = TargetValue + delta;
        if (clampToScale && (next < minTemp - 0.001f || next > maxTemp + 0.001f))
        {
            Play(sfxBlocked);
            StartCoroutine(BlockedShake());
            return;
        }
        TargetValue = next;
        Presses++;
        hold = 0f;
        Play(sfxStep);
    }

    private IEnumerator BlockedShake()
    {
        if (thermometer == null) yield break;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            thermometer.anchoredPosition = thermoHome + new Vector2(Mathf.Sin(t * 70f) * 10f * (1f - t / 0.3f), 0f);
            yield return null;
        }
        thermometer.anchoredPosition = thermoHome;
    }

    // =========================================================== VÒNG LẶP
    private void Update()
    {
        ReadKeys();

        if (!Done && !melting)
        {
            Temperature = Mathf.MoveTowards(Temperature, TargetValue, mercurySpeed * Time.deltaTime);
            bool arrived = Mathf.Approximately(Temperature, TargetValue);
            bool onTarget = JarPlaced && arrived && Mathf.Abs(TargetValue - targetTemp) < 0.001f;
            hold = onTarget ? hold + Time.deltaTime : 0f;
            if (hold >= holdSeconds) StartCoroutine(MeltRoutine());
        }
        else if (Done)
        {
            Temperature = Mathf.MoveTowards(Temperature, minTemp, mercurySpeed * 0.4f * Time.deltaTime);
        }

        RefreshVisuals();
    }

    private void ReadKeys()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) PressStep(+1f);
        if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) PressStep(-1f);
#endif
    }

    private void RefreshVisuals()
    {
        float level = Mathf.InverseLerp(minTemp, maxTemp, Temperature);
        if (valve != null) valve.SetLevel(level);

        // cột thủy ngân: chiều cao mặt nạ = tỉ lệ nhiệt độ so với cả nhiệt kế; run rẩy mạnh hơn khi sắp thắng
        if (mercuryMask != null)
        {
            float shiver = (Mathf.PerlinNoise(Time.time * 18f, 0.37f) - 0.5f) * (0.002f + 0.006f * HoldProgress);
            float fraction = Mathf.Clamp01(fillAtMin + (Temperature - minTemp) * fillPerDegree + shiver);
            float full = ((RectTransform)mercuryMask.parent).rect.height;
            mercuryMask.sizeDelta = new Vector2(0f, fraction * full);
        }

        if (!Done)
        {
            float p = HoldProgress;
            float softAlpha = Mathf.SmoothStep(0f, 1f, p);
            float heat = Mathf.InverseLerp(startTemp - 1f, targetTemp, Temperature);
            Color tint = Color.Lerp(Color.white, new Color(1f, 0.86f, 0.76f, 1f), Mathf.Clamp01(heat));
            if (jarSolid != null) jarSolid.color = tint;
            if (jarSoft != null) { Color c = tint; c.a = softAlpha; jarSoft.color = c; }

            if (jarRoot != null && !melting)
                jarRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 38f) * 1.6f * p);

            if (progressLamps != null)
            {
                for (int i = 0; i < progressLamps.Length; i++)
                {
                    if (progressLamps[i] == null) continue;
                    bool on = hold >= holdSeconds * (i + 1) / progressLamps.Length - 0.0001f;
                    if (on && lampOn != null) progressLamps[i].sprite = lampOn;
                    if (!on && lampOff != null) progressLamps[i].sprite = lampOff;
                }
            }
        }

        AnimateFlame(level);
    }

    private void AnimateFlame(float level)
    {
        if (flame == null) return;
        bool lit = JarPlaced && flameFactor > 0.02f;
        if (flame.gameObject.activeSelf != lit) flame.gameObject.SetActive(lit);
        if (!lit) return;

        if (flameFrames != null && flameFrames.Length > 0)
            flame.sprite = flameFrames[(int)(Time.time * flameFps) % flameFrames.Length];
        float s = Mathf.Lerp(flameScaleRange.x, flameScaleRange.y, Mathf.Clamp01(level)) * flameFactor;
        flame.rectTransform.localScale = new Vector3(s * (1f + 0.04f * Mathf.Sin(Time.time * 17f)), s * (1f + 0.09f * Mathf.Sin(Time.time * 23f)), 1f);
    }

    // =========================================================== SÁP TAN, MỌI THỨ BIẾN MẤT
    private IEnumerator MeltRoutine()
    {
        melting = true;
        Done = true;
        if (valve != null) valve.Locked = true;
        Play(sfxWaxMelt);

        // sáp mềm hẳn, lọ rung nhẹ
        const float shake = 1.0f;
        for (float t = 0f; t < shake; t += Time.deltaTime)
        {
            float k = t / shake;
            if (jarSoft != null) { Color c = jarSoft.color; c.a = Mathf.Lerp(c.a, 1f, k); jarSoft.color = c; }
            if (jarRoot != null) jarRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 38f) * 1.6f * (1f - k));
            yield return null;
        }
        if (jarRoot != null) jarRoot.localRotation = Quaternion.identity;

        // nhiệt kế, van, nút, đèn báo mờ dần; ngọn lửa tắt; lớp sáp mềm tan mất để lộ lọ đã mở nắp
        SetJarSprite(jarOpenSprite);
        var groups = new CanvasGroup[hideWhenSolved != null ? hideWhenSolved.Length : 0];
        for (int i = 0; i < groups.Length; i++)
        {
            if (hideWhenSolved[i] == null) continue;
            groups[i] = hideWhenSolved[i].GetComponent<CanvasGroup>();
            if (groups[i] == null) groups[i] = hideWhenSolved[i].AddComponent<CanvasGroup>();
        }
        Play(sfxDone);
        const float fade = 0.8f;
        for (float t = 0f; t < fade; t += Time.deltaTime)
        {
            float k = t / fade;
            foreach (var g in groups) if (g != null) g.alpha = 1f - k;
            flameFactor = 1f - k;
            if (jarSoft != null) { Color c = jarSoft.color; c.a = 1f - k; jarSoft.color = c; }
            yield return null;
        }
        flameFactor = 0f;
        SetHidden(true);
        if (jarSoft != null) { Color c = jarSoft.color; c.a = 0f; jarSoft.color = c; }
        if (jarSolid != null) jarSolid.color = Color.white;

        onWaxMelted?.Invoke();
        melting = false;
        if (jarSolid != null) jarSolid.raycastTarget = true;     // từ giờ bấm được vào lọ
    }

    private void SetHidden(bool hidden)
    {
        if (hideWhenSolved == null) return;
        foreach (var go in hideWhenSolved)
        {
            if (go == null) continue;
            var cg = go.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            go.SetActive(!hidden);
        }
    }

    // =========================================================== ĐỔ ĐỒ RA BÀN
    /// <summary>Gọi từ FeverJarClick khi bấm vào lọ đã mở nắp.</summary>
    public void OnJarClicked()
    {
        if (!Done || melting || pouring || Poured) return;
        StartCoroutine(PourRoutine());
    }

    private IEnumerator PourRoutine()
    {
        pouring = true;
        if (jarSolid != null)
        {
            jarSolid.raycastTarget = false;
            HideGlow(jarSolid);
        }
        Play(sfxPour);

        yield return RotateJar(pourTiltDegrees, 0.55f);                    // lọ úp nghiêng, miệng lọ (ở dưới) hướng xuống bên phải
        StartCoroutine(Spill(hairpin, hairpinLanding, hairpinLandingAngle, 0.85f, 90f, 1f));
        yield return new WaitForSeconds(0.4f);
        StartCoroutine(Spill(prescription, prescriptionLanding, prescriptionLandingAngle, 1.0f, -70f, 1.1f));
        yield return new WaitForSeconds(1.0f);
        SetJarSprite(jarEmptySprite);                                      // lọ đã rỗng
        yield return new WaitForSeconds(0.2f);
        yield return RotateJar(0f, 0.55f);

        Poured = true;
        pouring = false;
        onPoured?.Invoke();
    }

    private IEnumerator RotateJar(float targetZ, float duration)
    {
        if (jarRoot == null) yield break;
        float start = NormalizeAngle(jarRoot.localEulerAngles.z);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            jarRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(start, targetZ, k));
            yield return null;
        }
        jarRoot.localRotation = Quaternion.Euler(0f, 0f, targetZ);
    }

    /// <summary>Một món đồ trượt ra từ miệng lọ rồi rơi xuống mặt bàn (quỹ đạo cung, xoay dần về góc nằm).</summary>
    private IEnumerator Spill(Image item, Vector2 landing, float landingAngle, float duration, float spin, float arcHeightScale)
    {
        if (item == null) yield break;
        Vector2 mouth = jarRoot.anchoredPosition + (Vector2)(jarRoot.localRotation * new Vector3(0f, jarRoot.rect.height * mouthOffsetRatio, 0f));
        item.gameObject.SetActive(true);
        item.raycastTarget = false;
        var rt = item.rectTransform;
        rt.anchoredPosition = mouth;
        float arc = 130f * arcHeightScale;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            float e = 1f - (1f - k) * (1f - k);                                    // ra nhanh, chậm dần khi chạm bàn
            Vector2 pos = Vector2.Lerp(mouth, landing, e);
            pos.y += arc * 4f * k * (1f - k);
            rt.anchoredPosition = pos;
            rt.localRotation = Quaternion.Euler(0f, 0f, landingAngle + spin * (1f - e));
            rt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(k * 2.5f));
            yield return null;
        }
        rt.anchoredPosition = landing;
        rt.localRotation = Quaternion.Euler(0f, 0f, landingAngle);
        rt.localScale = Vector3.one;
        item.raycastTarget = true;                                          // nhặt được bằng PickableItem
    }

    /// <summary>Panel bị đóng giữa lúc đang đổ: đặt mọi thứ vào vị trí cuối cho đỡ kẹt.</summary>
    private void FinishPourImmediately()
    {
        foreach (var (item, pos, ang) in new[] { (hairpin, hairpinLanding, hairpinLandingAngle), (prescription, prescriptionLanding, prescriptionLandingAngle) })
        {
            if (item == null) continue;
            item.gameObject.SetActive(true);
            item.rectTransform.anchoredPosition = pos;
            item.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
            item.rectTransform.localScale = Vector3.one;
            item.raycastTarget = true;
        }
        SetJarSprite(jarEmptySprite);
        Poured = true;
        pouring = false;
    }

    // =========================================================== PHỤ TRỢ
    private void SetJarSprite(Sprite s)
    {
        if (jarSolid == null || s == null) return;
        jarSolid.sprite = s;
        Transform glow = jarSolid.transform.Find(jarSolid.name + "_Glow");     // đồng bộ lớp sáng của ItemHoverGlow
        if (glow != null && glow.TryGetComponent(out Image gi)) gi.sprite = s;
    }

    private static void HideGlow(Image img)
    {
        var g = img.GetComponent<ItemHoverGlow>();
        if (g != null) g.HideGlow();
    }

    private static float NormalizeAngle(float a) { return a > 180f ? a - 360f : a; }

    private void Play(AudioClip clip)
    {
        AudioManager.Play(clip);
    }
}
