using System.Collections;
using UnityEngine;

/// <summary>
/// Hiệu ứng Glitch trên bức ảnh con gái ở PHÒNG (room_center) TRƯỚC KHI click.
/// Ảnh tự động rung lắc, nhấp nháy đổi màu và thi thoảng bùng pixel để thu hút sự chú ý.
/// Khi người chơi thấy bất thường → click vào → mở PhotoZoom_Panel.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BackgroundPhotoGlitch : MonoBehaviour
{
    [Header("--- Sprites đổi trạng thái chu kỳ ---")]
    public Sprite spriteNormal;         // Ảnh bức ảnh bình thường (glitch.png)
    public Sprite spriteStateA;         // Biến thể màu đỏ ấm (glitch_state_a.png)
    public Sprite spriteStateB;         // Biến thể màu xanh lạnh (glitch_state_b.png)
    public Sprite spriteStateC;         // Biến thể nhiễu nặng (glitch_state_c.png)

    [Header("--- Cường độ hiệu ứng ---")]
    [Tooltip("Biên độ rung lắc (đơn vị Unity World)")]
    public float shakeAmplitude = 0.06f;
    [Tooltip("Tốc độ rung (lần/giây)")]
    public float shakeSpeed = 18f;
    [Tooltip("Chu kỳ đổi trạng thái ảnh (giây)")]
    public float stateCycleDuration = 1.2f;
    [Tooltip("Tần suất nháy lỗi đột ngột (giây)")]
    public float glitchBurstInterval = 3f;

    [Header("--- Âm thanh nền ---")]
    public AudioSource audioSource;
    public AudioClip glitchLoopClip;
    public AudioClip eerieAmbientClip;

    private SpriteRenderer sr;
    private Vector3 originalLocalPos;
    private Sprite[] stateSprites;
    private int currentStateIndex = 0;
    private float stateTimer = 0f;
    private float burstTimer = 0f;
    private bool isBursting = false;

    // Cho phép PhotoGlitchPuzzle tắt glitch khi đã giải xong
    [HideInInspector] public bool disableGlitch = false;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        originalLocalPos = transform.localPosition;
    }

    private void Start()
    {
        stateSprites = new Sprite[] { spriteNormal, spriteStateA, spriteStateB, spriteStateC };

        // Phát nhạc nền rùng rợn
        if (audioSource != null)
        {
            if (eerieAmbientClip != null)
            {
                audioSource.clip = eerieAmbientClip;
                audioSource.loop = true;
                audioSource.volume = 0.35f;
                audioSource.Play();
            }
        }

        // Bắt đầu glitch burst ngẫu nhiên
        StartCoroutine(GlitchBurstRoutine());
    }

    private void Update()
    {
        if (disableGlitch)
        {
            transform.localPosition = originalLocalPos;
            if (spriteNormal != null) sr.sprite = spriteNormal;
            return;
        }

        // --- Rung lắc liên tục nhẹ ---
        float offsetX = Mathf.Sin(Time.time * shakeSpeed) * shakeAmplitude * 0.5f;
        float offsetY = Mathf.Cos(Time.time * shakeSpeed * 1.3f) * shakeAmplitude * 0.3f;

        // Rung mạnh hơn khi đang burst
        if (isBursting)
        {
            offsetX += Random.Range(-shakeAmplitude * 2f, shakeAmplitude * 2f);
            offsetY += Random.Range(-shakeAmplitude * 1.5f, shakeAmplitude * 1.5f);
        }

        transform.localPosition = originalLocalPos + new Vector3(offsetX, offsetY, 0);

        // --- Chu kỳ đổi trạng thái ảnh ---
        stateTimer += Time.deltaTime;
        if (stateTimer >= stateCycleDuration)
        {
            stateTimer = 0f;
            currentStateIndex = (currentStateIndex + 1) % stateSprites.Length;
            if (stateSprites[currentStateIndex] != null)
            {
                sr.sprite = stateSprites[currentStateIndex];
            }
        }

        // --- Nhấp nháy alpha ngẫu nhiên ---
        if (isBursting)
        {
            float flickerAlpha = Random.Range(0.3f, 1f);
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, flickerAlpha);
        }
        else
        {
            // Nhấp nháy nhẹ bình thường
            float subtleFlicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 7f);
            sr.color = new Color(1f, 1f, 1f, subtleFlicker);
        }
    }

    /// <summary>
    /// Coroutine tạo cơn burst glitch mạnh theo chu kỳ
    /// </summary>
    private IEnumerator GlitchBurstRoutine()
    {
        while (!disableGlitch)
        {
            yield return new WaitForSeconds(glitchBurstInterval + Random.Range(-0.5f, 1f));

            if (disableGlitch) break;

            // Burst mạnh 0.3-0.6 giây
            isBursting = true;

            // Phát âm thanh glitch
            if (audioSource != null && glitchLoopClip != null)
            {
                audioSource.PlayOneShot(glitchLoopClip, 0.4f);
            }

            yield return new WaitForSeconds(Random.Range(0.25f, 0.55f));
            isBursting = false;

            // Reset về trạng thái bình thường
            sr.color = Color.white;
        }
    }
}
