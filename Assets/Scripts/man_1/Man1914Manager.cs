using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Phase 3 (Màn 1, phần Sarajevo 1914): bộ não của cả scene. Xem docs/Man1_BangDieuTra_ThietKe.md mục 6.
///   Câu đố 1 "Thay đổi quá khứ": bấm tên sát thủ -> hắn xem đồng hồ, thì thầm 10:45, làm rơi đồng hồ (văng ra 1 bánh răng)
///       -> nhặt bánh răng, bấm đồng hồ để sửa (WatchRepairPanel) -> lùi kim về 10:44 -> hắn cảm ơn -> cầm đồng hồ (chọn trong túi đồ) bấm vào hắn để trả -> xe đi qua và hắn RÚT SÚNG.
///   Câu đố 2 "Ngăn cản tầm nhìn": 5 người đứng dọc theo mép đường, đánh số 1..5 từ XA tới GẦN camera (trên màn hình: trái -> phải), bấm 2 người để đổi chỗ
///       (không cần đứng cạnh nhau) nhưng không được vi phạm 4 quy tắc. Tên sát thủ đứng ngay sau người thứ 5.
///       Đưa người đàn ông cao (Gregor Vance) tới vị trí thứ 5 (ô số 4 trong mảng logic, ngoài cùng bên PHẢI, gần camera nhất)
///       -> hắn bóp cò, Vance trúng đạn thay thái tử; đoàn xe chạy tiếp ra khỏi đoạn đường, 2 cảnh sát chạy tới khống chế tên sát thủ
///       (bẻ quặt tay ra sau, súng rơi xuống đất) -> về thực tại, sang Màn 2.
/// Lời nhân vật (sát thủ, 5 người) hiện thành BÓNG THOẠI trên đầu họ (SpeechBubble); lời kể và lời nhân vật chính (không có hình) là phụ đề (SubtitleUI).
/// Không có chữ hướng dẫn trên màn hình.
/// </summary>
public class Man1914Manager : MonoBehaviour
{
    // số trùng với đề bài: 1 cảnh sát, 2 cô gái cầm ô, 3 phụ nữ cầm hoa, 4 đứa bé, 5 đàn ông cao
    public const int Police = 1, Umbrella = 2, Flower = 3, Kid = 4, Tall = 5;

    public enum Stage { Start, Dropped, Picked, Repaired, Returned, CrowdReady, Final }

    [Header("Đám đông (xuất phát 1-5-3-4-2). Ô theo thứ tự từ XA tới GẦN camera: ô 4 = người thứ 5 = ô thắng")]
    [Tooltip("5 ô đứng. Khi chạy, vị trí mỗi ô = vị trí hiện tại trong scene của người đang đứng ở ô đó: muốn đổi bố cục thì CỨ KÉO 5 NGƯỜI trong Scene view")]
    public Transform[] slots = new Transform[5];
    [Header("Phối cảnh: nhân vật tự to/nhỏ theo độ cao (y) trên màn hình, kể cả lúc đang đổi chỗ")]
    [Tooltip("y (world) của điểm tụ của con đường: ở đó tỉ lệ = 0")]
    public float horizonY = 0.38f;
    [Tooltip("y (world) mà tại đó tỉ lệ nhân vật = personFactor (hàng chuẩn)")]
    public float referenceY = -4.72f;
    public float personFactor = 1.15f;
    public float minDepthScale = 0.3f;
    [Tooltip("Thứ tự vẽ chung của 5 người + tên sát thủ (trong cùng thứ tự: gần camera vẽ đè xa). Lớp sáng khi rê chuột = +1; phải < 7 (chớp súng 7, đồng hồ/bánh răng 8, Canvas 10)")]
    public int crowdSortingOrder = 5;
    [Tooltip("Lật ngang 5 người + tên sát thủ cho quay mặt sang TRÁI (ảnh gốc quay sang phải). Hàng người ở vỉa hè bên trái đường thì để TẮT")]
    public bool faceLeft = false;
    private float Facing { get { return faceLeft ? -1f : 1f; } }
    [Tooltip("Tỉ lệ gốc của sprite tên sát thủ (nhân với phối cảnh như người trong hàng)")]
    public float assassinBaseScale = 0.37f;
    [Tooltip("Nhân vật theo số 1..5 (phần tử 0 bỏ trống)")]
    public CrowdPerson[] people = new CrowdPerson[6];
    public int[] occupant = { Police, Tall, Flower, Kid, Umbrella };

    [Header("Bóng thoại: 0 = tên sát thủ, 1..5 = nhân vật theo số, 6 = cảnh sát A, 7 = cảnh sát B")]
    public SpeechBubble[] bubbles = new SpeechBubble[8];

