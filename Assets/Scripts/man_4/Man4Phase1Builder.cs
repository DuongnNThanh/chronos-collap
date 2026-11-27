using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Tự động dựng toàn bộ 3 Phase (6 câu đố) của Màn 4 theo đúng tài liệu thiết kế nhomgame5.docx:
/// - Phase 1: Bức ảnh nghịch lý (1912) -> Tủ thuốc (Chìa khóa + 1912) -> Xác bác sĩ cắt chỉ đỏ lấy Cuộn phim.
/// - Phase 2: Buồng tối rửa phim (room_left: Khay A 3s -> B 1s -> C 2s -> Giấy ảnh ↓ → ↑ ←) -> Hút máu & soi Kính hiển vi (room_center: lấy nét -> đếm 4 gai protein).
/// - Phase 3: Nhổ Hoa Rễ Đỏ (room_right) -> Cối giã & Đèn cồn điều chế 4ml Vaccine (room_center) -> Hệ thống thông gió 4 bu-lông & Cutscene kết thúc Màn 4 (room_right).
/// </summary>
public static class Man4Phase1Builder
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBuildOnMan4Load()
    {
        if (GameObject.Find("Khung_Anh_ConGai") == null) return;

        Man4GameState.Reset();
        Man4DialogueUI.EnsureInstance();

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        FixRoomManagerAndNavigation(canvas.transform);
        SetupCenterRoomObjects(canvas.transform);
        SetupPhotoGlitchPuzzle(canvas.transform);
        SetupCabinetPuzzle(canvas.transform);
        SetupRightRoomPuzzles(canvas.transform);
        SetupLeftRoomDarkroomPuzzle(canvas.transform);
    }

    private static GameObject FindRootInActiveScene(string targetName, bool destroyDuplicates)
    {
        GameObject found = null;
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name == targetName)
            {
                if (found == null) found = go;
                else if (destroyDuplicates) Object.Destroy(go);
            }
        }
        return found;
    }

    private static void FixRoomManagerAndNavigation(Transform canvasTransform)
    {
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        if (rm == null) return;

        GameObject center = FindRootInActiveScene("room_center", false);
        GameObject left = FindRootInActiveScene("room_left", true);
        GameObject right = FindRootInActiveScene("room_right", true);

        if (left == null) { left = new GameObject("room_left"); left.SetActive(false); }
        if (right == null) { right = new GameObject("room_right"); right.SetActive(false); }

        rm.roomCenter = center;
        rm.roomLeft = left;
        rm.roomRight = right;

        Transform rightArrow = canvasTransform.Find("btn_right_arrow");
        if (rightArrow != null)
        {
            Button btnR = rightArrow.GetComponent<Button>();
            if (btnR != null) { btnR.onClick.RemoveAllListeners(); btnR.onClick.AddListener(rm.MoveRight); }
        }
        Transform leftArrow = canvasTransform.Find("btn_left_arrow");
        if (leftArrow != null)
        {
            Button btnL = leftArrow.GetComponent<Button>();
            if (btnL != null) { btnL.onClick.RemoveAllListeners(); btnL.onClick.AddListener(rm.MoveLeft); }
        }

        if (rm.GetComponent<Man4RoomSwipeController>() == null)
        {
            rm.gameObject.AddComponent<Man4RoomSwipeController>();
        }
    }

    private static Sprite LoadRuntimeSprite(string path)
    {
#if UNITY_EDITOR
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sp != null) return sp;
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
        if (all != null)
        {
            foreach (var obj in all)
            {
                if (obj is Sprite s) return s;
            }
        }
