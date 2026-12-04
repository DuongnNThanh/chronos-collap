using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Câu đố pha chế HNO3 (màn 1 - phòng bên phải). Không có chữ hướng dẫn trong lúc chơi.
///   1. Kéo bình 1 (nước tiểu) lên đèn cồn: vàng -> không màu
///   2. Kéo bình 2 (thuốc tím) lên đèn cồn: tím -> trắng, đáy xanh
///   3. Kéo bình 2 thả lên bình 1: bình 1 hóa nâu đỏ (NO2)
///   4. Kéo bình 1 thả lên bình 3: nước thành HNO3 vàng nhạt
///   5. Chọn vỏ đạn (dan_phao) trong túi đồ, bấm vào khay để đặt lên khay
///   6. Kéo bình 3 (HNO3) thả lên khay: axit rỏ xuống, vỏ đạn bị ăn mòn rồi tách làm đôi
///   7. Bấm vào khay (vỏ đạn đã tách) -> mở panel phần thưởng (bấm lại để mở lại nếu lỡ đóng)
/// </summary>
public class ChemistryPuzzleManager : MonoBehaviour
{
    [Header("3 bình hóa chất")]
    public ChemFlask flask1;
    public ChemFlask flask2;
    public ChemFlask flask3;

    [Header("Đèn cồn")]
    [Tooltip("Vùng thả bình để đun (bao quanh đèn cồn)")]
    public RectTransform burnerZone;
    [Tooltip("Vị trí bình nằm trên kiềng khi đang đun")]
    public RectTransform burnerFlaskAnchor;
    public Image flame;
    [Tooltip("Các khung hình ngọn lửa, đổi liên tục khi đun để lửa nhấp nháy")]
    public Sprite[] flameFrames;
    public float flameFps = 10f;

    [Header("Khay đặt vỏ đạn")]
    [Tooltip("Vùng thả bình axit lên khay")]
    public RectTransform trayZone;
    [Tooltip("Ảnh vỏ đạn nằm trên khay (ẩn lúc đầu)")]
    public Image trayShell;
    [Tooltip("2 nửa vỏ đạn sau khi bị axit ăn mòn (ẩn lúc đầu, cùng vị trí/kích thước với trayShell)")]
    public Image trayShellLeft;
    public Image trayShellRight;
    public Vector2 splitOffset = new Vector2(95f, -6f);
    public float splitAngle = 9f;
    [Tooltip("ID vật phẩm vỏ đạn pháo trong túi đồ")]
    public string shellItemID = "dan_phao";
    public GameObject rewardPanel;

    [Header("Khí / bọt (ảnh mẫu, sẽ được nhân bản)")]
    public Image gasPuffTemplate;
    [Tooltip("Ảnh mẫu giọt axit (tuỳ chọn, để trống thì dùng ảnh khói)")]
    public Image dropTemplate;
    [Tooltip("Ảnh mẫu bọt sủi (tuỳ chọn, để trống thì dùng ảnh khói)")]
    public Image bubbleTemplate;
    public Color gasNoColor = new Color(1f, 1f, 1f, 0.7f);
    public Color gasOxygenColor = new Color(0.85f, 1f, 0.9f, 0.7f);
    public Color gasNo2Color = new Color(0.75f, 0.35f, 0.1f, 0.85f);
    public Color acidDropColor = new Color(0.95f, 0.85f, 0.3f, 0.95f);

    [Header("Thời gian (giây)")]
    public float heatDuration = 2.5f;
    public float gasTransferDuration = 1.8f;
    public float pourDuration = 2.4f;

    [Header("Âm thanh (BỎ TRỐNG - kéo clip vào sau)")]
    public AudioSource sfxSource;
    public AudioClip sfxPickFlask;
    public AudioClip sfxHeat;
    public AudioClip sfxGasTransfer;
    public AudioClip sfxPlaceShell;
    public AudioClip sfxPourAcid;
    public AudioClip sfxWrong;
    public AudioClip sfxAcidReady;
    public AudioClip sfxShellCrack;

    [Header("Sự kiện")]
    public UnityEvent onAcidReady;      // pha chế xong HNO3
    public UnityEvent onShellDissolved; // vỏ đạn đã bị ăn mòn và tách đôi
    public UnityEvent onRewardOpened;   // người chơi bấm vào khay để mở phần thưởng

    public bool IsBusy { get; private set; }
    public bool AcidReady { get; private set; }
    public bool ShellPlaced { get; private set; }
    public bool ShellDissolved { get; private set; }