    [Header("Tên sát thủ + đồng hồ + bánh răng")]
    public SpriteRenderer assassin;
    public Sprite poseIdle;                  // đứng, tay trong túi áo
    public Sprite poseWatch;                 // cúi nhìn đồng hồ
    public Sprite poseDraw;                  // rút súng khỏi áo
    public Sprite poseAim;                   // giơ súng ngắm
    public Sprite poseArrested;              // bị bẻ quặt 2 tay ra sau lưng (cảnh bắt giữ)
    public Transform handPoint;              // chỗ bàn tay cầm đồng hồ (tư thế xem đồng hồ)
    public Transform muzzlePoint;            // đầu nòng súng (tư thế ngắm)
    public Transform watchWorld;             // đồng hồ rơi trên đường
    public Transform gearWorld;              // bánh răng văng ra
    public Vector3 watchLand;
    public Vector3 gearLand;
    public Sprite watchIcon;                 // icon đồng hồ trong túi đồ
    public Sprite gearIcon;                  // icon bánh răng trong túi đồ
    public WatchRepairPanel watchPanel;

    [Header("Đoàn xe thái tử: đầu xe hướng 5 giờ (xuống góc dưới-phải), chạy tới theo đường rồi rời khỏi đoạn đường")]
    public Transform car;
    [Tooltip("3 điểm trên đường (kéo trong Scene view): bắt đầu (xa), dừng gần, ra khỏi màn hình. Xe tự to/nhỏ theo y")]
    public Transform carStartPoint, carNearPoint, carExitPoint;
    public float carBaseScale = 0.42f;       // tỉ lệ xe khi chân xe ở carReferenceY
    public float carReferenceY = -2.42f;

    [Header("Bắt giữ sau phát súng: 2 cảnh sát chạy vào (A đứng bên phải, sau hắn; B bên trái, trước hắn)")]
    public SpriteRenderer copA, copB;
    public Sprite copRun;                    // dáng chạy (tay buông)
    public Sprite copGrab;                   // vươn tay túm
    public float copBaseScale = 0.3648f;     // nhân với phối cảnh như người trong hàng
    [Tooltip("Chỗ cảnh sát xuất phát (ngoài màn hình, kéo trong Scene view)")]
    public Transform copAStart, copBStart;
    [Tooltip("Điểm bàn tay trên ảnh cảnh sát (con của copA/copB, tính khi KHÔNG lật ảnh)")]
    public Transform copAHand, copBHand;
    [Tooltip("Chỗ bị túm trên người tên sát thủ (con của sat_thu): A túm bắp tay gần, B túm khuỷu tay xa")]
    public Transform assassinGripA, assassinGripB;
    public float copRunSeconds = 2.4f;
    public Transform droppedGun;             // khẩu súng rơi xuống đất khi bị bắt
    public float carExitSeconds = 7f;

    [Header("Hiệu ứng")]
    public SpriteRenderer muzzleFlash;
    public Image whiteOverlay;

    [Header("Vật phẩm / màn kế")]
    public string watchItemId = "dong_ho_sat_thu";
    public string gearItemId = "banh_rang_dong_ho";
    public string nextSceneName = "Man_2";

    [Header("Âm thanh (bỏ trống)")]
    public AudioSource sfxSource;
    public AudioClip sfxDrop, sfxDrawGun, sfxShot, sfxSwap, sfxDeny, sfxArrest;

    public Stage stage = Stage.Start;
    private bool busy;
    private CrowdPerson selected;

    private void Start()
    {
        if (muzzleFlash != null) muzzleFlash.gameObject.SetActive(false);
        if (watchWorld != null) watchWorld.gameObject.SetActive(false);
        if (gearWorld != null) gearWorld.gameObject.SetActive(false);
        if (car != null) car.gameObject.SetActive(false);
        if (copA != null) copA.gameObject.SetActive(false);
        if (copB != null) copB.gameObject.SetActive(false);
        if (droppedGun != null) droppedGun.gameObject.SetActive(false);
        if (whiteOverlay != null) whiteOverlay.color = new Color(1f, 1f, 1f, 0f);
        for (int s = 0; s < 5; s++)            // ô đứng = chỗ ND đã kéo 5 người tới trong scene
        {
            var p = people[occupant[s]];
            if (p != null && slots[s] != null) slots[s].position = p.transform.position;
        }
        ApplyDepth();
        StartCoroutine(Intro());
    }

    /// <summary>Hệ số phối cảnh theo y: gần camera (y thấp) -> to, xa (y cao, về phía điểm tụ) -> nhỏ.</summary>
    private float Depth(float y)
    {
        return Mathf.Max(minDepthScale, (horizonY - y) / (horizonY - referenceY));
    }

    private void LateUpdate() { ApplyDepth(); }

