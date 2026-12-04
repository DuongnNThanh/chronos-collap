using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu tạm dừng cho mọi màn (Man_*): phím Esc hoặc nút "II" ở góc trên-trái. Tự tạo lúc chạy, không cần gắn vào scene hay prefab.
/// Mở ra thì game dừng (Time.timeScale = 0). Có: Tiếp tục, Cài đặt (âm lượng), Lưu và về menu, Thoát game.
/// Tiến độ đã tự lưu bằng SaveManager (vào màn / mốc phase), nên "Lưu và về menu" chỉ cần chuyển scene.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    private static PauseMenu instance;

    private Canvas canvas;
    private GameObject pauseButton, panel, mainView, settingsView;
    private bool paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PauseMenu>();
    }

    private void Awake()
    {
        canvas = MenuUi.MakeCanvas("PauseCanvas", 32000);
        canvas.transform.SetParent(transform, false);
        Build();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Refresh(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (paused) Time.timeScale = 1f;
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        Close();
        Refresh(scene.name);
    }

    private void Refresh(string sceneName)
    {
        if (pauseButton != null) pauseButton.SetActive(SaveManager.IsGameScene(sceneName));
    }

    private void Update()
    {
        if (!SaveManager.IsGameScene(SceneManager.GetActiveScene().name)) return;
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (!paused) Open();
            else if (settingsView.activeSelf) ShowMain();
            else Close();
        }
    }

    // ---------------------------------------------------------------- dựng giao diện
    private void Build()
    {
        // nút tạm dừng: hai vạch đứng, góc trên-phải ngay bên trái thanh túi đồ (rộng 200) - khác chỗ nút X thoát panel (góc trên-trái panel)
        var pb = MenuUi.MakeButton(canvas.transform, "", new Vector2(64f, 64f), Open, 30f);
        MenuUi.Place((RectTransform)pb.transform, new Vector2(1f, 1f), new Vector2(64f, 64f), new Vector2(-262f, -46f));
        for (int i = 0; i < 2; i++)
        {
            var bar = MenuUi.Box(pb.transform, "Bar" + i, MenuUi.Paper);
            MenuUi.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(9f, 30f), new Vector2(i == 0 ? -10f : 10f, 0f));
        }
        pauseButton = pb.gameObject;

        // lớp phủ tối + thẻ giữa màn hình
        var dim = MenuUi.Box(canvas.transform, "Dim", new Color(0f, 0f, 0f, 0.62f), true);
        MenuUi.Stretch(dim.rectTransform);
        panel = dim.gameObject;

        // Ảnh nền của menu chính phía sau thẻ (phủ kín, không méo), phủ thêm lớp tối để thẻ nổi rõ
        var bgTex = Resources.Load<Texture2D>("Menu/menu_nen");
        if (bgTex != null)
        {
            var bgGo = MenuUi.New("MenuBackground", panel.transform);
            MenuUi.Stretch((RectTransform)bgGo.transform);
            var raw = bgGo.AddComponent<RawImage>();
            raw.texture = bgTex; raw.raycastTarget = false;
            var fit = bgGo.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)bgTex.width / bgTex.height;
            var shade = MenuUi.Box(panel.transform, "MenuShade", new Color(0f, 0f, 0f, 0.4f));
            MenuUi.Stretch(shade.rectTransform);
        }

        var card =MenuUi.Box(panel.transform, "Card", new Color(0.07f, 0.06f, 0.05f, 0.96f), true);
        MenuUi.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(860f, 720f), Vector2.zero);
        var ol = card.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(MenuUi.Gold.r, MenuUi.Gold.g, MenuUi.Gold.b, 0.7f); ol.effectDistance = new Vector2(3f, -3f);
        var title = MenuUi.Text(card.transform, "Title", "TẠM DỪNG", 76f, MenuUi.Gold);
        MenuUi.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(800f, 110f), new Vector2(0f, -85f));

        mainView = MenuUi.New("Main", card.transform);
        MenuUi.Stretch((RectTransform)mainView.transform);
        AddMainButton("Tiếp tục", 120f, Close);
        AddMainButton("Cài đặt", 0f, ShowSettings);
        AddMainButton("Lưu và về menu", -120f, SaveAndMenu);
        AddMainButton("Thoát game", -240f, MenuUi.QuitGame);

        settingsView = MenuUi.New("Settings", card.transform);
        MenuUi.Stretch((RectTransform)settingsView.transform);
        var vol = MenuUi.BuildVolumeBlock(settingsView.transform);
        MenuUi.Place((RectTransform)vol.transform, new Vector2(0.5f, 0.5f), new Vector2(760f, 250f), new Vector2(0f, 60f));
        var back = MenuUi.MakeButton(settingsView.transform, "Quay lại", new Vector2(420f, 90f), ShowMain, 42f);
        MenuUi.Place((RectTransform)back.transform, new Vector2(0.5f, 0.5f), new Vector2(420f, 90f), new Vector2(0f, -190f));

        panel.SetActive(false);
    }

    private void AddMainButton(string label, float y, System.Action onClick)
    {
        var b = MenuUi.MakeButton(mainView.transform, label, new Vector2(520f, 92f), onClick, 44f);
        MenuUi.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(520f, 92f), new Vector2(0f, y - 20f));
    }

    // ---------------------------------------------------------------- hành động
    private void ShowMain() { mainView.SetActive(true); settingsView.SetActive(false); }
    private void ShowSettings() { mainView.SetActive(false); settingsView.SetActive(true); }

    private void Open()
    {
        if (paused) return;
        paused = true;
        Time.timeScale = 0f;
        ShowMain();
        panel.SetActive(true);
    }

    private void Close()
    {
        if (!paused && !panel.activeSelf) return;
        paused = false;
        Time.timeScale = 1f;
        panel.SetActive(false);
    }

    private void SaveAndMenu()
    {
        PlayerPrefs.Save();
        Time.timeScale = 1f;
        paused = false;
        panel.SetActive(false);
        if (Application.CanStreamedLevelBeLoaded(SaveManager.MenuScene)) SceneManager.LoadScene(SaveManager.MenuScene);
        else Debug.LogWarning("[PauseMenu] Chưa có scene MainMenu trong Build Settings (chạy Chronos > Menu > Build Main Menu).");
    }
}
