using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu chính (scene MainMenu): Tiếp tục / Chọn màn / Cài đặt / Thoát. Toàn bộ giao diện dựng bằng code lúc chạy.
/// Ảnh nền: Resources/Menu/menu_nen.png; ảnh nhỏ các màn: Resources/Menu/thumb_1..4.png (thiếu ảnh thì thẻ chỉ có nền tối).
/// Tiến độ: SaveManager (màn + phase lần cuối) và PlayerPrefs "UnlockedLevel" (màn cao nhất đã mở khóa, do GameManager ghi).
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private static readonly string[] LevelScenes = { "Man_1_Chem", "Man_2", "Man_3", "Man_4", "Man_5" };
    private static readonly string[] LevelSubtitles = { "Sarajevo, 1914", "Boong-ke, 1918", "Nghịch lý quyền lực", "Phòng thí nghiệm", "Sắp ra mắt" };
    private const string PrefUnlockAll = "menu_unlock_all";
    private const int ComingSoonLevel = 5;                          // Màn 5 chưa có nội dung

    private Canvas canvas;
    private GameObject mainView, levelsView, settingsView;
    private Button continueBtn;
    private TextMeshProUGUI continueInfo;
    private Button unlockBtn, clearBtn;
    private bool clearArmed;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        canvas = MenuUi.MakeCanvas("MenuCanvas", 0);
        canvas.transform.SetParent(transform, false);
        BuildBackground();
        BuildTitle();
        BuildMain();
        BuildLevels();
        BuildSettings();
        Show(mainView);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && mainView != null && !mainView.activeSelf) Show(mainView);
    }

    private void Show(GameObject view)
    {
        mainView.SetActive(view == mainView);
        levelsView.SetActive(view == levelsView);
        settingsView.SetActive(view == settingsView);
        if (view == mainView) RefreshContinue();
        if (view == levelsView) RefreshLevels();
        if (view == settingsView) { clearArmed = false; RefreshSettingsButtons(); }
    }

    // ---------------------------------------------------------------- nền + tên game
    private void BuildBackground()
    {
        var bgGo = MenuUi.New("Background", canvas.transform);
        MenuUi.Stretch((RectTransform)bgGo.transform);
        var tex = Resources.Load<Texture2D>("Menu/menu_nen");
        if (tex != null)
        {
            var raw = bgGo.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            var fit = bgGo.AddComponent<AspectRatioFitter>();       // phủ kín màn hình, không méo (cắt phần thừa)
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)tex.width / tex.height;
        }
        else
        {
            var img = bgGo.AddComponent<Image>();
            img.color = new Color(0.05f, 0.05f, 0.07f, 1f); img.raycastTarget = false;
        }
        var shade = MenuUi.Box(canvas.transform, "Shade", new Color(0f, 0f, 0f, 0.28f));
        MenuUi.Stretch(shade.rectTransform);
    }

    private void BuildTitle()
    {
        var t = MenuUi.Text(canvas.transform, "GameTitle", "CHRONOS COLLAPSE", 118f, MenuUi.Paper);
        t.fontStyle = FontStyles.Bold; t.characterSpacing = 10f;
        MenuUi.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(1500f, 160f), new Vector2(0f, -150f));
        var line = MenuUi.Box(canvas.transform, "TitleLine", new Color(MenuUi.Gold.r, MenuUi.Gold.g, MenuUi.Gold.b, 0.8f));
        MenuUi.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(700f, 3f), new Vector2(0f, -240f));
    }

    // ---------------------------------------------------------------- màn hình chính
    private void BuildMain()
    {
        mainView = MenuUi.New("MainView", canvas.transform);
        MenuUi.Stretch((RectTransform)mainView.transform);
        Vector2 size = new Vector2(560f, 100f);
        continueBtn = AddButton(mainView.transform, "Tiếp tục", size, new Vector2(0f, -40f), OnContinue);
        continueInfo = MenuUi.Text(mainView.transform, "ContinueInfo", "", 30f, new Color(MenuUi.Paper.r, MenuUi.Paper.g, MenuUi.Paper.b, 0.8f));
        MenuUi.Place(continueInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(700f, 40f), new Vector2(0f, -112f));
        AddButton(mainView.transform, "Chọn màn", size, new Vector2(0f, -200f), delegate { Show(levelsView); });
        AddButton(mainView.transform, "Cài đặt", size, new Vector2(0f, -320f), delegate { Show(settingsView); });
        AddButton(mainView.transform, "Thoát", size, new Vector2(0f, -440f), MenuUi.QuitGame);
    }

    private Button AddButton(Transform parent, string label, Vector2 size, Vector2 pos, System.Action onClick)
    {
        var b = MenuUi.MakeButton(parent, label, size, onClick, 46f);
        MenuUi.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), size, pos);
        return b;
    }

    private void RefreshContinue()
    {
        bool has = SaveManager.HasSave && Application.CanStreamedLevelBeLoaded(SaveManager.SavedScene);
        continueBtn.interactable = has;
        if (!has) { continueInfo.text = "Chưa có dữ liệu lưu"; return; }
        string phase = SaveManager.SavedPhase > 1 ? ", giai đoạn " + SaveManager.SavedPhase : "";
        continueInfo.text = "Màn " + SaveManager.LevelOf(SaveManager.SavedScene) + phase;
    }

    private void OnContinue() { SaveManager.Resume(); }

    // ---------------------------------------------------------------- chọn màn
    private struct Card { public Button btn; public GameObject dim, lockIcon; public TextMeshProUGUI status; }
    private readonly Card[] cards = new Card[5];

    private void BuildLevels()
    {
        levelsView = MenuUi.New("LevelsView", canvas.transform);
        MenuUi.Stretch((RectTransform)levelsView.transform);
        var dim = MenuUi.Box(levelsView.transform, "Dim", new Color(0f, 0f, 0f, 0.55f), true);
        MenuUi.Stretch(dim.rectTransform);
        var head = MenuUi.Text(levelsView.transform, "Head", "CHỌN MÀN", 70f, MenuUi.Gold);
        MenuUi.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(900f, 100f), new Vector2(0f, -330f));

        float w = 330f, h = 470f, gap = 38f;
        float x0 = -(5 * w + 4 * gap) * 0.5f + w * 0.5f;
        for (int i = 0; i < 5; i++)
        {
            int idx = i;
            var card = MenuUi.Box(levelsView.transform, "Card" + (i + 1), MenuUi.Ink, true);
            MenuUi.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(w, h), new Vector2(x0 + i * (w + gap), -60f));
            var ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(MenuUi.Gold.r, MenuUi.Gold.g, MenuUi.Gold.b, 0.55f); ol.effectDistance = new Vector2(2f, -2f);
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            var cb = btn.colors; cb.highlightedColor = new Color(1.9f, 1.55f, 1.0f, 1f); cb.pressedColor = new Color(1.3f, 1f, 0.65f, 1f);
            cb.disabledColor = Color.white; cb.fadeDuration = 0.08f; btn.colors = cb;
            btn.onClick.AddListener(delegate { OnLevel(idx); });

            var tex = Resources.Load<Texture2D>("Menu/thumb_" + (i + 1));
            var thumbGo = MenuUi.New("Thumb", card.transform);
            MenuUi.Place((RectTransform)thumbGo.transform, new Vector2(0.5f, 1f), new Vector2(w - 24f, (w - 24f) * 9f / 16f), new Vector2(0f, -12f - (w - 24f) * 9f / 32f));
            if (tex != null) { var raw = thumbGo.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false; }
            else { var f = thumbGo.AddComponent<Image>(); f.color = new Color(0.12f, 0.11f, 0.1f, 1f); f.raycastTarget = false; }

            var title = MenuUi.Text(card.transform, "Title", "MÀN " + (i + 1), 52f, MenuUi.Paper);
            MenuUi.Place(title.rectTransform, new Vector2(0.5f, 0f), new Vector2(w - 20f, 70f), new Vector2(0f, 175f));
            title.fontStyle = FontStyles.Bold;
            var sub = MenuUi.Text(card.transform, "Sub", LevelSubtitles[i], 30f, new Color(MenuUi.Paper.r, MenuUi.Paper.g, MenuUi.Paper.b, 0.8f));
            MenuUi.Place(sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(w - 20f, 44f), new Vector2(0f, 120f));
            var status = MenuUi.Text(card.transform, "Status", "", 28f, MenuUi.Gold);
            MenuUi.Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(w - 20f, 44f), new Vector2(0f, 60f));

            // lớp tối + ổ khóa (vẽ bằng hình) cho màn chưa mở
            var shade = MenuUi.Box(card.transform, "Locked", new Color(0f, 0f, 0f, 0.62f));
            MenuUi.Place(shade.rectTransform, new Vector2(0.5f, 1f), new Vector2(w - 24f, (w - 24f) * 9f / 16f), new Vector2(0f, -12f - (w - 24f) * 9f / 32f));
            var lockGo = BuildLock(shade.transform);
            cards[i] = new Card { btn = btn, dim = shade.gameObject, lockIcon = lockGo, status = status };
        }

        var back = AddButton(levelsView.transform, "Quay lại", new Vector2(420f, 90f), new Vector2(0f, -400f), delegate { Show(mainView); });
        back.transform.SetAsLastSibling();
    }

    private GameObject BuildLock(Transform parent)
    {
        var root = MenuUi.New("Lock", parent);
        MenuUi.Place((RectTransform)root.transform, new Vector2(0.5f, 0.5f), new Vector2(80f, 100f), Vector2.zero);
        var col = new Color(0.85f, 0.8f, 0.7f, 1f);
        var shackle = MenuUi.Box(root.transform, "Shackle", col);       // quai khóa: khung chữ nhật rỗng (hai thanh đứng + thanh ngang)
        MenuUi.Place(shackle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(44f, 12f), new Vector2(0f, 38f));
        var l = MenuUi.Box(root.transform, "ShackleL", col);
        MenuUi.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12f, 36f), new Vector2(-16f, 22f));
        var r = MenuUi.Box(root.transform, "ShackleR", col);
        MenuUi.Place(r.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12f, 36f), new Vector2(16f, 22f));
        var body = MenuUi.Box(root.transform, "Body", col);
        MenuUi.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(76f, 54f), new Vector2(0f, -18f));
        var hole = MenuUi.Box(root.transform, "Hole", new Color(0.1f, 0.09f, 0.08f, 1f));
        MenuUi.Place(hole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12f, 22f), new Vector2(0f, -18f));
        return root;
    }

    private bool UnlockAll { get { return PlayerPrefs.GetInt(PrefUnlockAll, 0) == 1; } }
    private static int Unlocked { get { return PlayerPrefs.GetInt("UnlockedLevel", 1); } }

    private void RefreshLevels()
    {
        for (int i = 0; i < 5; i++)
        {
            int n = i + 1;
            bool soon = n == ComingSoonLevel;
            bool open = !soon && (UnlockAll || n <= Unlocked) && Application.CanStreamedLevelBeLoaded(LevelScenes[i]);
            cards[i].btn.interactable = open;
            cards[i].dim.SetActive(!open);
            cards[i].lockIcon.SetActive(!soon);
            cards[i].status.text = soon ? "" : (!open ? "Chưa mở khóa" : (n < Unlocked ? "Đã hoàn thành" : "Đang chơi"));
        }
    }

    private void OnLevel(int index)
    {
        if (!cards[index].btn.interactable) return;
        SaveManager.StartScene(LevelScenes[index]);
    }

    // ---------------------------------------------------------------- cài đặt
    private void BuildSettings()
    {
        settingsView = MenuUi.New("SettingsView", canvas.transform);
        MenuUi.Stretch((RectTransform)settingsView.transform);
        var dim = MenuUi.Box(settingsView.transform, "Dim", new Color(0f, 0f, 0f, 0.6f), true);
        MenuUi.Stretch(dim.rectTransform);
        var card = MenuUi.Box(settingsView.transform, "Card", new Color(0.07f, 0.06f, 0.05f, 0.96f), true);
        MenuUi.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(980f, 780f), new Vector2(0f, -70f));
        var ol = card.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(MenuUi.Gold.r, MenuUi.Gold.g, MenuUi.Gold.b, 0.7f); ol.effectDistance = new Vector2(3f, -3f);
        var title = MenuUi.Text(card.transform, "Title", "CÀI ĐẶT", 70f, MenuUi.Gold);
        MenuUi.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(800f, 100f), new Vector2(0f, -75f));
        var vol = MenuUi.BuildVolumeBlock(card.transform);
        MenuUi.Place((RectTransform)vol.transform, new Vector2(0.5f, 0.5f), new Vector2(760f, 250f), new Vector2(0f, 150f));

        unlockBtn = AddButton(card.transform, "", new Vector2(760f, 84f), new Vector2(0f, -40f), delegate
        {
            PlayerPrefs.SetInt(PrefUnlockAll, UnlockAll ? 0 : 1); PlayerPrefs.Save(); RefreshSettingsButtons();
        });
        clearBtn = AddButton(card.transform, "", new Vector2(760f, 84f), new Vector2(0f, -150f), delegate
        {
            if (!clearArmed) { clearArmed = true; RefreshSettingsButtons(); return; }
            SaveManager.Clear(); PlayerPrefs.SetInt("UnlockedLevel", 1); PlayerPrefs.Save();
            clearArmed = false; RefreshSettingsButtons();
        });
        var back = AddButton(card.transform, "Quay lại", new Vector2(420f, 90f), new Vector2(0f, -270f), delegate { PlayerPrefs.Save(); Show(mainView); });
        back.transform.SetAsLastSibling();
    }

    private void RefreshSettingsButtons()
    {
        MenuUi.SetLabel(unlockBtn, UnlockAll ? "Chế độ thử (mở mọi màn): BẬT" : "Chế độ thử (mở mọi màn): TẮT");
        MenuUi.SetLabel(clearBtn, clearArmed ? "Bấm lần nữa để xóa tiến độ" : "Xóa tiến độ đã lưu");
        foreach (var t in unlockBtn.GetComponentsInChildren<TextMeshProUGUI>()) t.fontSize = 34f;
        foreach (var t in clearBtn.GetComponentsInChildren<TextMeshProUGUI>()) t.fontSize = 34f;
    }
}