#endif
        return null;
    }

    private static AudioClip LoadRuntimeAudio(string path)
    {
#if UNITY_EDITOR
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
#else
        return null;
#endif
    }

    // =========================================================================
    // 1. ROOM CENTER: CỬA 2 BÊN, KÍNH HIỂN VI (CÂU ĐỐ 4) & CỐI GIÃ VACCINE (CÂU ĐỐ 5)
    // =========================================================================
    private static void SetupCenterRoomObjects(Transform canvasTransform)
    {
        GameObject center = FindRootInActiveScene("room_center", false);
        if (center == null) return;

        Transform bg = center.transform.Find("background");
        if (bg != null) bg.localScale = new Vector3(2.38f, 2.08f, 1f);

        // Cửa sang phòng phải (chạm sát sàn nhà, né thanh túi đồ bên phải)
        if (center.transform.Find("Door_To_Right") == null)
        {
            CreateDoor(center.transform, "Door_To_Right", new Vector3(8.15f, -2.84f, 0f), false, DoorTransition.Direction.Right);
        }
        // Cửa sang phòng trái (Buồng tối Darkroom - chạm sát sàn nhà)
        if (center.transform.Find("Door_To_Left") == null)
        {
            CreateDoor(center.transform, "Door_To_Left", new Vector3(-8.45f, -2.84f, 0f), true, DoorTransition.Direction.Left);
        }

        // --- Kính hiển vi trên bàn bên phải (Câu đố 4) ---
        if (center.transform.Find("Microscope_Object") == null)
        {
            GameObject microObj = new GameObject("Microscope_Object");
            microObj.transform.SetParent(center.transform, false);
            microObj.transform.localPosition = new Vector3(5.05f, -0.55f, 0f);
            microObj.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
            SpriteRenderer sr = microObj.AddComponent<SpriteRenderer>();
            sr.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/kinh_hien_vi.png");
            sr.sortingOrder = 2;
            microObj.AddComponent<BoxCollider2D>().size = new Vector2(1.5f, 1.9f);
            microObj.AddComponent<ItemHoverGlow>();
            OpenZoomView ozv = microObj.AddComponent<OpenZoomView>();
            ozv.zoomPanel = CreateMicroscopePanel(canvasTransform);
        }

        // --- Cối đá & Chày gỗ điều chế Vaccine trên bàn giữa (Câu đố 5) ---
        if (center.transform.Find("VaccineStation_Object") == null)
        {
            GameObject stationObj = new GameObject("VaccineStation_Object");
            stationObj.transform.SetParent(center.transform, false);
            stationObj.transform.localPosition = new Vector3(0.95f, -1.1f, 0f);
            stationObj.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            SpriteRenderer sr = stationObj.AddComponent<SpriteRenderer>();
            sr.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/coi_gia.png");
            sr.sortingOrder = 2;

            // Đặt chày gỗ cắm nghiêng vào trong cối đá
            GameObject pestleOnDesk = new GameObject("Chay_Gia_Visual");
            pestleOnDesk.transform.SetParent(stationObj.transform, false);
            pestleOnDesk.transform.localPosition = new Vector3(0.28f, 0.55f, 0f);
            pestleOnDesk.transform.localRotation = Quaternion.Euler(0, 0, -24f);
            pestleOnDesk.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            SpriteRenderer srP = pestleOnDesk.AddComponent<SpriteRenderer>();
            srP.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/chay_gia.png");
            srP.sortingOrder = 3;

            stationObj.AddComponent<BoxCollider2D>().size = new Vector2(2.2f, 2.0f);
            stationObj.AddComponent<ItemHoverGlow>();
            OpenZoomView ozv = stationObj.AddComponent<OpenZoomView>();
            ozv.zoomPanel = CreateVaccineCraftPanel(canvasTransform);
        }
    }

    private static void CreateDoor(Transform parent, string name, Vector3 pos, bool flipX, DoorTransition.Direction dir)
    {
        GameObject door = new GameObject(name);
        door.transform.SetParent(parent, false);
        door.transform.localPosition = pos;
        door.transform.localScale = new Vector3(1.65f, 2.05f, 1f);
        SpriteRenderer sr = door.AddComponent<SpriteRenderer>();
        sr.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/door_right.png");
        sr.flipX = flipX;
        sr.sortingOrder = 1;
        door.AddComponent<BoxCollider2D>().size = new Vector2(2.2f, 4.4f);
        door.AddComponent<ItemHoverGlow>();
        DoorTransition dt = door.AddComponent<DoorTransition>();
        dt.targetDirection = dir;
        dt.doorOpenSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");
    }

    // =========================================================================
    // 1B. PHOTO GLITCH PUZZLE (BỨC ẢNH CON GÁI -> MẢNH KÍNH & CHÌA KHÓA & 1912)
    // =========================================================================
    private static void SetupPhotoGlitchPuzzle(Transform canvasTransform)
    {
        GameObject khungAnh = GameObject.Find("Khung_Anh_ConGai");
        if (khungAnh == null) return;

        OpenZoomView ozv = khungAnh.GetComponent<OpenZoomView>() ?? khungAnh.AddComponent<OpenZoomView>();
        if (khungAnh.GetComponent<Collider2D>() == null)
        {
            khungAnh.AddComponent<BoxCollider2D>().size = new Vector2(1.97f, 2.29f);
        }

        if (ozv.zoomPanel != null) return;

        Transform existing = canvasTransform.Find("PhotoZoom_Panel");
        if (existing != null)
        {
            ozv.zoomPanel = existing.gameObject;
            return;
        }

        GameObject panel = CreateFullScreenPanel(canvasTransform, "PhotoZoom_Panel", new Color(0.03f, 0.04f, 0.06f, 0.95f));
        AudioSource panelAudio = panel.AddComponent<AudioSource>();

        TextMeshProUGUI tmpGuide = CreateText(panel.transform, "Guide_Text", new Vector2(0, 275), new Vector2(850, 50),
            "Canh lúc có VIỀN XANH HÀO QUANG (5 tuổi) rồi CLICK VÀO ẢNH!", 24, FontStyles.Bold, new Color(1f, 0.95f, 0.4f, 1f));

        Sprite spAge5 = LoadRuntimeSprite("Assets/Sprites/man_4/photo_age5.png");
        Sprite spAge15 = LoadRuntimeSprite("Assets/Sprites/man_4/photo_age15.png");
        Sprite spElderly = LoadRuntimeSprite("Assets/Sprites/man_4/photo_elderly.png");
        Sprite spGlitch = LoadRuntimeSprite("Assets/Sprites/man_4/photo_glitch_noise.png");

        // Khung ảnh chính
        GameObject photoObj = CreateRect(panel.transform, "Photo_Display", Vector2.zero, new Vector2(400, 460));
        Image imgPhoto = photoObj.AddComponent<Image>();
        imgPhoto.sprite = spAge5;
        imgPhoto.preserveAspect = true;
        Button btnPhoto = photoObj.AddComponent<Button>();
        btnPhoto.transition = Selectable.Transition.None;

        // Vòng hào quang timing
        GameObject ringObj = CreateRect(photoObj.transform, "TimingRing", Vector2.zero, new Vector2(430, 490));
        Image imgRing = ringObj.AddComponent<Image>();
        imgRing.color = new Color(0.3f, 0.95f, 1f, 0.35f);
        imgRing.raycastTarget = false;

        // Vết nứt kính
        GameObject crackObj = CreateRect(photoObj.transform, "CrackedGlass", Vector2.zero, new Vector2(400, 460));
        Image imgCrack = crackObj.AddComponent<Image>();
        imgCrack.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/crack_overlay.png");
        imgCrack.preserveAspect = true;
        imgCrack.color = new Color(1f, 1f, 1f, 0.7f);
        imgCrack.raycastTarget = false;

        // Số 1-9-1-2 phát quang UV
        GameObject uv1912 = CreateRect(photoObj.transform, "UV_Numbers_1912", new Vector2(0, -180), new Vector2(300, 60));
        TextMeshProUGUI tmpNums = uv1912.AddComponent<TextMeshProUGUI>();
        tmpNums.text = "1    9    1    2";
        tmpNums.fontSize = 44;
        tmpNums.alignment = TextAlignmentOptions.Center;
        tmpNums.color = new Color(0.65f, 0.15f, 1f, 0.95f);
        tmpNums.fontStyle = FontStyles.Bold;
        tmpNums.raycastTarget = false;

        // Chữ VOSS ẩn
        GameObject vossObj = CreateRect(photoObj.transform, "VOSS_Watermark", new Vector2(120, -150), new Vector2(100, 30));
        TextMeshProUGUI tmpVoss = vossObj.AddComponent<TextMeshProUGUI>();
        tmpVoss.text = "V O S S";
        tmpVoss.fontSize = 18;
        tmpVoss.alignment = TextAlignmentOptions.Center;
        tmpVoss.color = new Color(0.75f, 0.65f, 0.55f, 0.5f);
        tmpVoss.fontStyle = FontStyles.Italic;
        tmpVoss.raycastTarget = false;

        // Tia sáng UV overlay
        GameObject uvBeamObj = CreateRect(panel.transform, "UV_Beam_Overlay", Vector2.zero, new Vector2(600, 500));
        Image imgUvBeam = uvBeamObj.AddComponent<Image>();
        imgUvBeam.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/uv_beam_glow.png");
        imgUvBeam.preserveAspect = true;
        imgUvBeam.color = new Color(0.6f, 0.15f, 1f, 0.5f);
        imgUvBeam.raycastTarget = false;

        // Mảnh kính vỡ & Chìa khóa nhỏ rơi ra (đặt trên cùng để bấm nhặt được ngay)
        Sprite spManh = LoadRuntimeSprite("Assets/Sprites/man_4/manhguong.png");
        GameObject shardObj = CreatePickableUIItem(panel.transform, "GlassShard_Drop", new Vector2(-240, -210), new Vector2(105, 75),
            spManh, Color.white, "manh_kinh", "Mảnh kính vỡ");

        Sprite spKey = LoadRuntimeSprite("Assets/Sprites/man_4/chiakhoa.png");
        GameObject keyObj = CreatePickableUIItem(panel.transform, "SmallKey_Drop", new Vector2(240, -210), new Vector2(95, 65),
            spKey, Color.white, "chia_khoa_nho", "Chìa khóa nhỏ");

        // Nút Đèn UV
        GameObject btnUvObj = CreateRect(panel.transform, "Btn_UV_Light", new Vector2(-380, 240), new Vector2(170, 55));
        Image imgBtnUv = btnUvObj.AddComponent<Image>();
        imgBtnUv.color = new Color(0.35f, 0.15f, 0.5f, 0.9f);
        Button btnUv = btnUvObj.AddComponent<Button>();
        CreateText(btnUvObj.transform, "Text", Vector2.zero, new Vector2(160, 45), "Đèn UV", 22, FontStyles.Normal, Color.white);

        // Nút Kính Lúp
        GameObject btnMagObj = CreateRect(panel.transform, "Btn_Magnify", new Vector2(-380, 160), new Vector2(170, 55));
        btnMagObj.AddComponent<Image>().color = new Color(0.3f, 0.25f, 0.15f, 0.9f);
        Button btnMag = btnMagObj.AddComponent<Button>();
        CreateText(btnMagObj.transform, "Text", Vector2.zero, new Vector2(160, 45), "Kính Lúp", 22, FontStyles.Normal, Color.white);

        CreatePanelCloseButtons(panel);

        PhotoGlitchPuzzle puzzle = panel.AddComponent<PhotoGlitchPuzzle>();
        puzzle.photoDisplay = imgPhoto;
        puzzle.guideText = tmpGuide;
        puzzle.spriteAge5 = spAge5;
        puzzle.spriteAge15 = spAge15;
        puzzle.spriteElderly = spElderly;
        puzzle.spriteGlitch = spGlitch;
        puzzle.timingRingIndicator = imgRing;
        puzzle.crackedGlassOverlay = imgCrack;
        puzzle.glassShardPickup = shardObj;
        puzzle.smallKeyPickup = keyObj;
        puzzle.uvToggleButton = btnUv;
        puzzle.uvBeamOverlay = uvBeamObj;
        puzzle.uvSecretNumbers = uv1912;
        puzzle.uvButtonImage = imgBtnUv;
        puzzle.magnifyingButton = btnMag;
        puzzle.vossWatermark = vossObj;

        puzzle.audioSource = panelAudio;
        puzzle.freezeSuccessSfx = LoadRuntimeAudio("Assets/Audio/man_4/freeze_success.wav");
        puzzle.freezeFailSfx = LoadRuntimeAudio("Assets/Audio/man_4/freeze_fail.wav");
        puzzle.uvSwitchSfx = LoadRuntimeAudio("Assets/Audio/man_4/uv_switch.wav");
        puzzle.glitchLoopSfx = LoadRuntimeAudio("Assets/Audio/man_4/glitch_loop.wav");
        puzzle.glassDropSfx = LoadRuntimeAudio("Assets/Audio/man_4/glass_drop.wav");

        panel.SetActive(false);
        ozv.zoomPanel = panel;
    }

    // =========================================================================
    // 2. TỦ THUỐC (CHÌA KHÓA NHỎ + MẬT MÃ 1912)
    // =========================================================================
    private static void SetupCabinetPuzzle(Transform canvasTransform)
    {
        GameObject caiTu = GameObject.Find("Cai_Tu");
        if (caiTu == null) return;

        OpenZoomView ozv = caiTu.GetComponent<OpenZoomView>() ?? caiTu.AddComponent<OpenZoomView>();
        if (caiTu.GetComponent<Collider2D>() == null)
        {
            caiTu.AddComponent<BoxCollider2D>().size = new Vector2(2.2f, 2.8f);
        }

        if (ozv.zoomPanel != null)
        {
            CabinetCodeLock existingLock = ozv.zoomPanel.GetComponentInChildren<CabinetCodeLock>(true);
            if (existingLock != null && existingLock.keyholeLockVisual != null) return;
            Object.Destroy(ozv.zoomPanel);
        }

        GameObject panel = CreateFullScreenPanel(canvasTransform, "CabinetZoom_Panel", new Color(0.05f, 0.06f, 0.07f, 0.95f));
        AudioSource aud = panel.AddComponent<AudioSource>();

        CreateText(panel.transform, "Title", new Vector2(0, 260), new Vector2(650, 50),
            "TỦ THUỐC Y TẾ", 28, FontStyles.Bold, new Color(0.95f, 0.85f, 0.65f, 1f));

        GameObject cabinet = CreateRect(panel.transform, "Cabinet_Box", Vector2.zero, new Vector2(540, 390));
        cabinet.AddComponent<Image>().color = new Color(0.18f, 0.2f, 0.21f, 1f);

        CabinetCodeLock codeLock = cabinet.AddComponent<CabinetCodeLock>();
        codeLock.audioSource = aud;
        codeLock.requireKeyFirst = true;

        GameObject keyholePanel = CreateRect(cabinet.transform, "Keyhole_Layer", Vector2.zero, new Vector2(480, 340));
        keyholePanel.AddComponent<Image>().color = new Color(0.13f, 0.14f, 0.16f, 1f);
        GameObject lockBtnObj = CreateRect(keyholePanel.transform, "Btn_Keyhole", new Vector2(0, 20), new Vector2(150, 185));
        Image imgLock = lockBtnObj.AddComponent<Image>();
        imgLock.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/keyhole_lock.png");
        imgLock.preserveAspect = true;
        lockBtnObj.AddComponent<Button>();
        CreateText(keyholePanel.transform, "KeyHint", new Vector2(0, -115), new Vector2(440, 55),
            "Chọn CHÌA KHÓA NHỎ trong túi đồ rồi bấm vào ổ khóa", 19, FontStyles.Italic, new Color(0.95f, 0.85f, 0.55f, 1f));
        codeLock.keyholeLockVisual = keyholePanel;
        codeLock.keyholeButton = lockBtnObj.GetComponent<Button>();

        GameObject codePanel = CreateRect(cabinet.transform, "CodeLock_Layer", Vector2.zero, new Vector2(500, 350));
        codeLock.closedCabinetVisual = codePanel;
        for (int i = 0; i < 4; i++)
        {
            float xPos = -150 + i * 100;
            GameObject digitBg = CreateRect(codePanel.transform, $"DigitBg_{i}", new Vector2(xPos, 20), new Vector2(80, 95));
            digitBg.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 1f);
            codeLock.digitBoxButtons[i] = digitBg.AddComponent<Button>();

            GameObject btnUp = CreateRect(digitBg.transform, "BtnUp", new Vector2(0, 68), new Vector2(70, 36));
            btnUp.AddComponent<Image>().color = new Color(0.32f, 0.36f, 0.42f, 1f);
            codeLock.upButtons[i] = btnUp.AddComponent<Button>();
            CreateText(btnUp.transform, "Txt", Vector2.zero, new Vector2(70, 36), "+", 26, FontStyles.Bold, Color.white);

            GameObject btnDown = CreateRect(digitBg.transform, "BtnDown", new Vector2(0, -68), new Vector2(70, 36));
            btnDown.AddComponent<Image>().color = new Color(0.32f, 0.36f, 0.42f, 1f);
            codeLock.downButtons[i] = btnDown.AddComponent<Button>();
            CreateText(btnDown.transform, "Txt", Vector2.zero, new Vector2(70, 36), "-", 26, FontStyles.Bold, Color.white);

            codeLock.digitTexts[i] = CreateText(digitBg.transform, "DigitText", Vector2.zero, new Vector2(80, 80),
                "0", 52, FontStyles.Bold, new Color(0.3f, 1f, 0.5f, 1f));
        }
        CreateText(codePanel.transform, "Hint", new Vector2(0, -130), new Vector2(460, 40),
            "Nhập mật mã 4 số (soi đèn UV lên bức ảnh)", 18, FontStyles.Italic, new Color(0.85f, 0.8f, 0.65f, 0.9f));

        GameObject openedContent = CreateRect(cabinet.transform, "Opened_Content", Vector2.zero, new Vector2(500, 340));
        openedContent.AddComponent<Image>().color = new Color(0.11f, 0.15f, 0.14f, 1f);
        codeLock.openedCabinetVisual = openedContent;

        GameObject alcObj = CreatePickableUIItem(openedContent.transform, "Alcohol", new Vector2(-145, 15), new Vector2(105, 150),
            LoadRuntimeSprite("Assets/Sprites/man_4/alcohol_bottle.png"), new Color(0.3f, 0.7f, 0.9f, 1f), "con_y_te", "Cồn y tế");
        GameObject syrObj = CreatePickableUIItem(openedContent.transform, "Syringe", new Vector2(0, 15), new Vector2(120, 120),
            LoadRuntimeSprite("Assets/Sprites/man_4/syringe_empty.png"), new Color(0.9f, 0.6f, 0.3f, 1f), "ong_tiem", "Ống tiêm");

        GameObject noteObj = CreateRect(openedContent.transform, "DoctorNote", new Vector2(145, 15), new Vector2(110, 130));
        Image imgNote = noteObj.AddComponent<Image>();
        imgNote.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/doctor_note.png");
        imgNote.preserveAspect = true;
        noteObj.AddComponent<Button>().onClick.AddListener(() =>
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Ghi chú bác sĩ trực: 'Bệnh nhân nhiễm X-1912. Không có thuốc giải. Chỉ có thể giảm đau.' (Hãy kiểm tra xác bác sĩ ở phòng bên phải!)", 0f);
        });
        CreateText(noteObj.transform, "Label", new Vector2(0, -82), new Vector2(120, 26), "Ghi chú", 16, FontStyles.Normal, Color.white);

        codeLock.medicalAlcoholItem = alcObj;
        codeLock.emptySyringeItem = syrObj;
        codeLock.doctorNoteItem = noteObj;
        openedContent.SetActive(false);

        CreatePanelCloseButtons(panel);
        panel.SetActive(false);
        ozv.zoomPanel = panel;
    }

    // =========================================================================
    // 3. ROOM LEFT: BUỒNG TỐI RỬA PHIM (PHASE 2 - CÂU ĐỐ 3)
    // =========================================================================
    private static void SetupLeftRoomDarkroomPuzzle(Transform canvasTransform)
    {
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        GameObject roomLeft = rm != null && rm.roomLeft != null ? rm.roomLeft : FindRootInActiveScene("room_left", false);
        if (roomLeft == null || roomLeft.transform.Find("Darkroom_Trays") != null) return;

        GameObject bgObj = new GameObject("buong_toi_bg");
        bgObj.transform.SetParent(roomLeft.transform, false);
        bgObj.transform.localScale = new Vector3(2.38f, 2.08f, 1f);
        SpriteRenderer srBg = bgObj.AddComponent<SpriteRenderer>();
        srBg.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/buong_toi_bg.png");
        srBg.sortingOrder = 0;

        CreateDoor(roomLeft.transform, "Door_Back_To_Center", new Vector3(8.15f, -2.84f, 0f), false, DoorTransition.Direction.Right);

        // Vùng tương tác đặt khít lên 3 khay A, B, C trên mặt bàn của buong_toi_bg
        GameObject traysObj = new GameObject("Darkroom_Trays");
        traysObj.transform.SetParent(roomLeft.transform, false);
        traysObj.transform.localPosition = new Vector3(-1.3f, -2.65f, 0f);
        traysObj.AddComponent<BoxCollider2D>().size = new Vector2(11.5f, 2.6f);
        OpenZoomView ozv = traysObj.AddComponent<OpenZoomView>();

        // Đặt Giấy ảnh trắng ngay trên mặt bàn bên phải buồng tối để người chơi nhặt về dùng!
        GameObject blankPaperObj = new GameObject("Giay_Anh_Trang_Pickup");
        blankPaperObj.transform.SetParent(roomLeft.transform, false);
        blankPaperObj.transform.localPosition = new Vector3(5.4f, -3.25f, 0f);
        blankPaperObj.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
        blankPaperObj.transform.localRotation = Quaternion.Euler(0, 0, -10f);
        SpriteRenderer srBlank = blankPaperObj.AddComponent<SpriteRenderer>();
        srBlank.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_trang.png");
        srBlank.sortingOrder = 3;
        blankPaperObj.AddComponent<BoxCollider2D>().size = new Vector2(2.6f, 3.3f);
        blankPaperObj.AddComponent<ItemHoverGlow>();
        PickableItem pickPaper = blankPaperObj.AddComponent<PickableItem>();
        pickPaper.itemID = "giay_anh_trang";
        pickPaper.itemIcon = srBlank.sprite;

        // Đặt Kẹp gắp phim rõ ràng lên bàn cạnh 3 khay để dễ chú ý bấm vào
        GameObject tongsOnDesk = new GameObject("Kep_Gap_Phim_Table");
        tongsOnDesk.transform.SetParent(roomLeft.transform, false);
        tongsOnDesk.transform.localPosition = new Vector3(3.6f, -3.3f, 0f);
        tongsOnDesk.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        tongsOnDesk.transform.localRotation = Quaternion.Euler(0, 0, 20f);
        SpriteRenderer srTongs = tongsOnDesk.AddComponent<SpriteRenderer>();
        srTongs.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/kep_gap_phim.png");
        srTongs.sortingOrder = 3;
        tongsOnDesk.AddComponent<BoxCollider2D>().size = new Vector2(4f, 4f);
        tongsOnDesk.AddComponent<ItemHoverGlow>();
        OpenZoomView ozvTongs = tongsOnDesk.AddComponent<OpenZoomView>();

        GameObject panel = CreateFullScreenPanel(canvasTransform, "DarkroomZoom_Panel", new Color(0.08f, 0.02f, 0.02f, 0.96f));
        DarkroomPuzzle puzzle = panel.AddComponent<DarkroomPuzzle>();
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.waterSplashSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_nuoc.wav");

        Sprite spBlank = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_trang.png");
        Sprite spMo1 = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_mo_buoc1.png");
        Sprite spBurn = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_chay_den.png");
        Sprite spFaint2 = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_hien_nhe_buoc2.png");
        Sprite spFinal = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_hoan_thien.png");

        puzzle.spriteBlankPaper = spBlank;
        puzzle.spriteStep1Blurred = spMo1;
        puzzle.spriteStep1Burned = spBurn;
        puzzle.spriteStep2Faint = spFaint2;
        puzzle.spriteStep3Final = spFinal;

        CreateText(panel.transform, "Title", new Vector2(0, 285), new Vector2(720, 42),
            "BUỒNG TỐI (DARKROOM) - RỬA CUỘN PHIM", 25, FontStyles.Bold, new Color(0.95f, 0.4f, 0.4f, 1f));

        // Màn hình chuẩn bị: 1. Đặt Giấy ảnh trắng + 2. Lắp Cuộn phim vào máy rọi
        GameObject insertLayer = CreateRect(panel.transform, "Insert_Film_Layer", Vector2.zero, new Vector2(620, 340));
        insertLayer.AddComponent<Image>().color = new Color(0.16f, 0.05f, 0.05f, 1f);

        GameObject btnPaperSlot = CreateRect(insertLayer.transform, "Btn_InsertPaper", new Vector2(-145, 25), new Vector2(180, 210));
        Image imgPaperSlot = btnPaperSlot.AddComponent<Image>();
        imgPaperSlot.sprite = spBlank;
        imgPaperSlot.preserveAspect = true;
        btnPaperSlot.AddComponent<Button>().onClick.AddListener(puzzle.OnInsertPaperClicked);
        puzzle.insertPaperSlotImage = imgPaperSlot;
        puzzle.insertPaperStatusText = CreateText(insertLayer.transform, "PaperTxt", new Vector2(-145, -105), new Vector2(240, 40),
            "1. Đặt Giấy ảnh trắng", 17, FontStyles.Bold, Color.white);

        GameObject btnIns = CreateRect(insertLayer.transform, "Btn_InsertFilm", new Vector2(145, 25), new Vector2(180, 180));
        Image imgFilm = btnIns.AddComponent<Image>();
        imgFilm.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/film_reel.png");
        imgFilm.preserveAspect = true;
        btnIns.AddComponent<Button>().onClick.AddListener(puzzle.OnInsertFilmClicked);
        puzzle.insertFilmSlotImage = imgFilm;
        puzzle.insertFilmStatusText = CreateText(insertLayer.transform, "FilmTxt", new Vector2(145, -105), new Vector2(240, 40),
            "2. Lắp Cuộn phim", 17, FontStyles.Bold, Color.white);

        CreateText(insertLayer.transform, "Hint", new Vector2(0, -145), new Vector2(580, 35),
            "(Nhặt Giấy ảnh trắng trên bàn bên phải Buồng tối để đặt vào ô 1)", 16, FontStyles.Italic, new Color(1f, 0.88f, 0.6f, 1f));
        puzzle.insertLayer = insertLayer;

        // Màn hình Kẹp gắp + 3 khay A, B, C
        GameObject traysLayer = CreateRect(panel.transform, "Trays_Layer", Vector2.zero, new Vector2(820, 420));
        puzzle.stepIndicatorText = CreateText(traysLayer.transform, "StepText", new Vector2(0, 185), new Vector2(780, 38),
            "Quy trình: A (3s) -> B (1s) -> C (2s)", 20, FontStyles.Bold, new Color(1f, 0.9f, 0.65f, 1f));

        GameObject barBg = CreateRect(traysLayer.transform, "TimerBarBg", new Vector2(0, 145), new Vector2(480, 22));
        barBg.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 1f);
        GameObject barFill = CreateRect(barBg.transform, "Fill", Vector2.zero, new Vector2(476, 18));
        RectTransform rtFill = barFill.GetComponent<RectTransform>();
        rtFill.anchorMin = Vector2.zero; rtFill.anchorMax = Vector2.one;
        rtFill.offsetMin = new Vector2(2, 2); rtFill.offsetMax = new Vector2(-2, -2);
        Image imgFill = barFill.AddComponent<Image>();
        imgFill.type = Image.Type.Filled;
        imgFill.fillMethod = Image.FillMethod.Horizontal;
        imgFill.fillAmount = 0f;
        imgFill.color = new Color(0.95f, 0.75f, 0.25f, 1f);
        puzzle.timerFillBar = imgFill;

        puzzle.timerStatusText = CreateText(traysLayer.transform, "TimerStatus", new Vector2(0, 112), new Vector2(780, 32),
            "Nhúng đúng thứ tự, thấy thanh chuyển XANH LÁ thì bấm lại để NHẤC LÊN!", 17, FontStyles.Normal, Color.white);

        // Nút Kẹp gắp phim để người chơi bấm kẹp tờ giấy ảnh ban đầu
        GameObject btnTongsObj = CreateRect(traysLayer.transform, "Btn_Grab_Tongs", new Vector2(260, 40), new Vector2(160, 160));
        Image imgTongsBtn = btnTongsObj.AddComponent<Image>();
        imgTongsBtn.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/kep_gap_phim.png");
        imgTongsBtn.preserveAspect = true;
        Button tongsBtn = btnTongsObj.AddComponent<Button>();
        tongsBtn.onClick.AddListener(puzzle.OnGrabWithTongsClicked);
        CreateText(btnTongsObj.transform, "Txt", new Vector2(0, -88), new Vector2(170, 30), "Bấm Kẹp Gắp Phim", 16, FontStyles.Bold, new Color(1f, 0.9f, 0.5f, 1f));
        puzzle.tongsGrabButton = tongsBtn;

        // Kẹp gắp + Giấy ảnh live preview di chuyển trên 3 khay
        GameObject tongsHolder = CreateRect(traysLayer.transform, "Tongs_Holder", new Vector2(0, 60), new Vector2(140, 150));
        GameObject previewPaper = CreateRect(tongsHolder.transform, "Photo_Preview", new Vector2(0, -25), new Vector2(115, 145));
        Image imgPrev = previewPaper.AddComponent<Image>();
        imgPrev.sprite = spBlank;
        imgPrev.preserveAspect = true;
        imgPrev.raycastTarget = false;
        puzzle.livePhotoPreview = imgPrev;

        GameObject tongsSpriteOverlay = CreateRect(tongsHolder.transform, "Tongs_Overlay", new Vector2(20, 40), new Vector2(100, 100));
        Image imgTO = tongsSpriteOverlay.AddComponent<Image>();
        imgTO.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/kep_gap_phim.png");
        imgTO.preserveAspect = true;
        imgTO.raycastTarget = false;
        puzzle.tongsHolderTransform = tongsHolder.GetComponent<RectTransform>();

        // Nút Lấy giấy ảnh mới khi bị cháy đen / trắng xóa
        GameObject btnRetry = CreateRect(traysLayer.transform, "Btn_Retry_Paper", new Vector2(265, 50), new Vector2(180, 48));
        btnRetry.AddComponent<Image>().color = new Color(0.75f, 0.25f, 0.2f, 1f);
        btnRetry.AddComponent<Button>().onClick.AddListener(puzzle.OnRetryBlankPaper);
        CreateText(btnRetry.transform, "Txt", Vector2.zero, new Vector2(170, 44), "Lấy giấy ảnh mới", 17, FontStyles.Bold, Color.white);
        puzzle.retryPaperButtonObj = btnRetry;
        btnRetry.SetActive(false);

        string[] traySpritePaths = {
            "Assets/Sprites/man_4/khay_dung_dich_a.png",
            "Assets/Sprites/man_4/khay_nuoc_b.png",
            "Assets/Sprites/man_4/khay_dung_dich_c.png"
        };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            GameObject tBtn = CreateRect(traysLayer.transform, $"Tray_{i}", new Vector2(-240 + i * 240, -90), new Vector2(215, 130));
            Image tImg = tBtn.AddComponent<Image>();
            tImg.sprite = LoadRuntimeSprite(traySpritePaths[i]);
            tImg.preserveAspect = true;
            Button b = tBtn.AddComponent<Button>();
            b.onClick.AddListener(() => puzzle.OnTrayClicked(idx));
            puzzle.trayButtons[i] = b;
            puzzle.trayButtonLabels[i] = CreateText(tBtn.transform, "Lbl", new Vector2(0, -82), new Vector2(220, 40), "", 16, FontStyles.Bold, Color.white);
        }
        puzzle.traysLayer = traysLayer;

        // Giấy ảnh hoàn thiện sau khi rửa xong Khay C
        Man4GameState.DevelopedPhotoSprite = spFinal;
        GameObject photoResult = CreatePickableUIItem(panel.transform, "DevelopedPhoto_Drop", new Vector2(0, -5), new Vector2(420, 275),
            spFinal, Color.white, "giay_anh", "Giấy ảnh đã rửa (Click để nhặt)");
        puzzle.developedPhotoResultObj = photoResult;
        photoResult.SetActive(false);

        CreatePanelCloseButtons(panel);
        panel.SetActive(false);
        ozv.zoomPanel = panel;
        ozvTongs.zoomPanel = panel;
    }

    // =========================================================================
    // 4. KÍNH HIỂN VI (PHASE 2 - CÂU ĐỐ 4) & CỐI GIÃ VACCINE (PHASE 3 - CÂU ĐỐ 5)
    // =========================================================================
    private static GameObject CreateMicroscopePanel(Transform canvasTransform)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "MicroscopeZoom_Panel", new Color(0.03f, 0.04f, 0.05f, 0.96f));
        MicroscopePuzzle puzzle = panel.AddComponent<MicroscopePuzzle>();

        CreateText(panel.transform, "Title", new Vector2(0, 280), new Vector2(680, 45),
            "KÍNH HIỂN VI - PHÂN TÍCH GEN VIRUS X-1912", 25, FontStyles.Bold, new Color(0.55f, 0.9f, 1f, 1f));

        GameObject insertLayer = CreateRect(panel.transform, "Insert_Slide_Layer", Vector2.zero, new Vector2(460, 320));
        insertLayer.AddComponent<Image>().color = new Color(0.12f, 0.14f, 0.16f, 1f);
        GameObject btnSlide = CreateRect(insertLayer.transform, "Btn_InsertSlide", new Vector2(0, 20), new Vector2(200, 120));
        Image imgSlide = btnSlide.AddComponent<Image>();
        imgSlide.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/blood_slide.png");
        imgSlide.preserveAspect = true;
        btnSlide.AddComponent<Button>().onClick.AddListener(puzzle.OnInsertSlideClicked);
        CreateText(insertLayer.transform, "Hint", new Vector2(0, -105), new Vector2(420, 55),
            "Chọn LAM KÍNH MẪU MÁU (lam_kinh_mau) đặt lên bàn kính", 18, FontStyles.Italic, Color.white);
        puzzle.insertSlideLayer = insertLayer;

        GameObject viewLayer = CreateRect(panel.transform, "View_Layer", Vector2.zero, new Vector2(760, 420));
        puzzle.focusStatusText = CreateText(viewLayer.transform, "FocusStatus", new Vector2(0, 185), new Vector2(740, 38),
            "", 19, FontStyles.Bold, new Color(0.95f, 0.9f, 0.55f, 1f));

        // Vòng kính hiển vi
        GameObject scopeCircle = CreateRect(viewLayer.transform, "ScopeCircle", new Vector2(0, 20), new Vector2(270, 270));
        Image imgRing = scopeCircle.AddComponent<Image>();
        imgRing.color = new Color(0.8f, 0.35f, 0.3f, 0.4f);
        puzzle.focusRingImage = imgRing;

        GameObject virusObj = CreateRect(scopeCircle.transform, "Virus", Vector2.zero, new Vector2(240, 240));
        Image imgVirus = virusObj.AddComponent<Image>();
        imgVirus.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/virus_x1912.png");
        imgVirus.preserveAspect = true;
        puzzle.virusTransform = virusObj.GetComponent<RectTransform>();
        puzzle.virusImage = imgVirus;

        // 4 nút gai protein (Trên, Phải, Dưới, Trái)
        Vector2[] spikePos = { new Vector2(0, 102), new Vector2(102, 0), new Vector2(0, -102), new Vector2(-102, 0) };
        for (int i = 0; i < 4; i++)
        {
            GameObject spBtn = CreateRect(virusObj.transform, $"Spike_{i}", spikePos[i], new Vector2(44, 44));
            spBtn.AddComponent<Image>().color = new Color(0.85f, 0.25f, 0.25f, 0.95f);
            puzzle.spikeButtons[i] = spBtn.AddComponent<Button>();
            puzzle.spikeLabels[i] = CreateText(spBtn.transform, "Lbl", Vector2.zero, new Vector2(40, 40), "?", 18, FontStyles.Bold, Color.white);
        }

        // Núm chỉnh Thô & Tinh
        CreateFocusBtn(viewLayer.transform, new Vector2(-280, 50), "Thô -", () => puzzle.AdjustCoarse(-18f));
        CreateFocusBtn(viewLayer.transform, new Vector2(-280, -25), "Thô +", () => puzzle.AdjustCoarse(18f));
        CreateFocusBtn(viewLayer.transform, new Vector2(280, 50), "Tinh -", () => puzzle.AdjustFine(-3f));
        CreateFocusBtn(viewLayer.transform, new Vector2(280, -25), "Tinh +", () => puzzle.AdjustFine(3f));

        // Báo cáo gen khi đếm đủ 4 gai
        GameObject reportObj = CreatePickableUIItem(viewLayer.transform, "GenReport_Drop", new Vector2(0, -145), new Vector2(110, 125),
            LoadRuntimeSprite("Assets/Sprites/man_4/doctor_note.png"), Color.white, "bao_cao_gen", "Báo cáo gen (4ml)");
        puzzle.genReportPickupObj = reportObj;
        reportObj.SetActive(false);

        puzzle.viewLayer = viewLayer;
        CreatePanelCloseButtons(panel);
        panel.SetActive(false);
        return panel;
    }

    private static void CreateFocusBtn(Transform parent, Vector2 pos, string text, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreateRect(parent, text, pos, new Vector2(125, 52));
        go.AddComponent<Image>().color = new Color(0.25f, 0.3f, 0.36f, 1f);
        go.AddComponent<Button>().onClick.AddListener(action);
        CreateText(go.transform, "Txt", Vector2.zero, new Vector2(120, 48), text, 19, FontStyles.Bold, Color.white);
    }

    private static GameObject CreateVaccineCraftPanel(Transform canvasTransform)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "VaccineCraftZoom_Panel", new Color(0.04f, 0.04f, 0.05f, 0.96f));
        VaccineCraftPuzzle puzzle = panel.AddComponent<VaccineCraftPuzzle>();
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.grindSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_gia_hoa.wav");

        CreateText(panel.transform, "Title", new Vector2(0, 280), new Vector2(720, 45),
            "ĐIỀU CHẾ VACCINE TỪ HOA RỄ ĐỎ", 26, FontStyles.Bold, new Color(0.95f, 0.55f, 0.55f, 1f));

        // Step 0: Đặt 3 nguyên liệu
        GameObject s0 = CreateRect(panel.transform, "Step0_Prep", Vector2.zero, new Vector2(680, 340));
        GameObject b1 = CreateRect(s0.transform, "Btn_Flower", new Vector2(-210, 0), new Vector2(180, 75));
        b1.AddComponent<Image>().color = new Color(0.55f, 0.18f, 0.22f, 1f);
        b1.AddComponent<Button>().onClick.AddListener(puzzle.OnAddFlower);
        puzzle.prepFlowerBtnText = CreateText(b1.transform, "Txt", Vector2.zero, new Vector2(170, 70), "Đặt Hoa Rễ Đỏ", 18, FontStyles.Bold, Color.white);

        GameObject b2 = CreateRect(s0.transform, "Btn_Alcohol", new Vector2(0, 0), new Vector2(180, 75));
        b2.AddComponent<Image>().color = new Color(0.2f, 0.45f, 0.6f, 1f);
        b2.AddComponent<Button>().onClick.AddListener(puzzle.OnAddAlcohol);
        puzzle.prepAlcoholBtnText = CreateText(b2.transform, "Txt", Vector2.zero, new Vector2(170, 70), "Đặt Cồn Y Tế", 18, FontStyles.Bold, Color.white);

        GameObject b3 = CreateRect(s0.transform, "Btn_Syringe", new Vector2(210, 0), new Vector2(180, 75));
        b3.AddComponent<Image>().color = new Color(0.45f, 0.42f, 0.25f, 1f);
        b3.AddComponent<Button>().onClick.AddListener(puzzle.OnAddSyringe);
        puzzle.prepSyringeBtnText = CreateText(b3.transform, "Txt", Vector2.zero, new Vector2(170, 70), "Đặt Ống Tiêm", 18, FontStyles.Bold, Color.white);
        puzzle.step0PrepareLayer = s0;

        // Step 1: Giã hoa 10 lần (Cối đá + Hoa Rễ Đỏ + Chày gỗ nện xuống)
        GameObject s1 = CreateRect(panel.transform, "Step1_Grind", Vector2.zero, new Vector2(540, 340));
        GameObject mortarBtn = CreateRect(s1.transform, "Btn_Mortar", new Vector2(0, -10), new Vector2(220, 175));
        Image imgMortar = mortarBtn.AddComponent<Image>();
        imgMortar.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/coi_gia.png");
        imgMortar.preserveAspect = true;
        mortarBtn.AddComponent<Button>().onClick.AddListener(puzzle.OnGrindClick);
        puzzle.mortarVisual = mortarBtn.GetComponent<RectTransform>();

        // Hoa rễ đỏ nằm trong cối
        GameObject flInMortar = CreateRect(mortarBtn.transform, "Flower_Inside", new Vector2(0, 38), new Vector2(105, 120));
        Image imgFIM = flInMortar.AddComponent<Image>();
        imgFIM.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/hoa_re_do.png");
        imgFIM.preserveAspect = true;
        imgFIM.raycastTarget = false;

        // Chày gỗ nện lên xuống mỗi lần giã
        GameObject pestleObj = CreateRect(mortarBtn.transform, "Pestle", new Vector2(12, 60), new Vector2(85, 190));
        Image imgPestle = pestleObj.AddComponent<Image>();
        imgPestle.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/chay_gia.png");
        imgPestle.preserveAspect = true;
        imgPestle.raycastTarget = false;
        pestleObj.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0, 0, -18f);
        puzzle.pestleTransform = pestleObj.GetComponent<RectTransform>();

        puzzle.grindCountText = CreateText(s1.transform, "Txt", new Vector2(0, -130), new Vector2(460, 40), "Click vào cối để giã nát hoa: 0 / 10", 21, FontStyles.Bold, Color.white);
        puzzle.step1GrindLayer = s1;

        // Step 2: Đun sôi giữ kim trong vùng vàng 5s
        GameObject s2 = CreateRect(panel.transform, "Step2_Boil", Vector2.zero, new Vector2(600, 340));
        puzzle.boilTimerText = CreateText(s2.transform, "Timer", new Vector2(0, 110), new Vector2(560, 40), "", 20, FontStyles.Bold, Color.white);
        // Thanh 3 vùng: Xanh - Vàng - Đỏ
        GameObject gauge = CreateRect(s2.transform, "Gauge", new Vector2(0, 30), new Vector2(300, 40));
        CreateRect(gauge.transform, "Cold", new Vector2(-95, 0), new Vector2(110, 40)).AddComponent<Image>().color = new Color(0.25f, 0.55f, 0.85f, 1f);
        CreateRect(gauge.transform, "Ideal", new Vector2(0, 0), new Vector2(85, 40)).AddComponent<Image>().color = new Color(0.9f, 0.8f, 0.25f, 1f);
        CreateRect(gauge.transform, "Hot", new Vector2(95, 0), new Vector2(110, 40)).AddComponent<Image>().color = new Color(0.85f, 0.2f, 0.2f, 1f);
        GameObject needle = CreateRect(gauge.transform, "Needle", Vector2.zero, new Vector2(10, 56));
        needle.AddComponent<Image>().color = Color.white;
        puzzle.heatNeedle = needle.GetComponent<RectTransform>();

        CreateFocusBtn(s2.transform, new Vector2(-110, -70), "Giảm Lửa", () => puzzle.OnAdjustHeat(-0.14f));
        CreateFocusBtn(s2.transform, new Vector2(110, -70), "Tăng Lửa", () => puzzle.OnAdjustHeat(0.14f));
        puzzle.step2BoilLayer = s2;

        // Step 3: Lọc đúng 4 giọt
        GameObject s3 = CreateRect(panel.transform, "Step3_Filter", Vector2.zero, new Vector2(560, 340));
        puzzle.filterDropText = CreateText(s3.transform, "Drops", new Vector2(0, 75), new Vector2(520, 45), "", 22, FontStyles.Bold, Color.white);
        CreateFocusBtn(s3.transform, new Vector2(-100, -30), "+1 Giọt", puzzle.OnAddDropClick);
        CreateFocusBtn(s3.transform, new Vector2(100, -30), "Chốt Ống Tiêm", puzzle.OnConfirmFilter);
        puzzle.step3FilterLayer = s3;

        // Step 4: Nhặt Ống tiêm Vaccine 4ml
        GameObject s4 = CreateRect(panel.transform, "Step4_Result", Vector2.zero, new Vector2(460, 320));
        GameObject vacObj = CreatePickableUIItem(s4.transform, "Vaccine_Pickup", Vector2.zero, new Vector2(150, 150),
            LoadRuntimeSprite("Assets/Sprites/man_4/syringe_vaccine.png"), Color.white, "ong_tiem_vaccine", "Ống tiêm Vaccine (4ml)");
        puzzle.vaccineSyringePickup = vacObj;
        puzzle.step4ResultLayer = s4;

        CreatePanelCloseButtons(panel);
        panel.SetActive(false);
        return panel;
    }

    // =========================================================================
    // 5. ROOM RIGHT: XÁC BÁC SĨ (CÂU ĐỐ 2,4,5) & HỆ THỐNG THÔNG GIÓ (CÂU ĐỐ 6 + ENDING)
    // =========================================================================
    private static void SetupRightRoomPuzzles(Transform canvasTransform)
    {
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        GameObject roomRight = rm != null && rm.roomRight != null ? rm.roomRight : FindRootInActiveScene("room_right", false);
        if (roomRight == null || roomRight.transform.Find("Corpse_Doctor") != null) return;

        GameObject bgObj = new GameObject("phong_xac_bac_si_bg");
        bgObj.transform.SetParent(roomRight.transform, false);
        bgObj.transform.localScale = new Vector3(2.38f, 2.08f, 1f);
        SpriteRenderer srBg = bgObj.AddComponent<SpriteRenderer>();
        srBg.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/phong_xac_bac_si_bg.png");
        srBg.sortingOrder = 0;

        CreateDoor(roomRight.transform, "Door_Back_Center", new Vector3(-8.45f, -2.84f, 0f), true, DoorTransition.Direction.Left);

        // --- Xác bác sĩ mặc đồ bảo hộ nằm trên giường bệnh ---
        GameObject corpseObj = new GameObject("Corpse_Doctor");
        corpseObj.transform.SetParent(roomRight.transform, false);
        corpseObj.transform.localPosition = new Vector3(0.45f, -1.6f, 0);
        corpseObj.transform.localRotation = Quaternion.Euler(0, 0, -88f);
        corpseObj.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
        SpriteRenderer srCorpse = corpseObj.AddComponent<SpriteRenderer>();
        srCorpse.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/xac_bac_si.png");
        srCorpse.sortingOrder = 1;
        corpseObj.AddComponent<BoxCollider2D>().size = new Vector2(1.5f, 3.1f);
        corpseObj.AddComponent<ItemHoverGlow>();
        OpenZoomView ozvCorpse = corpseObj.AddComponent<OpenZoomView>();

        GameObject panel = CreateFullScreenPanel(canvasTransform, "CorpseZoom_Panel", new Color(0.04f, 0.03f, 0.03f, 0.96f));
        CorpseZipperPuzzle puzzle = panel.AddComponent<CorpseZipperPuzzle>();
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.cutThreadSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_cat_chi.wav");
        puzzle.bloodSlideSprite = LoadRuntimeSprite("Assets/Sprites/man_4/blood_slide.png");
        puzzle.redFlowerSprite = LoadRuntimeSprite("Assets/Sprites/man_4/hoa_re_do.png");

        CreateText(panel.transform, "Title", new Vector2(0, 275), new Vector2(720, 45),
            "XÁC BÁC SĨ BẢO HỘ", 26, FontStyles.Bold, new Color(0.9f, 0.45f, 0.4f, 1f));
        puzzle.flowerHintText = CreateText(panel.transform, "Hint", new Vector2(0, 232), new Vector2(780, 35),
            "", 18, FontStyles.Italic, new Color(0.95f, 0.85f, 0.6f, 1f));

        GameObject closedPocket = CreateRect(panel.transform, "Pocket_Closed", Vector2.zero, new Vector2(390, 390));
        Image imgClosed = closedPocket.AddComponent<Image>();
        imgClosed.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/corpse_pocket_closed.png");
        imgClosed.preserveAspect = true;
        closedPocket.AddComponent<Button>().onClick.AddListener(puzzle.OnCorpsePocketClicked);
        puzzle.closedPocketVisual = closedPocket;

        GameObject openedPocket = CreateRect(panel.transform, "Pocket_Opened", Vector2.zero, new Vector2(390, 390));
        Image imgOpened = openedPocket.AddComponent<Image>();
        imgOpened.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/corpse_pocket_opened.png");
        imgOpened.preserveAspect = true;
        openedPocket.AddComponent<Button>().onClick.AddListener(puzzle.OnCorpsePocketClicked);
        puzzle.openedPocketVisual = openedPocket;
        openedPocket.SetActive(false);

        GameObject flowerObj = CreateRect(panel.transform, "RedFlower_Sprout", new Vector2(-145, -15), new Vector2(180, 240));
        Image imgFlower = flowerObj.AddComponent<Image>();
        imgFlower.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/hoa_re_do.png");
        imgFlower.preserveAspect = true;
        flowerObj.AddComponent<Button>().onClick.AddListener(puzzle.OnRedFlowerClicked);
        puzzle.redFlowerSproutVisual = flowerObj;
        flowerObj.SetActive(false);

        GameObject filmObj = CreatePickableUIItem(panel.transform, "FilmReel_Item", new Vector2(0, -10), new Vector2(130, 130),
            LoadRuntimeSprite("Assets/Sprites/man_4/film_reel.png"), Color.gray, "cuon_phim", "Cuộn phim");
        puzzle.filmReelItem = filmObj;
        filmObj.SetActive(false);

        GameObject docObj = CreateRect(panel.transform, "ViralResearch_Note", new Vector2(165, -20), new Vector2(120, 140));
        Image imgDoc = docObj.AddComponent<Image>();
        imgDoc.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/doctor_note.png");
        imgDoc.preserveAspect = true;
        docObj.AddComponent<Button>().onClick.AddListener(() =>
        {
            Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                "Ghi chú: 'Virus X-1912. Gen gốc: Hoa Rễ Đỏ. Thuốc giải: chiết xuất rễ + cồn y tế. Liều: 4ml.'", 0f);
        });
        CreateText(docObj.transform, "Label", new Vector2(0, -85), new Vector2(130, 26), "Ghi chú", 16, FontStyles.Normal, Color.white);
        puzzle.viralResearchNote = docObj;
        docObj.SetActive(false);

        CreatePanelCloseButtons(panel);
        panel.SetActive(false);
        ozvCorpse.zoomPanel = panel;

        // --- Hệ thống thông gió trên tường (Câu đố 6 & Kết thúc) ---
        GameObject ventObj = new GameObject("Ventilation_Object");
        ventObj.transform.SetParent(roomRight.transform, false);
        ventObj.transform.localPosition = new Vector3(4.8f, 3.6f, 0f);
        ventObj.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        SpriteRenderer srVent = ventObj.AddComponent<SpriteRenderer>();
        srVent.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/ventilation_unit.png");
        srVent.sortingOrder = 1;
        ventObj.AddComponent<BoxCollider2D>().size = new Vector2(2.6f, 2.4f);
        ventObj.AddComponent<ItemHoverGlow>();
        OpenZoomView ozvVent = ventObj.AddComponent<OpenZoomView>();
        ozvVent.zoomPanel = CreateVentilationPanel(canvasTransform);
    }

    private static GameObject CreateVentilationPanel(Transform canvasTransform)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "VentilationZoom_Panel", new Color(0.03f, 0.04f, 0.04f, 0.96f));
        VentilationPuzzle puzzle = panel.AddComponent<VentilationPuzzle>();
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.fanSpinSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_quat_gio.wav");

        CreateText(panel.transform, "Title", new Vector2(0, 280), new Vector2(720, 45),
            "HỆ THỐNG THÔNG GIÓ PHÒNG THÍ NGHIỆM", 25, FontStyles.Bold, new Color(0.65f, 0.85f, 0.85f, 1f));

        // Step 1: 4 Bu-lông (↓ → ↑ ←)
        GameObject boltsLayer = CreateRect(panel.transform, "Bolts_Layer", Vector2.zero, new Vector2(680, 380));
        puzzle.boltStatusText = CreateText(boltsLayer.transform, "Status", new Vector2(0, 155), new Vector2(640, 40),
            "", 19, FontStyles.Bold, Color.white);

        GameObject ventImg = CreateRect(boltsLayer.transform, "Vent_Bg", Vector2.zero, new Vector2(280, 260));
        Image imgV = ventImg.AddComponent<Image>();
        imgV.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/ventilation_unit.png");
        imgV.preserveAspect = true;

        string[] arrows = { "v", ">", "^", "<" }; // Tránh Unicode lạ trên LiberationSans: dùng v, >, ^, <
        Vector2[] boltPos = { new Vector2(-120, 110), new Vector2(120, 110), new Vector2(-120, -110), new Vector2(120, -110) };
        for (int i = 0; i < 4; i++)
        {
            GameObject bGo = CreateRect(ventImg.transform, $"Bolt_{i}", boltPos[i], new Vector2(64, 64));
            Image bImg = bGo.AddComponent<Image>();
            bImg.color = new Color(0.45f, 0.42f, 0.38f, 1f);
            puzzle.boltImages[i] = bImg;
            puzzle.boltButtons[i] = bGo.AddComponent<Button>();
            CreateText(bGo.transform, "Txt", Vector2.zero, new Vector2(60, 60), arrows[i], 30, FontStyles.Bold, Color.white);
        }

        // Nút xem lại Giấy ảnh nếu đã rửa phim
        GameObject hintBtn = CreateRect(boltsLayer.transform, "Btn_ViewPhoto", new Vector2(-260, -145), new Vector2(170, 48));
        hintBtn.AddComponent<Image>().color = new Color(0.32f, 0.28f, 0.22f, 1f);
        hintBtn.AddComponent<Button>().onClick.AddListener(puzzle.TogglePhotoHint);
        CreateText(hintBtn.transform, "Txt", Vector2.zero, new Vector2(160, 44), "Xem Giấy Ảnh", 17, FontStyles.Bold, Color.white);

        GameObject hintPop = CreateRect(boltsLayer.transform, "PhotoHint_Popup", new Vector2(0, 0), new Vector2(360, 265));
        Image imgPop = hintPop.AddComponent<Image>();
        imgPop.preserveAspect = true;
        puzzle.photoHintPopup = hintPop;
        puzzle.photoHintImage = imgPop;
        puzzle.boltsLayer = boltsLayer;

        // Step 2: Bơm Vaccine & Gạt quạt
        GameObject fanLayer = CreateRect(panel.transform, "Fan_Layer", Vector2.zero, new Vector2(620, 340));
        puzzle.fanStatusText = CreateText(fanLayer.transform, "Status", new Vector2(0, 120), new Vector2(580, 45), "", 20, FontStyles.Bold, Color.white);
        GameObject btnInj = CreateRect(fanLayer.transform, "Btn_Inject", new Vector2(-130, -10), new Vector2(210, 75));
        btnInj.AddComponent<Image>().color = new Color(0.25f, 0.55f, 0.45f, 1f);
        btnInj.AddComponent<Button>().onClick.AddListener(puzzle.OnInjectVaccineClicked);
        CreateText(btnInj.transform, "Txt", Vector2.zero, new Vector2(200, 68), "Bơm Vaccine (4ml)", 19, FontStyles.Bold, Color.white);
        puzzle.injectButton = btnInj.GetComponent<Button>();

        GameObject btnLever = CreateRect(fanLayer.transform, "Btn_Lever", new Vector2(130, -10), new Vector2(210, 75));
        btnLever.AddComponent<Image>().color = new Color(0.7f, 0.35f, 0.2f, 1f);
        btnLever.AddComponent<Button>().onClick.AddListener(puzzle.OnPullFanLever);
        CreateText(btnLever.transform, "Txt", Vector2.zero, new Vector2(200, 68), "Gạt Cần Quạt", 19, FontStyles.Bold, Color.white);
        puzzle.fanLeverButton = btnLever.GetComponent<Button>();
        puzzle.fanLayer = fanLayer;

        // Step 3: Cutscene Kết Thúc Màn 4
        GameObject cutLayer = CreateRect(panel.transform, "Cutscene_Layer", Vector2.zero, new Vector2(780, 480));
        puzzle.endingTitleText = CreateText(cutLayer.transform, "EndTitle", new Vector2(0, 195), new Vector2(720, 48), "", 26, FontStyles.Bold, Color.white);
        puzzle.endingQuoteText = CreateText(cutLayer.transform, "EndQuote", new Vector2(0, -165), new Vector2(720, 65), "", 19, FontStyles.Italic, new Color(0.85f, 0.85f, 0.82f, 1f));

        GameObject daughterGo = CreateRect(cutLayer.transform, "Daughter_WhiteDress", new Vector2(0, 15), new Vector2(220, 300));
        Image imgDaughter = daughterGo.AddComponent<Image>();
        imgDaughter.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/daughter_white_dress.png");
        imgDaughter.preserveAspect = true;
        Button btnHand = daughterGo.AddComponent<Button>();
        btnHand.onClick.AddListener(puzzle.OnTouchDaughterHand);
        puzzle.daughterImage = imgDaughter;
        puzzle.touchHandButton = btnHand;
        daughterGo.SetActive(false);

        GameObject badge = CreateRect(cutLayer.transform, "Finish_Badge", new Vector2(0, 30), new Vector2(540, 80));
        badge.AddComponent<Image>().color = new Color(0.12f, 0.14f, 0.15f, 0.95f);
        CreateText(badge.transform, "Txt", Vector2.zero, new Vector2(520, 70),
            "HOÀN THÀNH MÀN 4: SỰ BIẾN DẠNG CỦA THỰC TẠI\n(Sẵn sàng bước sang Màn 5)", 22, FontStyles.Bold, new Color(0.55f, 0.95f, 0.78f, 1f));
        puzzle.finishBadge = badge;
        puzzle.cutsceneLayer = cutLayer;

        CreatePanelCloseButtons(panel);
        panel.SetActive(false);
        return panel;
    }

    // =========================================================================
    // HELPERS UI
    // =========================================================================
    private static GameObject CreateFullScreenPanel(Transform parent, string name, Color bgColor)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = bgColor;
        return panel;
    }

    private static GameObject CreateRect(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 pos, Vector2 size,
        string content, float fontSize, FontStyles style, Color color)
    {
        GameObject go = CreateRect(parent, name, pos, size);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static GameObject CreatePickableUIItem(Transform parent, string name, Vector2 pos, Vector2 size,
        Sprite sprite, Color fallbackColor, string itemID, string label)
    {
        GameObject obj = CreateRect(parent, name, pos, size);
        Image img = obj.AddComponent<Image>();
        if (sprite != null) { img.sprite = sprite; img.preserveAspect = true; }
        else img.color = fallbackColor;

        PickableItem pick = obj.AddComponent<PickableItem>();
        pick.itemID = itemID;
        pick.itemIcon = sprite;

        CreateText(obj.transform, "Label", new Vector2(0, -size.y * 0.5f - 18), new Vector2(150, 26),
            label, 16, FontStyles.Normal, Color.white);
        return obj;
    }

    private static void CreatePanelCloseButtons(GameObject panel)
    {
        GameObject btnX = CreateRect(panel.transform, "Btn_Close_X", new Vector2(-230, -35), new Vector2(60, 60));
        RectTransform rtX = btnX.GetComponent<RectTransform>();
        rtX.anchorMin = new Vector2(1, 1); rtX.anchorMax = new Vector2(1, 1); rtX.pivot = new Vector2(1, 1);
        btnX.AddComponent<Image>().color = new Color(0.85f, 0.15f, 0.15f, 0.95f);
        btnX.AddComponent<Button>();
        btnX.AddComponent<CloseZoomButton>().targetPanel = panel;
        CreateText(btnX.transform, "X", Vector2.zero, new Vector2(60, 60), "X", 34, FontStyles.Bold, Color.white);

        GameObject btnBack = CreateRect(panel.transform, "Btn_Return_Room", new Vector2(0, 165), new Vector2(260, 46));
        RectTransform rtB = btnBack.GetComponent<RectTransform>();
        rtB.anchorMin = new Vector2(0.45f, 0f); rtB.anchorMax = new Vector2(0.45f, 0f); rtB.pivot = new Vector2(0.5f, 0f);
        btnBack.AddComponent<Image>().color = new Color(0.2f, 0.22f, 0.28f, 0.95f);
        btnBack.AddComponent<Button>();
        btnBack.AddComponent<CloseZoomButton>().targetPanel = panel;
        CreateText(btnBack.transform, "Txt", Vector2.zero, new Vector2(260, 46), "< QUAY LẠI PHÒNG", 20, FontStyles.Bold, Color.white);
    }
}