    private void ApplyDepth()
    {
        for (int w = 1; w <= 5; w++)
        {
            var p = people[w];
            if (p == null) continue;
            float d = Depth(p.transform.position.y);
            float ps = p.baseScale * personFactor * d;
            p.transform.localScale = new Vector3(Facing * ps, ps, 1f);       // scale âm = lật cả ảnh, vùng bấm, lớp sáng
            var sr = p.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = crowdSortingOrder;
            SetDepthZ(p.transform);
        }
        if (assassin != null)
        {
            float d = Depth(assassin.transform.position.y);
            float s = assassinBaseScale * personFactor * d;
            assassin.transform.localScale = new Vector3(Facing * s, s, 1f);  // lật cả điểm bàn tay / đầu nòng / chỗ bị túm (con của hắn)
            assassin.sortingOrder = crowdSortingOrder;                 // cùng lớp với hàng người: ai GẦN camera hơn (chân thấp hơn) thì vẽ đè lên
            SetDepthZ(assassin.transform);
        }
        foreach (var cop in new[] { copA, copB })
            if (cop != null && cop.gameObject.activeSelf)
            {
                cop.transform.localScale = Vector3.one * CopScaleAt(cop.transform.position.y);
                cop.sortingOrder = crowdSortingOrder;                        // chen đúng chỗ trong đám đông theo độ xa gần
                SetDepthZ(cop.transform);
            }
        if (car != null && car.gameObject.activeSelf)
        {
            var csr = car.GetComponent<SpriteRenderer>();
            if (csr != null) csr.sortingOrder = crowdSortingOrder;           // xe gần camera hơn người thì vẽ đè lên người và ngược lại
            SetDepthZ(car);
        }
    }

    /// <summary>5 người + tên sát thủ cùng một thứ tự vẽ; trong cùng thứ tự Unity vẽ theo z (xa camera vẽ trước) và bấm chuột trúng vật có z gần
    /// camera nhất, nên đặt z theo độ sâu: chân càng thấp (gần camera) thì z càng nhỏ -> vẽ đè lên và bấm trúng trước.</summary>
    private void SetDepthZ(Transform t)
    {
        Vector3 p = t.position;
        p.z = (p.y - referenceY) * 0.01f;
        t.position = p;
    }

    private float CopScaleAt(float y) { return copBaseScale * personFactor * Depth(y); }

    private float CarScaleAt(float y)
    {
        return carBaseScale * Mathf.Max(0.05f, (horizonY - y) / (horizonY - carReferenceY));
    }

    private IEnumerator Intro()
    {
        yield return new WaitForSeconds(0.8f);
        Say("Sarajevo, 28/6/1914. 10:40. Còn năm phút nữa.", 4.5f);
    }

    /// <summary>Phụ đề cuối màn hình: lời kể / lời nhân vật chính.</summary>
    private static void Say(string msg, float seconds = 4.5f)
    {
        if (SubtitleUI.Instance != null) SubtitleUI.Instance.Show(msg, seconds);
    }

    /// <summary>Bóng thoại trên đầu nhân vật (0 = sát thủ, 1..5 = người trong hàng). Không có bóng thì rơi về phụ đề.</summary>
    private void Speak(int who, string msg, float seconds)
    {
        if (who >= 0 && who < bubbles.Length && bubbles[who] != null) bubbles[who].Show(msg, seconds);
        else Say(msg, seconds);
    }

    private void Sfx(AudioClip c) { AudioManager.Play(c); }

    // ===================================================================== TƯƠNG TÁC CHUNG
    public void OnHotspot(Man1914Hotspot.Kind kind)
    {
        if (busy) return;
        if (kind == Man1914Hotspot.Kind.Assassin) OnAssassin();
        else if (kind == Man1914Hotspot.Kind.Watch) OnWatch();
        else if (kind == Man1914Hotspot.Kind.Gear) OnGear();
    }

    /// <summary>Nhặt bánh răng văng ra vào túi đồ (cùng cách bấm với đồng hồ, có ghi log lý do nếu không nhặt được).</summary>
    private void OnGear()
    {
        if (stage != Stage.Dropped && stage != Stage.Picked)
        {
            Debug.Log("[Man1914] Chưa nhặt được bánh răng: stage = " + stage);
            return;
        }
        var inv = InventoryManager.Instance;
        if (inv == null) { Debug.LogWarning("[Man1914] Không có InventoryManager trong scene (thiếu core_system?)."); return; }
        if (!inv.AddItem(gearIcon, gearItemId)) { Say("Túi đồ đã đầy.", 3f); return; }
        if (gearWorld != null) gearWorld.gameObject.SetActive(false);
        Say("Mình nhặt chiếc bánh răng bị văng ra.", 3.5f);
    }

    private bool Holding(string id)
    {
        return InventoryManager.Instance != null && InventoryManager.Instance.IsHoldingItem(id);
    }

