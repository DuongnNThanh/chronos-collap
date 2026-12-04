#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: Chronos > Man 1 > Build Phong Phai (Pha che HNO3)
/// Dựng phòng bên phải + các panel của câu đố pha chế HNO3 trong scene đang mở, gắn script và tham chiếu.
/// Chạy lại được nhiều lần (xóa bản cũ rồi dựng lại).
/// </summary>
public static class BuildChemistryRoom
{
    private const string SpriteDir = "Assets/Sprites/man_1/";

    private static readonly string[] SpriteNames =
    {
        "phong_phai_bg", "chem_ban_props", "chem_zoom_bg", "chem_reward_bg",
        "flask_1_yellow", "flask_1_clear", "flask_1_brown", "flask_2_purple", "flask_2_white", "flask_3_water", "flask_3_hno3",
        "chem_burner", "chem_flame", "chem_flame_0", "chem_flame_1", "chem_flame_2", "chem_gas_puff", "chem_fx_drop", "chem_fx_bubble", "chem_tray", "chem_dan_phao", "chem_dan_phao_left", "chem_dan_phao_right",
        "chem_recipe_note", "chem_recipe_icon", "chem_book_note",
        "item_lo_thuy_tinh", "item_to_giay", "item_manh_dan_vo",
        // phòng phải mới + đố 3 (Kỷ vật của con gái)
        "man_phai_3", "man_phai_3_clean", "man_phai_3_tranh", "man_phai_ban", "item_lo_sap", "item_lo_sap_mem", "item_lo_sap_mo", "item_lo_rong", "item_lo_sap_nguoc", "item_lo_sap_mem_nguoc", "item_lo_sap_mo_nguoc", "item_lo_rong_nguoc", "item_cai_toc", "item_don_thuoc",
        "fever_thermo_back", "fever_thermo_mercury", "fever_valve", "fever_btn_up", "fever_btn_down", "fever_lamp_on", "fever_lamp_off",
    };

    private static readonly string[] PanelNames =
    {
        "ChemistryZoom_Panel", "RecipeNote_Panel", "BookNote_Panel", "ChemReward_Panel", "PaperZoom_Panel",
        "FeverPuzzle_Panel", "FeverReward_Panel", "PrescriptionZoom_Panel",
    };

    [MenuItem("Chronos/Man 1/Build Phong Phai (Pha che HNO3)")]
    public static void Build()
    {
        ImportSprites();

        GameObject roomRight = FindInScene("room_right");
        Canvas canvas = FindCanvas();
        if (roomRight == null || canvas == null)
        {
            string msg = "Không tìm thấy 'room_right' hoặc Canvas trong scene hiện tại. Hãy mở scene Man_1 (có prefab core_system) rồi chạy lại.";
            if (Application.isBatchMode) Debug.LogError("[BuildChemistryRoom] " + msg);
            else EditorUtility.DisplayDialog("Thiếu đối tượng", msg, "OK");
            return;
        }

        // ---------- dọn bản cũ ----------
        foreach (string n in PanelNames) DestroyAll(n);
        DestroyAll("phong_phai_bg");

        // ---------- panels UI ----------
        Transform cv = canvas.transform;
        GameObject recipePanel = BuildNotePanel(cv, "RecipeNote_Panel", "chem_recipe_note", new Vector2(1100, 800));
        GameObject bookPanel = BuildNotePanel(cv, "BookNote_Panel", "chem_book_note", new Vector2(1500, 970));
        GameObject paperPanel = BuildNotePanel(cv, "PaperZoom_Panel", "item_to_giay", new Vector2(760, 1000));
        GameObject rewardPanel = BuildRewardPanel(cv, paperPanel);
        GameObject prescriptionPanel = BuildNotePanel(cv, "PrescriptionZoom_Panel", "item_don_thuoc", new Vector2(760, 1000));   // chỉ để đọc
        GameObject feverPanel = BuildFeverPanel(cv, prescriptionPanel);
        GameObject zoomPanel = BuildZoomPanel(cv, recipePanel, rewardPanel, feverPanel);

        // thứ tự: nằm dưới thanh túi đồ ("inventory bar"), panel phóng to giấy nằm trên cùng
        GameObject bar = FindInScene("inventory bar");
        int idx = bar != null ? bar.transform.GetSiblingIndex() : cv.childCount;
        var ordered = new[] { zoomPanel, recipePanel, bookPanel, rewardPanel, feverPanel, paperPanel, prescriptionPanel };
        foreach (GameObject p in ordered) p.transform.SetSiblingIndex(idx++);

        foreach (GameObject p in ordered) p.SetActive(false);

        // ---------- phòng phải (world) ----------
        BuildRoomRight(roomRight.transform, zoomPanel);

        // ---------- sách ở phòng giữa -> mở ghi chú ----------
        GameObject book = FindInScene("cuon_sach_0");
        if (book != null)
        {
            if (book.GetComponent<Collider2D>() == null) book.AddComponent<PolygonCollider2D>();
            var open = book.GetComponent<OpenZoomView>();
            if (open == null) open = book.AddComponent<OpenZoomView>();
            open.zoomPanel = bookPanel;
            if (book.GetComponent<ItemHoverGlow>() == null) book.AddComponent<ItemHoverGlow>();
            EditorUtility.SetDirty(book);
        }
        else Debug.LogWarning("[BuildChemistryRoom] Không thấy 'cuon_sach_0' - hãy gán OpenZoomView cho cuốn sách thủ công (zoomPanel = BookNote_Panel).");

        EnsureHoverEverywhere();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[BuildChemistryRoom] Xong. Lưu scene (Ctrl+S) rồi Play thử.");
    }

