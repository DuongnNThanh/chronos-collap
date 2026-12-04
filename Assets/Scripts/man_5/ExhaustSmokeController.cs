using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExhaustSmokeController : MonoBehaviour
{
    [Header("Sprite cụm khói (kéo 1 hoặc nhiều sprite khói vào đây)")]
    public Sprite[] smokeSprites;

    [Header("Trạng thái hoạt động")]
    public bool emitOnStart = true;
    [Min(0.08f)] public float spawnInterval = 0.42f;
    [Min(0.2f)] public float puffLifetime = 2.1f;

    [Header("Chuyển động & Kích thước cụm khói")]
    public Vector2 riseVelocity = new Vector2(0.15f, 1.15f); // Bay lên và tạt nhẹ sang phải
    public float swayAmplitude = 0.14f;                      // Độ lắc lư ngang tự nhiên
    public float swayFrequency = 2.4f;
    public float startScale = 0.32f;
    public float endScale = 1.15f;
    [Range(0f, 1f)] public float maxAlpha = 0.85f;

    [Header("Lớp hiển thị (Sorting)")]
    public string sortingLayerName = "Default";
    public int orderInLayer = 4;

    private readonly List<GameObject> activePuffs = new List<GameObject>();
    private Coroutine emitRoutine;
    public bool IsSmoking { get; private set; } = false;

    private void Start()
    {
        if (emitOnStart)
        {
            StartSmoking();
        }
    }

    private void OnEnable()
    {
        // Khi người chơi quay lại room_center: tiếp tục bốc khói nếu 3 van chưa xả xong
        if (IsSmoking && emitRoutine == null)
        {
            emitRoutine = StartCoroutine(EmitLoopRoutine());
        }
    }

    private void OnDisable()
    {
        // Dọn các cụm khói đang bay dở khi chuyển sang phòng khác để không bị đơ giữa không trung
        if (emitRoutine != null)
        {
            StopCoroutine(emitRoutine);
            emitRoutine = null;
        }

        for (int i = activePuffs.Count - 1; i >= 0; i--)
        {
            if (activePuffs[i] != null)
                Destroy(activePuffs[i]);
        }
        activePuffs.Clear();
    }

    public void StartSmoking()
    {
        if (IsSmoking) return;
        IsSmoking = true;

        if (gameObject.activeInHierarchy && emitRoutine == null)
        {
            emitRoutine = StartCoroutine(EmitLoopRoutine());
        }
    }

    // Nối hàm này vào sự kiện On All Valves Drained () của ThreeValvesPuzzle bên phòng phải
    public void StopSmoking()
    {
        IsSmoking = false;

        if (emitRoutine != null)
        {
            StopCoroutine(emitRoutine);
            emitRoutine = null;
        }
    }

    private IEnumerator EmitLoopRoutine()
    {
        while (IsSmoking)
        {
            SpawnSinglePuff();
            yield return new WaitForSeconds(spawnInterval);
        }
        emitRoutine = null;
    }

    private void SpawnSinglePuff()
    {
        if (smokeSprites == null || smokeSprites.Length == 0) return;

        Sprite chosenSprite = smokeSprites[Random.Range(0, smokeSprites.Length)];
        if (chosenSprite == null) return;

        GameObject puffObj = new GameObject("SmokePuff");
        puffObj.transform.SetParent(transform, false);
        puffObj.transform.localPosition = new Vector3(Random.Range(-0.06f, 0.06f), 0f, 0f);
        puffObj.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        puffObj.transform.localScale = Vector3.one * startScale;

        SpriteRenderer sr = puffObj.AddComponent<SpriteRenderer>();
        sr.sprite = chosenSprite;
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = orderInLayer;

        activePuffs.Add(puffObj);
        StartCoroutine(AnimatePuffRoutine(puffObj, sr));
    }

    private IEnumerator AnimatePuffRoutine(GameObject puffObj, SpriteRenderer sr)
    {
        Vector3 startPos = puffObj.transform.localPosition;
        float rotSpeed = Random.Range(-28f, 28f);
        float swayPhase = Random.Range(0f, Mathf.PI * 2f);
        float duration = Mathf.Max(0.2f, puffLifetime);

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (puffObj == null) yield break;

            float k = t / duration;

            // 1. Bay lên + lắc ngang hình sin
            float swayX = Mathf.Sin(t * swayFrequency + swayPhase) * swayAmplitude * k;
            puffObj.transform.localPosition = startPos + new Vector3(
                riseVelocity.x * t + swayX,
                riseVelocity.y * t,
                0f
            );

            // 2. Xoay nhẹ và nở to dần
            puffObj.transform.Rotate(0f, 0f, rotSpeed * Time.deltaTime);
            float scale = Mathf.Lerp(startScale, endScale, Mathf.SmoothStep(0f, 1f, k));
            puffObj.transform.localScale = Vector3.one * scale;

            // 3. Hiện rõ nhanh ở đầu và mờ dần biến mất ở cuối
            float fadeIn = Mathf.Clamp01(k / 0.15f);
            float fadeOut = 1f - Mathf.SmoothStep(0.35f, 1f, k);
            Color c = sr.color;
            c.a = maxAlpha * fadeIn * fadeOut;
            sr.color = c;

            yield return null;
        }

        if (puffObj != null)
        {
            activePuffs.Remove(puffObj);
            Destroy(puffObj);
        }
    }
}