using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Điều khiển chiếc Rèm cửa trên ô cửa kính phòng bệnh nhân (room_right):
/// Click vào rèm sẽ kéo mở 2 cánh rèm sang hai bên (lộ bóng người ngoài cửa kính),
/// click lần nữa sẽ kéo đóng rèm khép lại mượt mà.
/// </summary>
public class HospitalCurtainInteractable : MonoBehaviour
{
    public Transform leftCurtain;
    public Transform rightCurtain;
    public AudioSource audioSource;
    public AudioClip curtainSlideSfx;
    public AudioClip windLoopSfx;
    [Range(0f, 1f)] public float windVolume = 0.45f;

    [Header("Thông số đóng / mở rèm")]
    public float closedOffsetX = 2.62f;
    public float openOffsetX = 4.48f;
    public float closedScaleX = 1.52f;
    public float openScaleX = 0.42f;
    public float curtainScaleY = 1.64f;
    public float animDuration = 0.42f;

    private bool isOpen = false;
    private bool isAnimating = false;
    private bool shownEerieComment = false;
    private AudioSource windAudioSource;

    private void Awake()
    {
        windAudioSource = gameObject.AddComponent<AudioSource>();
        windAudioSource.playOnAwake = false;
        windAudioSource.loop = true;
        windAudioSource.volume = windVolume;
    }

    private void Start()
    {
        ApplyCurtainPose(0f); // Khởi đầu rèm đang đóng kín che cửa kính
    }

    private void OnEnable()
    {
        UpdateWindSound();
    }

    private void OnDisable()
    {
        if (windAudioSource != null && windAudioSource.isPlaying)
        {
            windAudioSource.Stop();
        }
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (isAnimating) return;
        StartCoroutine(ToggleCurtainRoutine());
    }

    private IEnumerator ToggleCurtainRoutine()
    {
        isAnimating = true;
        bool targetOpen = !isOpen;

        if (curtainSlideSfx != null && audioSource != null)
        {
            audioSource.pitch = targetOpen ? 1.05f : 0.92f;
            audioSource.PlayOneShot(curtainSlideSfx, 0.75f);
        }
        else
        {
            AudioClip clickClip = Resources.Load<AudioClip>("SFX/ui_click");
            if (clickClip != null) AudioManager.Play(clickClip);
        }

        float startT = isOpen ? 1f : 0f;
        float endT = targetOpen ? 1f : 0f;
        float elapsed = 0f;

        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / animDuration);
            float smooth = u * u * (3f - 2f * u); // SmoothStep mượt hai đầu
            ApplyCurtainPose(Mathf.Lerp(startT, endT, smooth));
            yield return null;
        }

        ApplyCurtainPose(endT);
        isOpen = targetOpen;
        isAnimating = false;
        UpdateWindSound();

        if (isOpen)
        {
            shownEerieComment = true;
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Khung cảnh thật u ám và độc hại, phải điều chế được vaccin để cứu rỗi nơi này.", 0f);
        }
    }

    private void UpdateWindSound()
    {
        if (windAudioSource == null) return;

        if (isOpen && gameObject.activeInHierarchy && windLoopSfx != null)
        {
            if (windAudioSource.clip != windLoopSfx) windAudioSource.clip = windLoopSfx;
            windAudioSource.volume = windVolume;
            if (!windAudioSource.isPlaying) windAudioSource.Play();
        }
        else
        {
            if (windAudioSource.isPlaying) windAudioSource.Stop();
        }
    }

    private void ApplyCurtainPose(float openFactor)
    {
        float x = Mathf.Lerp(closedOffsetX, openOffsetX, openFactor);
        float sx = Mathf.Lerp(closedScaleX, openScaleX, openFactor);

        if (leftCurtain != null)
        {
            leftCurtain.localPosition = new Vector3(-x, 0f, 0f);
            leftCurtain.localScale = new Vector3(sx, curtainScaleY, 1f);
        }

        if (rightCurtain != null)
        {
            rightCurtain.localPosition = new Vector3(x, 0f, 0f);
            rightCurtain.localScale = new Vector3(sx, curtainScaleY, 1f);
        }
    }
}
