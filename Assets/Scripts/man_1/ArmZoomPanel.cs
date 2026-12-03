using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel zoom cánh tay (câu đố hiến máu). Không có chữ.
///   - Cầm dao mổ, bấm vào mạch máu -> mạch máu bị rạch, máu chảy dọc mạch và nhỏ xuống mặt bàn thành vũng.
///   - Cầm lọ rỗng, bấm vào máu -> hứng máu: lọ rỗng đổi thành lọ máu (ID binh_mau), panel tự đóng.
/// </summary>
public class ArmZoomPanel : MonoBehaviour
{
    public LeftRoomManager manager;

    [Header("Mạch máu")]
    [Tooltip("Vùng bấm đúng hình mạch máu (Image trong suốt có sprite mạch máu)")]
    public Button veinButton;
    [Tooltip("Lớp máu đỏ cùng hình mạch máu, Image kiểu Filled (Vertical, Origin Top)")]
    public Image bloodFill;

    [Header("Máu nhỏ xuống bàn")]
    public RectTransform dripStart;
    public RectTransform dripEnd;
    public Image pool;
    [Tooltip("Vùng bấm quanh vũng máu để hứng bằng lọ rỗng")]
    public Button poolButton;
    public Image dropTemplate;
    public Color bloodColor = new Color(0.72f, 0.09f, 0.11f, 1f);

    [Header("Vật phẩm")]
    public string scalpelID = "dao_mo";
    public string flaskID = "binh_rong";
    public string bloodFlaskID = "binh_mau";
    public Sprite bloodFlaskSprite;
    public float closeDelay = 0.9f;

    [Header("Âm thanh (bỏ trống)")]
    public AudioSource sfxSource;
    public AudioClip sfxCut;
    public AudioClip sfxFill;

    public bool Cut { get; private set; }
    public bool Collected { get; private set; }
    private bool cutInProgress;

    private void Awake()
    {
        if (veinButton != null) veinButton.onClick.AddListener(OnVein);
        if (poolButton != null) poolButton.onClick.AddListener(OnPool);
        if (dropTemplate != null) dropTemplate.gameObject.SetActive(false);
        ShowState();
    }

    public void Open()
    {
        OpenZoomView.BringToFrontBelowInventory(transform);       // trên các panel khác, dưới túi đồ
        gameObject.SetActive(true);
    }
    public void Close() { gameObject.SetActive(false); }

    private void OnEnable()
    {
        if (cutInProgress) { cutInProgress = false; Cut = true; }      // bị tắt giữa lúc đang rạch: coi như đã rạch xong
        ShowState();
        if (Cut && !Collected) StartCoroutine(Drips());
    }

    private void ShowState()
    {
        if (bloodFill != null) bloodFill.fillAmount = Cut ? 1f : 0f;
        if (pool != null) { Color c = pool.color; c.a = Cut ? 1f : 0f; pool.color = c; pool.rectTransform.localScale = Vector3.one; }
        if (poolButton != null) poolButton.gameObject.SetActive(Cut && !Collected);
        if (veinButton != null) veinButton.gameObject.SetActive(!Cut);
    }

    private static bool Holding(string id)
    {
        var inv = InventoryManager.Instance;
        return inv != null && inv.IsHoldingItem(id);
    }

    // =========================================================== RẠCH MẠCH MÁU
    private void OnVein()
    {
        if (Cut || cutInProgress || !Holding(scalpelID)) return;
        StartCoroutine(CutRoutine());
    }

    private IEnumerator CutRoutine()
    {
        cutInProgress = true;
        Play(sfxCut);
        if (bloodFill != null)
        {
            bloodFill.color = bloodColor;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                bloodFill.fillAmount = Mathf.SmoothStep(0f, 1f, t / 1.6f);        // máu trào dọc mạch từ trên xuống
                yield return null;
            }
            bloodFill.fillAmount = 1f;
        }
        cutInProgress = false;
        Cut = true;
        if (veinButton != null) veinButton.gameObject.SetActive(false);
        if (poolButton != null) poolButton.gameObject.SetActive(true);
        StartCoroutine(Drips());
        if (pool != null)
        {
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.4f);
                Color c = pool.color; c.a = k; pool.color = c;
                pool.rectTransform.localScale = new Vector3(0.4f + 0.6f * k, 0.4f + 0.6f * k, 1f);
                yield return null;
            }
        }
    }

    private IEnumerator Drips()
    {
        while (Cut && !Collected && dropTemplate != null && dripStart != null && dripEnd != null)
        {
            var drop = Instantiate(dropTemplate, dropTemplate.transform.parent);
            drop.gameObject.SetActive(true);
            drop.raycastTarget = false;
            drop.color = bloodColor;
            var rt = drop.rectTransform;
            rt.anchoredPosition = dripStart.anchoredPosition;
            StartCoroutine(DropFall(rt, 0.55f));
            yield return new WaitForSeconds(0.42f);
        }
    }

    private IEnumerator DropFall(RectTransform rt, float duration)
    {
        Vector2 a = dripStart.anchoredPosition, b = dripEnd.anchoredPosition;
        for (float t = 0f; t < duration && rt != null; t += Time.deltaTime)
        {
            float k = t / duration;
            rt.anchoredPosition = Vector2.Lerp(a, b, k * k);
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
    }

    // =========================================================== HỨNG MÁU
    private void OnPool()
    {
        if (!Cut || Collected || !Holding(flaskID)) return;
        var inv = InventoryManager.Instance;
        inv.ConsumeSelectedItem();
        inv.AddItem(bloodFlaskSprite, bloodFlaskID);
        Collected = true;
        if (manager != null) manager.OnBloodCollected();          // có lọ máu rồi: cánh tay giơ lên biến mất hẳn
        Play(sfxFill);
        if (poolButton != null) poolButton.gameObject.SetActive(false);
        StartCoroutine(CloseSoon());
    }

    private IEnumerator CloseSoon()
    {
        yield return new WaitForSeconds(closeDelay);
        Close();
    }

    private void Play(AudioClip clip)
    {
        AudioManager.Play(clip);
    }
}