    // ===================================================================== CÂU ĐỐ 1
    private void OnAssassin()
    {
        switch (stage)
        {
            case Stage.Start: StartCoroutine(Safe(DropRoutine(), OnDropFailed)); break;
            case Stage.Dropped:
            case Stage.Picked: Speak(0, "Đừng làm phiền tôi, tôi đang chờ đoàn xe.", 3.5f); break;
            case Stage.Repaired:
                if (Holding(watchItemId)) { InventoryManager.Instance.DeselectAll(); StartReturn(); }       // cầm đồng hồ bấm vào hắn: trả đồng hồ
                else Speak(0, "Đưa đồng hồ cho tôi đi.", 3f);
                break;
            case Stage.Returned:
            case Stage.CrowdReady: Speak(0, "Tránh ra! Đừng cản đường tôi!", 3.5f); break;
        }
    }

    private void SetPose(Sprite s)
    {
        if (assassin == null || s == null) return;
        assassin.sprite = s;
        var glow = assassin.transform.Find(assassin.name + "_Glow");               // lớp sáng của ItemHoverGlow giữ ảnh cũ
        if (glow != null) { var gsr = glow.GetComponent<SpriteRenderer>(); if (gsr != null) gsr.sprite = s; }
    }

    private IEnumerator DropRoutine()
    {
        busy = true;
        SetPose(poseWatch);
        Speak(0, "Sao đoàn xe còn chưa tới...?", 2.4f);
        yield return new WaitForSeconds(1.6f);
        Speak(0, "Mười giờ bốn mươi lăm...", 2.6f);
        yield return new WaitForSeconds(2.4f);

        Sfx(sfxDrop);
        Vector3 from = handPoint != null ? handPoint.position : assassin.transform.position + Vector3.up * 1.5f;
        watchWorld.gameObject.SetActive(true);
        SetColliders(watchWorld, false);
        SetPose(poseIdle);
        yield return FallTo(watchWorld, from, watchLand, 0.55f, 0.35f);           // rơi, nảy một nhịp

        gearWorld.gameObject.SetActive(true);
        SetColliders(gearWorld, false);
        yield return FallTo(gearWorld, watchLand + new Vector3(0f, 0.08f, 0f), gearLand, 0.5f, 0.22f);   // bánh răng văng ra, lăn đi
        SetColliders(watchWorld, true);
        SetColliders(gearWorld, true);
        Say("Tôi sẽ giúp anh.", 3f);
        stage = Stage.Dropped;
        busy = false;
    }

    private static void SetColliders(Transform t, bool on)
    {
        foreach (var c in t.GetComponentsInChildren<Collider2D>(true)) c.enabled = on;
    }