    /// <summary>Chạy từ dòng lệnh: Unity -batchmode -executeMethod BuildChemistryRoom.BuildBatch [-sceneIn path] [-sceneOut path]</summary>
    public static void BuildBatch()
    {
        string sceneIn = "Assets/Scenes/Man_1.unity", sceneOut = null;
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-sceneIn") sceneIn = args[i + 1];
            if (args[i] == "-sceneOut") sceneOut = args[i + 1];
        }
        EditorSceneManager.OpenScene(sceneIn);
        Build();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), sceneOut ?? sceneIn);
        AssetDatabase.SaveAssets();
    }


    /// <summary>Mọi vật tương tác được (nhặt, mở zoom, kéo thả, bấm...) phải có ItemHoverGlow. Thêm vào nếu thiếu.</summary>
    private static void EnsureHoverEverywhere()
    {
        var scene = EditorSceneManager.GetActiveScene();
        int added = 0;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.scene != scene || EditorUtility.IsPersistent(go)) continue;
            if (go.name.EndsWith("_Glow") || go.name.EndsWith("_Panel")) continue;       // lớp sáng + panel phóng to toàn màn hình
            bool interactive = go.GetComponent<PickableItem>() != null || go.GetComponent<OpenZoomView>() != null
                || go.GetComponent<ChemFlask>() != null || go.GetComponent<ChemTray>() != null
                || go.GetComponent<FeverLampTrigger>() != null || go.GetComponent<FeverStepButton>() != null || go.GetComponent<FeverJarClick>() != null
                || go.GetComponent<WallPaintingPuzzle>() != null
                || go.GetComponent<NicheJar>() != null;
            if (!interactive || go.GetComponent<ItemHoverGlow>() != null) continue;
            if (go.GetComponent<Image>() == null && go.GetComponent<SpriteRenderer>() == null) continue;
            go.AddComponent<ItemHoverGlow>();
            EditorUtility.SetDirty(go);
            added++;
        }
        if (added > 0) Debug.Log("[BuildChemistryRoom] Đã thêm ItemHoverGlow cho " + added + " vật tương tác còn thiếu.");
    }

    // =====================================================================  ROOM
    // Nền phòng phải = man_phai_3_clean (= man_phai_3.png đã gỡ tranh + vẽ hốc, xem tools/make_painting_puzzle_assets.py).
    // Ảnh 2752x1536, tâm (1376,768) px, 100 px = 1 đơn vị world. Đổi toạ độ ảnh -> toạ độ local của object "phong_phai_bg".
    private static Vector3 PxToLocal(float x, float y) { return new Vector3((x - 1376f) / 100f, (768f - y) / 100f, 0f); }

    private static void BuildRoomRight(Transform roomRight, GameObject zoomPanel)
    {
        GameObject bg = new GameObject("phong_phai_bg");
        bg.transform.SetParent(roomRight, false);
        // Phóng nền lên cho cận hơn: camera ortho size 8 đặt ở gốc (nhìn 28.44 x 16 đơn vị), ảnh gốc 27.52 x 15.36.
        // Zoom 1.2 + dịch (-1.23, -0.386): góc tường sau nằm ở ~8% (trái) và ~84% (phải) bề ngang màn hình, chỉ còn một dải tường
        // bên trái và một dải tường bên phải (phần ngoài ~89.5% bị thanh túi đồ che). Đáy ảnh (v > 0.913) bị cắt bớt.
        bg.transform.localPosition = new Vector3(-1.23f, -0.386f, 0f);
        bg.transform.localScale = Vector3.one * 1.2f;
        var sr = bg.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("man_phai_3_clean");
        sr.sortingOrder = 0;

        // đèn cồn, khay, 3 bình đã ghép sẵn lên mặt bàn (tools/compose_right_room.py)
        GameObject props = new GameObject("chem_ban_props");
        props.transform.SetParent(bg.transform, false);
        var psr = props.AddComponent<SpriteRenderer>();
        psr.sprite = Spr("chem_ban_props");
        psr.sortingOrder = 1;
        // vùng bấm = cả mặt bàn (trong ảnh: x 819..1960, y 921..999)
        var box = props.AddComponent<BoxCollider2D>();
        box.offset = new Vector2(0.14f, -1.92f);
        box.size = new Vector2(11.5f, 0.9f);
        props.AddComponent<ItemHoverGlow>();
        props.AddComponent<OpenZoomView>().zoomPanel = zoomPanel;

        // lọ sáp trong hốc sau tranh (ẩn cho tới khi tranh rời tường). Đáy lọ đặt trên mặt đáy hốc (y=591 px). Scale 0.2 (sprite cao 616 px, đáy thân ở 86.7%)
        // = cùng tỉ lệ so với đèn cồn như lúc lọ nằm trên kiềng trong panel đố nhiệt độ
        GameObject jar = new GameObject("niche_jar");
        jar.transform.SetParent(bg.transform, false);
        jar.transform.localPosition = PxToLocal(1380f, 591f - 0.367f * 616f * 0.2f);
        jar.transform.localScale = Vector3.one * 0.2f;
        var jsr = jar.AddComponent<SpriteRenderer>();
        jsr.sprite = Spr("item_lo_sap");
        jsr.sortingOrder = 1;
        jar.AddComponent<BoxCollider2D>();
        jar.AddComponent<ItemHoverGlow>();
        var nicheJar = jar.AddComponent<NicheJar>();
        nicheJar.itemID = "lo_sap";
        nicheJar.itemIcon = Spr("item_lo_sap");

        // bức tranh cô bé: bấm -> rơi, lộ hốc
        GameObject painting = new GameObject("tranh_treo_tuong");
        painting.transform.SetParent(bg.transform, false);
        painting.transform.localPosition = PxToLocal(1380f, 507.5f);
        var tsr = painting.AddComponent<SpriteRenderer>();
        tsr.sprite = Spr("man_phai_3_tranh");
        tsr.sortingOrder = 3;
        painting.AddComponent<BoxCollider2D>();
        var paintingGlow = painting.AddComponent<ItemHoverGlow>();
        paintingGlow.glowColor = new Color(1f, 1f, 1f, 0.16f);   // tranh lớn và sẫm: dùng lớp sáng nhạt hơn mặc định để không bị đậm
        var puzzle = painting.AddComponent<WallPaintingPuzzle>();
        puzzle.jar = jar;
        nicheJar.puzzle = puzzle;
        jar.SetActive(false);

        EditorUtility.SetDirty(roomRight);
    }

    // =====================================================================  ZOOM PANEL
    // Nền cận bàn = man_phai_ban (bàn nhỏ hơn bản cũ): mặt bàn trong panel 1920x1080 nằm ở y -121 (mép trước) .. +157 (mép sau),
    // x +-800 (trước) .. +-580 (sau); vết cháy tròn (chỗ đặt đèn cồn) ở (493, -1). Phía trên y > 408 là bức tranh trên tường.
    private static GameObject BuildZoomPanel(Transform parent, GameObject recipePanel, GameObject rewardPanel, GameObject feverPanel)
    {
        GameObject panel = NewUI("ChemistryZoom_Panel", parent);
        Stretch(panel);
        Img(panel, "man_phai_ban").raycastTarget = true;
        var mgr = panel.AddComponent<ChemistryPuzzleManager>();
        var audio = panel.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        mgr.sfxSource = audio;       // clip để trống, kéo vào sau
        mgr.rewardPanel = rewardPanel;
        mgr.splitOffset = new Vector2(82f, -5f);

        // Đèn cồn + kiềng đặt trên vết cháy
        Vector2 burnerSize = Fit("chem_burner", 230, 302);
        Vector2 burnerPos = new Vector2(493f, -10f + burnerSize.y * 0.5f);
        GameObject burner = NewUI("Burner", panel.transform);
        Place(burner, burnerPos, burnerSize);
        Img(burner, "chem_burner").raycastTarget = true;   // bấm vào đèn khi đang cầm lọ niêm phong -> đố nhiệt độ
        var lampTrigger = burner.AddComponent<FeverLampTrigger>();
        lampTrigger.fever = feverPanel.GetComponent<FeverPuzzleManager>();
        burner.AddComponent<ItemHoverGlow>();

        // ngọn lửa đặt ngay trên đầu bấc của đèn cồn 2D (bấc ở 262/500 chiều cao ảnh)
        GameObject flame = NewUI("Flame", panel.transform);
        Place(flame, burnerPos + new Vector2(0f, burnerSize.y * 0.12f), new Vector2(60, 95));
        var flameImg = Img(flame, "chem_flame_0"); flameImg.raycastTarget = false;
        flame.SetActive(false);
        mgr.flameFrames = new[] { Spr("chem_flame_0"), Spr("chem_flame_1"), Spr("chem_flame_2") };

        GameObject puff = NewUI("GasPuffTemplate", panel.transform);
        Place(puff, Vector2.zero, new Vector2(110, 110));
        var puffImg = Img(puff, "chem_gas_puff"); puffImg.raycastTarget = false;
        puff.SetActive(false);

        GameObject drop = NewUI("DropTemplate", panel.transform);
        Place(drop, Vector2.zero, new Vector2(34, 48));
        var dropImg = Img(drop, "chem_fx_drop"); dropImg.raycastTarget = false; drop.SetActive(false);
        GameObject bub = NewUI("BubbleTemplate", panel.transform);
        Place(bub, Vector2.zero, new Vector2(40, 40));
        var bubImg = Img(bub, "chem_fx_bubble"); bubImg.raycastTarget = false; bub.SetActive(false);
        mgr.dropTemplate = dropImg;
        mgr.bubbleTemplate = bubImg;

        GameObject zone = NewUI("BurnerZone", panel.transform);
        Place(zone, burnerPos + new Vector2(0f, burnerSize.y * 0.4f), new Vector2(311, 380));
        GameObject anchor = NewUI("BurnerFlaskAnchor", panel.transform);
        Place(anchor, burnerPos + new Vector2(0f, burnerSize.y * 0.6f), new Vector2(10, 10));   // đáy bình nằm trên vòng kiềng

        mgr.burnerZone = (RectTransform)zone.transform;
        mgr.burnerFlaskAnchor = (RectTransform)anchor.transform;
        mgr.flame = flameImg;
        mgr.gasPuffTemplate = puffImg;

        // Khay đặt vỏ đạn (bấm khi đang cầm dan_phao) + vùng thả bình axit, bên trái mặt bàn
        Vector2 traySize = Fit("chem_tray", 480, 205);
        Vector2 trayPos = new Vector2(-450f, -100f + traySize.y * 0.5f);
        GameObject tray = NewUI("Tray", panel.transform);
        Place(tray, trayPos, traySize);
        Img(tray, "chem_tray");
        tray.AddComponent<ChemTray>().manager = mgr;
        tray.AddComponent<ItemHoverGlow>();

        Vector2 shellSize = Fit("chem_dan_phao", 380, 112);
        GameObject shell = NewUI("TrayShell", panel.transform);
        Place(shell, trayPos + new Vector2(0, 12), shellSize);
        var shellImg = Img(shell, "chem_dan_phao"); shellImg.raycastTarget = false;
        shell.SetActive(false);

        // 2 nửa vỏ đạn (hiện khi axit ăn mòn xong); không chặn chuột để bấm xuyên xuống khay
        Image[] halves = new Image[2];
        string[] halfNames = { "chem_dan_phao_left", "chem_dan_phao_right" };
        for (int i = 0; i < 2; i++)
        {
            GameObject h = NewUI(i == 0 ? "TrayShell_Left" : "TrayShell_Right", panel.transform);
            Place(h, trayPos + new Vector2(0, 12), shellSize);
            halves[i] = Img(h, halfNames[i]); halves[i].raycastTarget = false;
            h.SetActive(false);
        }
        mgr.trayShellLeft = halves[0];
        mgr.trayShellRight = halves[1];

        GameObject trayZone = NewUI("TrayZone", panel.transform);
        Place(trayZone, trayPos + new Vector2(0, 34), new Vector2(620, 360));
        mgr.trayZone = (RectTransform)trayZone.transform;
        mgr.trayShell = shellImg;

        // 3 bình ở giữa mặt bàn (giữa khay và đèn cồn)
        Vector2 flaskSize = new Vector2(170, 234);
        float flaskY = -55f + flaskSize.y * 0.5f;
        mgr.flask2 = MakeFlask(panel.transform, mgr, "Flask_2", 2, new Vector2(-110, flaskY), flaskSize, "flask_2_purple", "flask_2_white");
        mgr.flask1 = MakeFlask(panel.transform, mgr, "Flask_1", 1, new Vector2(70, flaskY), flaskSize, "flask_1_yellow", "flask_1_clear", "flask_1_brown");
        mgr.flask3 = MakeFlask(panel.transform, mgr, "Flask_3", 3, new Vector2(250, flaskY), flaskSize, "flask_3_water", "flask_3_hno3");

        // Giấy công thức đặt NẰM trên mặt bàn, ở dải phía trước các bình (mép trước bàn y=-121, đáy bình y=-55): thu dẹt theo chiều dọc
        // để trông như tờ giấy nằm phẳng, hơi lệch (bấm để đọc)
        GameObject icon = NewUI("RecipeIcon", panel.transform);
        var iconRt = Place(icon, new Vector2(30, -86), new Vector2(150, 64));
        iconRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
        Img(icon, "chem_recipe_icon");
        icon.AddComponent<Button>().transition = Selectable.Transition.None;
        var open = icon.AddComponent<PanelButton>(); open.target = recipePanel; open.open = true;
        icon.AddComponent<ItemHoverGlow>();

        MakeCloseButton(panel.transform, panel);
        return panel;
    }

    private static ChemFlask MakeFlask(Transform parent, ChemistryPuzzleManager mgr, string name, int number, Vector2 pos, Vector2 size, params string[] stages)
    {
        GameObject go = NewUI(name, parent);
        Place(go, pos, size);
        Img(go, stages[0]);
        var f = go.AddComponent<ChemFlask>();
        f.flaskNumber = number;
        f.manager = mgr;
        f.stageSprites = new Sprite[stages.Length];
        for (int i = 0; i < stages.Length; i++) f.stageSprites[i] = Spr(stages[i]);
        go.AddComponent<ItemHoverGlow>();
        return f;
    }

    // =====================================================================  NOTE / REWARD
    /// <summary>Panel phóng to một tờ giấy/sổ tay: nền tối, chỉ bấm RA NGOÀI tờ giấy mới đóng. Không có chữ nào ngoài nội dung giấy.</summary>
    private static GameObject BuildNotePanel(Transform parent, string name, string spriteName, Vector2 maxSize)
    {
        GameObject panel = NewUI(name, parent);
        Stretch(panel);
        var dim = panel.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.8f);
        panel.AddComponent<Button>().transition = Selectable.Transition.None;
        panel.AddComponent<PanelButton>().target = panel;

        GameObject note = NewUI("Note", panel.transform);
        Place(note, Vector2.zero, Fit(spriteName, maxSize.x, maxSize.y));
        Img(note, spriteName).raycastTarget = true;      // tờ giấy chặn chuột: chỉ bấm RA NGOÀI tờ giấy mới đóng panel (xem PanelButton)
        return panel;
    }

    private static GameObject BuildRewardPanel(Transform parent, GameObject paperPanel)
    {
        GameObject panel = NewUI("ChemReward_Panel", parent);
        Stretch(panel);
        Img(panel, "chem_reward_bg");

        // nền = khay trên mặt bàn nhìn từ trên xuống; trong khay: mảnh đạn vỡ (nhặt được) + tờ giấy (chỉ phóng to)
        MakePickup(panel.transform, "Item_manh_dan_vo", "manh_dan_vo", "item_manh_dan_vo", new Vector2(-250, -20), Fit("item_manh_dan_vo", 560, 380));

        // tờ giấy: chỉ phóng to để đọc, không nhặt
        GameObject paper = NewUI("Item_to_giay", panel.transform);
        Place(paper, new Vector2(330, 10), Fit("item_to_giay", 300, 400));
        ((RectTransform)paper.transform).localRotation = Quaternion.Euler(0, 0, -7);
        Img(paper, "item_to_giay").preserveAspect = true;
        paper.AddComponent<Button>().transition = Selectable.Transition.None;
        var pb = paper.AddComponent<PanelButton>(); pb.target = paperPanel; pb.open = true;
        paper.AddComponent<ItemHoverGlow>();

        MakeCloseButton(panel.transform, panel);
        return panel;
    }

    // =====================================================================  ĐỐ 3: KỶ VẬT CỦA CON GÁI
    /// <summary>Panel đố nhiệt độ (nền man_phai_ban): lọ sáp trên kiềng đèn cồn đặt giữa mặt bàn, nhiệt kế 41°C to ở bên trái,
    /// van hiển thị + 2 nút tăng/giảm ở bên phải, 3 đèn tiến độ phía trên nhiệt kế. Giải xong: nhiệt kế/van/nút/đèn biến mất,
    /// lọ mất nắp sáp; bấm vào lọ thì cài tóc + tờ đơn thuốc đổ ra mặt bàn (nhặt được).</summary>
    private static GameObject BuildFeverPanel(Transform parent, GameObject prescriptionPanel)
    {
        GameObject panel = NewUI("FeverPuzzle_Panel", parent);
        Stretch(panel);
        Img(panel, "man_phai_ban").raycastTarget = true;
        var mgr = panel.AddComponent<FeverPuzzleManager>();
        var audio = panel.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        mgr.sfxSource = audio;

        // đèn cồn + kiềng (to hơn panel pha chế), đáy đặt trên mặt bàn (y = -70). Vòng kiềng ở ~24% chiều cao từ trên, bấc ở ~51%
        Vector2 burnerSize = Fit("chem_burner", 330, 434);
        Vector2 burnerPos = new Vector2(0f, -70f + burnerSize.y * 0.5f);
        GameObject burner = NewUI("Burner", panel.transform);
        Place(burner, burnerPos, burnerSize);
        Img(burner, "chem_burner").raycastTarget = false;
        float burnerTop = burnerPos.y + burnerSize.y * 0.5f;
        float ringY = burnerTop - burnerSize.y * 0.24f;
        float wickY = burnerTop - burnerSize.y * 0.51f;

        // ngọn lửa: pivot ở đáy để to/nhỏ theo nhiệt độ
        GameObject flame = NewUI("Flame", panel.transform);
        var frt = Place(flame, new Vector2(burnerPos.x, wickY), new Vector2(72, 112));
        frt.pivot = new Vector2(0.5f, 0f);
        frt.anchoredPosition = new Vector2(burnerPos.x, wickY);
        var flameImg = Img(flame, "chem_flame_0"); flameImg.raycastTarget = false;
        flame.SetActive(false);
        mgr.flame = flameImg;
        mgr.flameFrames = new[] { Spr("chem_flame_0"), Spr("chem_flame_1"), Spr("chem_flame_2") };

        // lọ niêm phong ÚP NGƯỢC trên vòng kiềng: nắp sáp quay xuống ngọn lửa. Sprite lọ úp cao 716 px (có viền trong suốt 28),
        // mép dưới nắp sáp (chỗ tựa vào kiềng) ở khoảng 76.8% chiều cao tính từ trên xuống
        Vector2 jarSize = Fit("item_lo_sap_nguoc", 215, 310);
        GameObject jar = NewUI("JarRoot", panel.transform);
        Place(jar, new Vector2(burnerPos.x, ringY + jarSize.y * (0.768f - 0.5f)), jarSize);
        GameObject solid = NewUI("JarSolid", jar.transform); Stretch(solid);
        var solidImg = Img(solid, "item_lo_sap_nguoc"); solidImg.raycastTarget = false; solidImg.preserveAspect = true;   // chỉ bấm được sau khi sáp tan
        solid.AddComponent<FeverJarClick>().manager = mgr;
        solid.AddComponent<ItemHoverGlow>();
        GameObject soft = NewUI("JarSoft", jar.transform); Stretch(soft);
        var softImg = Img(soft, "item_lo_sap_mem_nguoc"); softImg.raycastTarget = false; softImg.preserveAspect = true;
        softImg.color = new Color(1f, 1f, 1f, 0f);
        mgr.jarRoot = (RectTransform)jar.transform;
        mgr.jarSolid = solidImg;
        mgr.jarSoft = softImg;
        mgr.jarOpenSprite = Spr("item_lo_sap_mo_nguoc");
        mgr.jarEmptySprite = Spr("item_lo_rong_nguoc");

        // nhiệt kế: ảnh nền + MẶT NẠ cắt cột thủy ngân. Ảnh thủy ngân cao đúng bằng cả nhiệt kế, bám đáy;
        // chiều cao mặt nạ (RectMask2D) = tỉ lệ nhiệt độ => cột thủy ngân khớp từng vạch (không phụ thuộc cách Unity cắt viền sprite)
        Vector2 thermoSize = Fit("fever_thermo_back", 260, 860);
        GameObject thermo = NewUI("Thermometer", panel.transform);
        Place(thermo, new Vector2(-640, 20), thermoSize);
        Img(thermo, "fever_thermo_back").raycastTarget = false;
        mgr.thermometer = (RectTransform)thermo.transform;
        GameObject maskGO = NewUI("MercuryMask", thermo.transform);
        var mrt = (RectTransform)maskGO.transform;
        mrt.anchorMin = new Vector2(0f, 0f); mrt.anchorMax = new Vector2(1f, 0f); mrt.pivot = new Vector2(0.5f, 0f);
        mrt.anchoredPosition = Vector2.zero;
        mrt.sizeDelta = new Vector2(0f, thermoSize.y * mgr.fillAtMin);
        maskGO.AddComponent<RectMask2D>();
        GameObject hg = NewUI("Mercury", maskGO.transform);
        var hrt = (RectTransform)hg.transform;
        hrt.anchorMin = new Vector2(0f, 0f); hrt.anchorMax = new Vector2(1f, 0f); hrt.pivot = new Vector2(0.5f, 0f);
        hrt.anchoredPosition = Vector2.zero;
        hrt.sizeDelta = new Vector2(0f, thermoSize.y);               // cao bằng cả nhiệt kế, bị mặt nạ cắt từ trên xuống
        Img(hg, "fever_thermo_mercury").raycastTarget = false;
        mgr.mercuryMask = mrt;

        // 3 đèn tiến độ phía trên nhiệt kế (mỗi giây giữ đúng 41°C sáng thêm 1 đèn)
        mgr.lampOn = Spr("fever_lamp_on");
        mgr.lampOff = Spr("fever_lamp_off");
        mgr.progressLamps = new Image[3];
        var hide = new System.Collections.Generic.List<GameObject> { thermo };
        for (int i = 0; i < 3; i++)
        {
            GameObject lamp = NewUI("Lamp_" + (i + 1), panel.transform);
            Place(lamp, new Vector2(-720 + i * 80, 492), new Vector2(66, 66));
            mgr.progressLamps[i] = Img(lamp, "fever_lamp_off");
            mgr.progressLamps[i].raycastTarget = false;
            hide.Add(lamp);
        }

        // van: chỉ hiển thị độ nóng (xoay theo nhiệt độ), không bấm được. Điều khiển bằng 2 nút tăng/giảm
        GameObject valveGO = NewUI("Valve", panel.transform);
        Place(valveGO, new Vector2(560, 100), Fit("fever_valve", 230, 230));
        Img(valveGO, "fever_valve").raycastTarget = false;
        var valve = valveGO.AddComponent<FeverValve>();
        valve.wheel = (RectTransform)valveGO.transform;
        valve.level = 0f;
        mgr.valve = valve;
        hide.Add(valveGO);

        // 2 nút bấm: mũi tên lên = tăng, mũi tên xuống = giảm. Cố ý KHÔNG ghi số; người chơi tự tìm quy luật (+3 / -2, xem FeverPuzzleManager)
        hide.Add(MakeStepButton(panel.transform, "Btn_Up", new Vector2(560, 285), "fever_btn_up", mgr, +1f));
        hide.Add(MakeStepButton(panel.transform, "Btn_Down", new Vector2(560, -80), "fever_btn_down", mgr, -1f));
        foreach (var go in hide) go.AddComponent<CanvasGroup>();
        mgr.hideWhenSolved = hide.ToArray();

        // đồ đổ ra từ lọ: ẩn tới khi bấm vào lọ đã mở; nhặt được vào túi đồ
        mgr.hairpin = MakeSpillItem(panel.transform, "Item_cai_toc", "cai_toc", "item_cai_toc", Fit("item_cai_toc", 220, 115));
        mgr.prescription = MakeReadableSpillItem(panel.transform, "Item_don_thuoc", "item_don_thuoc", Fit("item_don_thuoc", 190, 252), prescriptionPanel);   // chỉ đọc, không nhặt

        MakeCloseButton(panel.transform, panel);
        return panel;
    }

    /// <summary>Vật đổ ra từ lọ nhưng KHÔNG nhặt được: bấm vào thì mở panel phóng to cho người chơi đọc.</summary>
    private static Image MakeReadableSpillItem(Transform parent, string name, string spriteName, Vector2 size, GameObject zoomPanel)
    {
        GameObject go = NewUI(name, parent);
        Place(go, Vector2.zero, size);
        Img(go, spriteName).preserveAspect = true;
        go.AddComponent<Button>().transition = Selectable.Transition.None;
        var pb = go.AddComponent<PanelButton>();
        pb.target = zoomPanel;
        pb.open = true;
        go.AddComponent<ItemHoverGlow>();
        go.SetActive(false);
        return go.GetComponent<Image>();
    }

    private static Image MakeSpillItem(Transform parent, string name, string itemId, string spriteName, Vector2 size)
    {
        GameObject go = MakePickupGO(parent, name, itemId, spriteName, Vector2.zero, size);
        go.SetActive(false);
        return go.GetComponent<Image>();
    }

    private static GameObject MakeStepButton(Transform parent, string name, Vector2 pos, string spriteName, FeverPuzzleManager mgr, float dir)
    {
        GameObject go = NewUI(name, parent);
        Place(go, pos, Fit(spriteName, 110, 110));
        Img(go, spriteName);
        var sb = go.AddComponent<FeverStepButton>();
        sb.manager = mgr;
        sb.direction = dir;
        go.AddComponent<ItemHoverGlow>();
        return go;
    }

    private static GameObject MakePickupGO(Transform parent, string name, string itemId, string spriteName, Vector2 pos, Vector2 size)
    {
        GameObject go = NewUI(name, parent);
        Place(go, pos, size);
        Img(go, spriteName).preserveAspect = true;
        var pick = go.AddComponent<PickableItem>();
        pick.itemID = itemId;
        pick.itemIcon = Spr(spriteName);
        go.AddComponent<ItemHoverGlow>();
        return go;
    }

    private static void MakePickup(Transform parent, string name, string itemId, string spriteName, Vector2 pos, Vector2 size)
    {
        GameObject go = NewUI(name, parent);
        Place(go, pos, size);
        Img(go, spriteName).preserveAspect = true;
        var pick = go.AddComponent<PickableItem>();
        pick.itemID = itemId;
        pick.itemIcon = Spr(spriteName);
        go.AddComponent<ItemHoverGlow>();
    }

    private static void MakeCloseButton(Transform parent, GameObject target)
    {
        GameObject btn = NewUI("btn_close", parent);
        var rt = (RectTransform)btn.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(30, -30);
        rt.sizeDelta = new Vector2(90, 90);
        var bg = btn.AddComponent<Image>(); bg.color = new Color(0.1f, 0.09f, 0.1f, 0.85f);
        btn.AddComponent<Button>();
        btn.AddComponent<PanelButton>().target = target;
        btn.AddComponent<ItemHoverGlow>();

        GameObject label = NewUI("Text (TMP)", btn.transform);
        Stretch(label);
        var t = label.AddComponent<TextMeshProUGUI>();
        t.text = "X"; t.fontSize = 48; t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.95f, 0.92f, 0.85f); t.raycastTarget = false;
    }

    // =====================================================================  HELPERS
    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(GameObject go)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static RectTransform Place(GameObject go, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    /// <summary>Kích thước vừa khung maxW x maxH nhưng giữ đúng tỉ lệ ảnh.</summary>
    private static Vector2 Fit(string spriteName, float maxW, float maxH)
    {
        Sprite s = Spr(spriteName);
        if (s == null) return new Vector2(maxW, maxH);
        float aspect = s.rect.width / s.rect.height;
        float w = maxW, h = maxW / aspect;
        if (h > maxH) { h = maxH; w = maxH * aspect; }
        return new Vector2(w, h);
    }

    private static Image Img(GameObject go, string spriteName)
    {
        var img = go.AddComponent<Image>();
        img.sprite = Spr(spriteName);
        return img;
    }

    private static Sprite Spr(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
        if (s == null) Debug.LogError("[BuildChemistryRoom] Thiếu sprite: " + SpriteDir + name + ".png (chạy tools/*.py)");
        return s;
    }

    private static void ImportSprites()
    {
        foreach (string n in SpriteNames)
        {
            string path = SpriteDir + n + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { AssetDatabase.ImportAsset(path); ti = AssetImporter.GetAtPath(path) as TextureImporter; }
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }

    private static Canvas FindCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas && c.gameObject.scene.IsValid()) return c;
        return null;
    }

    private static GameObject FindInScene(string name)
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene == scene && go.name == name && !EditorUtility.IsPersistent(go)) return go;
        return null;
    }

    private static void DestroyAll(string name)
    {
        var found = new List<GameObject>();
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene == scene && go.name == name && !EditorUtility.IsPersistent(go)) found.Add(go);
        foreach (var go in found) if (go != null) Object.DestroyImmediate(go);
    }
}
#endif