    private void OnEnable()
    {
        if (flame != null) flame.gameObject.SetActive(false);
        if (gasPuffTemplate != null) gasPuffTemplate.gameObject.SetActive(false);
        if (dropTemplate != null) dropTemplate.gameObject.SetActive(false);
        if (bubbleTemplate != null) bubbleTemplate.gameObject.SetActive(false);
        if (rewardPanel != null) rewardPanel.SetActive(false);
        if (trayShell != null) trayShell.gameObject.SetActive(ShellPlaced && !ShellDissolved);
        ShowHalves(ShellDissolved, true);
    }

    /// <summary>Hiện/ẩn 2 nửa vỏ đạn; atRest = true thì đặt luôn ở vị trí đã tách.</summary>
    private void ShowHalves(bool show, bool atRest)
    {
        foreach (var (img, dir) in new[] { (trayShellLeft, -1f), (trayShellRight, 1f) })
        {
            if (img == null) continue;
            img.gameObject.SetActive(show);
            if (!show || !atRest || trayShell == null) continue;
            img.rectTransform.anchoredPosition = trayShell.rectTransform.anchoredPosition + new Vector2(dir * splitOffset.x, splitOffset.y);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -dir * splitAngle);
            img.color = trayShell.color;
        }
    }

    private void OnDisable()
    {
        // Đóng panel giữa chừng: dừng hiệu ứng, trả mọi thứ về chỗ cũ để không kẹt trạng thái "busy"
        StopAllCoroutines();
        IsBusy = false;
        if (flame != null) flame.gameObject.SetActive(false);
        foreach (var f in new[] { flask1, flask2, flask3 })
        {
            if (f == null) continue;
            f.Rect.anchoredPosition = f.HomePosition;
            f.Rect.localScale = Vector3.one;
            f.Rect.localRotation = Quaternion.identity;
        }
        if (trayShell != null && ShellPlaced && !ShellDissolved)
        {
            trayShell.color = Color.white;
            trayShell.rectTransform.localScale = Vector3.one;
            ShowHalves(false, false);
        }
        if (gasPuffTemplate != null)
        {
            Transform parent = gasPuffTemplate.transform.parent;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform c = parent.GetChild(i);
                if (c != gasPuffTemplate.transform && c.name.EndsWith("(Clone)")) Destroy(c.gameObject);
            }
        }
    }

    private void Update()
    {
        // Nhấp nháy nhẹ bình 3 khi axit sẵn sàng và vỏ đạn đã nằm trên khay (gợi ý bằng hình, không dùng chữ)
        if (flask3 != null && !IsBusy)
            flask3.SetPulse(AcidReady && ShellPlaced && !ShellDissolved);
    }

    // =========================================================== INPUT
    public void OnFlaskDropped(ChemFlask flask, Vector2 screenPos, Camera cam)
    {
        if (IsBusy) { StartCoroutine(flask.MoveRoutine(flask.HomePosition, 0.2f)); return; }
        StartCoroutine(HandleDrop(flask, screenPos, cam));
    }

    /// <summary>Gọi từ ChemTray khi người chơi bấm vào khay.</summary>
    public void OnTrayClicked()
    {
        if (IsBusy) return;

        if (ShellDissolved)
        {
            if (rewardPanel != null)                              // mở (hoặc mở lại) panel phần thưởng, nằm trên panel bàn nhưng dưới túi đồ
            {
                OpenZoomView.BringToFrontBelowInventory(rewardPanel.transform);
                rewardPanel.SetActive(true);
            }
            onRewardOpened?.Invoke();
            return;
        }
        if (ShellPlaced) return;

        var inv = InventoryManager.Instance;
        if (inv != null && inv.IsHoldingItem(shellItemID))
        {
            inv.ConsumeSelectedItem();
            ShellPlaced = true;
            Play(sfxPlaceShell);
            if (trayShell != null)
            {
                trayShell.color = Color.white;
                trayShell.rectTransform.localScale = Vector3.one;
                trayShell.gameObject.SetActive(true);
            }
        }
    }

    // =========================================================== XỬ LÝ THẢ BÌNH
    private IEnumerator HandleDrop(ChemFlask flask, Vector2 screenPos, Camera cam)
    {
        IsBusy = true;

        if (Over(burnerZone, screenPos, cam))
        {
            yield return HeatRoutine(flask);
        }
        else if (Over(trayZone, screenPos, cam))
        {
            yield return TrayDropRoutine(flask);
        }
        else
        {
            ChemFlask target = FindTarget(flask, screenPos, cam);
            if (target != null) yield return TransferRoutine(flask, target);
            else yield return flask.MoveRoutine(flask.HomePosition, 0.25f);
        }

        IsBusy = false;
    }

    private ChemFlask FindTarget(ChemFlask dragged, Vector2 screenPos, Camera cam)
    {
        foreach (var f in new[] { flask1, flask2, flask3 })
            if (f != null && f != dragged && Over(f.Rect, screenPos, cam)) return f;
        return null;
    }

    private static bool Over(RectTransform rt, Vector2 screenPos, Camera cam)
    {
        return rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam);
    }

    // =========================================================== ĐUN
    private IEnumerator HeatRoutine(ChemFlask flask)
    {
        bool valid = (flask == flask1 || flask == flask2) && flask.Stage == 0;
        if (!valid)
        {
            yield return WrongRoutine(flask);
            yield break;
        }

        Vector2 target = burnerFlaskAnchor != null ? burnerFlaskAnchor.anchoredPosition : flask.HomePosition;
        yield return flask.MoveRoutine(target, 0.3f);

        if (flame != null) flame.gameObject.SetActive(true);
        Play(sfxHeat);

        Color gasColor = flask == flask1 ? gasNoColor : gasOxygenColor;
        float t = 0f, nextPuff = 0f;
        while (t < heatDuration)
        {
            t += Time.deltaTime;
            nextPuff -= Time.deltaTime;
            if (nextPuff <= 0f)
            {
                SpawnPuff(flask.Rect.anchoredPosition + new Vector2(Random.Range(-15f, 15f), 140f),
                          flask.Rect.anchoredPosition + new Vector2(Random.Range(-40f, 40f), 340f), gasColor, 1.1f);
                nextPuff = 0.18f;
            }
            AnimateFlame();
            yield return null;
        }

        flask.SetStage(1);
        if (flame != null) flame.gameObject.SetActive(false);
        yield return flask.MoveRoutine(flask.HomePosition, 0.3f);
    }

    // =========================================================== DẪN KHÍ
    private IEnumerator TransferRoutine(ChemFlask src, ChemFlask dst)
    {
        // Bình 2 -> bình 1: cần cả hai đã đun
        if (src == flask2 && dst == flask1 && flask2.Stage == 1 && flask1.Stage == 1)
        {
            yield return GasMove(src, dst, gasOxygenColor);
            flask1.SetStage(2); // NO2 nâu đỏ
            yield break;
        }

        // Bình 1 -> bình 3: cần bình 1 đã nâu đỏ
        if (src == flask1 && dst == flask3 && flask1.Stage == 2 && flask3.Stage == 0)
        {
            yield return GasMove(src, dst, gasNo2Color);
            flask1.SetStage(1);
            flask3.SetStage(1); // HNO3 vàng nhạt
            AcidReady = true;
            Play(sfxAcidReady);
            onAcidReady?.Invoke();
            yield break;
        }

        yield return WrongRoutine(src);
    }

    private IEnumerator GasMove(ChemFlask src, ChemFlask dst, Color gasColor)
    {
        Vector2 hover = dst.HomePosition + new Vector2(src.HomePosition.x < dst.HomePosition.x ? -170f : 170f, 120f);
        yield return src.MoveRoutine(hover, 0.35f);
        Play(sfxGasTransfer);

        float t = 0f, next = 0f;
        while (t < gasTransferDuration)
        {
            t += Time.deltaTime;
            next -= Time.deltaTime;
            if (next <= 0f)
            {
                SpawnPuff(src.Rect.anchoredPosition + new Vector2(0f, 150f), dst.HomePosition + new Vector2(0f, 150f), gasColor, 0.9f);
                next = 0.12f;
            }
            yield return null;
        }
        yield return src.MoveRoutine(src.HomePosition, 0.35f);
    }

    // =========================================================== RỎ AXIT LÊN VỎ ĐẠN TRÊN KHAY
    private IEnumerator TrayDropRoutine(ChemFlask flask)
    {
        if (flask != flask3 || !AcidReady || !ShellPlaced || ShellDissolved)
        {
            yield return WrongRoutine(flask);
            yield break;
        }

        Vector2 shellPos = trayShell != null ? trayShell.rectTransform.anchoredPosition : trayZone.anchoredPosition;
        const float tilt = 75f;
        Vector2 hover = shellPos + new Vector2(170f, 90f);

        yield return flask.MoveRoutine(hover, 0.4f);
        yield return flask.RotateRoutine(tilt, 0.4f);
        Play(sfxPourAcid);

        // miệng bình sau khi nghiêng
        Vector2 mouth = hover + (Vector2)(Quaternion.Euler(0f, 0f, tilt) * new Vector3(0f, 150f, 0f));

        float t = 0f, nextDrop = 0f, nextBubble = 0f;
        while (t < pourDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / pourDuration);
            nextDrop -= Time.deltaTime; nextBubble -= Time.deltaTime;

            if (nextDrop <= 0f)
            {
                SpawnPuff(mouth, shellPos + new Vector2(Random.Range(-60f, 60f), 20f), acidDropColor, 0.45f,
                          dropTemplate != null ? 1f : 0.22f, dropTemplate != null ? 1f : 0.3f, dropTemplate);
                nextDrop = 0.1f;
            }
            if (nextBubble <= 0f)
            {
                Vector2 p = shellPos + new Vector2(Random.Range(-180f, 180f), Random.Range(-10f, 30f));
                SpawnPuff(p, p + new Vector2(Random.Range(-20f, 20f), 120f), new Color(1f, 1f, 0.85f, 0.9f), 0.9f, 0.4f, 1f, bubbleTemplate);
                nextBubble = 0.08f;
            }
            if (trayShell != null)
            {
                // vỏ đạn sẫm lại như bị ăn mòn và rung nhẹ
                trayShell.color = Color.Lerp(Color.white, new Color(0.72f, 0.66f, 0.5f, 1f), k);
                trayShell.rectTransform.localScale = Vector3.one + (Vector3)Random.insideUnitCircle * 0.006f;
            }
            yield return null;
        }

        yield return flask.RotateRoutine(0f, 0.3f);
        StartCoroutine(flask.MoveRoutine(flask.HomePosition, 0.4f));

        // vỏ đạn tách làm đôi
        Play(sfxShellCrack);
        if (trayShell != null) { trayShell.rectTransform.localScale = Vector3.one; trayShell.gameObject.SetActive(false); }
        ShowHalves(true, false);
        Vector2 center = trayShell != null ? trayShell.rectTransform.anchoredPosition : shellPos;
        Color tint = trayShell != null ? trayShell.color : Color.white;
        for (float t2 = 0f; t2 < 0.45f; t2 += Time.deltaTime)
        {
            float e = 1f - Mathf.Pow(1f - t2 / 0.45f, 3f);
            foreach (var (img, dir) in new[] { (trayShellLeft, -1f), (trayShellRight, 1f) })
            {
                if (img == null) continue;
                img.color = tint;
                img.rectTransform.anchoredPosition = center + new Vector2(dir * splitOffset.x * e, splitOffset.y * e);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -dir * splitAngle * e);
            }
            yield return null;
        }
        ShowHalves(true, true);
        yield return new WaitForSeconds(0.4f);

        ShellDissolved = true;
        flask.SetPulse(false);
        onShellDissolved?.Invoke();   // chưa mở panel: người chơi tự bấm vào khay
    }

    // =========================================================== PHỤ TRỢ
    private IEnumerator WrongRoutine(ChemFlask flask)
    {
        Play(sfxWrong);
        yield return flask.MoveRoutine(flask.HomePosition, 0.2f);
        yield return flask.ShakeRoutine();
    }

    private void AnimateFlame()
    {
        if (flame == null) return;
        if (flameFrames != null && flameFrames.Length > 0)
            flame.sprite = flameFrames[(int)(Time.time * flameFps) % flameFrames.Length];
        else
            flame.rectTransform.localScale = new Vector3(1f, 1f + 0.08f * Mathf.Sin(Time.time * 20f), 1f);
    }

    private void SpawnPuff(Vector2 from, Vector2 to, Color color, float life, float startScale = 0.5f, float endScale = 1.6f, Image template = null)
    {
        if (template == null) template = gasPuffTemplate;
        if (template == null) return;
        Image puff = Instantiate(template, template.transform.parent);
        puff.gameObject.SetActive(true);
        puff.raycastTarget = false;
        puff.color = color;
        puff.rectTransform.anchoredPosition = from;
        StartCoroutine(PuffRoutine(puff, from, to, life, color, startScale, endScale));
    }

    private IEnumerator PuffRoutine(Image puff, Vector2 from, Vector2 to, float life, Color color, float s0, float s1)
    {
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            puff.rectTransform.anchoredPosition = Vector2.Lerp(from, to, k);
            puff.rectTransform.localScale = Vector3.one * Mathf.Lerp(s0, s1, k);
            Color c = color; c.a = color.a * (1f - k * k);
            puff.color = c;
            yield return null;
        }
        Destroy(puff.gameObject);
    }

    public void PlayPickSound() { Play(sfxPickFlask); }

    private void Play(AudioClip clip)
    {
        AudioManager.Play(clip);
    }
}
