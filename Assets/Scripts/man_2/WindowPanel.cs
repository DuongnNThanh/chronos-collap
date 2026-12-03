using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel phóng to cửa sổ nứt (Phase 1, câu đố 1). Khí vàng lọt qua vết nứt cho tới khi người chơi cầm BÔNG bấm vào vết nứt.
/// Nền panel (ảnh cua_so_nut) do builder gán vào Image của chính panel.</summary>
public class WindowPanel : MonoBehaviour
{
    public Man2Manager manager;
    public Sprite gasSprite;                  // khi_vang
    public Sprite cottonSprite;               // bong
    public Vector2 crackPx = new Vector2(1110f, 760f);
    public Vector2 crackBoxPx = new Vector2(360f, 920f);

    private bool built;
    private Image gas, plug;

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
        Refresh();
    }

    private void Build()
    {
        if (built) return;
        built = true;
        gas = Man2Ui.Img(transform, "Gas", gasSprite, new Color(1f, 1f, 1f, 0f), false);
        Man2Ui.Stretch(gas.rectTransform);
        gas.preserveAspect = false;

        var crack = Man2Ui.Img(transform, "CrackZone", null, new Color(1f, 1f, 1f, 0.004f), true);
        Man2Ui.PlacePoint(crack.rectTransform, crackPx, crackBoxPx);
        Man2Ui.MakeClickable(crack.gameObject, delegate { if (manager != null) manager.OnWindowCrackClicked(); });
        var glow = crack.gameObject.AddComponent<ItemHoverGlow>();
        glow.glowColor = new Color(1f, 1f, 1f, 0.12f);

        plug = Man2Ui.Img(transform, "CottonPlug", cottonSprite, Color.white, false);
        Man2Ui.PlacePoint(plug.rectTransform, crackPx, new Vector2(300f, 240f));
        plug.gameObject.SetActive(false);
        Man2Ui.KeepCloseOnTop(transform);
    }

    private void OnEnable() { if (built) Refresh(); }

    /// <summary>Gọi khi bông vừa được nhét vào vết nứt.</summary>
    public void ShowPlug()
    {
        Build();
        if (plug != null) plug.gameObject.SetActive(true);
    }

    private void Refresh()
    {
        if (plug != null) plug.gameObject.SetActive(manager != null && manager.WindowPlugged);
    }

    private void Update()
    {
        if (gas == null || manager == null) return;
        float target = manager.GasActive ? 0.6f + 0.15f * Mathf.Sin(Time.time * 2.2f) : 0f;
        Color c = gas.color;
        c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 0.35f);
        gas.color = c;
    }
}