    private IEnumerator FallTo(Transform t, Vector3 from, Vector3 to, float duration, float bounce)
    {
        t.position = from;
        for (float e = 0f; e < duration; e += Time.deltaTime)
        {
            float k = e / duration;
            Vector3 p = Vector3.Lerp(from, to, k);
            p.y = Mathf.Lerp(from.y, to.y, k * k);
            t.position = p;
            yield return null;
        }
        for (float e = 0f; e < 0.3f; e += Time.deltaTime)
        {
            float k = e / 0.3f;
            t.position = to + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * bounce, 0f);
            yield return null;
        }
        t.position = to;
    }

    /// <summary>Bấm đồng hồ rơi trên đường: nhặt vào TÚI ĐỒ (chưa mở màn sửa). Muốn sửa thì bấm đồng hồ trong túi đồ (xem Update).</summary>
    private void OnWatch()
    {
        if (stage != Stage.Dropped) return;
        var inv = InventoryManager.Instance;
        if (inv == null) { Debug.LogWarning("[Man1914] Không có InventoryManager trong scene (thiếu core_system?)."); return; }
        if (!inv.AddItem(watchIcon, watchItemId)) { Say("Túi đồ đã đầy.", 3f); return; }
        if (watchWorld != null) watchWorld.gameObject.SetActive(false);
        stage = Stage.Picked;
    }

    /// <summary>Theo dõi việc bấm đồng hồ TRONG TÚI ĐỒ (chọn ô đồ): CHỈ khi đồng hồ còn hỏng mới mở màn sửa.
    /// Đã sửa xong (đã lắp bánh răng rơi ra - xem WatchRepairPanel.OnDisable): bấm ô đồ chỉ chọn/phát sáng như mọi món đồ khác,
    /// không mở mặt đồng hồ nữa; trả đồng hồ bằng cách đang cầm nó rồi bấm vào tên sát thủ (xem OnAssassin). ND chốt lại 2026-12-01.</summary>
    private void Update()
    {
        if (stage != Stage.Picked) return;
        var inv = InventoryManager.Instance;
        if (inv == null || busy || !inv.IsHoldingItem(watchItemId)) return;
        inv.DeselectAll();                                           // bỏ chọn để lần sau bấm lại mới mở lại
        if (watchPanel != null && !watchPanel.gameObject.activeSelf) watchPanel.Open();
    }

    /// <summary>WatchRepairPanel gọi khi đã sửa xong và lùi kim về 10:44: màn đồng hồ chỉ đóng lại (không chữ), đồng hồ vẫn ở trong túi đồ; hắn nói, rồi cầm đồng hồ bấm vào hắn để trả.</summary>
    public void OnWatchRepaired()
    {
        if (stage >= Stage.Repaired) return;                         // chỉ chạy một lần
        stage = Stage.Repaired;
        StartCoroutine(Safe(AfterRepairSpeech(), null));
    }

    private IEnumerator AfterRepairSpeech()
    {
        yield return new WaitForSeconds(0.7f);
        Speak(0, "Anh đã sửa xong rồi ư? Cảm ơn anh.", 4f);
    }

    private bool returning;

    private void StartReturn()
    {
        if (returning) return;
        returning = true;
        StartCoroutine(Safe(ReturnWatchRoutine(), OnReturnFailed));
    }

    private IEnumerator ReturnWatchRoutine()
    {
        busy = true;
        if (InventoryManager.Instance != null) InventoryManager.Instance.RemoveItem(watchItemId);          // trả đồng hồ cho hắn: rời túi đồ
        SetPose(poseWatch);
        yield return new WaitForSeconds(1.8f);                       // hắn cúi xuống xem đồng hồ
        SetPose(poseIdle);

        // đoàn xe đi qua
        if (car != null && carStartPoint != null && carNearPoint != null)
        {
            car.gameObject.SetActive(true);
            car.position = carStartPoint.position; car.localScale = Vector3.one * CarScaleAt(car.position.y);
            StartCoroutine(CarDrive(carStartPoint.position, carNearPoint.position, 12f));
        }
        Say("Đoàn xe của thái tử đang chạy qua, sắp rời khỏi đoạn đường! Hắn vội vàng rút súng, nhưng phía trước có quá nhiều người che tầm nhìn.", 8f);
        yield return new WaitForSeconds(2.2f);

        // RÚT SÚNG: khỏi áo rồi giơ lên ngắm
        Sfx(sfxDrawGun);
        SetPose(poseDraw);
        yield return new WaitForSeconds(0.45f);
        SetPose(poseAim);
        stage = Stage.Returned;
        busy = false;
    }

    /// <summary>Chạy một coroutine nhưng nếu nó báo lỗi (exception) thì ghi log và mở khóa luồng, không để cả màn bị kẹt.</summary>
    private IEnumerator Safe(IEnumerator routine, System.Action onFail)
    {
        while (true)
        {
            bool more = false, failed = false;
            object cur = null;
            try { more = routine.MoveNext(); if (more) cur = routine.Current; }
            catch (System.Exception e) { Debug.LogException(e); failed = true; }
            if (failed) { if (onFail != null) onFail(); yield break; }
            if (!more) yield break;
            yield return cur;
        }
    }

    private void OnDropFailed()
    {
        Debug.LogWarning("[Man1914] Lỗi trong cảnh đánh rơi đồng hồ: mở khóa để chơi tiếp.");
        if (watchWorld != null) { watchWorld.gameObject.SetActive(true); SetColliders(watchWorld, true); }
        if (gearWorld != null) { gearWorld.gameObject.SetActive(true); SetColliders(gearWorld, true); }
        SetPose(poseIdle);
        stage = Stage.Dropped;
        busy = false;
    }

    private void OnReturnFailed()
    {
        Debug.LogWarning("[Man1914] Lỗi khi trả đồng hồ / rút súng: bỏ qua để sang câu đố đổi chỗ.");
        if (InventoryManager.Instance != null) InventoryManager.Instance.RemoveItem(watchItemId);
        SetPose(poseAim != null ? poseAim : poseIdle);
        stage = Stage.Returned;
        busy = false;
    }

    /// <summary>Xe chạy TIẾN (đầu xe hướng 5 giờ) dọc theo đường: từ xa (trên-trái) tới gần (dưới-phải), to dần theo phối cảnh.</summary>
    private IEnumerator CarDrive(Vector3 a, Vector3 b, float seconds)
    {
        for (float e = 0f; e < seconds; e += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, e / seconds);
            car.position = Vector3.Lerp(a, b, k);
            car.localScale = Vector3.one * CarScaleAt(car.position.y);          // gần to, xa nhỏ
            yield return null;
        }
        car.position = b; car.localScale = Vector3.one * CarScaleAt(b.y);
    }

    // ===================================================================== CÂU ĐỐ 2
    private static string LineOf(int who)
    {
        switch (who)
        {
            case Police: return "Xin lỗi, tôi bị dị ứng với phấn hoa. Tôi không thể đứng cạnh người cầm hoa.";
            case Flower: return "Hai mẹ con tôi không thể đứng cách nhau.";
            case Kid: return "Con muốn đứng cạnh mẹ!";
            case Tall: return "Tôi khá cao nên hay bị chạm đầu vào những thứ xung quanh.";
            case Umbrella: return "Tôi chỉ muốn đứng bên phải chị cầm hoa kia, để che ô cho hai mẹ con họ.";
        }
        return "";
    }

    private static string AmbientLine(int who)
    {
        switch (who)
        {
            case Police: return "Giữ trật tự! Đoàn xe của thái tử sắp tới rồi.";
            case Umbrella: return "Hôm nay nắng đẹp quá, mong xe tới sớm.";
            case Flower: return "Tôi muốn tặng bó hoa này cho thái tử.";
            case Kid: return "Mẹ ơi, khi nào xe mới tới ạ?";
            case Tall: return "Ai cũng chen lên phía trước để xem xe.";
        }
        return "";
    }

    private const string CrowdIntro =
        "\"Mọi người chắn hết tầm nhìn của tôi rồi. Mọi người đổi chỗ cho nhau được không? Tôi sẽ không tranh chỗ của ai, tôi chỉ nhìn qua đầu mọi người, miễn là người đó không cao hơn tôi.\"";

    public void OnPerson(CrowdPerson p)
    {
        if (busy || stage == Stage.Final || p == null) return;
        if (stage < Stage.Returned) { Speak(p.who, AmbientLine(p.who), 3.8f); return; }       // trước khi xe tới: mỗi người nói một câu của riêng mình
        if (stage == Stage.Returned) { Say(CrowdIntro, 9f); stage = Stage.CrowdReady; return; }

        if (selected == null) { Select(p); Speak(p.who, LineOf(p.who), 4.5f); return; }
        if (selected == p) { Deselect(); return; }
        TrySwap(selected, p);
    }

    private void Select(CrowdPerson p)
    {
        selected = p;
        p.SetLifted(true);
    }

    private void Deselect()
    {
        if (selected != null) selected.SetLifted(false);
        selected = null;
    }

    private int SlotOf(int who)
    {
        for (int s = 0; s < occupant.Length; s++) if (occupant[s] == who) return s;
        return -1;
    }

    /// <summary>0 = hợp lệ, ngược lại trả về số của nhân vật lên tiếng phản đối. 4 quy tắc (theo ô logic):
    /// cảnh sát KHÔNG cạnh người cầm hoa | mẹ con luôn cạnh nhau | cô gái cầm ô KHÔNG cạnh người cao | cô gái cầm ô luôn đứng ở số lớn hơn người cầm hoa
    /// (trên màn hình: bên PHẢI người cầm hoa).</summary>
    public static int Violation(int[] arr)
    {
        int[] pos = new int[6];
        for (int s = 0; s < arr.Length; s++) pos[arr[s]] = s;
        if (Mathf.Abs(pos[Police] - pos[Flower]) == 1) return Police;
        if (Mathf.Abs(pos[Kid] - pos[Flower]) != 1) return Kid;
        if (Mathf.Abs(pos[Umbrella] - pos[Tall]) == 1) return Tall;
        if (pos[Flower] > pos[Umbrella]) return Umbrella;
        return 0;
    }

    private void TrySwap(CrowdPerson a, CrowdPerson b)
    {
        int sa = SlotOf(a.who), sb = SlotOf(b.who);
        int[] test = (int[])occupant.Clone();
        test[sa] = b.who; test[sb] = a.who;
        int bad = Violation(test);
        if (bad != 0) StartCoroutine(Reject(a, b, bad));
        else StartCoroutine(Swap(a, b, sa, sb));
    }

    private IEnumerator Reject(CrowdPerson a, CrowdPerson b, int speaker)
    {
        busy = true;
        Deselect();
        Sfx(sfxDeny);
        // người nói là người có quy tắc bị vi phạm; mẹ con thì nói bằng người cầm hoa nếu em bé không bị đổi
        if (speaker == Kid && a.who != Kid && b.who != Kid) speaker = Flower;
        Speak(speaker, LineOf(speaker), 5f);
        Vector3 pa = a.transform.position, pb = b.transform.position;
        for (float e = 0f; e < 0.35f; e += Time.deltaTime)
        {
            float off = Mathf.Sin(e * 60f) * 0.09f * (1f - e / 0.35f);
            a.transform.position = pa + new Vector3(off, 0f, 0f);
            b.transform.position = pb + new Vector3(-off, 0f, 0f);
            yield return null;
        }
        a.transform.position = pa; b.transform.position = pb;
        busy = false;
    }

    private IEnumerator Swap(CrowdPerson a, CrowdPerson b, int sa, int sb)
    {
        busy = true;
        Deselect();
        Sfx(sfxSwap);
        Vector3 pa = SlotPos(sa), pb = SlotPos(sb);
        occupant[sa] = b.who; occupant[sb] = a.who;
        for (float e = 0f; e < 0.4f; e += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, e / 0.4f);
            float hop = Mathf.Sin(k * Mathf.PI) * 0.25f;
            a.transform.position = Vector3.Lerp(pa, pb, k) + new Vector3(0f, hop, 0f);
            b.transform.position = Vector3.Lerp(pb, pa, k) + new Vector3(0f, hop, 0f);
            yield return null;
        }
        a.transform.position = pb; b.transform.position = pa;
        if (occupant[occupant.Length - 1] == Tall) { StartCoroutine(FinalRoutine()); yield break; }
        busy = false;
    }

    private Vector3 SlotPos(int s) { return slots[s].position; }

    // ===================================================================== KẾT: PHÁT SÚNG, VANCE TRÚNG ĐẠN
    private IEnumerator FinalRoutine()
    {
        busy = true;
        stage = Stage.Final;
        if (PlayerPrefs.GetInt("UnlockedLevel", 1) < 2) { PlayerPrefs.SetInt("UnlockedLevel", 2); PlayerPrefs.Save(); }
        yield return new WaitForSeconds(0.9f);

        // phát súng đúng lúc người cao vừa bước tới
        Sfx(sfxShot);
        AudioManager.DuckMusic(0.25f, 5f);                     // nhạc nền lặng xuống sau tiếng súng
        if (muzzleFlash != null)
        {
            muzzleFlash.gameObject.SetActive(true);
            muzzleFlash.transform.position = (muzzlePoint != null ? muzzlePoint.position : assassin.transform.position + Vector3.up) + new Vector3(0.15f * Facing, 0f, -0.5f);
        }
        SetWhite(0.65f);
        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
        for (float e = 0f; e < 0.3f; e += Time.deltaTime)
        {
            if (cam != null) cam.transform.position = camPos + (Vector3)(Random.insideUnitCircle * 0.12f);
            SetWhite(Mathf.Lerp(0.65f, 0f, e / 0.3f));
            yield return null;
        }
        if (cam != null) cam.transform.position = camPos;
        SetWhite(0f);
        if (muzzleFlash != null) muzzleFlash.gameObject.SetActive(false);
        if (car != null && car.gameObject.activeSelf && carExitPoint != null) StartCoroutine(CarDrive(car.position, carExitPoint.position, carExitSeconds));   // đoàn xe thái tử vẫn chạy tiếp, rời khỏi đoạn đường

        // Gregor Vance ngã xuống (ngã ra xa tên sát thủ)
        var vance = people[Tall];
        if (vance != null)
        {
            float dir = assassin != null && assassin.transform.position.x < vance.transform.position.x ? -1f : 1f;
            Quaternion q0 = vance.transform.rotation, q1 = Quaternion.Euler(0f, 0f, 82f * dir);
            for (float e = 0f; e < 1.0f; e += Time.deltaTime)
            {
                float k = e / 1.0f;
                vance.transform.rotation = Quaternion.Slerp(q0, q1, k * k);
                yield return null;
            }
            vance.transform.rotation = q1;
        }
        yield return new WaitForSeconds(0.4f);

        Speak(Police, "Ngài Vance! Đại sứ Gregor Vance bị trúng đạn! Hãy bắt lấy kẻ cầm súng!", 4f);
        yield return new WaitForSeconds(0.8f);
        bool arrested = false;
        StartCoroutine(Safe(ArrestRoutine(() => arrested = true), () => arrested = true));
        for (float e = 0f; !arrested && e < 12f; e += Time.deltaTime) yield return null;
        yield return new WaitForSeconds(1.2f);
        Speak(Tall, "Nói với Richter... hòa bình... Không phải sự yếu hèn... Nếu tôi chết... con quái vật trong nó... sẽ nuốt chửng cả thế giới.", 9.5f);
        yield return new WaitForSeconds(10.5f);
        Say("Quá khứ đã bị thay đổi. Mình đang bị kéo về thực tại...", 4f);
        AudioManager.Play("m2_xuyen_thoi_gian|xuyen_thoi_gian|thanh_cong");      // tiếng bị kéo về thực tại (sang Màn 2)
        AudioManager.DuckMusic(0.2f, 4f);
        for (float e = 0f; e < 3.2f; e += Time.deltaTime)
        {
            SetWhite(Mathf.SmoothStep(0f, 1f, e / 3.2f));
            yield return null;
        }
        SetWhite(1f);
        yield return new WaitForSeconds(0.6f);
        if (GameManager.Instance != null) GameManager.Instance.LoadLevel(nextSceneName);
        else SceneManager.LoadScene(nextSceneName);
    }

    // ===================================================================== BẮT GIỮ: 2 CẢNH SÁT CHẠY TỚI KHỐNG CHẾ TÊN SÁT THỦ
    private IEnumerator ArrestRoutine(System.Action done)
    {
        if (copA == null || copB == null || assassin == null) { done(); yield break; }
        // điểm đứng cuối: bàn tay cảnh sát chạm đúng chỗ bị túm trên người hắn
        // hắn quay mặt sang phải: A đứng bên phải hắn quay mặt sang trái, B bên trái; hắn quay sang trái (faceLeft) thì ngược lại
        bool flipA = !faceLeft, flipB = faceLeft;
        Vector3 endA = StandFor(copAHand, flipA, assassinGripA);
        Vector3 endB = StandFor(copBHand, flipB, assassinGripB);

        bool aDone = false, bDone = false;
        StartCoroutine(CopRun(copB, copBStart, endB, copRunSeconds, flipB, () => bDone = true));
        yield return new WaitForSeconds(0.45f);
        StartCoroutine(CopRun(copA, copAStart, endA, copRunSeconds, flipA, () => aDone = true));
        while (!bDone) yield return null;

        // B túm được: hắn bị bẻ quặt tay ra sau, súng rơi xuống đất
        Sfx(sfxArrest);
        Vector3 gunFrom = muzzlePoint != null ? muzzlePoint.position : assassin.transform.position + Vector3.up * 3f;
        SetPose(poseArrested);
        StartCoroutine(Jolt(assassin.transform, new Vector3(0.18f * Facing, 0.05f, 0f), 0.25f));
        if (droppedGun != null)
        {
            droppedGun.gameObject.SetActive(true);
            droppedGun.localScale = Vector3.one * Mathf.Abs(assassin.transform.localScale.y);
            droppedGun.localScale = new Vector3(Facing * Mathf.Abs(droppedGun.localScale.x), droppedGun.localScale.y, 1f);
            Vector3 land = assassin.transform.position + new Vector3(1.1f * Facing * assassin.transform.localScale.y / 0.37f, -0.25f, -0.2f);
            StartCoroutine(FallTo(droppedGun, gunFrom + new Vector3(-0.9f * Facing, 0f, 0f), land, 0.45f, 0.18f));
        }
        Speak(7, "Đứng yên! Không được nhúc nhích!", 2.6f);
        while (!aDone) yield return null;
        StartCoroutine(Jolt(assassin.transform, new Vector3(-0.12f * Facing, 0f, 0f), 0.2f));
        yield return new WaitForSeconds(2.4f);
        Speak(0, "Buông tôi ra!", 2.2f);
        yield return new WaitForSeconds(2.0f);
        done();
    }

    /// <summary>Tìm chỗ đứng (chân) của cảnh sát sao cho bàn tay (hand, đã nhân tỉ lệ phối cảnh tại chỗ đứng) chạm đúng target.</summary>
    private Vector3 StandFor(Transform hand, bool flip, Transform target)
    {
        if (hand == null || target == null) return assassin.transform.position + new Vector3(flip ? 1.5f : -1.5f, 0f, 0f);
        Vector3 local = hand.localPosition;
        if (flip) local.x = -local.x;
        Vector3 t = target.position;
        Vector3 p = new Vector3(t.x, t.y - 3f, 0f);
        for (int i = 0; i < 6; i++)                                  // tỉ lệ phụ thuộc y của chân: lặp vài lần là hội tụ
        {
            float s = CopScaleAt(p.y);
            p = new Vector3(t.x - local.x * s, t.y - local.y * s, 0f);
        }
        return p;
    }

    /// <summary>Cảnh sát chạy (nhún + nghiêng qua lại) từ ngoài màn hình tới chỗ đứng, tới nơi thì quay mặt (nếu cần) và vươn tay túm.</summary>
    private IEnumerator CopRun(SpriteRenderer cop, Transform start, Vector3 end, float seconds, bool faceLeftAtEnd, System.Action arrived)
    {
        Vector3 from = start != null ? start.position : end + new Vector3(-16f, 0f, 0f);
        end.z = cop.transform.position.z;
        from.z = end.z;
        cop.gameObject.SetActive(true);
        cop.sprite = copRun;
        cop.flipX = end.x < from.x;                                  // ảnh gốc quay mặt sang PHẢI
        for (float e = 0f; e < seconds; e += Time.deltaTime)
        {
            float k = e / seconds;
            float kk = 1f - (1f - k) * (1f - k);                     // chạy nhanh rồi chậm lại khi tới nơi
            float bob = Mathf.Abs(Mathf.Sin(e * 14f)) * 0.14f * (1f - k * 0.5f);
            cop.transform.position = Vector3.Lerp(from, end, kk) + new Vector3(0f, bob, 0f);
            cop.transform.localScale = Vector3.one * CopScaleAt(cop.transform.position.y);
            cop.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(e * 14f) * 3.5f * (cop.flipX ? 1f : -1f));
            yield return null;
        }
        cop.transform.position = end;
        cop.transform.rotation = Quaternion.identity;
        cop.flipX = faceLeftAtEnd;
        cop.sprite = copGrab;
        cop.transform.localScale = Vector3.one * CopScaleAt(end.y);
        arrived();
    }

    private IEnumerator Jolt(Transform t, Vector3 offset, float seconds)
    {
        Vector3 p0 = t.position;
        for (float e = 0f; e < seconds; e += Time.deltaTime)
        {
            t.position = p0 + offset * Mathf.Sin(e / seconds * Mathf.PI);
            yield return null;
        }
        t.position = p0;
    }

    private void SetWhite(float a)
    {
        if (whiteOverlay != null) whiteOverlay.color = new Color(1f, 1f, 1f, a);
    }
}
